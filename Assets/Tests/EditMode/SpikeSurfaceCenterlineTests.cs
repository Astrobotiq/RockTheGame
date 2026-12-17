using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Duvar şeklinin orta çizgisi (SZ3): yüzeyden gövde/2 uzaklık, köşe yayları, miter, uçlar.</summary>
    public class SpikeSurfaceCenterlineTests
    {
        const float Body = 0.16f;
        const float Half = Body * 0.5f;
        const float Spike = 1f;

        static List<Vector2Int> Row(int x0, int x1, int y)
        {
            var l = new List<Vector2Int>();
            for (int x = x0; x <= x1; x++) l.Add(new Vector2Int(x, y));
            return l;
        }

        /// <summary>Oda 24'teki gibi: zemin (0..5, 0), basamak (2,1), iki karoluk sütun (5,1..2).</summary>
        static List<Vector2Int> StepCells()
        {
            var cells = Row(0, 5, 0);
            cells.Add(new Vector2Int(2, 1));
            cells.Add(new Vector2Int(5, 1));
            cells.Add(new Vector2Int(5, 2));
            return cells;
        }

        static float DistanceToCells(Vector2 p, IEnumerable<Vector2Int> cells)
        {
            float best = float.MaxValue;
            foreach (var c in cells)
            {
                float dx = Mathf.Max(c.x - p.x, 0f, p.x - (c.x + 1));
                float dy = Mathf.Max(c.y - p.y, 0f, p.y - (c.y + 1));
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
            }
            return best;
        }

        static bool StrictlyInside(Vector2 p, IEnumerable<Vector2Int> cells, float margin = 1e-3f)
        {
            foreach (var c in cells)
                if (p.x > c.x + margin && p.x < c.x + 1 - margin && p.y > c.y + margin && p.y < c.y + 1 - margin) return true;
            return false;
        }

        static SubPath Closed(List<Vector2Int> cells, bool forward)
        {
            Assert.IsTrue(SpikeSurfaceCenterline.TryBuild(cells, Vector2.zero, new Vector2(0.5f, 1f), Vector2.zero, forward, true, Half, Spike, out var sub));
            return sub;
        }

        static SubPath Open(List<Vector2Int> cells, Vector2 a, Vector2 b, bool forward)
        {
            Assert.IsTrue(SpikeSurfaceCenterline.TryBuild(cells, Vector2.zero, a, b, forward, false, Half, Spike, out var sub));
            return sub;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ClosedLoop_EverySampleExactlyHalfBodyFromSurface(bool forward)
        {
            var cells = StepCells();
            var sub = Closed(cells, forward);

            foreach (var s in sub.Samples)
                Assert.That(DistanceToCells(s.Position, cells), Is.EqualTo(Half).Within(1e-3f), $"S={s.S} {s.Position}");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void StraightSegments_StayHalfBodyFromSurface_IncludingMidpoints(bool forward)
        {
            var cells = StepCells();
            var sub = Closed(cells, forward);

            for (int i = 1; i < sub.Samples.Count; i++)
            {
                var a = sub.Samples[i - 1];
                var b = sub.Samples[i];
                // Yay parçalarında kiriş yaydan içeri girer; yalnız aynı yöne bakan (düz) parçalar.
                if (Vector2.Dot(a.Tangent, b.Tangent) < 0.999f) continue;
                Assert.That(DistanceToCells((a.Position + b.Position) * 0.5f, cells), Is.EqualTo(Half).Within(1e-3f));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void NoSampleInsideTile_AndNormalIsRightOfTangent(bool forward)
        {
            var cells = StepCells();
            var sub = Closed(cells, forward);

            foreach (var s in sub.Samples)
            {
                Assert.IsFalse(StrictlyInside(s.Position, cells));
                Assert.That(Tangent2D.Cross(s.Tangent, s.Normal), Is.EqualTo(-1f).Within(1e-3f), $"S={s.S}");
                Assert.That(s.Tangent.magnitude, Is.EqualTo(1f).Within(1e-3f));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OuterCorner_SAdvancesAtReferenceRadius(bool forward)
        {
            // Tek karo: 4 dış köşe. Düz kısımlar 1 birim, her yay π/2 · (gövde/2 + diken/2).
            var sub = Closed(new List<Vector2Int> { new Vector2Int(0, 0) }, forward);
            float refRadius = Half + Spike * 0.5f;

            Assert.That(sub.Length, Is.EqualTo(4f + 2f * Mathf.PI * refRadius).Within(0.02f));
            Assert.That(sub.Closed, Is.True);
        }

        [Test]
        public void OuterCorner_ArcSamplesStayOnQuarterCircleAroundCorner()
        {
            var sub = Closed(new List<Vector2Int> { new Vector2Int(0, 0) }, false);
            var corners = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };

            foreach (var s in sub.Samples)
            {
                float nearest = corners.Min(c => Vector2.Distance(c, s.Position));
                // Köşeye Half uzaklıktaysa yaydadır; değilse düz yüz üzerindedir (yüze Half, köşeye ≥ Half).
                Assert.That(nearest, Is.GreaterThanOrEqualTo(Half - 1e-3f));
            }
            Assert.That(sub.Samples.Count, Is.GreaterThan(4 * 5), "her köşe çeyrek yay: birden çok örnek");
        }

        [Test]
        public void InnerCorner_MiterPointWithTwoSamples_AndSlideSigns()
        {
            // Basamak: (2,1) karosunun solunda iç köşe (2,1): zemin üstü + basamak sol yüzü.
            var cells = StepCells();
            var sub = Closed(cells, false);
            var miter = new Vector2(2f - Half, 1f + Half); // iç köşe (2,1), dışa normaller (0,1) ve (-1,0)

            var at = sub.Samples.Where(s => Vector2.Distance(s.Position, miter) < 1e-3f).ToList();
            Assert.That(at.Count, Is.EqualTo(2), "iç köşede iki örnek");
            Assert.That(at[0].S, Is.EqualTo(at[1].S).Within(1e-4f));
            Assert.That(at.Select(a => a.Slide).OrderBy(x => x), Is.EqualTo(new[] { -1f, 1f }));
            foreach (var a in at) Assert.That(a.Normal.magnitude, Is.EqualTo(Mathf.Sqrt(2f)).Within(1e-3f), "miter normali √2");
        }

        [Test]
        public void MeshVertices_NeverInsideTiles_AndOuterEdgeReachesSpikeTop()
        {
            var cells = StepCells();
            foreach (bool forward in new[] { true, false })
            {
                var sub = Closed(cells, forward);
                var mesh = new Mesh();
                float extentOut = Half + 0.1f + Spike * SpikePathMath.SpikeReach;
                SpikePathMeshBuilder.Build(mesh, new[] { sub }, extentOut, Half);

                foreach (var v in mesh.vertices)
                    Assert.IsFalse(StrictlyInside(v, cells), $"{v} karo içinde (forward={forward})");

                var uv = new List<Vector2>();
                mesh.GetUVs(0, uv);
                Assert.That(uv.Max(u => u.y), Is.EqualTo(extentOut).Within(1e-4f));
                Assert.That(uv.Min(u => u.y), Is.EqualTo(-Half).Within(1e-4f));
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void MiterVertices_ShiftS_SoEachFaceKeepsTrueProjection()
        {
            var cells = StepCells();
            var sub = Closed(cells, false);
            var mesh = new Mesh();
            SpikePathMeshBuilder.Build(mesh, new[] { sub }, 1.2f, Half);
            var uv = new List<Vector2>();
            mesh.GetUVs(0, uv);

            PathSample at = sub.Samples.Find(s => s.Slide < 0f);
            // Köşe örneğinin dış köşesi S - 1.2, iç köşesi S + Half (Slide = -1); satır sırası yelpaze geçişlerinde kayar, konumla ara.
            var vertices = mesh.vertices;
            int outer = System.Array.FindIndex(vertices, v => Vector2.Distance(v, at.Position + at.Normal * 1.2f) < 1e-4f);
            int inner = System.Array.FindIndex(vertices, v => Vector2.Distance(v, at.Position - at.Normal * Half) < 1e-4f);
            Assert.That(outer, Is.GreaterThanOrEqualTo(0));
            Assert.That(inner, Is.GreaterThanOrEqualTo(0));
            Assert.That(uv[outer].x, Is.EqualTo(at.S - 1.2f).Within(1e-4f));
            Assert.That(uv[inner].x, Is.EqualTo(at.S + Half).Within(1e-4f));
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void OpenPath_FaceEnds_AreFlatAndPerpendicular()
        {
            var cells = StepCells();
            var sub = Open(cells, new Vector2(0.5f, 1f), new Vector2(1.5f, 1f), true);

            Assert.That(sub.Closed, Is.False);
            Assert.That(sub.StartEnd, Is.EqualTo(SurfaceEndKind.Face));
            Assert.That(sub.EndEnd, Is.EqualTo(SurfaceEndKind.Face));
            Assert.That(sub.Length, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(sub.Samples.Count, Is.EqualTo(2));
            foreach (var s in sub.Samples)
            {
                Assert.That(s.Normal, Is.EqualTo(Vector2.up));
                Assert.That(s.Position.y, Is.EqualTo(1f + Half).Within(1e-4f));
            }
        }

        [Test]
        public void OpenPath_EndKinds_FollowTraceDirection()
        {
            var cells = StepCells();
            // (0.5,1) yüz ortası → (2,1) iç köşe (basamak dibi): ileri yönde bitiş duvara dayanır.
            var fwd = Open(cells, new Vector2(0.5f, 1f), new Vector2(2f, 1f), true);
            Assert.That(fwd.StartEnd, Is.EqualTo(SurfaceEndKind.Wall), "ileri yön ters çevrilir: S=0 ucu duvar");
            Assert.That(fwd.EndEnd, Is.EqualTo(SurfaceEndKind.Face));

            // (0,1) dış köşe → (1,1) yüz: dış köşede başlar.
            var back = Open(cells, new Vector2(0f, 1f), new Vector2(1f, 1f), true);
            Assert.That(back.StartEnd, Is.EqualTo(SurfaceEndKind.Face));
            Assert.That(back.EndEnd, Is.EqualTo(SurfaceEndKind.OuterCorner));
        }

        [Test]
        public void WallEnd_IsPerpendicularCutOnTheWallPlane_NoMiter()
        {
            var cells = StepCells();
            var sub = Open(cells, new Vector2(0.5f, 1f), new Vector2(2f, 1f), true);
            bool start = sub.StartEnd == SurfaceEndKind.Wall;
            var wallSample = start ? sub.Samples[0] : sub.Samples[sub.Samples.Count - 1];

            // Karşı yüz (x = 2 duvarı) dikensiz: uç duvar düzleminde, yüze dik; köşegen ve miter kayması yok.
            Assert.That(wallSample.Position.x, Is.EqualTo(2f).Within(1e-3f));
            Assert.That(wallSample.Position.y, Is.EqualTo(1f + Half).Within(1e-3f));
            Assert.That(wallSample.Normal.magnitude, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(wallSample.Slide, Is.EqualTo(0f));
            Assert.That(sub.Samples.Count(s => s.Slide != 0f), Is.EqualTo(0));
            Assert.That(sub.Length, Is.EqualTo(sub.Samples[sub.Samples.Count - 1].S).Within(1e-4f));
            Assert.That(sub.Samples[0].S, Is.EqualTo(0f).Within(1e-4f));

            // Şerit duvar düzleminde biter: bütün mesh köşeleri x <= 2 (duvarın içine girmez).
            var mesh = new Mesh();
            SpikePathMeshBuilder.Build(mesh, new[] { sub }, Half + 0.1f + Spike * 1.4f, Half, Half);
            foreach (var v in mesh.vertices)
                Assert.That(v.x, Is.LessThanOrEqualTo(2f + 1e-3f));
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void SameStartAndEnd_OpenPath_IsEmpty_ClosedPath_IsFullLoop()
        {
            var cells = Row(0, 3, 0);
            Assert.IsFalse(SpikeSurfaceCenterline.TryBuild(cells, Vector2.zero, new Vector2(1f, 1f), new Vector2(1f, 1f), true, false, Half, Spike, out _));
            Assert.IsTrue(SpikeSurfaceCenterline.TryBuild(cells, Vector2.zero, new Vector2(1f, 1f), new Vector2(1f, 1f), true, true, Half, Spike, out var sub));
            Assert.That(sub.Closed, Is.True);
            Assert.That(sub.Samples[0].Position, Is.EqualTo(sub.Samples[sub.Samples.Count - 1].Position).Using(Vector2EqualityComparer.Instance));
            Assert.That(sub.Samples[sub.Samples.Count - 1].S, Is.EqualTo(sub.Length).Within(1e-4f));
        }

        [Test]
        public void Offset_TranslatesPositionsAndAcceptsLocalEndpoints()
        {
            var cells = Row(0, 3, 0);
            var offset = new Vector2(10f, 5f);
            Assert.IsTrue(SpikeSurfaceCenterline.TryBuild(cells, offset, new Vector2(10.5f, 6f), new Vector2(12.5f, 6f), true, false, Half, Spike, out var sub));

            foreach (var s in sub.Samples) Assert.That(s.Position.y, Is.EqualTo(6f + Half).Within(1e-4f));
            Assert.That(sub.Samples.Min(s => s.Position.x), Is.EqualTo(10.5f).Within(1e-4f));
            Assert.That(sub.Samples.Max(s => s.Position.x), Is.EqualTo(12.5f).Within(1e-4f));
        }

        [Test]
        public void NoCells_ReturnsFalse()
        {
            Assert.IsFalse(SpikeSurfaceCenterline.TryBuild(new List<Vector2Int>(), Vector2.zero, Vector2.zero, Vector2.one, true, false, Half, Spike, out var sub));
            Assert.IsNull(sub);
        }

        [Test]
        public void IsUnitSquareShape_AcceptsSquare_RejectsHalfTileAndTriangle()
        {
            var square = new[] { new Vector2(-.5f, -.5f), new Vector2(-.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, -.5f) };
            var half = new[] { new Vector2(-.5f, -.5f), new Vector2(-.5f, 0f), new Vector2(.5f, 0f), new Vector2(.5f, -.5f) };
            var tri = new[] { new Vector2(-.5f, -.5f), new Vector2(-.5f, .5f), new Vector2(.5f, -.5f) };
            var diamond = new[] { new Vector2(0, -.5f), new Vector2(-.5f, 0), new Vector2(0, .5f), new Vector2(.5f, 0) };

            Assert.IsTrue(SpikeSurfaceCenterline.IsUnitSquareShape(square, 1f));
            Assert.IsFalse(SpikeSurfaceCenterline.IsUnitSquareShape(half, 1f));
            Assert.IsFalse(SpikeSurfaceCenterline.IsUnitSquareShape(tri, 1f));
            Assert.IsFalse(SpikeSurfaceCenterline.IsUnitSquareShape(diamond, 1f));
        }

        static class Tangent2D
        {
            public static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        }

        sealed class Vector2EqualityComparer : IEqualityComparer<Vector2>
        {
            public static readonly Vector2EqualityComparer Instance = new Vector2EqualityComparer();
            public bool Equals(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-8f;
            public int GetHashCode(Vector2 v) => 0;
        }
    }
}
