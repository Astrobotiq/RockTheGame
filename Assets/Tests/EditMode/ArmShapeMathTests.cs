using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class ArmShapeMathTests
    {
        private const float Tol = 1e-4f;

        private static void AssertVec(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Tol);
            Assert.AreEqual(expected.y, actual.y, Tol);
        }

        [Test]
        public void Bezier_Endpoints_AreAAndB()
        {
            AssertVec(new Vector2(0, 0), ArmShapeMath.Bezier(Vector2.zero, new Vector2(1, 5), new Vector2(2, 0), 0f));
            AssertVec(new Vector2(2, 0), ArmShapeMath.Bezier(Vector2.zero, new Vector2(1, 5), new Vector2(2, 0), 1f));
        }

        [Test]
        public void Bezier_Mid_IsHalfwayToControl()
        {
            AssertVec(new Vector2(1, 2), ArmShapeMath.Bezier(Vector2.zero, new Vector2(1, 4), new Vector2(2, 0), 0.5f));
        }

        [Test]
        public void BowForLength_AtIdleReach_IsIdleBow()
        {
            Assert.AreEqual(0.25f, ArmShapeMath.BowForLength(0.6f, 0.6f, 0.25f), Tol);
        }

        [Test]
        public void BowForLength_LongArm_ShrinksTowardZero()
        {
            Assert.AreEqual(0.01f, ArmShapeMath.BowForLength(15f, 0.6f, 0.25f), Tol);
        }

        [Test]
        public void BowForLength_ZeroLength_IsIdleBowNotNaN()
        {
            float bow = ArmShapeMath.BowForLength(0f, 0.6f, 0.25f);
            Assert.IsFalse(float.IsNaN(bow));
            Assert.AreEqual(0.25f, bow, Tol);
        }

        // --- Süzülen eller (docs/ucan-eller-plani.md) ---

        private static readonly Vector2 Idle = new Vector2(0.88f, -0.08f);
        private static readonly Vector2 Rise = new Vector2(0.88f, -0.29f);
        private static readonly Vector2 Fall = new Vector2(0.92f, 0.38f);

        [Test]
        public void IdleFlyTarget_SitsBesideTheBody_AndBobsOutOfPhase()
        {
            AssertVec(new Vector2(0.88f, -0.08f + Mathf.Sin(1f) * 0.07f),
                ArmShapeMath.IdleFlyTarget(1f, Idle, 0f, 4f, 0.07f));
            AssertVec(new Vector2(-0.88f, -0.08f + Mathf.Sin(-1f) * 0.07f),
                ArmShapeMath.IdleFlyTarget(-1f, Idle, 0f, 4f, 0.07f));
            AssertVec(new Vector2(0.88f, -0.08f + Mathf.Sin(3f) * 0.07f),
                ArmShapeMath.IdleFlyTarget(1f, Idle, 0.5f, 4f, 0.07f));
        }

        [Test]
        public void RunFlyTarget_SwingsWithPhase_MirroredInX()
        {
            var position = new Vector2(0.96f, 0.04f);
            float quarter = Mathf.PI / 2f;
            var right = ArmShapeMath.RunFlyTarget(1f, position, quarter, 0.1f, 0.08f);
            var left = ArmShapeMath.RunFlyTarget(-1f, position, quarter, 0.1f, 0.08f);
            AssertVec(new Vector2(1.06f, 0.04f + Mathf.Sin(Mathf.PI + 1f) * 0.08f), right);
            AssertVec(new Vector2(-1.06f, 0.04f + Mathf.Sin(Mathf.PI - 1f) * 0.08f), left);
        }

        [Test]
        public void RunPhaseStep_OneTurnPerCycleDistance_EitherDirection()
        {
            Assert.AreEqual(Mathf.PI, ArmShapeMath.RunPhaseStep(0f, 4.3f, 8.6f), Tol);
            Assert.AreEqual(Mathf.PI, ArmShapeMath.RunPhaseStep(0f, -4.3f, 8.6f), Tol);
            Assert.AreEqual(Mathf.PI / 2f, ArmShapeMath.RunPhaseStep(Mathf.PI * 1.5f, 4.3f, 8.6f), Tol);
        }

        [Test]
        public void AirFlyTarget_RisingLow_FallingHigh_Symmetric()
        {
            AssertVec(new Vector2(0.88f, -0.29f), ArmShapeMath.AirFlyTarget(1f, Rise, Fall, 5f));
            AssertVec(new Vector2(-0.88f, -0.29f), ArmShapeMath.AirFlyTarget(-1f, Rise, Fall, 5f));
            AssertVec(new Vector2(0.92f, 0.38f), ArmShapeMath.AirFlyTarget(1f, Rise, Fall, -5f));
            AssertVec(new Vector2(-0.92f, 0.38f), ArmShapeMath.AirFlyTarget(-1f, Rise, Fall, -5f));
        }

        [Test]
        public void AimFlyTarget_AroundPointAboveBodyCentre()
        {
            AssertVec(new Vector2(1f, 0.29f), ArmShapeMath.AimFlyTarget(new Vector2(3f, 0f), 0.29f, 1f));
            AssertVec(new Vector2(0f, -0.71f), ArmShapeMath.AimFlyTarget(Vector2.down, 0.29f, 1f));
        }

        [Test]
        public void WallFlyTarget_IsOnTheWallSide()
        {
            AssertVec(new Vector2(0.56f, 0.5f), ArmShapeMath.WallFlyTarget(1, 0.56f, 0.5f));
            AssertVec(new Vector2(-0.56f, 0.5f), ArmShapeMath.WallFlyTarget(-1, 0.56f, 0.5f));
        }

        [Test]
        public void FromBody_FlippedGravity_MirrorsOnlyHeight()
        {
            var body = new Vector2(2f, 3f);
            var offset = new Vector2(0.88f, -0.29f);
            AssertVec(new Vector2(2.88f, 2.71f), ArmShapeMath.FromBody(body, offset, 1f));
            AssertVec(new Vector2(2.88f, 3.29f), ArmShapeMath.FromBody(body, offset, -1f));
        }

        [Test]
        public void WallHandOffsetY_GripSlidesDown_ThenReachesUp()
        {
            // low=-0.1, high=0.9: tutarken (faz 0..0.7) el yukarıdan aşağı iner, sonra hızla yukarı uzanır.
            Assert.AreEqual(0.9f, ArmShapeMath.WallHandOffsetY(0f, -0.1f, 0.9f), Tol);
            Assert.AreEqual(-0.1f, ArmShapeMath.WallHandOffsetY(0.7f, -0.1f, 0.9f), Tol);
            Assert.AreEqual(0.9f, ArmShapeMath.WallHandOffsetY(1f, -0.1f, 0.9f), Tol);
            Assert.AreEqual(0.9f, ArmShapeMath.WallHandOffsetY(2f, -0.1f, 0.9f), Tol);
        }

        [Test]
        public void WallHandOffsetY_NegativePhase_Wraps()
        {
            Assert.AreEqual(ArmShapeMath.WallHandOffsetY(0.25f, -0.1f, 0.9f), ArmShapeMath.WallHandOffsetY(-0.75f, -0.1f, 0.9f), Tol);
        }

        [Test]
        public void IsWallGrip_TrueWhileGripping_FalseWhileReaching()
        {
            Assert.IsTrue(ArmShapeMath.IsWallGrip(0.3f));
            Assert.IsFalse(ArmShapeMath.IsWallGrip(0.85f));
            Assert.IsTrue(ArmShapeMath.IsWallGrip(-0.8f));
        }

        [Test]
        public void WallPhaseStep_BodyTravelEqualsHandSlideWhileGripping()
        {
            // Gövde 0.5 yükselince tutan el dünyada sabit kalmalı: ofset tam 0.5 düşer.
            float phase = ArmShapeMath.WallPhaseStep(0f, 0.5f, -0.1f, 0.9f);
            float before = ArmShapeMath.WallHandOffsetY(0f, -0.1f, 0.9f);
            float after = ArmShapeMath.WallHandOffsetY(phase, -0.1f, 0.9f);
            Assert.AreEqual(0.5f, before - after, Tol);
        }

        [Test]
        public void ExtendProgress_Bounds()
        {
            Assert.AreEqual(0f, ArmShapeMath.ExtendProgress(0f, 0.1f), Tol);
            Assert.AreEqual(1f, ArmShapeMath.ExtendProgress(0.1f, 0.1f), Tol);
            Assert.AreEqual(1f, ArmShapeMath.ExtendProgress(0.2f, 0.1f), Tol);
            Assert.AreEqual(0.875f, ArmShapeMath.ExtendProgress(0.05f, 0.1f), Tol);
            Assert.AreEqual(1f, ArmShapeMath.ExtendProgress(0.05f, 0f), Tol);
        }

        // --- Review Focus 1 ve 5 ---

        [Test]
        public void IsNewGrab_SameMovingNode_IsFalse()
        {
            var node = new GameObject("n").transform;
            try
            {
                Assert.IsFalse(ArmShapeMath.IsNewGrab(true, node, node, new Vector2(1, 1), new Vector2(2, 2)));
            }
            finally { Object.DestroyImmediate(node.gameObject); }
        }

        [Test]
        public void IsNewGrab_FromNothing_IsTrue()
        {
            Assert.IsTrue(ArmShapeMath.IsNewGrab(false, null, null, null, Vector2.one));
        }

        [Test]
        public void IsNewGrab_StaticPointMoved_IsTrue()
        {
            Assert.IsTrue(ArmShapeMath.IsNewGrab(true, null, null, new Vector2(1, 1), new Vector2(5, 5)));
        }

        [Test]
        public void ShouldSnap_Teleport_IsTrue()
        {
            Assert.IsTrue(ArmShapeMath.ShouldSnap(Vector2.zero, new Vector2(10, 0), 0.6f));
        }

        [Test]
        public void ShowPalm_PointingUp_ShowsPalm()
        {
            Assert.IsTrue(ArmShapeMath.ShowPalm(false, 0.7f));
        }

        [Test]
        public void ShowPalm_PointingDown_ShowsBack()
        {
            Assert.IsFalse(ArmShapeMath.ShowPalm(true, -0.7f));
        }

        [Test]
        public void ShowPalm_NearHorizontal_KeepsPrevious()
        {
            Assert.IsTrue(ArmShapeMath.ShowPalm(true, -0.1f));
            Assert.IsFalse(ArmShapeMath.ShowPalm(false, 0.1f));
        }

        // --- Tutunan kol: gerilim ve sarkma (KV1) ---

        [Test]
        public void SwingTension_FastAtBottom_IsFull()
        {
            Assert.AreEqual(1f, ArmShapeMath.SwingTension01(new Vector2(0, -5), Vector2.zero, new Vector2(20, 0), 30f, 1f, 2.5f), Tol);
        }

        [Test]
        public void SwingTension_StillAtTop_IsZero()
        {
            Assert.AreEqual(0f, ArmShapeMath.SwingTension01(new Vector2(0, 5), Vector2.zero, Vector2.zero, 30f, 1f, 2.5f), Tol);
        }

        [Test]
        public void SwingTension_ReversedGravity_IsMirrored()
        {
            float down = ArmShapeMath.SwingTension01(new Vector2(3, -4), Vector2.zero, new Vector2(4, 3), 30f, 1f, 2.5f);
            float up = ArmShapeMath.SwingTension01(new Vector2(3, 4), Vector2.zero, new Vector2(4, -3), 30f, -1f, 2.5f);
            Assert.AreEqual(down, up, Tol);
            Assert.Greater(down, 0f);
            Assert.Less(down, 1f);
        }

        [Test]
        public void SwingTension_RadialSpeed_DoesNotLoadTheArm()
        {
            float still = ArmShapeMath.SwingTension01(new Vector2(0, -5), Vector2.zero, Vector2.zero, 30f, 1f, 2.5f);
            float falling = ArmShapeMath.SwingTension01(new Vector2(0, -5), Vector2.zero, new Vector2(0, -20), 30f, 1f, 2.5f);
            Assert.AreEqual(0.4f, still, Tol);
            Assert.AreEqual(still, falling, Tol);
        }

        [Test]
        public void SagTarget_TautOrVerticalRope_IsZero()
        {
            Assert.AreEqual(0f, ArmShapeMath.SagTarget(1f, 6f, 1f, 0.13f, 0.95f), Tol);
            // Dik ipte normal yataydır: yerçekiminin normal boyunca payı yok.
            Assert.AreEqual(0f, ArmShapeMath.SagTarget(0f, 6f, ArmShapeMath.GravityAlong(Vector2.right, 1f), 0.13f, 0.95f), Tol);
        }

        [Test]
        public void SagTarget_GrowsWithLength_UpToCap_TowardGravity()
        {
            float down = ArmShapeMath.GravityAlong(Vector2.down, 1f);
            Assert.AreEqual(0.26f, ArmShapeMath.SagTarget(0f, 2f, down, 0.13f, 0.95f), Tol);
            Assert.AreEqual(0.95f, ArmShapeMath.SagTarget(0f, 10f, down, 0.13f, 0.95f), Tol);
            // Normal yukarı bakıyorsa kayma negatif: yine yerçekimine doğru. Ters yerçekiminde aynalanır.
            Assert.AreEqual(-0.95f, ArmShapeMath.SagTarget(0f, 10f, ArmShapeMath.GravityAlong(Vector2.up, 1f), 0.13f, 0.95f), Tol);
            Assert.AreEqual(0.95f, ArmShapeMath.SagTarget(0f, 10f, ArmShapeMath.GravityAlong(Vector2.up, -1f), 0.13f, 0.95f), Tol);
        }

        [Test]
        public void Envelope_IsZeroAtBothEnds()
        {
            Assert.AreEqual(0f, ArmShapeMath.Envelope(0f), Tol);
            Assert.AreEqual(1f, ArmShapeMath.Envelope(0.5f), Tol);
            Assert.AreEqual(0f, ArmShapeMath.Envelope(1f), Tol);
        }

        // --- Sürüklenme yayı ve gevşek kol (KV2) ---

        [Test]
        public void DragBow_LagsBehindVelocity_AndIsCapped()
        {
            Assert.AreEqual(-0.2f, ArmShapeMath.DragBowTarget(new Vector2(0, 4), Vector2.up, 3f, 0.05f, 0.6f, 4f), Tol);
            Assert.AreEqual(-0.6f, ArmShapeMath.DragBowTarget(new Vector2(0, 40), Vector2.up, 3f, 0.05f, 0.6f, 4f), Tol);
            Assert.AreEqual(0.6f, ArmShapeMath.DragBowTarget(new Vector2(0, -40), Vector2.up, 3f, 0.05f, 0.6f, 4f), Tol);
        }

        [Test]
        public void DragBow_ShrinksOnLongArm()
        {
            Assert.AreEqual(-0.3f, ArmShapeMath.DragBowTarget(new Vector2(0, 40), Vector2.up, 8f, 0.05f, 0.6f, 4f), Tol);
        }

        [Test]
        public void Slack_IsRopeMinusDistance_NeverNegative()
        {
            Assert.AreEqual(2f, ArmShapeMath.Slack(6f, 4f), Tol);
            Assert.AreEqual(0f, ArmShapeMath.Slack(6f, 7f), Tol);
        }

        [Test]
        public void DualTension_ZeroWhileSlack_FullWhenStretched()
        {
            Assert.AreEqual(0f, ArmShapeMath.DualTension01(6f, 5f, 25f, 25f, 2.5f), Tol);
            Assert.AreEqual(0.4f, ArmShapeMath.DualTension01(6f, 7f, 25f, 25f, 2.5f), Tol);
            Assert.AreEqual(1f, ArmShapeMath.DualTension01(6f, 12f, 25f, 25f, 2.5f), Tol);
        }

        [Test]
        public void SlackSag_GrowsWithSlack_AndIsCapped()
        {
            float small = ArmShapeMath.SlackSagTarget(0.5f, 0f, 5f, 1f, 0.55f, 0.05f, 1.8f);
            float more = ArmShapeMath.SlackSagTarget(1f, 0f, 5f, 1f, 0.55f, 0.05f, 1.8f);
            Assert.Greater(more, small);
            Assert.AreEqual(1.8f, ArmShapeMath.SlackSagTarget(8f, 0f, 10f, 1f, 0.55f, 0.05f, 1.8f), Tol);
            Assert.AreEqual(-1.8f, ArmShapeMath.SlackSagTarget(8f, 0f, 10f, -1f, 0.55f, 0.05f, 1.8f), Tol);
            Assert.AreEqual(0f, ArmShapeMath.SlackSagTarget(0f, 1f, 10f, 1f, 0.55f, 0.05f, 1.8f), Tol);
        }

        [Test]
        public void SlackSnapped_FiresOnce_AfterRealSlack()
        {
            bool armed = false;
            Assert.IsFalse(ArmShapeMath.SlackSnapped(ref armed, 0f, 0.15f, 0.02f), "hiç gevşemedi");
            Assert.IsFalse(ArmShapeMath.SlackSnapped(ref armed, 0.1f, 0.15f, 0.02f), "titreme eşiği aşmadı");
            Assert.IsFalse(ArmShapeMath.SlackSnapped(ref armed, 0.5f, 0.15f, 0.02f));
            Assert.IsFalse(ArmShapeMath.SlackSnapped(ref armed, 0.08f, 0.15f, 0.02f), "henüz gerilmedi");
            Assert.IsTrue(ArmShapeMath.SlackSnapped(ref armed, 0f, 0.15f, 0.02f));
            Assert.IsFalse(ArmShapeMath.SlackSnapped(ref armed, 0f, 0.15f, 0.02f), "tek sefer");
        }

        // --- Kamçı dalgası ve yumru (KV3) ---

        private static float Whip(float s, float age, bool toShoulder) =>
            ArmShapeMath.WhipOffset(s, age, toShoulder, 0.38f, 0.13f, 0.22f, 0.35f, 3f, 0.22f);

        private static float Bulge(float s, float age, bool toShoulder) =>
            ArmShapeMath.BulgeWidth(s, age, toShoulder, 0.24f, 0.16f, 0.35f, 0.09f);

        [Test]
        public void Whip_IsZeroAtArmEnds_AndAfterLife()
        {
            for (float age = 0f; age < 0.35f; age += 0.02f)
            {
                Assert.AreEqual(0f, Whip(0f, age, false), Tol);
                Assert.AreEqual(0f, Whip(1f, age, false), Tol);
            }
            Assert.AreEqual(0f, Whip(0.5f, 0.35f, false), Tol);
            Assert.AreNotEqual(0f, Whip(0.4f, 0.11f, false));
        }

        [Test]
        public void Waves_RunShoulderToHand_OrBack()
        {
            Assert.AreEqual(0f, ArmShapeMath.WaveFront(0f, 0.2f, false), Tol);
            Assert.AreEqual(1f, ArmShapeMath.WaveFront(0.2f, 0.2f, false), Tol);
            Assert.AreEqual(1f, ArmShapeMath.WaveFront(0f, 0.2f, true), Tol);
            Assert.AreEqual(0f, ArmShapeMath.WaveFront(0.2f, 0.2f, true), Tol);
            // Yumru gidiş yönüne göre: erken yaşta başlangıç ucunda.
            Assert.Greater(Bulge(0.25f, 0.04f, false), Bulge(0.75f, 0.04f, false));
            Assert.Greater(Bulge(0.75f, 0.04f, true), Bulge(0.25f, 0.04f, true));
        }

        [Test]
        public void Bulge_PeaksAtFront_FadesAway_AndEndsWithLife()
        {
            Assert.AreEqual(0.24f, Bulge(0.5f, 0.08f, false), Tol);
            Assert.AreEqual(0f, Bulge(0f, 0.08f, false), Tol);
            Assert.AreEqual(0f, Bulge(1f, 0.08f, false), Tol);
            Assert.AreEqual(0f, Bulge(1f, 0.35f, false), Tol);
        }

        [Test]
        public void AngularSpeed_CountsOnlyPerpendicularVelocity()
        {
            // Gövde anchor'ın 2 birim altında: teğet hız 6 → 3 rad/sn, ip boyunca hız sayılmaz.
            Assert.AreEqual(3f, ArmShapeMath.AngularSpeed(new Vector2(0, -2), Vector2.zero, new Vector2(6, 0)), Tol);
            Assert.AreEqual(3f, ArmShapeMath.AngularSpeed(new Vector2(0, -2), Vector2.zero, new Vector2(-6, 4)), Tol);
            Assert.AreEqual(0f, ArmShapeMath.AngularSpeed(new Vector2(0, -2), Vector2.zero, new Vector2(0, 8)), Tol);
            Assert.AreEqual(0f, ArmShapeMath.AngularSpeed(Vector2.zero, Vector2.zero, new Vector2(6, 0)), Tol);
        }

        [Test]
        public void SmearStrength_OffBelowThreshold_FullAboveFullSpeed()
        {
            Assert.AreEqual(0f, ArmShapeMath.SmearStrength(0.5f, 0.9f, 2.1f), Tol);
            Assert.AreEqual(0f, ArmShapeMath.SmearStrength(0.9f, 0.9f, 2.1f), Tol);
            Assert.AreEqual(0.5f, ArmShapeMath.SmearStrength(1.5f, 0.9f, 2.1f), Tol);
            Assert.AreEqual(1f, ArmShapeMath.SmearStrength(5f, 0.9f, 2.1f), Tol);
        }

        [Test]
        public void ShouldSnap_NormalSway_IsFalse()
        {
            Assert.IsFalse(ArmShapeMath.ShouldSnap(Vector2.zero, new Vector2(1, 0), 0.6f));
        }
    }
}
