using New_Scripts.Collectible;
using New_Scripts.Door;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Grup 2 efektlerinin hesabı, Efekt Stüdyosu'ndaki (js/dunya.js, js/nesne.js) sayılarla.</summary>
    public class CollectEffectMathTests
    {
        private const float Eps = 1e-3f;

        [Test]
        public void ChordPoint_MiddleStringAtHit_IsPluckedAlongFlight()
        {
            Vector2 middle = DoorHitMath.ChordPoint(0, 6, 0f, 1f); // u = 0
            Assert.AreEqual(0.22f, middle.x, Eps);
            Assert.AreEqual(0f, middle.y, Eps);
            Vector2 end = DoorHitMath.ChordPoint(1, 12, 0f, 1f); // u = 1, yan tel daha kısa
            Assert.AreEqual(0.36f, end.x, Eps);
            Assert.AreEqual(0.6f, end.y, Eps);
        }

        [Test]
        public void Strike_StartsAroundDoorAndShrinksToNothing()
        {
            DoorHitMath.Strike(1, 0, 0f, 1f, out Vector2 from, out Vector2 to);
            Assert.AreEqual(0.65f * Mathf.Cos(0.25f), from.x, Eps);
            Assert.AreEqual(0.75f, (to - from).magnitude, Eps);
            DoorHitMath.Strike(-1, 2, DoorHitMath.StrikeWindow, 1f, out from, out to);
            Assert.Less(from.x, 0f);
            Assert.AreEqual(0f, (to - from).magnitude, Eps);
        }

        [Test]
        public void Foil_TailStopsAtStartAndFadesAfterArrival()
        {
            Assert.Less(CollectFxMath.FoilTime(0.05f, 0.6f, 14, 1.2f), 0f);
            Assert.AreEqual(0.6f - 0.24f, CollectFxMath.FoilTime(1f, 0.6f, 14, 1.2f), Eps);
            Assert.AreEqual(1f, CollectFxMath.FoilRemain(0.3f, 0.6f, 1.2f), Eps);
            Assert.AreEqual(0.5f, CollectFxMath.FoilRemain(0.6f + 0.108f, 0.6f, 1.2f), Eps);
            Assert.AreEqual(0f, CollectFxMath.FoilRemain(1f, 0.6f, 1.2f), Eps);
        }

        [Test]
        public void Swell_MatchesStudioCurveScaledToStarRadius()
        {
            // Studyo cizgi kalinligi 0.75*s...; canvas cizgisinin yalniz dis yarisi gorunur, kagit kenari o kadar kabarir.
            float studio = 0.5f * 0.75f * Mathf.Exp(-0.25f) * (1f + 0.35f * Mathf.Cos(1.3f));
            Assert.AreEqual(studio, CollectFxMath.Swell(0.05f, 1f, CollectFxMath.StudioStarRadius), Eps);
            Assert.AreEqual(studio * 0.5f, CollectFxMath.Swell(0.05f, 1f, CollectFxMath.StudioStarRadius * 0.5f), Eps);
            Assert.AreEqual(0f, CollectFxMath.Swell(0f, 1f, 1f), Eps);
            Assert.AreEqual(0f, CollectFxMath.Swell(CollectFxMath.SwellEnd, 1f, 1f), Eps);
        }

        [Test]
        public void Flake_AlternatesSidesDriftsDownAndShrinks()
        {
            Assert.Greater(CollectFxMath.FlakeOffset(1, 0f).x, 0f);
            Assert.Less(CollectFxMath.FlakeOffset(2, 0f).x, 0f);
            Assert.AreEqual(-0.9f, CollectFxMath.FlakeOffset(1, 1f).y, Eps);
            Assert.AreEqual(0.24f, CollectFxMath.FlakeRadius(0.5f, 1f), Eps);
            Assert.AreEqual(0.12f, CollectFxMath.FlakeRadius(0.8f, 1f), Eps);
            Assert.AreEqual(0f, CollectFxMath.FlakeRadius(1f, 1f), Eps);
        }
    }
}
