using System.Collections.Generic;
using System.Linq;
using New_Scripts.Editor;
using NUnit.Framework;
using UnityEngine;
using static New_Scripts.Editor.RoomAuditRules;

namespace RockTheGame.Tests
{
    /// <summary>"Diken ucu yanında küçük güvenli alan" kuralının saf kısmı (ızgara → bileşen → uyarı).</summary>
    public class SpikePocketRulesTests
    {
        private const int Nx = 40, Ny = 10;
        private const float Step = 0.1f;

        private PocketCell[] _cells;
        private bool[] _scan;

        [SetUp]
        public void SetUp()
        {
            // Her konum serbest (açık alan); kapalı niş testi kendi duvarlarını kurar.
            _cells = Enumerable.Repeat(new PocketCell { Free = true }, Nx * Ny).ToArray();
            _scan = Enumerable.Repeat(true, Nx * Ny).ToArray();
        }

        private void Floor(int fromX, int toX, int y, bool near)
        {
            for (int x = fromX; x <= toX; x++)
            {
                _cells[x + y * Nx].Floor = true;
                _cells[x + y * Nx].NearBand = near;
            }
        }

        private List<Pocket> Find() => FindPockets(_cells, _scan, Nx, Ny, Vector2.zero, Step);

        [Test]
        public void ShortFloorNearBandWarns()
        {
            Floor(10, 20, 3, true);
            var pockets = Find();
            Assert.AreEqual(1, pockets.Count);
            Assert.AreEqual(1f, pockets[0].Extent, 1e-4f);
            Assert.IsTrue(pockets[0].IsWarning);
        }

        [Test]
        public void ExtentIsSpanOfBoxCentres_SingleCellIsZero()
        {
            Floor(5, 5, 2, true);
            Assert.AreEqual(0f, Find()[0].Extent, 1e-6f);
        }

        [Test]
        public void TwoTilesOrLongerIsNotAWarning()
        {
            Floor(5, 25, 3, true);
            var p = Find()[0];
            Assert.AreEqual(2f, p.Extent, 1e-4f);
            Assert.IsFalse(p.IsWarning, "2 karo ve üstü uyarı değil");
        }

        [Test]
        public void ShortFloorFarFromBandIsNotAWarning()
        {
            Floor(10, 14, 3, false);
            Assert.IsFalse(Find()[0].IsWarning);
        }

        [Test]
        public void ComponentTouchingScanBorderIsLongNotWarning()
        {
            Floor(0, 8, 3, true); // tarama bölgesinin kenarından devam ediyor
            // Hücre 0'ın solu bölge dışı.
            var p = Find()[0];
            Assert.IsTrue(p.TouchesBorder);
            Assert.IsFalse(p.IsWarning);
        }

        [Test]
        public void UnscannedNeighbourCountsAsBorder()
        {
            Floor(10, 14, 3, true);
            _scan[15 + 3 * Nx] = false;
            Assert.IsTrue(Find()[0].TouchesBorder);
        }

        [Test]
        public void SeparatedRunsAreSeparatePockets()
        {
            Floor(2, 6, 3, true);
            Floor(12, 16, 3, true);
            Assert.AreEqual(2, Find().Count);
        }

        [Test]
        public void DiagonalCellsConnect()
        {
            _cells[10 + 3 * Nx].Floor = true;
            _cells[11 + 4 * Nx].Floor = true;
            Assert.AreEqual(1, Find().Count);
        }

        [Test]
        public void KindsAreSeparate_WallExtentIsVertical()
        {
            for (int y = 2; y <= 6; y++)
            {
                _cells[10 + y * Nx].WallLeft = true;
                _cells[10 + y * Nx].WallRight = true;
                _cells[10 + y * Nx].NearBand = true;
            }
            var pockets = Find();
            Assert.AreEqual(2, pockets.Count);
            Assert.That(pockets.Select(p => p.Kind), Is.EquivalentTo(new[] { PocketKind.WallLeft, PocketKind.WallRight }));
            Assert.AreEqual(0.4f, pockets[0].Extent, 1e-4f);
            Assert.IsTrue(pockets.All(p => p.IsWarning));
        }

        [Test]
        public void NearBandIfAnyCellIsNear()
        {
            Floor(10, 14, 3, false);
            _cells[12 + 3 * Nx].NearBand = true;
            Assert.IsTrue(Find()[0].IsWarning);
        }

        [Test]
        public void MessageHasPathKindPositionAndLength()
        {
            Floor(10, 14, 3, true);
            string msg = PocketMessage("SpikePath (2)", GroupWarnings(Find())[0]);
            StringAssert.Contains("SpikePath (2)", msg);
            StringAssert.Contains("basılabilir yer", msg);
            StringAssert.Contains("uzunluk 0", msg);
        }

        [Test]
        public void TangentPocketIsNotAWarning_SingleOrDoubleGridCell()
        {
            Floor(10, 10, 3, true);
            Floor(20, 21, 3, true); // 0.1 uzanım
            Assert.IsFalse(Find().Any(p => p.IsWarning));
            Floor(30, 32, 3, true); // 0.2: sınırdaki gerçek alan sayılır
            Assert.IsTrue(Find().Any(p => p.IsWarning && p.Min.x > 2.9f));
        }

        [Test]
        public void SqueezedCellIsNotTangent()
        {
            // 1 birimlik oyuğa tam oturan konum: zemin ve iki duvara birden değer.
            _cells[10 + 3 * Nx] = new PocketCell { Free = true, Floor = true, WallLeft = true, WallRight = true, NearBand = true };
            Assert.IsTrue(Find().All(p => p.IsWarning));
        }

        [Test]
        public void ClosedNicheIsNotAWarning()
        {
            // 5-7 × 3-5 serbest kutu, çevresi dolu: açık alana bağlı değil.
            for (int i = 0; i < _cells.Length; i++) _cells[i].Free = false;
            for (int y = 3; y <= 5; y++)
            for (int x = 5; x <= 7; x++) _cells[x + y * Nx].Free = true;
            Floor(5, 7, 3, true);
            Assert.IsFalse(Find()[0].Reachable);
            Assert.IsFalse(Find()[0].IsWarning);
        }

        [Test]
        public void NicheConnectedToScanBorderIsReachable()
        {
            for (int i = 0; i < _cells.Length; i++) _cells[i].Free = false;
            for (int x = 0; x <= 7; x++) _cells[x + 3 * Nx].Free = true; // koridor tarama kenarına çıkar
            Floor(3, 7, 3, true);
            Assert.IsTrue(Find()[0].Reachable);
        }

        [Test]
        public void FragmentsOnSameFaceBecomeOneLine()
        {
            for (int y = 2; y <= 4; y++) { _cells[10 + y * Nx].WallLeft = true; _cells[10 + y * Nx].NearBand = true; }
            for (int y = 6; y <= 8; y++) { _cells[10 + y * Nx].WallLeft = true; _cells[10 + y * Nx].NearBand = true; }
            var groups = GroupWarnings(Find());
            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual(2, groups[0].Fragments);
            Assert.AreEqual(0.6f, groups[0].Extent, 1e-4f);
        }

        [Test]
        public void FarApartOrDifferentFacesStaySeparateLines()
        {
            Floor(2, 4, 1, true);
            Floor(30, 32, 1, true);  // aynı yüz ama 2.5 birim ötede
            Floor(2, 4, 6, true);    // başka yüz
            Assert.AreEqual(3, GroupWarnings(Find()).Count);
        }
    }
}
