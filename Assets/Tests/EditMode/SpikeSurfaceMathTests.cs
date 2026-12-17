using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class SpikeSurfaceMathTests
    {
        // ---- yardımcılar

        static List<Vector2Int> Row(int x0, int x1, int y)
        {
            var l = new List<Vector2Int>();
            for (int x = x0; x <= x1; x++) l.Add(new Vector2Int(x, y));
            return l;
        }

        static SurfaceOutline Build(params Vector2Int[] cells) => SpikeSurfaceMath.BuildOutline(cells);

        /// <summary>Oda 24'teki gibi: zemin (0..5, y=0), bir karoluk basamak (2,1), iki karoluk sütun (5,1..2).</summary>
        static SurfaceOutline Step()
        {
            var cells = Row(0, 5, 0);
            cells.Add(new Vector2Int(2, 1));
            cells.Add(new Vector2Int(5, 1));
            cells.Add(new Vector2Int(5, 2));
            return SpikeSurfaceMath.BuildOutline(cells);
        }

        static SurfacePoint Snap(SurfaceOutline o, float x, float y)
        {
            Assert.IsTrue(SpikeSurfaceMath.TrySnap(o, new Vector2(x, y), out var p));
            return p;
        }

        static void AssertV(Vector2 actual, float x, float y)
        {
            Assert.That(actual.x, Is.EqualTo(x).Within(1e-4f), "x: " + actual);
            Assert.That(actual.y, Is.EqualTo(y).Within(1e-4f), "y: " + actual);
        }

        // ---- dış hat

        [Test]
        public void SingleTile_OneLoop_FourOuterCorners()
        {
            var o = Build(new Vector2Int(0, 0));
            Assert.AreEqual(1, o.Loops.Count);
            var l = o.Loops[0];
            Assert.AreEqual(4, l.Corners.Length);
            Assert.AreEqual(4f, l.Length);
            Assert.IsFalse(l.IsHole);
            Assert.That(l.CornerKinds, Is.All.EqualTo(SurfaceCornerKind.Outer));
            // Dolu taraf sağda: sol kenar yukarı, dışa normal -x.
            AssertV(l.EdgeDirection(0), 0, 1);
            AssertV(l.EdgeNormal(0), -1, 0);
        }

        [Test]
        public void OutwardNormals_PointAwayFromFilledCells()
        {
            var o = Step();
            var l = o.Loops[0];
            for (int e = 0; e < l.EdgeCount; e++)
            {
                var mid = (Vector2)l.Corners[e] + l.EdgeDirection(e) * ((l.CornerS[e + 1] - l.CornerS[e]) * 0.5f);
                var outside = mid + l.EdgeNormal(e) * 0.01f;
                var inside = mid - l.EdgeNormal(e) * 0.01f;
                Assert.IsFalse(o.IsFilled(Vector2Int.FloorToInt(outside)), "dış, kenar " + e);
                Assert.IsTrue(o.IsFilled(Vector2Int.FloorToInt(inside)), "iç, kenar " + e);
            }
        }

        [Test]
        public void RowOfTiles_CollinearEdgesMerge()
        {
            var o = SpikeSurfaceMath.BuildOutline(Row(0, 4, 0));
            Assert.AreEqual(1, o.Loops.Count);
            Assert.AreEqual(4, o.Loops[0].Corners.Length);
            Assert.AreEqual(12f, o.Loops[0].Length);
        }

        [Test]
        public void LShape_FiveOuterOneInner()
        {
            var o = Build(new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1));
            var l = o.Loops.Single();
            Assert.AreEqual(6, l.Corners.Length);
            Assert.AreEqual(8f, l.Length);
            Assert.AreEqual(5, l.CornerKinds.Count(k => k == SurfaceCornerKind.Outer));
            Assert.AreEqual(1, l.CornerKinds.Count(k => k == SurfaceCornerKind.Inner));
            int inner = System.Array.IndexOf(l.CornerKinds, SurfaceCornerKind.Inner);
            Assert.AreEqual(new Vector2Int(1, 1), l.Corners[inner]);
        }

        [Test]
        public void Step_CornerCountsAndLength()
        {
            var l = Step().Loops.Single();
            Assert.AreEqual(10, l.Corners.Length);
            Assert.AreEqual(7, l.CornerKinds.Count(k => k == SurfaceCornerKind.Outer));
            Assert.AreEqual(3, l.CornerKinds.Count(k => k == SurfaceCornerKind.Inner));
            Assert.AreEqual(20f, l.Length);
        }

        [Test]
        public void BlockWithHole_OuterAndHoleLoops()
        {
            var cells = new List<Vector2Int>();
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3; y++)
                    if (!(x == 1 && y == 1)) cells.Add(new Vector2Int(x, y));
            var o = SpikeSurfaceMath.BuildOutline(cells);
            Assert.AreEqual(2, o.Loops.Count);
            var outer = o.Loops.Single(l => !l.IsHole);
            var hole = o.Loops.Single(l => l.IsHole);
            Assert.AreEqual(12f, outer.Length);
            Assert.AreEqual(4f, hole.Length);
            Assert.That(outer.CornerKinds, Is.All.EqualTo(SurfaceCornerKind.Outer));
            Assert.That(hole.CornerKinds, Is.All.EqualTo(SurfaceCornerKind.Inner));
            // Deliğin normali boşluğa (merkeze) bakar.
            for (int e = 0; e < hole.EdgeCount; e++)
            {
                var mid = (Vector2)hole.Corners[e] + hole.EdgeDirection(e) * 0.5f;
                Assert.IsFalse(o.IsFilled(Vector2Int.FloorToInt(mid + hole.EdgeNormal(e) * 0.01f)));
            }
        }

        [Test]
        public void TwoSeparateIslands_TwoLoops()
        {
            var o = Build(new Vector2Int(0, 0), new Vector2Int(5, 0));
            Assert.AreEqual(2, o.Loops.Count);
            Assert.That(o.Loops.Select(l => l.Length), Is.All.EqualTo(4f));
        }

        [Test]
        public void DiagonalCells_AreSeparateLoops()
        {
            var o = Build(new Vector2Int(0, 0), new Vector2Int(1, 1));
            Assert.AreEqual(2, o.Loops.Count);
            Assert.That(o.Loops.Select(l => l.Corners.Length), Is.All.EqualTo(4));
        }

        [Test]
        public void Empty_NoLoops_SnapFails()
        {
            var o = SpikeSurfaceMath.BuildOutline(new Vector2Int[0]);
            Assert.AreEqual(0, o.Loops.Count);
            Assert.IsFalse(SpikeSurfaceMath.TrySnap(o, Vector2.zero, out _));
        }

        // ---- yapışma

        [Test]
        public void Snap_NearCorner_SnapsToCorner()
        {
            var o = Build(new Vector2Int(0, 0));
            var p = Snap(o, 1.1f, 1.1f);
            AssertV(p.Position, 1, 1);
            Assert.AreEqual(SurfaceCornerKind.Outer, SpikeSurfaceMath.CornerKindAt(o.Loops[0], p.S));
        }

        [Test]
        public void Snap_RoundsToHalfUnit()
        {
            var o = SpikeSurfaceMath.BuildOutline(Row(0, 4, 0));
            AssertV(Snap(o, 1.3f, 1.4f).Position, 1.5f, 1);   // 1.3 → 1.5
            AssertV(Snap(o, 1.2f, 0.9f).Position, 1.0f, 1);   // 1.2 → 1.0
            AssertV(Snap(o, 2.74f, 2f).Position, 2.5f, 1);
        }

        [Test]
        public void Snap_PicksNearestLoop()
        {
            var o = Build(new Vector2Int(0, 0), new Vector2Int(5, 0));
            var near = Snap(o, 5.4f, 1.3f);
            AssertV(near.Position, 5.5f, 1);
            var far = Snap(o, 0.5f, 1.3f);
            AssertV(far.Position, 0.5f, 1);
            Assert.AreNotEqual(near.Loop, far.Loop);
        }

        [Test]
        public void Snap_InsideBlock_StillOnOutline()
        {
            var o = SpikeSurfaceMath.BuildOutline(Row(0, 4, 0));
            var p = Snap(o, 2.2f, 0.9f); // dolu hücrenin içi, üst yüze en yakın
            AssertV(p.Position, 2.0f, 1);
        }

        // ---- yol

        [Test]
        public void Trace_Forward_CollectsCornersWithKindsAndNormals()
        {
            var o = Step();
            var a = Snap(o, 0.4f, 1.3f);   // (0.5, 1) zeminin üstü
            var b = Snap(o, 5.5f, 3.2f);   // (5.5, 3) sütunun tepesi
            AssertV(a.Position, 0.5f, 1);
            AssertV(b.Position, 5.5f, 3);

            var path = SpikeSurfaceMath.Trace(o, a, b, true);
            var pts = path.Points;
            Assert.AreEqual(8, pts.Count);
            AssertV(pts[0].Position, 0.5f, 1);
            AssertV(pts[1].Position, 2, 1); Assert.AreEqual(SurfaceCornerKind.Inner, pts[1].Corner);
            AssertV(pts[2].Position, 2, 2); Assert.AreEqual(SurfaceCornerKind.Outer, pts[2].Corner);
            AssertV(pts[3].Position, 3, 2); Assert.AreEqual(SurfaceCornerKind.Outer, pts[3].Corner);
            AssertV(pts[4].Position, 3, 1); Assert.AreEqual(SurfaceCornerKind.Inner, pts[4].Corner);
            AssertV(pts[5].Position, 5, 1); Assert.AreEqual(SurfaceCornerKind.Inner, pts[5].Corner);
            AssertV(pts[6].Position, 5, 3); Assert.AreEqual(SurfaceCornerKind.Outer, pts[6].Corner);
            AssertV(pts[7].Position, 5.5f, 3);
            Assert.AreEqual(9f, path.Length, 1e-4f);
            Assert.AreEqual(9f, pts[7].Distance, 1e-4f);
            Assert.IsFalse(path.Closed);

            // Uçlarda dışarıdaki yarı normal sıfır; ilk kenar üst yüz → normal +y.
            AssertV(pts[0].NormalIn, 0, 0);
            AssertV(pts[0].NormalOut, 0, 1);
            AssertV(pts[7].NormalOut, 0, 0);
            AssertV(pts[7].NormalIn, 0, 1);
            // Dış köşe (2,2): gelen yüz basamağın sol yanı (-x), çıkan yüz tepe (+y).
            AssertV(pts[2].NormalIn, -1, 0);
            AssertV(pts[2].NormalOut, 0, 1);
        }

        [Test]
        public void Trace_Backward_GoesTheOtherWayAround()
        {
            var o = Step();
            var a = Snap(o, 0.4f, 1.3f);
            var b = Snap(o, 5.5f, 3.2f);
            var path = SpikeSurfaceMath.Trace(o, a, b, false);
            var pts = path.Points;
            Assert.AreEqual(20f - 9f, path.Length, 1e-4f);
            Assert.AreEqual(6, pts.Count);
            AssertV(pts[1].Position, 0, 1); Assert.AreEqual(SurfaceCornerKind.Outer, pts[1].Corner);
            AssertV(pts[2].Position, 0, 0);
            AssertV(pts[3].Position, 6, 0);
            AssertV(pts[4].Position, 6, 3);
            AssertV(pts[5].Position, 5.5f, 3);
            // Normal yine dışa (yürüyüş ters olsa da): ilk kenar üst yüz → +y.
            AssertV(pts[0].NormalOut, 0, 1);
            // Zemin sol kenarı: dışa -x.
            AssertV(pts[1].NormalOut, -1, 0);
            // Yönler tamamlayıcı
            var fwd = SpikeSurfaceMath.Trace(o, a, b, true);
            Assert.AreEqual(o.Loops[0].Length, fwd.Length + path.Length, 1e-4f);
        }

        [Test]
        public void Trace_WrapsAroundLoopStart()
        {
            var o = Build(new Vector2Int(0, 0));
            var a = Snap(o, -0.2f, 0.7f); // sol kenar, s = 0.5
            var b = Snap(o, 0.5f, 1.2f);  // üst kenar... (0.5,1) s=1.5
            var path = SpikeSurfaceMath.Trace(o, b, a, true); // üstten, sağ, alt, sola: baştan sarar
            Assert.AreEqual(3f, path.Length, 1e-4f);
            Assert.AreEqual(5, path.Points.Count);
            AssertV(path.Points[1].Position, 1, 1);
            AssertV(path.Points[2].Position, 1, 0);
            AssertV(path.Points[3].Position, 0, 0);
        }

        [Test]
        public void Trace_SamePoint_IsSinglePoint()
        {
            var o = Build(new Vector2Int(0, 0));
            var a = Snap(o, 0.5f, 1.2f);
            var path = SpikeSurfaceMath.Trace(o, a, a, true);
            Assert.AreEqual(1, path.Points.Count);
            Assert.AreEqual(0f, path.Length);
        }

        [Test]
        public void Trace_DifferentLoops_Throws()
        {
            var o = Build(new Vector2Int(0, 0), new Vector2Int(5, 0));
            var a = Snap(o, 0.5f, 1.2f);
            var b = Snap(o, 5.5f, 1.2f);
            Assert.Throws<System.ArgumentException>(() => SpikeSurfaceMath.Trace(o, a, b, true));
        }

        [Test]
        public void TraceClosed_FullLoop_ReturnsToStart()
        {
            var o = Build(new Vector2Int(0, 0));
            var a = Snap(o, 0.5f, 1.2f);
            foreach (var fwd in new[] { true, false })
            {
                var path = SpikeSurfaceMath.TraceClosed(o, a, fwd);
                Assert.IsTrue(path.Closed);
                Assert.AreEqual(4f, path.Length);
                Assert.AreEqual(6, path.Points.Count); // başlangıç + 4 köşe + başlangıç
                AssertV(path.Points[0].Position, 0.5f, 1);
                AssertV(path.Points[5].Position, 0.5f, 1);
                Assert.AreEqual(SurfaceEndKind.None, SpikeSurfaceMath.ClassifyEnd(path, true));
                // Kapalı yolda normaller her yerde dolu (sarma): ilk noktanın gelen normali de üst yüz.
                AssertV(path.Points[0].NormalIn, 0, 1);
                AssertV(path.Points[5].NormalOut, 0, 1);
            }
        }

        [Test]
        public void TraceClosed_StartingOnCorner_HasCornerAtBothEnds()
        {
            var o = Build(new Vector2Int(0, 0));
            var a = Snap(o, 1.1f, 1.1f);
            var path = SpikeSurfaceMath.TraceClosed(o, a, true);
            Assert.AreEqual(5, path.Points.Count);
            Assert.AreEqual(SurfaceCornerKind.Outer, path.Points[0].Corner);
            Assert.AreEqual(SurfaceCornerKind.Outer, path.Points[4].Corner);
        }

        // ---- uç sınıflaması

        [Test]
        public void ClassifyEnd_FaceMiddle()
        {
            var o = Step();
            var path = SpikeSurfaceMath.Trace(o, Snap(o, 0.5f, 1.2f), Snap(o, 1.5f, 1.2f), true);
            Assert.AreEqual(SurfaceEndKind.Face, SpikeSurfaceMath.ClassifyEnd(path, false));
            Assert.AreEqual(SurfaceEndKind.Face, SpikeSurfaceMath.ClassifyEnd(path, true));
        }

        [Test]
        public void ClassifyEnd_InnerCornerIsWall_OuterCornerIsOuter()
        {
            var o = Step();
            // (5,1) iç köşe → (5,3) dış köşe, yukarı doğru sütunun sol yüzü
            var path = SpikeSurfaceMath.Trace(o, Snap(o, 5f, 1f), Snap(o, 5f, 3f), true);
            Assert.AreEqual(SurfaceEndKind.Wall, SpikeSurfaceMath.ClassifyEnd(path, false));
            Assert.AreEqual(SurfaceEndKind.OuterCorner, SpikeSurfaceMath.ClassifyEnd(path, true));
            Assert.AreEqual(2f, path.Length, 1e-4f);
        }

        [Test]
        public void ClassifyEnd_SameCornerBothDirections()
        {
            var o = Step();
            var wall = Snap(o, 5f, 1f);
            var face = Snap(o, 4f, 1f);
            // Zeminin üst yüzü: (4,1) yüz ortası → (5,1) duvar; ters yönde (5,1) yolun başı olur.
            var fwd = SpikeSurfaceMath.Trace(o, face, wall, true);
            Assert.AreEqual(SurfaceEndKind.Face, SpikeSurfaceMath.ClassifyEnd(fwd, false));
            Assert.AreEqual(SurfaceEndKind.Wall, SpikeSurfaceMath.ClassifyEnd(fwd, true));
            var back = SpikeSurfaceMath.Trace(o, wall, face, false);
            Assert.AreEqual(SurfaceEndKind.Wall, SpikeSurfaceMath.ClassifyEnd(back, false));
            Assert.AreEqual(SurfaceEndKind.Face, SpikeSurfaceMath.ClassifyEnd(back, true));
        }
    }
}
