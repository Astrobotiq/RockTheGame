using System;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class CameraRigTests
    {
        private const float Ortho = 12f;
        private const float Aspect = 16f / 9f;
        private const float Dt = 1f / 120f;

        private CameraFeelSO _feel;

        [SetUp]
        public void SetUp() => _feel = ScriptableObject.CreateInstance<CameraFeelSO>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_feel);

        private static CameraRigInput Input(Vector2 follow) => new CameraRigInput
        {
            FollowPoint = follow, GravitySign = 1, MaxRun = 12.857f, OrthoSize = Ortho, Aspect = Aspect
        };

        private CameraRig Rig(Vector2 start)
        {
            var rig = new CameraRig(_feel);
            rig.Snap(start);
            return rig;
        }

        private static void Run(CameraRig rig, CameraRigInput input, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++) rig.Step(input, Dt);
        }

        [Test]
        public void StillTarget_SamePath_At60And240Hz()
        {
            CameraRig slow = Rig(new Vector2(-8f, -5f));
            CameraRig fast = Rig(new Vector2(-8f, -5f));
            CameraRigInput input = Input(Vector2.zero);

            for (int i = 0; i < 120; i++)
            {
                slow.Step(input, 1f / 60f);
                for (int j = 0; j < 4; j++) fast.Step(input, 1f / 240f);
                Assert.That(Vector2.Distance(slow.Position, fast.Position), Is.LessThan(0.05f), $"kare {i}");
            }
        }

        [Test]
        public void StillPlayer_CameraStops()
        {
            CameraRig rig = Rig(new Vector2(-8f, -5f));
            Run(rig, Input(Vector2.zero), 3f);
            Vector2 before = rig.Position;
            Run(rig, Input(Vector2.zero), 1f);

            Assert.That(Vector2.Distance(before, rig.Position), Is.LessThan(1e-3f));
            Assert.That(rig.Velocity.magnitude, Is.LessThan(1e-2f));
        }

        [TestCase(70f, 0f, false)]
        [TestCase(0f, -70f, false)]
        [TestCase(50f, 50f, false)]
        [TestCase(-70f, 0f, true)]
        [TestCase(0f, -23f, true)]
        public void FastPlayer_NeverLeavesSafeArea(float vx, float vy, bool calm)
        {
            CameraRig rig = Rig(Vector2.zero);
            var velocity = new Vector2(vx, vy);
            var half = new Vector2(Ortho * Aspect, Ortho) * _feel.SafeLimit;

            for (int i = 1; i <= 240; i++)
            {
                CameraRigInput input = Input(velocity * (i * Dt));
                input.Velocity = velocity;
                input.Calm = calm;
                rig.Step(input, Dt);

                Vector2 off = rig.Position - input.FollowPoint;
                Assert.That(Mathf.Abs(off.x), Is.LessThanOrEqualTo(half.x + 1e-3f), $"adım {i} x");
                Assert.That(Mathf.Abs(off.y), Is.LessThanOrEqualTo(half.y + 1e-3f), $"adım {i} y");
            }
        }

        [TestCase(20f, 100f, true)]
        [TestCase(100f, 20f, false)]
        public void NarrowRoom_CentersOnlyNarrowAxis(float width, float height, bool narrowX)
        {
            var room = new Rect(0f, 0f, width, height);
            var follow = narrowX ? new Vector2(3f, 70f) : new Vector2(70f, 3f);
            CameraRig rig = Rig(follow);
            CameraRigInput input = Input(follow);
            input.RoomBounds = room;
            Run(rig, input, 3f);

            if (narrowX)
            {
                Assert.That(rig.Position.x, Is.EqualTo(room.center.x).Within(1e-3f));
                Assert.That(rig.Position.y, Is.EqualTo(follow.y).Within(0.05f));
            }
            else
            {
                Assert.That(rig.Position.y, Is.EqualTo(room.center.y).Within(1e-3f));
                Assert.That(rig.Position.x, Is.EqualTo(follow.x).Within(0.05f));
            }
        }

        [Test]
        public void GrabAndRelease_PositionAndVelocityContinuous()
        {
            CameraRig rig = Rig(Vector2.zero);
            CameraRigInput free = Input(Vector2.zero);
            CameraRigInput swing = free;
            swing.NodeA = new Vector2(6f, 8f);
            swing.RopeLength = 10f;

            Run(rig, free, 0.5f);
            AssertContinuous(rig, swing, 1.5f);
            Assert.That(rig.NodeWeight, Is.GreaterThan(0.99f));
            AssertContinuous(rig, free, 1.5f);
        }

        [Test]
        public void ZeroDt_ChangesNothing()
        {
            CameraRig rig = Rig(Vector2.zero);
            CameraRigInput input = Input(new Vector2(5f, 3f));
            Run(rig, input, 0.1f);
            Vector2 position = rig.Position, velocity = rig.Velocity;

            CameraRigInput other = Input(new Vector2(200f, -50f));
            other.NodeA = new Vector2(210f, -40f);
            rig.Step(other, 0f);

            Assert.That(rig.Position, Is.EqualTo(position));
            Assert.That(rig.Velocity, Is.EqualTo(velocity));
            Assert.That(rig.NodeWeight, Is.Zero);
        }

        [Test]
        public void Calm_CameraStillWhilePlayerInsideWindow()
        {
            CameraRig rig = Rig(Vector2.zero);

            for (int i = 0; i < 600; i++)
            {
                float t = i * Dt;
                CameraRigInput input = Input(new Vector2(Mathf.Sin(t * 3f) * 5.9f, Mathf.Sin(t * 5f) * 3.4f));
                input.Velocity = new Vector2(Mathf.Cos(t * 3f) * 17.7f, Mathf.Cos(t * 5f) * 17f);
                input.Calm = true;
                rig.Step(input, Dt);

                Assert.That(rig.Position.magnitude, Is.LessThan(1e-4f), $"adım {i}");
            }
        }

        [Test]
        public void ReversedGravity_NodeFrameIsMirrored()
        {
            CameraRig normal = Rig(Vector2.zero);
            CameraRig reversed = Rig(Vector2.zero);
            CameraRigInput down = Input(Vector2.zero);
            down.NodeA = new Vector2(4f, 8f);
            down.RopeLength = 9f;
            CameraRigInput up = down;
            up.NodeA = new Vector2(4f, -8f);
            up.GravitySign = -1;

            Run(normal, down, 3f);
            Run(reversed, up, 3f);

            Assert.That(reversed.Position.x, Is.EqualTo(normal.Position.x).Within(1e-3f));
            Assert.That(reversed.Position.y, Is.EqualTo(-normal.Position.y).Within(1e-3f));
            // lerp(node.y − ip × 0,55, oyuncu.y, 0,25)
            Assert.That(normal.Position.y, Is.EqualTo((8f - 9f * 0.55f) * 0.75f).Within(0.01f));
        }

        [Test]
        public void DualHook_FramesMidpointOfBothNodes()
        {
            CameraRig rig = Rig(Vector2.zero);
            CameraRigInput input = Input(Vector2.zero);
            input.NodeA = new Vector2(-2f, 8f);
            input.NodeB = new Vector2(10f, 8f);
            Run(rig, input, 3f);

            Assert.That(rig.Position.x, Is.EqualTo(4f * 0.8f).Within(0.01f));
        }

        [Test]
        public void Sling_CameraSettlesBeyondLanding()
        {
            CameraRig rig = Rig(Vector2.zero);
            CameraRigInput input = Input(Vector2.zero);
            input.SlingTarget = new Vector2(12f, 4f);
            input.SlingDirection = new Vector2(1f, 0f);
            Run(rig, input, 3f);

            Assert.That(rig.Position.x, Is.EqualTo(16f).Within(0.01f));
            Assert.That(rig.Position.y, Is.EqualTo(4f).Within(0.01f));
        }

        [Test]
        public void FollowPointMovedAwayAndBack_PositionAndVelocityContinuous()
        {
            CameraRig rig = Rig(Vector2.zero);
            Run(rig, Input(Vector2.zero), 0.5f);

            var away = new Vector2(60f, 30f);
            AssertContinuous(rig, Input(away), 3f);
            // Serbest pencere: kamera noktaya tam değil, pencere payına kadar yaklaşır.
            float reach = _feel.FreeWindow.magnitude + 0.1f;
            Assert.That(Vector2.Distance(rig.Position, away), Is.LessThan(reach));

            AssertContinuous(rig, Input(Vector2.zero), 3f);
            Assert.That(rig.Position.magnitude, Is.LessThan(reach));
        }

        [Test]
        public void CalmToggledWhileMoving_PositionAndVelocityContinuous()
        {
            CameraRig rig = Rig(Vector2.zero);
            CameraRigInput input = Input(new Vector2(9f, 5f));
            Run(rig, input, 0.3f);
            CameraRigInput calm = input;
            calm.Calm = true;

            AssertContinuous(rig, calm, 1f);
            AssertContinuous(rig, input, 1f);
        }

        [Test]
        public void ExactFocus_SettlesOnThePoint_EvenInCalmMode()
        {
            CameraRig rig = Rig(Vector2.zero);
            CameraRigInput input = Input(new Vector2(5f, 3f));
            input.ExactFocus = true;
            input.Calm = true;
            Run(rig, input, 4f);

            Assert.That(Vector2.Distance(rig.Position, new Vector2(5f, 3f)), Is.LessThan(0.01f));
        }

        [Test]
        public void SafeAreaDisabled_FollowPointCanOutrunCamera_ThenReturnsSmoothly()
        {
            CameraRig rig = Rig(Vector2.zero);
            Vector2 follow = Vector2.zero;

            // Dürbün gibi: nokta oyuncudan yavaşça uzaklaşır, güvenli alan kapalı.
            for (int i = 0; i < 240; i++)
            {
                follow.x += 60f * Dt;
                CameraRigInput input = Input(follow);
                input.DisableSafeArea = true;
                rig.Step(input, Dt);
            }

            Assert.That(follow.x - rig.Position.x, Is.GreaterThan(Ortho * Aspect * _feel.SafeLimit));
            AssertContinuous(rig, Input(Vector2.zero), 3f);
        }

        /// <summary>
        /// Adım başına konum ve hız değişimi yayın üretebileceğiyle sınırlı kalır: hedefe ışınlanma yok.
        /// </summary>
        private static void AssertContinuous(CameraRig rig, CameraRigInput input, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++)
            {
                Vector2 position = rig.Position, velocity = rig.Velocity;
                rig.Step(input, Dt);

                // Yayın ivmesi en çok omega² × uzaklık; uzaklık testlerde 70 birimin, omega 2/0,28'in altında.
                float maxVelocityStep = Mathf.Pow(2f / 0.28f, 2f) * 70f * Dt;
                float maxPositionStep = (Math.Max(velocity.magnitude, rig.Velocity.magnitude) + maxVelocityStep) * Dt;
                Assert.That((rig.Velocity - velocity).magnitude, Is.LessThan(maxVelocityStep), $"adım {i} hız");
                Assert.That(Vector2.Distance(position, rig.Position), Is.LessThan(maxPositionStep), $"adım {i} konum");
            }
        }
    }
}
