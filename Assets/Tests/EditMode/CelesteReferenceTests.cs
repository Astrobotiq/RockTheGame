using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Celeste sabitlerinin RTG birimine çevirisi ve CelesteScale (docs/hareket-yeniden-yazim-plani.md §3.0).</summary>
    public class CelesteReferenceTests
    {
        [Test]
        public void ToUnits_TileIsEightPixels_ThenScaled()
        {
            Assert.AreEqual(1f, CelesteReference.ToUnits(8f, 1f), 1e-5f);
            Assert.AreEqual(11.25f, CelesteReference.ToUnits(CelesteReference.MaxRun, 1f), 1e-4f);
            Assert.AreEqual(15f, CelesteReference.ToUnits(CelesteReference.JumpSpeed, CelesteReference.DefaultScale), 1e-3f);
        }

        [Test]
        public void ApplyCelesteValues_ScalesLengthsButNotTimesOrStamina()
        {
            var stats = ScriptableObject.CreateInstance<PlayerStatsSO>();
            try
            {
                stats.CelesteScale = 2f;
                stats.ApplyCelesteValues();

                Assert.AreEqual(90f / 8f * 2f, stats.MaxRun, 1e-4f);
                Assert.AreEqual(900f / 8f * 2f, stats.CoreGravity, 1e-3f);
                Assert.AreEqual(130f / 8f * 2f, stats.WallJumpHSpeed, 1e-4f);

                Assert.AreEqual(0.2f, stats.JumpHoldTime, 1e-6f);
                Assert.AreEqual(1.2f, stats.WallSlideTime, 1e-6f);
                Assert.AreEqual(0.65f, stats.AirMult, 1e-6f);
                Assert.AreEqual(110f, stats.ClimbMaxStamina, 1e-6f);
                Assert.AreEqual(27.5f, stats.ClimbJumpCost, 1e-6f);
            }
            finally { Object.DestroyImmediate(stats); }
        }

        [Test]
        public void FieldDefaults_MatchApplyAtDefaultScale()
        {
            var defaults = ScriptableObject.CreateInstance<PlayerStatsSO>();
            var applied = ScriptableObject.CreateInstance<PlayerStatsSO>();
            try
            {
                applied.CelesteScale = CelesteReference.DefaultScale;
                applied.ApplyCelesteValues();
                Assert.AreEqual(JsonUtility.ToJson(applied), JsonUtility.ToJson(defaults));
            }
            finally
            {
                Object.DestroyImmediate(defaults);
                Object.DestroyImmediate(applied);
            }
        }

        [Test]
        public void DefaultScale_FullJumpIsFourUnits()
        {
            // Tam zıplama: tutma süresince sabit hız, sonra tam yerçekimi, |vy| eşiğin altında yarım yerçekimi.
            var s = ScriptableObject.CreateInstance<PlayerStatsSO>();
            try
            {
                float v = s.JumpSpeed, g = s.CoreGravity, h = s.HalfGravThreshold;
                float height = v * s.JumpHoldTime + (v * v - h * h) / (2f * g) + h * h / g;
                Assert.AreEqual(4f, height, 0.05f);
            }
            finally { Object.DestroyImmediate(s); }
        }
    }
}
