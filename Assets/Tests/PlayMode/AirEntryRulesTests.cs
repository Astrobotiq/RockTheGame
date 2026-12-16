using System;
using System.Collections;
using System.Collections.Generic;
using New_Scripts.Platform;
using New_Scripts.Player;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// docs/bozulmamali-davranislar.md H1-H2 (v2, 10 Aralık 2026): zıplama yüksekliği tuştan bağımsız, bütün havaya
    /// girişlerde tek yerçekimi kuralı. Her fizik adımındaki dikey hız <see cref="JumpMath.GravityStep"/> ile karşılaştırılır;
    /// hızın değişmediği adımlar zıplama tutmasıdır (ya da düşüş sınırı) ve atlanır.
    /// </summary>
    public class AirEntryRulesTests : PlayerRuleTestBase
    {
        private const float StepTolerance = 0.01f;

        // Eski 2 × ApexThreshold: swing bırakış noktası CM5 öncesiyle aynı kalsın.
        private const float RisingReleaseSpeed = 4f;

        /// <summary>Oyuncu havadayken her fizik adımından sonraki dikey hızı kaydeder.</summary>
        private IEnumerator SampleAirborne(List<float> samples, int maxSteps = 120)
        {
            samples.Add(Player.Velocity.y);
            for (int i = 0; i < maxSteps && Player.IsInNormalAir; i++)
            {
                yield return new WaitForFixedUpdate();
                if (!Player.IsInNormalAir) break;
                samples.Add(Player.Velocity.y);
            }
        }

        /// <summary>H2: hızın değiştiği her adım ortak kuralla aynı (stick boş, tuştan bağımsız: holdsJump hep açık).</summary>
        private void AssertSingleGravityRule(List<float> s, string what, int minSteps = 5)
        {
            var stats = Player.Stats;
            int checkedSteps = 0;
            // Son örnek yere değdiği adım olabilir (çarpışma hızı keser): ölçülmez.
            for (int i = 1; i < s.Count - 1; i++)
            {
                if (Mathf.Abs(s[i] - s[i - 1]) < 1e-4f) continue;
                float expected = JumpMath.GravityStep(s[i - 1], stats.MaxFall, stats.CoreGravity, stats.HalfGravThreshold,
                    true, Time.fixedDeltaTime);
                Assert.AreEqual(expected, s[i], StepTolerance, $"{what}: adım {i}; ölçülen hızlar: {string.Join(", ", s)}");
                checkedSteps++;
            }
            Assert.GreaterOrEqual(checkedSteps, minSteps, $"{what}: yeterli adım yok; ölçülen hızlar: {string.Join(", ", s)}");
        }

        /// <summary>Hızın sabit kaldığı ilk adımların sayısı (zıplama tutması).</summary>
        private static int HoldSteps(List<float> s)
        {
            int n = 0;
            while (n + 1 < s.Count && Mathf.Abs(s[n + 1] - s[0]) < 1e-4f) n++;
            return n;
        }

        private IEnumerator JumpFromFloor(bool jumpHeld, List<float> samples, List<float> heights = null)
        {
            yield return LandOnFloor();
            yield return WaitForHitStopEnd();
            Input.IsJumpHeld = jumpHeld;
            // Yükseklik zeminden ölçülür: havaya geçişin hangi adımda görüldüğü ölçüyü kaydırmasın.
            float startY = Player.PlayerRigidbody.position.y;
            yield return PressJump();
            yield return WaitForAir();
            samples.Add(Player.Velocity.y);
            for (int i = 0; i < 120 && Player.IsInNormalAir; i++)
            {
                yield return new WaitForFixedUpdate();
                if (!Player.IsInNormalAir) break;
                samples.Add(Player.Velocity.y);
                heights?.Add(Player.PlayerRigidbody.position.y - startY);
            }
        }

        private static float Max(List<float> values)
        {
            float max = float.MinValue;
            foreach (float v in values) max = Mathf.Max(max, v);
            return max;
        }

        [UnityTest]
        public IEnumerator H1_GroundJump_TapAndHold_SameHeight_AndSingleRule()
        {
            var held = new List<float>();
            var heldHeights = new List<float>();
            yield return JumpFromFloor(true, held, heldHeights);

            var tapped = new List<float>();
            var tappedHeights = new List<float>();
            yield return JumpFromFloor(false, tapped, tappedHeights);

            Assert.AreEqual(Max(heldHeights), Max(tappedHeights), 0.02f, "dokunmak ve basılı tutmak aynı yükseklik");
            Assert.Greater(HoldSteps(tapped), 5, "tuş bırakılsa da zıplama tutması sürmeli");
            AssertSingleGravityRule(held, "basılı");
            AssertSingleGravityRule(tapped, "dokunma");
        }

        // Yukarı oda geçişi (Celeste BeforeUpTransition / AutoJump): kısa zıplama açıkken ve tuş basılı değilken de
        // tam zıplama yüksekliği; yoksa oyuncu yeni odanın kenarından geri düşer (2026-12-10 geliştirici bildirimi).
        [UnityTest]
        public IEnumerator H1_RoomTransitionUp_FullJumpWithoutButton()
        {
            bool shortHop = Player.Stats.ShortHopEnabled;
            try
            {
                Player.Stats.ShortHopEnabled = true;
                Input.IsJumpHeld = false;
                Teleport(Origin + new Vector2(0f, 20f));
                float startY = Player.PlayerRigidbody.position.y;
                Player.FreezeForTransition();
                Player.UnfreezeFromTransition(New_Scripts.LevelChange.TransitionDirection.Up);

                float apex = startY;
                for (int i = 0; i < 60; i++)
                {
                    yield return new WaitForFixedUpdate();
                    apex = Mathf.Max(apex, Player.PlayerRigidbody.position.y);
                }
                Assert.Greater(apex - startY, 3.5f, "yukarı geçiş tuşsuz da tam zıplama yüksekliği vermeli (~3.8)");
            }
            finally
            {
                Player.Stats.ShortHopEnabled = shortHop;
            }
        }

        [UnityTest]
        public IEnumerator H1_ShortHopEnabled_ReleasedIsLower()
        {
            bool shortHop = Player.Stats.ShortHopEnabled;
            try
            {
                Player.Stats.ShortHopEnabled = true;
                var held = new List<float>();
                var heldHeights = new List<float>();
                yield return JumpFromFloor(true, held, heldHeights);

                var tapped = new List<float>();
                var tappedHeights = new List<float>();
                yield return JumpFromFloor(false, tapped, tappedHeights);

                Assert.Less(Max(tappedHeights), Max(heldHeights) * 0.6f, "kısa zıplama açıkken bırakılan tuş alçak zıplar");
            }
            finally
            {
                Player.Stats.ShortHopEnabled = shortHop;
            }
        }

        [UnityTest]
        public IEnumerator H2_SwingRelease_SingleRule()
        {
            var anchor = Origin + new Vector2(3f, 0f);
            Input.IsJumpHeld = true;
            StartSwingFrom(anchor);

            // Dibi geçip karşı tarafta yükselirken bırak.
            float deadline = Time.unscaledTime + Timeout;
            while (!(Player.PlayerRigidbody.position.x > anchor.x && Player.Velocity.y > RisingReleaseSpeed)
                   && Player.CurrentState is SwingingState && Time.unscaledTime < deadline)
                yield return new WaitForFixedUpdate();
            Assert.IsInstanceOf<SwingingState>(Player.CurrentState, $"bırakma noktasına varılmadı, hız {Player.Velocity}");

            Input.IsRightTriggerHeld = false;
            yield return WaitForAir();
            var s = new List<float>();
            yield return SampleAirborne(s);

            Assert.AreEqual(0, HoldSteps(s), "kanca bırakışında zıplama tutması yok");
            AssertSingleGravityRule(s, "swing bırakışı");
        }

        [UnityTest]
        public IEnumerator H2_LaunchPad_SingleRule()
        {
            Input.IsJumpHeld = true;
            yield return TouchLaunchPad();
            AssertInAir();

            var s = new List<float>();
            yield return SampleAirborne(s, 20);

            AssertSingleGravityRule(s, "launch pad");
        }

        [UnityTest]
        public IEnumerator H2_LaunchPad_HoldsLikeSpring_WithoutJumpButton()
        {
            Input.IsJumpHeld = false;
            yield return TouchLaunchPad();
            AssertInAir();

            var s = new List<float>();
            yield return SampleAirborne(s, 20);

            // Celeste yayı: JumpHoldTime (0.2 sn) boyunca yukarı hız sabit, zıplama tuşundan bağımsız (~9 örnek; bir
            // örneklik kare kayması kararsızlık yapıyordu, bu yüzden 7'den fazla).
            Assert.Greater(HoldSteps(s), 7, $"launch pad zıplama tutması vermeli; ölçülen hızlar: {string.Join(", ", s)}");
        }

        /// <summary>Zıplama boost'u olan, kendisi hareket etmeyen yüzey.</summary>
        private sealed class BoostSurface : MonoBehaviour, IMovingSurface
        {
            public Vector2 DeltaPosition => Vector2.zero;
            public Vector2 SurfaceVelocity => Vector2.zero;
            public float JumpBoostMultiplier => 1f;
        }

        [UnityTest]
        public IEnumerator H2_BoostSurfaceJump_SameRule_WithHold()
        {
            var floor = SpawnFloor(Player.PlayerRigidbody.position.y - 1f);
            floor.AddComponent<BoostSurface>();
            yield return WaitForGround();
            yield return WaitForHitStopEnd();

            Input.IsJumpHeld = false;
            yield return PressJump();
            yield return WaitForAir();
            var s = new List<float>();
            yield return SampleAirborne(s);

            Assert.Greater(HoldSteps(s), 5, "boost'lu yüzeyden zıplamada da tutma var");
            AssertSingleGravityRule(s, "boost'lu yüzey");
        }

        [UnityTest]
        public IEnumerator H2_DashEnd_SingleRule()
        {
            Input.IsJumpHeld = true;
            Input.LeftStick = Vector2.up;
            yield return PressDash();
            yield return WaitForState<DashState>();
            yield return WaitForAir();
            Input.LeftStick = Vector2.zero;

            var s = new List<float>();
            yield return SampleAirborne(s);

            AssertSingleGravityRule(s, "dash sonu");
        }
    }
}
