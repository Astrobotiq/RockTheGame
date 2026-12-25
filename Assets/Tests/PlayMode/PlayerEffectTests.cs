using System.Collections;
using System.Linq;
using System.Reflection;
using New_Scripts.Player;
using New_Scripts.Player.States;
using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>Tek vuruşluk oyuncu efektleri (PlayerVFXManager): hangi harekette hangisi çıkar, nereye ve ne yöne.</summary>
    public class PlayerEffectTests : PlayerRuleTestBase
    {
        private PlayerEffectSettingsSO _effects;

        [UnitySetUp]
        public IEnumerator FindEffects()
        {
            _effects = (PlayerEffectSettingsSO)typeof(PlayerVFXManager)
                .GetField("effects", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Player.VFX);
            Assert.IsNotNull(_effects, "Player.prefab'da efekt ayarı bağlı değil");
            ClearEffects();
            // Önceki testin dash izi sönsün.
            float deadline = Time.unscaledTime + Timeout;
            while (VisibleTrails().Length > 0 && Time.unscaledTime < deadline) yield return null;
            Assert.IsEmpty(VisibleTrails(), "eski iz sönmedi");
        }

        private static ParticleSystem[] Alive(ParticleSystem prefab) =>
            Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)
                .Where(p => p.name == prefab.name + "(Clone)" && p.particleCount > 0).ToArray();

        private static void ClearEffects()
        {
            foreach (var system in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                if (system.name.StartsWith("FX_Studyo_")) system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static IEnumerator WaitForEffect(ParticleSystem prefab, System.Action<Transform> found = null)
        {
            float deadline = Time.unscaledTime + Timeout;
            while (Alive(prefab).Length == 0 && Time.unscaledTime < deadline) yield return null;
            Assert.IsNotEmpty(Alive(prefab), $"{prefab.name} çıkmadı");
            found?.Invoke(Alive(prefab)[0].transform);
        }

        private float FeetY => Player.PlayerRigidbody.position.y - 0.5f;

        [UnityTest]
        public IEnumerator Jump_ThenSoftLanding_AtFeet()
        {
            yield return LandOnFloor();
            yield return WaitFixedSteps(3);
            float floorY = FeetY;
            ClearEffects();

            yield return PressJump();
            Transform jump = null;
            yield return WaitForEffect(_effects.Jump, t => jump = t);
            Assert.AreEqual(floorY, jump.position.y, 0.35f, "zıplama tozu yerde");
            Assert.IsEmpty(Alive(_effects.SoftLand));

            yield return WaitForAir();
            yield return WaitForEffect(_effects.SoftLand, t => Assert.AreEqual(floorY, t.position.y, 0.1f, "iniş tozu yerde"));
            Assert.IsEmpty(Alive(_effects.HardLand), "normal iniş sert değil");
        }

        [UnityTest]
        public IEnumerator FastFall_LandsHard()
        {
            SpawnFloor(Player.PlayerRigidbody.position.y - 20f);
            Input.LeftStick = Vector2.down;

            yield return WaitForEffect(_effects.HardLand);
            Assert.IsEmpty(Alive(_effects.SoftLand));
        }

        [UnityTest]
        public IEnumerator Run_ThenTurn_ShowsRunAndSkid()
        {
            yield return LandOnFloor();
            Input.LeftStick = Vector2.right;
            yield return WaitForEffect(_effects.Run, t => Assert.Less(t.right.x, 0f, "toz geriye bakar"));
            yield return WaitFixedSteps(20);
            Assert.IsEmpty(Alive(_effects.Skid));

            Input.LeftStick = Vector2.left;
            yield return WaitForEffect(_effects.Skid, t => Assert.Greater(t.right.x, 0f, "toz kayılan yöne bakar"));
        }

        [UnityTest]
        public IEnumerator Dash_BurstsBackwards()
        {
            Input.LeftStick = Vector2.right;
            yield return PressDash();
            yield return WaitForEffect(_effects.Dash, t => Assert.Less(t.right.x, -0.9f));
        }

        private static MeshRenderer[] VisibleTrails() =>
            Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r => r.name == "PaperTrail" && r.enabled).ToArray();

        [UnityTest]
        public IEnumerator Dash_DrawsPaperTrail_InsteadOfOldTrail_ThenFades()
        {
            float startX = Player.PlayerRigidbody.position.x;
            Input.LeftStick = Vector2.right;
            yield return PressDash();
            yield return WaitForState<DashState>();
            yield return WaitForHitStopEnd();
            yield return WaitFixedSteps(5);

            Assert.IsInstanceOf<DashState>(Player.CurrentState);
            Assert.AreEqual(1, VisibleTrails().Length, "dash izi");
            Assert.IsFalse(Player.VFX.MovementTrail.emitting, "eski çizgi dash'te çıkmaz");
            Assert.IsEmpty(Object.FindObjectsByType<GhostAfterimage>(FindObjectsSortMode.None), "gövde kopyası yok");
            Bounds bounds = VisibleTrails()[0].bounds;
            Assert.AreEqual(startX, bounds.min.x, 0.3f, "iz dash'in başladığı yerden");
            Assert.AreEqual(Player.transform.position.x, bounds.max.x, 0.8f, "iz oyuncuya kadar");

            yield return new WaitForSeconds(0.6f);
            Assert.IsEmpty(VisibleTrails(), "iz söner");
        }

        [UnityTest]
        public IEnumerator Dash_InterruptedByRespawn_TrailDoesNotStretch()
        {
            Input.LeftStick = Vector2.right;
            yield return PressDash();
            yield return WaitForState<DashState>();
            yield return WaitForHitStopEnd();
            yield return WaitFixedSteps(3);

            yield return ResetPlayerAt(Origin + new Vector2(0f, 40f));
            foreach (MeshRenderer trail in VisibleTrails())
                Assert.Less(trail.bounds.size.magnitude, 8f, "iz doğulan yere uzamaz");
        }

        private static int VisibleCopies() =>
            Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Count(r => r.name == "PaperCopy" && r.enabled);

        [UnityTest]
        public IEnumerator Swing_DrawsPaperTrail_WithBodyCopies()
        {
            yield return GrabWithRight(Player.PlayerRigidbody.position + new Vector2(5f, 3f));
            bool copied = false;
            float deadline = Time.unscaledTime + 1.5f;
            while (!copied && Time.unscaledTime < deadline)
            {
                yield return null;
                copied = VisibleCopies() > 0;
            }

            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            Assert.IsNotEmpty(VisibleTrails(), "sallanma izi");
            Assert.IsTrue(copied, "gövde kopyası");
            Assert.IsFalse(Player.VFX.MovementTrail.emitting, "eski çizgi çıkmaz");
        }

        [UnityTest]
        public IEnumerator FastFall_HasTrail_NormalFallDoesNot()
        {
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(-Player.Stats.MaxFall, Player.Velocity.y, 0.1f, "normal düşüş sınırında");
            Assert.IsEmpty(VisibleTrails(), "normal düşüşte iz yok");

            Input.LeftStick = Vector2.down;
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, VisibleTrails().Length, "hızlı düşüş izi");
            Assert.AreEqual(0, VisibleCopies(), "kopyası yok");
        }

        [UnityTest]
        public IEnumerator LaunchPad_TrailWhileRising_EndsBeforeFalling()
        {
            EnterAir(new Vector2(0f, 32f), AirEntry.LaunchPad());
            yield return new WaitForSeconds(0.12f);
            Assert.AreEqual(1, VisibleTrails().Length, "yükselirken iz");

            float deadline = Time.unscaledTime + Timeout;
            while (Player.Velocity.y > 0f && Time.unscaledTime < deadline) yield return null;
            yield return new WaitForSeconds(0.25f);
            Assert.IsEmpty(VisibleTrails(), "düşerken iz yok");
        }

        [UnityTest]
        public IEnumerator Slingshot_OneTrail_FromLaunchThroughFlight()
        {
            Vector2 start = Player.PlayerRigidbody.position;
            Player.LeftAnchor = start + new Vector2(4f, 0f);
            Player.RightAnchor = start + new Vector2(4f, 0f);
            Input.IsLeftTriggerHeld = Input.IsRightTriggerHeld = true;
            Player.TransitionToState(new SlingshotState(Player));
            Assert.IsEmpty(VisibleTrails(), "gerilmede iz yok");

            float deadline = Time.unscaledTime + Timeout;
            while (Player.CurrentState is SlingshotState && Time.unscaledTime < deadline) yield return null;
            yield return WaitFixedSteps(3);
            Assert.IsTrue(Player.CurrentState is NormalState { IsSlingshotFlight: true }, "sapan uçuşu");
            Assert.AreEqual(1, VisibleTrails().Length, "fırlatış ve uçuş tek iz");
            Assert.AreEqual(Player.transform.position.x, VisibleTrails()[0].bounds.max.x, 1.5f, "iz oyuncuya kadar");
        }

        [UnityTest]
        public IEnumerator Hyper_HasTrailWithCopies_EndsAfterLanding()
        {
            yield return LandOnFloor();
            Input.LeftStick = Vector2.right;
            EnterAir(new Vector2(Player.Stats.HyperSpeedX, 7.5f), AirEntry.Hyper());
            yield return new WaitForSeconds(0.12f);
            Assert.IsTrue(Player.CurrentState is NormalState { IsHyperFlight: true }, "hyper uçuşu");
            Assert.AreEqual(1, VisibleTrails().Length, "hyper izi");
            Assert.Greater(VisibleCopies(), 0, "gövde kopyası");

            yield return WaitForGround();
            yield return new WaitForSeconds(0.45f);
            Assert.IsEmpty(VisibleTrails(), "yerde iz söner");
        }

        [UnityTest]
        public IEnumerator WallJump_DustSitsOnWall()
        {
            yield return SlideOnRightWall();
            float wallX = Player.PlayerRigidbody.position.x + WallTouchOffset;
            ClearEffects();

            yield return PressJump();
            yield return WaitForEffect(_effects.WallJump, t =>
            {
                Assert.AreEqual(wallX, t.position.x, 0.06f, "duvar yüzeyinde");
                Assert.Less(t.up.x, -0.9f, "duvardan dışarı bakar");
            });
            Assert.IsEmpty(Alive(_effects.Jump));
        }

        [UnityTest]
        public IEnumerator Wallbounce_HasItsOwnBurst_NotJumpDust()
        {
            SpawnWall(Player.PlayerRigidbody.position.x + WallTouchOffset);
            EnterAir(new Vector2(-Player.Stats.SuperWallJumpH, Player.Stats.SuperWallJumpSpeed),
                AirEntry.Wallbounce(Player.Stats.SuperWallJumpVarTime));

            yield return WaitForEffect(_effects.Wallbounce, t => Assert.IsTrue(t.right.x < 0f && t.right.y < 0f, "aşağı ve dışarı"));
            Assert.IsEmpty(Alive(_effects.Jump));
        }

        [UnityTest]
        public IEnumerator SwingRelease_Bursts()
        {
            yield return GrabWithRight(Player.PlayerRigidbody.position + new Vector2(3f, 4f));
            yield return WaitFixedSteps(5);
            Assert.IsEmpty(Alive(_effects.GrappleRelease));

            Input.IsRightTriggerHeld = false;
            yield return WaitForEffect(_effects.GrappleRelease,
                t => Assert.Less(Vector2.Dot(t.right, Player.Velocity.normalized), -0.8f, "gidişin tersine"));
        }

        [UnityTest]
        public IEnumerator Slingshot_LaunchesAndSlamsIntoWall()
        {
            Vector2 start = Player.PlayerRigidbody.position;
            float wallX = start.x + 9f;
            SpawnWall(wallX);
            Player.LeftAnchor = start + new Vector2(4f, 0f);
            Player.RightAnchor = start + new Vector2(4f, 0f);
            Input.IsLeftTriggerHeld = Input.IsRightTriggerHeld = true;
            Player.TransitionToState(new SlingshotState(Player));

            yield return WaitForEffect(_effects.SlingshotLaunch, t => Assert.Less(t.right.x, -0.9f, "gidişin tersine"));
            yield return WaitForEffect(_effects.SlingshotSlam, t =>
            {
                Assert.AreEqual(wallX, t.position.x, 0.06f, "duvar yüzeyinde");
                Assert.Less(t.up.x, -0.9f, "duvardan dışarı bakar");
            });
        }

        [UnityTest]
        public IEnumerator Respawn_Bursts()
        {
            yield return ResetPlayerAt(Origin);
            yield return WaitForEffect(_effects.Respawn);
        }
    }
}
