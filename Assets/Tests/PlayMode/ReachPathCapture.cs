using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using New_Scripts.LevelDesign;
using New_Scripts.Player;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Ulaşım yollarını ölçer (docs/ulasim-yollari-plani.md): gerçek oyuncuyu sabit girdilerle koşturur, her fizik adımında
    /// konumunu kaydeder ve LevelDesign/SO/ReachPaths.asset'e yazar. Kural testi değil: normal koşuda çalışmaz, yalnızca
    /// adıyla çağrılınca (`--filter RockTheGame.Tests.PlayMode.ReachPathCapture`).
    ///
    /// Her hareket kenarda başlar: zemin başlangıçta biter, önü boştur. Koşarak başlayanlar kenarın gerisinden koşar ve
    /// girdi, oyuncunun sağ yüzü kenara vardığı adımda verilir; kayıt o adımda başlar.
    /// </summary>
    [Explicit("Ulaşım yollarını ölçer, kural testi değil")]
    [Category("ReachCapture")]
    public class ReachPathCapture : PlayerRuleTestBase
    {
        public const string AssetPath = "Assets/Scripts/New-Scripts/LevelDesign/SO/ReachPaths.asset";

        private const float MaxSeconds = 2f;
        private const float MinY = -12f;
        private const float RunUp = 4f;
        private const float HalfWidth = 0.5f;

        /// <summary>Kenarın x'i (zeminin sağ yüzü). Duran oyuncunun merkezi bunun yarım birim gerisinde.</summary>
        private float EdgeX => Origin.x + HalfWidth;

        private readonly List<ReachPath> _captured = new List<ReachPath>();

        private static readonly Dictionary<ReachPathCategory, Color> CategoryColors = new Dictionary<ReachPathCategory, Color>
        {
            { ReachPathCategory.Jump, new Color(1f, 0.92f, 0.3f) },
            { ReachPathCategory.GroundDash, new Color(0.35f, 1f, 0.45f) },
            { ReachPathCategory.AirDash, new Color(0.3f, 0.95f, 1f) },
            { ReachPathCategory.Hyper, new Color(1f, 0.35f, 0.9f) },
            { ReachPathCategory.Wall, new Color(1f, 0.6f, 0.2f) },
            { ReachPathCategory.Fall, new Color(0.75f, 0.75f, 0.75f) },
        };

        [UnityTest]
        public IEnumerator CaptureAll()
        {
            yield return Capture("jump-full-run", "Koşarak tam zıplama", ReachPathCategory.Jump,
                "Tam hızla koşarken kenarda zıpla, zıplamayı basılı tut, çubuk sağda.", JumpFullRun());
            yield return Capture("jump-short-run", "Koşarak kısa zıplama", ReachPathCategory.Jump,
                "Tam hızla koşarken kenarda zıpla, bir adım sonra bırak, çubuk sağda.", JumpShortRun());
            yield return Capture("jump-full-still", "Durarak tam zıplama", ReachPathCategory.Jump,
                "Kenarda dururken zıpla, basılı tut, havada çubuk sağda.", JumpFullStill());
            yield return Capture("jump-vertical", "Dik zıplama", ReachPathCategory.Jump,
                "Kenarda dururken zıpla, basılı tut, çubuk boş.", JumpVertical());
            yield return Capture("fall-run", "Koşarak kenardan düşme", ReachPathCategory.Fall,
                "Tam hızla koşarak kenardan yürü, çubuk sağda.", FallRun());
            yield return Capture("dash-ground-right", "Yerden → dash", ReachPathCategory.GroundDash,
                "Kenarda dururken → dash, sonra çubuk sağda.", GroundDash(Vector2.right));
            yield return Capture("dash-ground-upright", "Yerden ↗ dash", ReachPathCategory.GroundDash,
                "Kenarda dururken ↗ dash, sonra çubuk sağda.", GroundDash(new Vector2(1f, 1f).normalized));
            yield return Capture("hyper", "Hyper (↘ dash + zıpla)", ReachPathCategory.Hyper,
                "Kenarda dururken ↘ dash ve hemen zıpla (erken hyper), basılı tut, çubuk sağda.", Hyper());

            foreach (var (suffix, name, dir) in new[]
                     {
                         ("right", "→", Vector2.right),
                         ("upright", "↗", new Vector2(1f, 1f).normalized),
                         ("up", "↑", Vector2.up),
                         ("downright", "↘", new Vector2(1f, -1f).normalized),
                     })
            {
                yield return Capture($"jumpdash-apex-{suffix}", $"Zıpla + tepede {name} dash", ReachPathCategory.AirDash,
                    $"Koşarak tam zıpla, yükselişin bittiği ilk adımda {name} dash, sonra çubuk sağda.", JumpFullRun(),
                    DashAtApex(dir));
            }
            yield return Capture("jumpdash-early-upright", "Zıpla + hemen ↗ dash", ReachPathCategory.AirDash,
                "Koşarak tam zıpla, 3. fizik adımında ↗ dash, sonra çubuk sağda.", JumpFullRun(),
                DashAtStep(3, new Vector2(1f, 1f).normalized));

            yield return Capture("walljump-slide", "Kayarken duvar zıplaması", ReachPathCategory.Wall,
                "Sağ duvarda kayarken zıpla (WallSlideJumpForce), havada çubuk sola. Başlangıç: duvara değen oyuncunun merkezi.",
                WallSlideJump(), withFloor: false);
            yield return Capture("walljump-climb-neutral", "Tutunurken dik zıplama", ReachPathCategory.Wall,
                "Sağ duvara tutunmuşken zıpla (ClimbVerticalJumpVelocity), bumper bırakılır, çubuk boş.",
                WallClimbJump(Vector2.zero), withFloor: false);
            yield return Capture("walljump-climb-drift", "Tutunurken zıpla, havada uzaklaş", ReachPathCategory.Wall,
                "Sağ duvara tutunmuşken zıpla (zıplama hep dik), bumper bırakılır, havada çubuk sola.",
                WallClimbJump(Vector2.left), withFloor: false);

            Save();
        }

        // ---- Hareketler: her biri kayıt başlangıcında oyuncuyu hazır bırakır ve ilk girdiyi verir ----

        private IEnumerator JumpFullRun()
        {
            yield return RunToEdge();
            Jump(held: true);
        }

        private IEnumerator JumpShortRun()
        {
            yield return RunToEdge();
            Jump(held: true);
            _onStep = step => { if (step >= 1) Input.IsJumpHeld = false; };
        }

        private IEnumerator JumpFullStill()
        {
            yield return StandAtEdge();
            Jump(held: true);
            Input.LeftStick = Vector2.right;
        }

        private IEnumerator JumpVertical()
        {
            yield return StandAtEdge();
            Jump(held: true);
        }

        private IEnumerator FallRun()
        {
            yield return RunToEdge();
        }

        private IEnumerator GroundDash(Vector2 direction)
        {
            yield return StandAtEdge();
            DashNow(direction);
            Input.LeftStick = Vector2.right;
        }

        private IEnumerator Hyper()
        {
            yield return StandAtEdge();
            DashNow(new Vector2(1f, -1f).normalized);
            FillJumpBuffer();
            Input.IsJumpHeld = true;
            _expectHyper = true;
        }

        // Kayıt sırasında verilen girdiler: adım numarasıyla çağrılır (1 = ilk kaydedilen adım).

        private Action<int> DashAtApex(Vector2 direction)
        {
            bool done = false;
            return step =>
            {
                if (done || Player.Velocity.y > 0f) return;
                done = true;
                DashNow(direction);
                Input.LeftStick = Vector2.right;
            };
        }

        private Action<int> DashAtStep(int at, Vector2 direction) => step =>
        {
            if (step != at) return;
            DashNow(direction);
            Input.LeftStick = Vector2.right;
        };

        private IEnumerator WallSlideJump()
        {
            yield return WaitForAir();
            _wall = SpawnWall(Player.PlayerRigidbody.position.x + WallTouchOffset);
            Input.LeftStick = Vector2.right;
            yield return WaitForState<WallSlidingState>();
            yield return WaitForHitStopEnd();
            Input.LeftStick = Vector2.zero;
            Jump(held: true);
            Input.LeftStick = Vector2.left;
        }

        private IEnumerator WallClimbJump(Vector2 stickAfter)
        {
            yield return WaitForAir();
            _wall = SpawnWall(Player.PlayerRigidbody.position.x + WallTouchOffset);
            Input.IsRightBumperHeld = true;
            yield return WaitForState<WallClimbingState>();
            yield return WaitForHitStopEnd();
            Input.IsRightBumperHeld = false;
            Jump(held: true);
            Input.LeftStick = stickAfter;
        }

        // ---- Kayıt ----

        private Action<int> _onStep;
        private GameObject _wall;
        private bool _expectHyper;

        private IEnumerator Capture(string id, string displayName, ReachPathCategory category, string notes, IEnumerator setup,
            Action<int> onStep = null, bool withFloor = true)
        {
            Input.Clear();
            _onStep = null;
            _expectHyper = false;
            yield return WaitForHitStopEnd();
            yield return ResetPlayerAt(Origin);
            GameObject floor = withFloor
                ? SpawnBox("ReachFloor", new Vector2(EdgeX - 10f, Origin.y - 1f), new Vector2(20f, 1f), 0f)
                : null;

            yield return setup;
            if (onStep != null) _onStep = onStep;

            Vector2 start = Player.PlayerRigidbody.position;
            var points = new List<Vector2> { Vector2.zero };
            bool leftGround = !Player.IsInNormalGround;
            bool sawHyper = false;
            int maxSteps = Mathf.RoundToInt(MaxSeconds / Time.fixedDeltaTime);
            int steps = 0;
            float deadline = Time.unscaledTime + 10f;

            while (steps < maxSteps)
            {
                yield return new WaitForFixedUpdate();
                Assert.Less(Time.unscaledTime, deadline, $"{id}: kayıt bitmedi");
                if (Player.IsPaused) continue; // hit stop: oyuncu durur, yol aynı

                steps++;
                Vector2 p = Player.PlayerRigidbody.position - start;
                points.Add(p);

                _onStep?.Invoke(steps);
                if (Player.CurrentState is NormalState { IsHyperFlight: true }) sawHyper = true;

                if (!Player.IsInNormalGround) leftGround = true;
                else if (leftGround) break; // geri indi
                if (p.y < MinY) break;
            }

            Assert.IsTrue(leftGround, $"{id}: oyuncu yerden hiç ayrılmadı; durum {Player.CurrentState?.GetType().Name}");
            if (_expectHyper) Assert.IsTrue(sawHyper, $"{id}: hyper olmadı");

            _captured.Add(new ReachPath
            {
                Id = id,
                DisplayName = displayName,
                Category = category,
                Color = CategoryColors[category],
                Points = points.ToArray(),
                StepSeconds = Time.fixedDeltaTime,
                Notes = notes
            });

            Vector2 apex = ReachPathMetrics.Apex(points.ToArray());
            string distance = ReachPathMetrics.TryDistanceAtStartHeight(points.ToArray(), out float x) ? x.ToString("0.00") : "-";
            Debug.Log($"[ReachCapture] {id}: tepe ({apex.x:0.00}, {apex.y:0.00}), başlangıç yüksekliği {distance}, " +
                      $"{points.Count} nokta, son ({points[points.Count - 1].x:0.00}, {points[points.Count - 1].y:0.00})");

            Input.Clear();
            if (floor != null) UnityEngine.Object.Destroy(floor);
            // Duvar TearDown'u beklemeden kalkar: sonraki hareketin önüne çıkmasın.
            if (_wall != null) UnityEngine.Object.Destroy(_wall);
            _wall = null;
            yield return null;
        }

        // ---- Kurulum yardımcıları ----

        /// <summary>Kenarda durur: oyuncunun sağ yüzü kenarla aynı hizada.</summary>
        private IEnumerator StandAtEdge()
        {
            yield return WaitFixedSteps(10);
            yield return WaitForGround();
            yield return WaitForHitStopEnd();
            Assert.AreEqual(0f, Player.Velocity.x, 0.01f, "kenarda durmuyor");
        }

        /// <summary>Kenarın gerisinden sağa koşar; merkez başlangıç noktasına (sağ yüz kenara) vardığı adımda döner.</summary>
        private IEnumerator RunToEdge()
        {
            Teleport(Origin - new Vector2(RunUp, 0f));
            yield return WaitFixedSteps(10);
            yield return WaitForGround();
            yield return WaitForHitStopEnd();

            Input.LeftStick = Vector2.right;
            float deadline = Time.unscaledTime + Timeout;
            while (Player.PlayerRigidbody.position.x < Origin.x)
            {
                Assert.Less(Time.unscaledTime, deadline, "kenara koşulamadı");
                yield return new WaitForFixedUpdate();
            }
            AssertOnGround("kenara varmadan yerden ayrıldı");
            Assert.AreEqual(Player.Stats.MoveSpeed, Player.Velocity.x, 0.01f, "tam hıza ulaşılmadı");
        }

        private void Jump(bool held)
        {
            Input.IsJumpHeld = held;
            FillJumpBuffer();
            ApplyInputNow();
            AssertInAir("zıplanmadı");
        }

        private void DashNow(Vector2 direction)
        {
            Input.LeftStick = direction;
            Input.IsDashPressed = true;
            ApplyInputNow();
            Input.IsDashPressed = false;
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "Dash başlamadı");
        }

        // 1 sn: WaitForFixedUpdate ile sonraki adım arasındaki bir kare buffer'ı bitirmesin (HyperRulesTests ile aynı).
        private void FillJumpBuffer()
        {
            var field = typeof(PlayerController).GetField("<JumpBufferTimer>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "PlayerController.JumpBufferTimer alanı bulunamadı");
            field.SetValue(Player, 1f);
        }

        // ---- Asset ----

        private void Save()
        {
#if UNITY_EDITOR
            var library = UnityEditor.AssetDatabase.LoadAssetAtPath<ReachPathLibrarySO>(AssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<ReachPathLibrarySO>();
                UnityEditor.AssetDatabase.CreateAsset(library, AssetPath);
            }

            // Aynı Id'li yol yenisiyle değişir, bu koşuda ölçülmeyenler kalır.
            foreach (var path in _captured)
            {
                int index = library.Paths.FindIndex(p => p.Id == path.Id);
                if (index >= 0) library.Paths[index] = path;
                else library.Paths.Add(path);
            }

            library.CapturedAt = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            library.StatsFingerprint = PlayerStatsFingerprint.Compute(Player.Stats);
            UnityEditor.EditorUtility.SetDirty(library);
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log($"[ReachCapture] {_captured.Count} yol yazıldı: {AssetPath}");
#endif
        }
    }
}
