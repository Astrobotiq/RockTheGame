using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>SZ4: öldürme bandı uca kadar gider, incelen uçta daralır ama yüzeyi kaplar (plan §6.1, §6.3).</summary>
    public class SpikeKillBandTests
    {
        private const float Core = 0.24f, Spike = 0.6f, Kill = 0.35f;

        private SpikePath sp;
        private SpikePathSettingsSO settings;

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<SpikePathSettingsSO>();
            settings.softKillFraction = Kill;
            sp = new GameObject("KillBandTest").AddComponent<SpikePath>();
            sp.settings = settings;
            sp.spikeHeight = Spike;
            sp.coreThickness = Core;
            sp.taperLength = 1.2f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(sp.gameObject);
            Object.DestroyImmediate(settings);
        }

        private static SpikeKillBand.Profile LineProfile(float taperLength = 1.2f) => new SpikeKillBand.Profile
        {
            HalfCore = Core * 0.5f, OutSpike = Spike * Kill, InSpike = Spike * Kill, TaperLength = taperLength,
            InnerLimit = float.PositiveInfinity
        };

        private SubPath Line(float length) =>
            SpikePathMath.BuildSubPaths(SpikePathShape.Line, Vector2.zero, 0f, length, new List<Vector2>())[0];

        [Test]
        public void Taper_MatchesShaderSmoothstep()
        {
            Assert.That(SpikeKillBand.Taper(0f, 1.2f), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(SpikeKillBand.Taper(0.6f, 1.2f), Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(SpikeKillBand.Taper(5f, 1.2f), Is.EqualTo(1f).Within(1e-6f));
            Assert.That(SpikeKillBand.Taper(0f, 0f), Is.EqualTo(1f), "taperLength 0: incelme yok");
        }

        [Test]
        public void OpenLine_BandReachesBothEnds_NoTrim()
        {
            var loops = SpikeKillBand.Build(Line(10f), LineProfile());

            Assert.That(loops.Count, Is.EqualTo(1));
            Assert.That(loops[0].Min(p => p.x), Is.EqualTo(-5f).Within(1e-4f));
            Assert.That(loops[0].Max(p => p.x), Is.EqualTo(5f).Within(1e-4f));
        }

        [Test]
        public void Line_BandCoversSurfaceAtTheEnd()
        {
            sp.shape = SpikePathShape.Line;
            sp.lineLength = 4f;
            sp.Rebuild();
            Physics2D.SyncTransforms();

            var poly = sp.GetComponent<PolygonCollider2D>();
            foreach (float x in new[] { -1.999f, 1.999f })
                foreach (float y in new[] { 0f, 0.05f, -0.05f })
                    Assert.That(poly.OverlapPoint(new Vector2(x, y)), Is.True, $"({x}, {y})");
            Assert.That(poly.OverlapPoint(new Vector2(2.2f, 0f)), Is.False, "uçtan öte öldürmez");
        }

        [Test]
        public void TaperedEnd_OuterEdgeAtLeastMinEdge_AndWithinVisualSpike()
        {
            var loops = SpikeKillBand.Build(Line(10f), LineProfile());

            float endMax = loops[0].Where(p => Mathf.Abs(p.x) > 4.99f).Max(p => p.y);
            Assert.That(endMax, Is.EqualTo(SpikeKillBand.MinEdge).Within(1e-3f), "uçta dış kenar MinEdge'e iner");
            Assert.That(endMax, Is.GreaterThanOrEqualTo(SpikeKillBand.MinEdge - 1e-4f));
            Assert.That(loops[0].Max(p => p.y), Is.EqualTo(Core * 0.5f + Spike * Kill).Within(1e-3f), "ortada tam boy");
            Assert.That(loops[0].Max(p => p.y), Is.LessThanOrEqualTo(Core * 0.5f + Spike), "dikenin görsel boyunu aşmaz");
        }

        [Test]
        public void TaperLength_ChangeMovesTheBand()
        {
            float At(float taper) => SpikeKillBand.Build(Line(10f), LineProfile(taper))[0]
                .Where(p => p.x > 4f && p.x < 4.2f).Max(p => p.y);

            Assert.That(At(0.8f), Is.GreaterThan(At(3f)), "kısa incelmede aynı yerde bant daha kalın");
        }

        [Test]
        public void ClosedRing_CenterDoesNotKill_BandDoes()
        {
            sp.shape = SpikePathShape.Arc;
            sp.radii = new Vector2(3f, 3f);
            sp.Rebuild();
            Physics2D.SyncTransforms();

            var poly = sp.GetComponent<PolygonCollider2D>();
            Assert.That(poly.pathCount, Is.EqualTo(2), "dış + iç halka");
            Assert.That(poly.shapeCount, Is.GreaterThan(0));
            Assert.That(poly.OverlapPoint(Vector2.zero), Is.False);
            Assert.That(poly.OverlapPoint(new Vector2(3f, 0f)), Is.True);
            Assert.That(poly.OverlapPoint(new Vector2(0f, -3f)), Is.True);
        }

        [TestCase(0.3f)]
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void SmallRadiusArc_BandDoesNotSelfIntersect_AndHasShapes(float radius)
        {
            sp.radii = new Vector2(radius, radius);
            sp.visibleRanges = new List<Vector2> { new(0, 270) };
            sp.Rebuild();

            var poly = sp.GetComponent<PolygonCollider2D>();
            Assert.That(poly.shapeCount, Is.GreaterThan(0));
            for (int p = 0; p < poly.pathCount; p++)
                Assert.That(SelfIntersects(poly.GetPath(p)), Is.False, $"yarıçap {radius}, yol {p}");
        }

        [Test]
        public void SmallClosedRing_LoopsDoNotSelfIntersect()
        {
            sp.radii = new Vector2(0.5f, 0.5f);
            sp.Rebuild();

            var poly = sp.GetComponent<PolygonCollider2D>();
            Assert.That(poly.shapeCount, Is.GreaterThan(0));
            for (int p = 0; p < poly.pathCount; p++) Assert.That(SelfIntersects(poly.GetPath(p)), Is.False);
        }

        // ---------------------------------------------------------------- Duvar

        private static SubPath SurfacePathWithWall(out Vector2 wallEndPosition, out bool wallIsEnd)
        {
            // Düz sıra + sağ ucunda bir karo daha yukarıda: üst yüz duvara dayanır.
            var cells = Enumerable.Range(0, 6).Select(x => new Vector2Int(x, 0)).Append(new Vector2Int(5, 1)).ToList();
            SpikeSurfaceCenterline.TryBuild(cells, Vector2.zero, new Vector2(0.5f, 1f), new Vector2(5f, 1f), true, false,
                Core * 0.5f, Spike, out SubPath path);
            Assert.That(path, Is.Not.Null);
            wallIsEnd = path.EndEnd == SurfaceEndKind.Wall;
            Assert.That(wallIsEnd || path.StartEnd == SurfaceEndKind.Wall, Is.True, "duvara dayanan uç bulunmalı");
            wallEndPosition = wallIsEnd ? path.Samples[path.Samples.Count - 1].Position : path.Samples[0].Position;
            return path;
        }

        [Test]
        public void SurfaceBand_WallEnd_KeepsFullThickness_FaceEndTapers()
        {
            SubPath path = SurfacePathWithWall(out Vector2 wallPos, out bool wallIsEnd);
            var profile = new SpikeKillBand.Profile
            {
                HalfCore = Core * 0.5f, OutSpike = Spike * Kill, TaperLength = 1.2f, Surface = true,
                InnerLimit = float.PositiveInfinity
            };
            var loops = SpikeKillBand.Build(path, profile);
            Assert.That(loops.Count, Is.EqualTo(1));

            // Yüzey y = 1. Dış mesafe = y - 1.
            float full = Core + Spike * Kill;
            float wallMax = loops[0].Where(p => Mathf.Abs(p.x - wallPos.x) < 0.4f && p.y > 1f).Max(p => p.y - 1f);
            Assert.That(wallMax, Is.EqualTo(full).Within(1e-3f), "Wall ucunda tam kalınlık");

            float otherX = wallIsEnd ? path.Samples[0].Position.x : path.Samples[path.Samples.Count - 1].Position.x;
            float faceEnd = loops[0].Where(p => Mathf.Abs(p.x - otherX) < 0.01f && p.y > 1f).Max(p => p.y - 1f);
            Assert.That(faceEnd, Is.EqualTo(Mathf.Max(SpikeKillBand.MinEdge, Core)).Within(1e-3f), "Face ucunda incelmiş");
            Assert.That(loops[0].Min(p => p.y), Is.EqualTo(1f - SpikeKillBand.SurfaceInset).Within(1e-3f), "iç kenar yüzeyin 0.02 içinde");
        }

        // ---------------------------------------------------------------- Eski collider

        [Test]
        public void LegacyEdgeCollider_IsRemovedOnRebuild_WhenPolygonTakesOver()
        {
            sp.shape = SpikePathShape.Line;
            sp.gameObject.AddComponent<DeathZone>();
            sp.gameObject.AddComponent<EdgeCollider2D>();
            sp.Rebuild();

            Assert.That(sp.GetComponents<EdgeCollider2D>().Length, Is.EqualTo(0));
            Assert.That(sp.GetComponents<PolygonCollider2D>().Count(c => c.enabled), Is.EqualTo(1));
        }

        private static bool SelfIntersects(Vector2[] ring)
        {
            int n = ring.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % n];
                for (int j = i + 1; j < n; j++)
                {
                    if (j == i + 1 || (i == 0 && j == n - 1)) continue;
                    if (SegmentsCross(a, b, ring[j], ring[(j + 1) % n])) return true;
                }
            }
            return false;
        }

        private static bool SegmentsCross(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
        {
            static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            float d1 = Cross(q1, q2, p1), d2 = Cross(q1, q2, p2), d3 = Cross(p1, p2, q1), d4 = Cross(p1, p2, q2);
            return d1 * d2 < -1e-9f && d3 * d4 < -1e-9f;
        }
    }
}
