using New_Scripts.Player;
using NUnit.Framework;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Koşu ve hava kontrolünün saf kuralı (bozulmamali-davranislar.md K1–K4).</summary>
    public class RunMathTests
    {
        private const float MaxRun = 12f, Accel = 120f, Reduce = 48f, Dt = 1f / 60f;

        [TestCase(0.29f, 0)]
        [TestCase(0.3f, 1)]
        [TestCase(0.5f, 1)]
        [TestCase(1f, 1)]
        [TestCase(-0.31f, -1)]
        [TestCase(-1f, -1)]
        [TestCase(0f, 0)]
        public void MoveX_IsDigital(float stick, int expected) =>
            Assert.AreEqual(expected, RunMath.MoveX(stick, 0.3f));

        [Test]
        public void K1_HalfTiltReachesTheSameSpeedAsFullTilt()
        {
            float half = Run(0f, RunMath.MoveX(0.5f, 0.3f), 1f, 60);
            float full = Run(0f, RunMath.MoveX(1f, 0.3f), 1f, 60);
            Assert.AreEqual(MaxRun, half, 1e-4f);
            Assert.AreEqual(full, half, 1e-4f);
        }

        [Test]
        public void K2_SpeedApproachesTarget_NotInstantly()
        {
            float v = RunMath.Step(0f, 1, MaxRun, Accel, Reduce, 1f, Dt);
            Assert.AreEqual(Accel * Dt, v, 1e-4f);
            Assert.Less(v, MaxRun);
        }

        [Test]
        public void K2_AirAccelIsAFractionOfGround_StoppingToo()
        {
            Assert.AreEqual(Accel * 0.65f * Dt, RunMath.Step(0f, 1, MaxRun, Accel, Reduce, 0.65f, Dt), 1e-4f);
            Assert.AreEqual(MaxRun - Accel * 0.65f * Dt, RunMath.Step(MaxRun, 0, MaxRun, Accel, Reduce, 0.65f, Dt), 1e-4f);
        }

        [Test]
        public void K3_OverspeedSameDirection_DecaysSlowerThanReleasing()
        {
            const float fast = 30f;
            float holding = RunMath.Step(fast, 1, MaxRun, Accel, Reduce, 1f, Dt);
            float released = RunMath.Step(fast, 0, MaxRun, Accel, Reduce, 1f, Dt);
            Assert.AreEqual(fast - Reduce * Dt, holding, 1e-4f);
            Assert.AreEqual(fast - Accel * Dt, released, 1e-4f);
            Assert.Greater(holding, released, "ileri basmak bırakmaktan hızlı söndürmemeli");
        }

        [Test]
        public void K3_OverspeedSettlesAtMaxRun_NotBelow()
        {
            Assert.AreEqual(MaxRun, Run(30f, 1, 1f, 600), 1e-4f);
        }

        [Test]
        public void OverspeedOppositeDirection_UsesFullAccel()
        {
            Assert.AreEqual(30f - Accel * Dt, RunMath.Step(30f, -1, MaxRun, Accel, Reduce, 1f, Dt), 1e-4f);
        }

        [TestCase(5f, 0, true)]
        [TestCase(30f, 1, true)]
        [TestCase(30f, -1, false)]
        [TestCase(5f, 1, false)]
        [TestCase(-30f, -1, true)]
        public void IsBraking(float v, int moveX, bool expected) =>
            Assert.AreEqual(expected, RunMath.IsBraking(v, moveX, MaxRun));

        private static float Run(float v, int moveX, float mult, int steps)
        {
            for (int i = 0; i < steps; i++) v = RunMath.Step(v, moveX, MaxRun, Accel, Reduce, mult, Dt);
            return v;
        }

        // ---- Kanca uçuşu (KA2) ----
        private const float FlightReduce = 20f, AirMult = 0.65f;

        private static float Flight(float v, int moveX) =>
            RunMath.GrappleFlightStep(v, moveX, MaxRun, Accel, Reduce, AirMult, FlightReduce, Dt);

        [TestCase(0)]
        [TestCase(1)]
        public void KA2_Overspeed_DecaysAtFlightReduce_NeutralOrForward(int moveX)
        {
            Assert.AreEqual(30f - FlightReduce * Dt, Flight(30f, moveX), 1e-4f);
            Assert.AreEqual(-30f + FlightReduce * Dt, Flight(-30f, -moveX), 1e-4f);
        }

        [Test]
        public void KA2_OppositeStick_BrakesNormally()
        {
            Assert.AreEqual(RunMath.Step(30f, -1, MaxRun, Accel, Reduce, AirMult, Dt), Flight(30f, -1), 1e-4f);
            Assert.Less(Flight(30f, -1), Flight(30f, 0));
        }

        [Test]
        public void KA2_StopsAtMaxRun_ThenNormalRule()
        {
            Assert.AreEqual(MaxRun, Flight(MaxRun + 0.1f, 0), 1e-4f);
            Assert.AreEqual(RunMath.Step(5f, 0, MaxRun, Accel, Reduce, AirMult, Dt), Flight(5f, 0), 1e-4f);
        }
    }
}
