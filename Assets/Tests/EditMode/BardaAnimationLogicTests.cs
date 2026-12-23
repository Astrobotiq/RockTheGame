using New_Scripts.Editor;
using New_Scripts.Player;
using New_Scripts.Player.States;
using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class BardaAnimationLogicTests
    {
        private const float G = 128f, J = 15f;

        [Test]
        public void OnlyPlayerJumpsRaiseTheSignal()
        {
            Assert.AreEqual(JumpKind.Ground, JumpSignal.FromEntry(AirEntryKind.Jump));
            Assert.AreEqual(JumpKind.Wall, JumpSignal.FromEntry(AirEntryKind.WallJump));
            Assert.AreEqual(JumpKind.Climb, JumpSignal.FromEntry(AirEntryKind.ClimbJump));
            Assert.AreEqual(JumpKind.Hyper, JumpSignal.FromEntry(AirEntryKind.Hyper));
            Assert.AreEqual(JumpKind.Wallbounce, JumpSignal.FromEntry(AirEntryKind.Wallbounce));
            foreach (var kind in new[] { AirEntryKind.Fall, AirEntryKind.WalkOff, AirEntryKind.ClimbHop, AirEntryKind.LaunchPad,
                         AirEntryKind.SwingRelease, AirEntryKind.SlingshotLaunch, AirEntryKind.WallDrop, AirEntryKind.RoomTransitionUp })
                Assert.IsNull(JumpSignal.FromEntry(kind), kind.ToString());
        }

        // Sarkaç: açı (dikeyden, sağa +) ve açısal hız.
        private static float Phase(float degrees, float omega, int facing, int gravitySign = 1, float previous = 0.25f)
        {
            const float length = 3f;
            float a = degrees * Mathf.Deg2Rad;
            var from = new Vector2(Mathf.Sin(a), -Mathf.Cos(a) * gravitySign) * length;
            var velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * gravitySign) * (omega * length);
            return SwingAnimMath.Phase(from, velocity, G, gravitySign, facing, previous);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void SwingPhaseRunsForwardThenBack(int gravitySign)
        {
            Assert.AreEqual(0.25f, Phase(0f, 3f, 1, gravitySign), 1e-3f, "altta öne");
            Assert.AreEqual(0.5f, Phase(40f, 0f, 1, gravitySign), 1e-3f, "ön uç");
            Assert.AreEqual(0.75f, Phase(0f, -3f, 1, gravitySign), 1e-3f, "altta geri");
            Assert.AreEqual(0f, Phase(-40f, 0f, 1, gravitySign), 1e-3f, "arka uç");
        }

        [Test]
        public void SwingPhaseMirrorsWithFacing()
        {
            Assert.AreEqual(Phase(20f, 2f, 1), Phase(-20f, -2f, -1), 1e-3f);
        }

        [Test]
        public void SwingPhaseIsContinuousOverASwingAndAFullLoop()
        {
            // Sarkaç: genlik 70°.
            float previous = Step(t => (70f * Mathf.Sin(t), 70f * Mathf.Deg2Rad * Mathf.Cos(t) * 6f));
            // Tam tur: açı sürekli döner, hız tepede de aynı yönde.
            previous = Step(t => (Mathf.Repeat(t * Mathf.Rad2Deg + 180f, 360f) - 180f, 8f));

            float Step(System.Func<float, (float angle, float omega)> motion)
            {
                float last = 0f;
                for (int i = 0; i <= 720; i++)
                {
                    var (angle, omega) = motion(i * Mathf.Deg2Rad);
                    float phase = Phase(angle, omega, 1, previous: last);
                    if (i > 0)
                        Assert.Less(Mathf.Abs(Mathf.DeltaAngle(last * 360f, phase * 360f)), 8f, $"adım {i}: {last} -> {phase}");
                    last = phase;
                }
                return last;
            }
        }

        [Test]
        public void SwingPhaseHoldsWhenHanging() => Assert.AreEqual(0.6f, Phase(1f, 0f, 1, previous: 0.6f));

        private static int Jumps(params (float x, float speed, float up, bool blocked)[] samples)
        {
            var detector = new JumpPoseDetector();
            int count = 0;
            foreach (var s in samples)
                if (detector.Step(new Vector2(s.x, 0f), s.speed, s.up, s.blocked, J)) count++;
            return count;
        }

        [Test]
        public void GhostDetectsGroundAndBufferedJumps() => Assert.AreEqual(2, Jumps(
            (0f, 0f, 0f, false), (0f, 0f, J, false), (0f, 0f, J, false), (0f, 0f, 2f, false),
            (0f, 0f, -12f, false), (0f, 0f, J, false)));

        [Test]
        public void GhostDetectsWallToWallWhileRising() => Assert.AreEqual(2, Jumps(
            (0f, 0f, 0f, false), (0.3f, 10f, J, false), (0.6f, 10f, J, false), (0.3f, 11f, J, false), (0f, 11f, J, false)));

        [Test]
        public void GhostIgnoresDashSwingAndLaunchPad()
        {
            Assert.AreEqual(0, Jumps((0f, 0f, 0f, false), (0f, 0f, J, true), (0f, 0f, J, false)), "dash/sallanma");
            Assert.AreEqual(0, Jumps((0f, 0f, 0f, false), (0f, 0f, J * 2f, false)), "launch pad");
        }

        [Test]
        public void ClimbPhaseFollowsTheDistanceClimbedBothWays()
        {
            float half = WallAnimMath.ClimbCycleDistance * 0.5f;
            Assert.AreEqual(0.5f, WallAnimMath.AdvanceClimbPhase(0f, half, 1f), 1e-4f, "yukarı ileri");
            Assert.AreEqual(0.75f, WallAnimMath.AdvanceClimbPhase(0.25f, -half, 1f), 1e-4f, "aşağı geri");
            Assert.AreEqual(0.3f, WallAnimMath.AdvanceClimbPhase(0.3f, 0f, 1f), 1e-4f, "durunca kalır");
            Assert.IsFalse(WallAnimMath.IsClimbMoving(0f));
            Assert.IsTrue(WallAnimMath.IsClimbMoving(-1f));
        }

        // 60 fps'te okunur kalsın: tırmanma hızı ya da döngü boyu değişirse burada görünür.
        [Test]
        public void ClimbCycleStaysReadableAtStatsSpeeds()
        {
            var stats = AssetDatabase.LoadAssetAtPath<PlayerStatsSO>("Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset");
            foreach (float speed in new[] { stats.ClimbUpSpeed, stats.ClimbDownSpeed })
                Assert.LessOrEqual(speed / WallAnimMath.ClimbCycleDistance * 8f, 32f, $"{speed} b/sn: kare/sn");
        }

        [Test]
        public void TiredConditionIsTheFlashCondition()
        {
            var state = new StaminaFlashState();
            Assert.IsFalse(state.IsWarning(10f, 20f), "tırmanmıyor");
            state.SetActive(true);
            foreach (var (remaining, expected) in new[] { (20.1f, false), (20f, true), (0.1f, true), (0f, false) })
            {
                Assert.AreEqual(expected, state.IsWarning(remaining, 20f), remaining.ToString());
                state.Stop();
                state.SetActive(true);
                Assert.AreEqual(expected, state.Step(0.001f, remaining, 20f, 7f, 12f), "yanıp sönme " + remaining);
            }
        }

        // Ayaklar duvara değsin diye kullanılan uzaklık gerçek boşlukla aynı kalsın.
        [Test]
        public void WallFaceDistanceMatchesTheStatsGap()
        {
            var stats = AssetDatabase.LoadAssetAtPath<PlayerStatsSO>("Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset");
            Assert.AreEqual(0.5f + stats.WallSnapSafetyOffset, WallAnimMath.WallFaceDistance, 1e-4f);
        }

        [Test]
        public void ControllerHasNoRestartingBoolTransitionAndNoBlending()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BardaControllerBuilder.ControllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (var t in machine.anyStateTransitions)
            {
                bool trigger = t.destinationState.name == "Jump" || t.destinationState.name == "Dash";
                Assert.AreEqual(trigger, t.canTransitionToSelf, t.destinationState.name);
                Assert.AreEqual(0f, t.duration, t.destinationState.name);
            }
            foreach (var child in machine.states)
            {
                Assert.IsInstanceOf<AnimationClip>(child.state.motion, child.state.name);
                Assert.IsTrue(child.state.writeDefaultValues, child.state.name);
                foreach (var t in child.state.transitions) Assert.AreEqual(0f, t.duration, child.state.name);
            }
        }
    }
}
