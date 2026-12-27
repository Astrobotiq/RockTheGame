using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using New_Scripts.Audio;
using New_Scripts.Platform;
using New_Scripts.Player;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>docs/bozulmamali-davranislar.md PD1-PD5: dash'li pad zıplaması (docs/dash-pad-plani.md).</summary>
    public class LaunchPadDashRulesTests : PlayerRuleTestBase
    {
        private float _hitStopDuration;
        private readonly List<float> _notePitches = new List<float>();
        private AudioCuePlayEventChannelSO _noteChannel;

        // Dash yolundan uzakta: pad yalnızca oyuncu ışınlanınca ya da üstüne dash atınca değer.
        private static Vector2 PadPosition => Origin + new Vector2(30f, 0f);

        private float NormalSpeed => Player.Stats.LaunchPadSpeed;
        private float DashSpeed => Player.Stats.LaunchPadSpeed * Player.Stats.LaunchPadDashMultiplier;

        [UnitySetUp]
        public IEnumerator SaveStats()
        {
            _hitStopDuration = Player.Stats.HitStopDuration;
            yield break;
        }

        [UnityTearDown]
        public IEnumerator RestoreStats()
        {
            Player.Stats.HitStopDuration = _hitStopDuration;
            if (_noteChannel != null) _noteChannel.OnPlayRequested -= RecordNote;
            _noteChannel = null;
            yield break;
        }

        // Pad'in nota sistemini dinler. Ses kapısı testler arası ortak asset'te durur: sıfırlanır.
        private void ListenNotes(LaunchPad pad)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var notes = (BounceNotePlayerSO)typeof(LaunchPad).GetField("noteSystem", flags).GetValue(pad);
            Assert.IsNotNull(notes, "test pad'inde nota sistemi yok");
            typeof(BounceNotePlayerSO).GetField("gate", flags).SetValue(notes, null);
            _noteChannel = (AudioCuePlayEventChannelSO)typeof(BounceNotePlayerSO).GetField("sfxPlayChannel", flags).GetValue(notes);
            _notePitches.Clear();
            _noteChannel.OnPlayRequested += RecordNote;
        }

        private void RecordNote(AudioCueSO cue, AudioCuePlayParams p)
        {
            if (cue.name.StartsWith("Note_")) _notePitches.Add(p.PitchMultiplier);
        }

        private IEnumerator DashDownAndWaitForEnd()
        {
            Input.LeftStick = Vector2.down;
            yield return PressDash();
            yield return WaitForState<DashState>();
            float deadline = Time.unscaledTime + Timeout;
            while (Player.CurrentState is DashState && Time.unscaledTime < deadline)
                yield return new WaitForFixedUpdate();
            Assert.IsInstanceOf<NormalState>(Player.CurrentState, "Dash bitmedi");
            Input.LeftStick = Vector2.zero;
        }

        private IEnumerator WaitForPadLaunch()
        {
            float deadline = Time.unscaledTime + Timeout;
            while (!(Player.CurrentState is NormalState { LastEntry: AirEntryKind.LaunchPad }) && Time.unscaledTime < deadline)
                yield return null;
            Assert.IsTrue(Player.CurrentState is NormalState { LastEntry: AirEntryKind.LaunchPad },
                $"Pad firlatmadi; durum {Player.CurrentState.GetType().Name}");
            yield return WaitForHitStopEnd();
        }

        // Zıplama tutması (JumpHoldTime) boyunca dikey hız fırlatma hızında sabit.
        private void AssertLaunch(bool dashed)
        {
            string info = $"durum {Player.CurrentState.GetType().Name}, hiz {Player.Velocity}, donuk {Player.IsPaused}, " +
                          $"konum {Player.PlayerRigidbody.position - Origin}, hitstop {New_Scripts.Player.IFramePauseable.HitStopEvents.IsActive}";
            Assert.AreEqual(dashed ? DashSpeed : NormalSpeed, Player.Velocity.y, 0.01f, info);
            Assert.AreEqual(dashed, Player.CurrentState is NormalState { IsDashLaunchFlight: true });
        }

        [UnityTest]
        public IEnumerator PD1_DashOntoPad_LaunchesFaster()
        {
            var pad = SpawnLaunchPad(PadPosition);
            yield return ResetPlayerAt(LaunchPadTouchPoint(pad) + Vector2.up * 2f);
            ListenNotes(pad);

            Input.LeftStick = Vector2.down;
            yield return PressDash();
            yield return WaitForPadLaunch();

            AssertLaunch(dashed: true);
            Assert.IsTrue(Player.HasDashCharge);
            yield return AssertLaunchVisuals(pad, dashed: true);
            Assert.AreEqual(2, _notePitches.Count, "nota + oktav");
            Assert.AreEqual(_notePitches[0] * 2f, _notePitches[1], 0.001f);
        }

        // İkinci dalga (Burst2) ve uzun iz yalnız dash'li fırlatmada.
        private IEnumerator AssertLaunchVisuals(LaunchPad pad, bool dashed)
        {
            yield return new WaitForSecondsRealtime(0.25f);

            var bursts = pad.GetComponentsInChildren<LiquidLightBurst>();
            Assert.AreEqual(2, bursts.Length, "pad'de iki dalga olmali");
            int showing = 0;
            foreach (var burst in bursts)
                if (burst.GetComponent<SpriteRenderer>().enabled) showing++;
            Assert.AreEqual(dashed ? 2 : 1, showing, "acik dalga sayisi");

            var style = typeof(PlayerVFXManager).GetField("activeStyle", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(style, "PlayerVFXManager.activeStyle alani bulunamadi");
            var effects = Player.VFX.Effects;
            Assert.AreSame(dashed ? effects.LaunchPadDashTrail : effects.LaunchPadTrail, style.GetValue(Player.VFX));
        }

        [UnityTest]
        public IEnumerator PD1_WithoutDash_LaunchesAtNormalSpeed()
        {
            var pad = SpawnLaunchPad(PadPosition);
            ListenNotes(pad);
            Teleport(LaunchPadTouchPoint(pad));
            yield return WaitForPadLaunch();

            AssertLaunch(dashed: false);
            yield return AssertLaunchVisuals(pad, dashed: false);
            Assert.AreEqual(1, _notePitches.Count, "dash'sizde oktav yok");
        }

        [UnityTest]
        public IEnumerator PD2_ShortlyAfterDash_StillCounts()
        {
            var pad = SpawnLaunchPad(PadPosition);
            yield return DashDownAndWaitForEnd();
            for (int i = 0; i < 2; i++)
                yield return new WaitForFixedUpdate();

            Teleport(LaunchPadTouchPoint(pad));
            yield return WaitForPadLaunch();

            AssertLaunch(dashed: true);
        }

        [UnityTest]
        public IEnumerator PD2_AfterGrace_DoesNotCount()
        {
            var pad = SpawnLaunchPad(PadPosition);
            yield return DashDownAndWaitForEnd();
            for (int i = 0; i < 8; i++)
                yield return new WaitForFixedUpdate();

            Teleport(LaunchPadTouchPoint(pad));
            yield return WaitForPadLaunch();

            AssertLaunch(dashed: false);
        }

        [UnityTest]
        public IEnumerator PD3_GrappleAfterDash_ClearsRecord()
        {
            var pad = SpawnLaunchPad(PadPosition);
            yield return DashDownAndWaitForEnd();

            // Araya fizik adımı girmeden tut ve bırak: tolerans dolmuş olamaz.
            GrabNowWithRight(SpawnNode(Player.PlayerRigidbody.position + new Vector2(3f, 3f)));
            Input.IsRightTriggerHeld = false;
            ApplyInputNow();
            Assert.IsInstanceOf<NormalState>(Player.CurrentState, "Kanca birakilmadi");

            Teleport(LaunchPadTouchPoint(pad));
            yield return WaitForPadLaunch();

            AssertLaunch(dashed: false);
        }

        [UnityTest]
        public IEnumerator PD4_DiagonalDashAndJumpOnPad_IsNotHyper()
        {
            Player.Stats.HitStopDuration = 0f;
            float floorTop = Player.PlayerRigidbody.position.y - 1f;
            SpawnFloor(floorTop);
            yield return WaitForGround();
            yield return WaitFixedSteps(20);
            yield return WaitForHitStopEnd();

            // Pad önce kapalı: dash yerde başlasın, ilk fizik adımında pad ve hyper aynı anda mümkün olsun.
            var pad = SpawnLaunchPad(PadPosition);
            pad.gameObject.SetActive(false);

            var buffer = typeof(PlayerController).GetField("<JumpBufferTimer>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(buffer, "PlayerController.JumpBufferTimer alani bulunamadi");
            Input.LeftStick = new Vector2(1f, -1f).normalized;
            Input.IsDashPressed = true;
            ApplyInputNow();
            Input.IsDashPressed = false;
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "Dash baslamadi");
            yield return WaitForHitStopEnd();

            Assert.IsTrue(Player.IsGrounded, "Dash yerde olmali");
            buffer.SetValue(Player, 1f);
            // Pedin üst yüzeyi zeminle aynı hizada: oyuncu pedin üstünde duruyor gibi.
            var box = pad.GetComponent<BoxCollider2D>();
            pad.transform.position = new Vector2(Player.PlayerRigidbody.position.x - box.offset.x,
                floorTop - box.offset.y - box.size.y * 0.5f);
            pad.gameObject.SetActive(true);
            Physics2D.SyncTransforms();
            yield return WaitForPadLaunch();

            Assert.IsFalse(Player.CurrentState is NormalState { IsHyperFlight: true }, "Pad ustunde hyper olmamali");
            AssertLaunch(dashed: true);
        }

        [UnityTest]
        public IEnumerator PD5_ChainedDashLaunches_ReachSameHeight()
        {
            var pad = SpawnLaunchPad(PadPosition);
            float touchY = LaunchPadTouchPoint(pad).y;
            yield return ResetPlayerAt(LaunchPadTouchPoint(pad) + Vector2.up * 2f);

            var apexes = new List<float>();
            for (int i = 0; i < 3; i++)
            {
                float deadline = Time.unscaledTime + Timeout * 2f;
                while (Player.PlayerRigidbody.position.y > touchY + 2.5f && Time.unscaledTime < deadline)
                    yield return new WaitForFixedUpdate();

                // Fizik adımından dönen coroutine'de basılan tuş iki Update görür: önce kareye dön.
                yield return null;
                Input.LeftStick = Vector2.down;
                yield return PressDash();
                yield return WaitForState<DashState>();
                deadline = Time.unscaledTime + Timeout;
                while (Player.CurrentState is DashState && Time.unscaledTime < deadline)
                    yield return new WaitForFixedUpdate();
                Input.LeftStick = Vector2.zero;
                yield return WaitForPadLaunch();
                AssertLaunch(dashed: true);

                float apex = touchY;
                deadline = Time.unscaledTime + Timeout * 2f;
                while (Player.Velocity.y > 0f && Time.unscaledTime < deadline)
                {
                    yield return new WaitForFixedUpdate();
                    apex = Mathf.Max(apex, Player.PlayerRigidbody.position.y);
                }
                apexes.Add(apex - touchY);
            }

            string heights = string.Join(", ", apexes);
            Assert.Greater(apexes[0], 14f, $"dash'li tepe normalden (~12) yuksek olmali: {heights}");
            Assert.AreEqual(apexes[0], apexes[1], 0.5f, heights);
            Assert.AreEqual(apexes[0], apexes[2], 0.5f, heights);
        }
    }
}
