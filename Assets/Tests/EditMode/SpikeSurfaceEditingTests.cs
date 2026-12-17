using System.Collections.Generic;
using New_Scripts.Death;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Duvar editörünün saf kısmı (SZ6): tutamak yapışması, çıplak yüz cebi, yeniden oturma.</summary>
    public class SpikeSurfaceEditingTests
    {
        static List<Vector2Int> Row(int x0, int x1, int y)
        {
            var l = new List<Vector2Int>();
            for (int x = x0; x <= x1; x++) l.Add(new Vector2Int(x, y));
            return l;
        }

        /// <summary>Zemin (0..4, y=0): üst yüz y=1'de x 0..5, dolu sağda yürüyüş +x.</summary>
        static SurfaceOutline Ground() => SpikeSurfaceMath.BuildOutline(Row(0, 4, 0));

        static SurfacePoint Snap(SurfaceOutline o, float x, float y)
        {
            Assert.IsTrue(SpikeSurfaceMath.TrySnap(o, new Vector2(x, y), out var p));
            return p;
        }

        // ---- köşeye çekme

        [Test]
        public void TrySnap_CornerPull_PullsNearCornerToCorner()
        {
            var o = Ground();
            Assert.IsTrue(SpikeSurfaceMath.TrySnap(o, new Vector2(0.25f, 1.1f), out var pulled, 0.35f));
            Assert.AreEqual(0f, Vector2.Distance(pulled.Position, new Vector2(0f, 1f)), 1e-4f);

            // Çekme yokken 0.5 adıma yapışır.
            Assert.IsTrue(SpikeSurfaceMath.TrySnap(o, new Vector2(0.25f, 1.1f), out var plain));
            Assert.AreEqual(0f, Vector2.Distance(plain.Position, new Vector2(0.5f, 1f)), 1e-4f);
        }

        [Test]
        public void TrySnap_CornerPull_FarFromCornerKeepsHalfStep()
        {
            var o = Ground();
            Assert.IsTrue(SpikeSurfaceMath.TrySnap(o, new Vector2(2.3f, 1.2f), out var p, 0.35f));
            Assert.AreEqual(0f, Vector2.Distance(p.Position, new Vector2(2.5f, 1f)), 1e-4f);
        }

        [Test]
        public void TrySnap_OnlyLoop_StaysOnGivenLoop()
        {
            // İki ayrı ada: (0,0) ve (10,0). İkincisine yakın nokta, 0. döngüde aranırsa ilk adaya yapışır.
            var o = SpikeSurfaceMath.BuildOutline(new[] { new Vector2Int(0, 0), new Vector2Int(10, 0) });
            var near = Snap(o, 10.5f, 1.2f);
            int other = 1 - near.Loop;
            Assert.IsTrue(SpikeSurfaceMath.TrySnap(o, new Vector2(10.5f, 1.2f), out var forced, 0f, other));
            Assert.AreEqual(other, forced.Loop);
            Assert.Less(forced.Position.x, 2f);
        }

        // ---- çıplak yüz

        [Test]
        public void DistanceToNextCorner_MeasuresAlongFace()
        {
            var o = Ground();
            var loop = o.Loops[0];
            var p = Snap(o, 2.5f, 1f);
            Assert.AreEqual(2.5f, SpikeSurfaceMath.DistanceToNextCorner(loop, p.S, true), 1e-4f);   // +x: x=5 köşesine
            Assert.AreEqual(2.5f, SpikeSurfaceMath.DistanceToNextCorner(loop, p.S, false), 1e-4f);  // -x: x=0 köşesine
            var q = Snap(o, 4.5f, 1f);
            Assert.AreEqual(0.5f, SpikeSurfaceMath.DistanceToNextCorner(loop, q.S, true), 1e-4f);
        }

        [Test]
        public void DistanceToNextCorner_OnCorner_IsZero()
        {
            var o = Ground();
            var corner = Snap(o, 5f, 1f);
            Assert.AreEqual(0f, SpikeSurfaceMath.DistanceToNextCorner(o.Loops[0], corner.S, true), 1e-4f);
            Assert.AreEqual(0f, SpikeSurfaceMath.DistanceToNextCorner(o.Loops[0], corner.S, false), 1e-4f);
        }

        [Test]
        public void IsPocket_OnlyBetweenZeroAndOne()
        {
            Assert.IsFalse(SpikeSurfaceMath.IsPocket(0f));
            Assert.IsTrue(SpikeSurfaceMath.IsPocket(0.5f));
            Assert.IsFalse(SpikeSurfaceMath.IsPocket(1f));
            Assert.IsFalse(SpikeSurfaceMath.IsPocket(2.5f));
        }

        [Test]
        public void Pocket_AtPathEnd_FollowsWalkingDirection()
        {
            // Üst yüzde x=1 → x=4.5: yürüyüş +x, bitişten sonra 0.5 çıplak yüz (cep); başlangıçtan önce 1 (cep değil).
            var o = Ground();
            var loop = o.Loops[0];
            var from = Snap(o, 1f, 1f);
            var to = Snap(o, 4.5f, 1f);
            Assert.IsTrue(SpikeSurfaceMath.IsPocket(SpikeSurfaceMath.DistanceToNextCorner(loop, to.S, true)));
            Assert.IsFalse(SpikeSurfaceMath.IsPocket(SpikeSurfaceMath.DistanceToNextCorner(loop, from.S, false)));
        }

        // ---- yeniden oturma

        [Test]
        public void TryResit_SnapsBothEndsToCurrentOutline()
        {
            var o = Ground();
            Assert.IsTrue(SpikeSurfaceMath.TryResit(o, new Vector2(1.2f, 1f), new Vector2(3.9f, 1.1f), false, 0.75f,
                out var from, out var to, out var error), error);
            Assert.AreEqual(0f, Vector2.Distance(from.Position, new Vector2(1f, 1f)), 1e-4f);
            Assert.AreEqual(0f, Vector2.Distance(to.Position, new Vector2(4f, 1f)), 1e-4f);
            Assert.AreEqual(from.Loop, to.Loop);
        }

        [Test]
        public void TryResit_TileRemoved_FarEndFailsWithMessage()
        {
            // Bitiş x=4..5 karosunda idi; karo silindi: yüz x=4'te biter, bitiş (4.5, 1) 0.5 yakında kalır ve yapışır.
            var cells = Row(0, 3, 0);
            var o = SpikeSurfaceMath.BuildOutline(cells);
            Assert.IsTrue(SpikeSurfaceMath.TryResit(o, new Vector2(1f, 1f), new Vector2(4.5f, 1f), false, 0.75f, out _, out var to, out _));
            Assert.AreEqual(0f, Vector2.Distance(to.Position, new Vector2(4f, 1f)), 1e-4f);

            // Bütün zemin silinip uzağa taşındıysa (>0.75) yapışamaz ve neden döner.
            var moved = SpikeSurfaceMath.BuildOutline(Row(0, 3, -5));
            Assert.IsFalse(SpikeSurfaceMath.TryResit(moved, new Vector2(1f, 1f), new Vector2(3f, 1f), false, 0.75f, out _, out _, out string error));
            StringAssert.Contains("uzakta", error);
        }

        [Test]
        public void TryResit_EmptyTilemap_Fails()
        {
            var o = SpikeSurfaceMath.BuildOutline(new Vector2Int[0]);
            Assert.IsFalse(SpikeSurfaceMath.TryResit(o, Vector2.zero, Vector2.one, false, 0.75f, out _, out _, out string error));
            StringAssert.Contains("boş", error);
        }

        [Test]
        public void TryResit_EndsOnDifferentIslands_Fails()
        {
            var o = SpikeSurfaceMath.BuildOutline(new[] { new Vector2Int(0, 0), new Vector2Int(10, 0) });
            Assert.IsFalse(SpikeSurfaceMath.TryResit(o, new Vector2(0.5f, 1f), new Vector2(10.5f, 1f), false, 0.75f, out _, out _, out string error));
            StringAssert.Contains("aynı dış hatta", error);
        }

        [Test]
        public void TryResit_Closed_IgnoresEnd()
        {
            var o = Ground();
            Assert.IsTrue(SpikeSurfaceMath.TryResit(o, new Vector2(2f, 1f), new Vector2(999f, 999f), true, 0.75f, out var from, out _, out _));
            Assert.AreEqual(0f, Vector2.Distance(from.Position, new Vector2(2f, 1f)), 1e-4f);
        }
    }
}
