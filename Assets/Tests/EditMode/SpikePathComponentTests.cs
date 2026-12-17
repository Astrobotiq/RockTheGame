using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RockTheGame.Tests
{
    public class SpikePathComponentTests
    {
        private SpikePath sp;
        private SpikePathSettingsSO settings;

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<SpikePathSettingsSO>();
            settings.softKillFraction = 0.35f;
            settings.quartzKillFraction = 0.2f;
            sp = new GameObject("SpikePathTest").AddComponent<SpikePath>();
            sp.settings = settings;
            // Beklenen sayılar bu ölçülere göre; bileşenin varsayılanlarından bağımsız.
            sp.spikeHeight = 0.6f;
            sp.coreThickness = 0.24f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(sp.gameObject);
            if (_grid != null) Object.DestroyImmediate(_grid);
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void TwoRanges_TwoTriggerPolygonColliders()
        {
            // Her alt yol için bir trigger bant
            sp.visibleRanges = new List<Vector2> { new(0, 90), new(180, 270) };
            sp.Rebuild();

            var cols = sp.GetComponents<PolygonCollider2D>();
            Assert.That(cols.Length, Is.EqualTo(2));
            foreach (var c in cols)
            {
                Assert.That(c.isTrigger, Is.True);
                Assert.That(c.pathCount, Is.EqualTo(1));
                Assert.That(c.shapeCount, Is.GreaterThan(0));
            }
        }

        [Test]
        public void RangeCountShrinks_ExtraCollidersRemoved()
        {
            sp.visibleRanges = new List<Vector2> { new(0, 60), new(120, 180), new(240, 300) };
            sp.Rebuild();
            sp.visibleRanges = new List<Vector2> { new(0, 60) };
            sp.Rebuild();

            Assert.That(sp.GetComponents<PolygonCollider2D>().Length, Is.EqualTo(1));
        }

        [Test]
        public void TinyRange_StillKills_NoException()
        {
            // Uç kısaltması yok (SZ4): kısa yay da, uzunluğu bant kalınlığından az olsa bile öldürür.
            sp.radii = new Vector2(1f, 1f);
            sp.visibleRanges = new List<Vector2> { new(0, 10) };

            Assert.DoesNotThrow(() => sp.Rebuild());
            var cols = sp.GetComponents<PolygonCollider2D>();
            Assert.That(cols.Length, Is.EqualTo(1));
            Assert.That(cols[0].shapeCount, Is.GreaterThan(0));
        }

        [Test]
        public void NoValidRange_WithDeathZone_LeavesNoActiveKillArea()
        {
            // DeathZone son Collider2D'nin silinmesine izin vermez: eski öldürme alanı açık kalmamalı.
            sp.Rebuild();
            sp.gameObject.AddComponent<DeathZone>();
            sp.shape = SpikePathShape.Line;
            sp.lineLength = 4f;
            sp.visibleRanges = new List<Vector2> { new(5, 6) }; // çizgi dışında: alt yol kalmaz
            sp.Rebuild();
            Assert.That(sp.GetComponents<PolygonCollider2D>().Count(c => c.enabled), Is.EqualTo(0));

            sp.visibleRanges = new List<Vector2>();
            sp.Rebuild();
            Assert.That(sp.GetComponents<PolygonCollider2D>().Count(c => c.enabled), Is.EqualTo(1));
        }

        [Test]
        public void Mesh_HasUvChannels_AndCoversSpikes()
        {
            sp.Rebuild();
            var m = sp.GetComponent<MeshFilter>().sharedMesh;
            var uv = new List<Vector2>();
            m.GetUVs(0, uv);

            Assert.That(m.vertexCount, Is.GreaterThan(0));
            Assert.That(uv.Max(v => v.y), Is.GreaterThanOrEqualTo(.12f + .6f)); // dışa: gövde + diken boyu sığar
        }

        [Test]
        public void SmallRadius_ShortensInnerSpikes()
        {
            sp.radii = new Vector2(1f, 1f);
            sp.Rebuild();
            var uv = new List<Vector2>();
            sp.GetComponent<MeshFilter>().sharedMesh.GetUVs(0, uv);

            Assert.That(sp.InnerExtentClamped, Is.True);
            Assert.That(uv.Min(v => v.y), Is.GreaterThanOrEqualTo(-.9f - 1e-4f)); // 0.9 * yarıçap
            var band = sp.CurrentKillBand;
            Assert.That(band.y - band.x, Is.LessThan(.12f + .6f * .35f)); // iç kenar kısalan dikenle gelir
        }

        [Test]
        public void QuartzStyle_UsesQuartzKillFraction()
        {
            sp.style = SpikeStyle.Quartz;
            sp.Rebuild();

            Assert.That(sp.CurrentKillBand.y, Is.EqualTo(.12f + .6f * .2f).Within(1e-4f));
        }

        // ---------------------------------------------------------------- Duvar şekli

        private GameObject _grid;

        // Tilemap (10, 5) kaymasıyla durur; SpikePath orijinde. Hücre (x,y) yerelde (10+x, 5+y).
        private Tilemap MakeTilemap(IEnumerable<Vector2Int> cells)
        {
            _grid = new GameObject("GridTest", typeof(Grid));
            var tm = new GameObject("TilemapTest", typeof(Tilemap)).GetComponent<Tilemap>();
            tm.transform.SetParent(_grid.transform, false);
            tm.transform.position = new Vector3(10f, 5f, 0f);
            var tile = ScriptableObject.CreateInstance<Tile>();
            foreach (var c in cells) tm.SetTile(new Vector3Int(c.x, c.y, 0), tile);
            return tm;
        }

        private static IEnumerable<Vector2Int> TileRow(int x0, int x1) => Enumerable.Range(x0, x1 - x0 + 1).Select(x => new Vector2Int(x, 0));

        [Test]
        public void Surface_BuildsOpenSubPath_AtTilemapOffset_WithMeshEndingOnSurface()
        {
            sp.shape = SpikePathShape.Surface;
            sp.surfaceTilemap = MakeTilemap(TileRow(0, 5));
            sp.surfaceStart = new Vector2(10.5f, 6f);
            sp.surfaceEnd = new Vector2(14.5f, 6f);
            sp.direction = SpikeDirection.Inward; // Duvar'da yok sayılır
            sp.Rebuild();

            Assert.That(sp.SubPaths.Count, Is.EqualTo(1));
            Assert.That(sp.SubPaths[0].Length, Is.EqualTo(4f).Within(1e-3f));
            Assert.That(sp.SubPaths[0].StartEnd, Is.EqualTo(SurfaceEndKind.Face));
            Assert.That(sp.EffectiveDirection, Is.EqualTo(SpikeDirection.Outward));
            foreach (var s in sp.SubPaths[0].Samples) Assert.That(s.Position.y, Is.EqualTo(6f + .12f).Within(1e-4f));

            var bounds = sp.GetComponent<MeshFilter>().sharedMesh.bounds;
            Assert.That(bounds.min.y, Is.EqualTo(6f).Within(1e-4f), "mesh yüzeyde biter, karoya girmez");
            Assert.That(bounds.max.y, Is.GreaterThan(6f + .12f + .6f));
        }

        [Test]
        public void Surface_KillBand_IgnoresDirectionField_AndMakesTriggerCollider()
        {
            sp.shape = SpikePathShape.Surface;
            sp.surfaceTilemap = MakeTilemap(TileRow(0, 5));
            sp.surfaceStart = new Vector2(10.5f, 6f);
            sp.surfaceEnd = new Vector2(14.5f, 6f);
            sp.direction = SpikeDirection.Both;
            sp.Rebuild();

            Vector2 expected = SpikePathMath.KillBand(SpikeDirection.Outward, .24f, .6f, .35f);
            Assert.That(sp.CurrentKillBand, Is.EqualTo(expected).Using(Vector2ApproxComparer.Instance));
            var edge = sp.GetComponent<PolygonCollider2D>();
            Assert.That(edge, Is.Not.Null);
            Assert.That(edge.isTrigger, Is.True);
        }

        [Test]
        public void Surface_WithoutTilemap_OrWithoutLoop_BuildsNothing_NoException()
        {
            sp.shape = SpikePathShape.Surface;
            Assert.DoesNotThrow(() => sp.Rebuild());
            Assert.That(sp.SubPaths.Count, Is.EqualTo(0));

            sp.surfaceTilemap = MakeTilemap(TileRow(0, 2));
            sp.surfaceStart = sp.surfaceEnd = new Vector2(11f, 6f); // açık yol, aynı nokta
            Assert.DoesNotThrow(() => sp.Rebuild());
            Assert.That(sp.SubPaths.Count, Is.EqualTo(0));
        }

        [Test]
        public void Surface_ClosedLoop_AroundInnerCorner_StaysClean()
        {
            var cells = TileRow(0, 3).ToList();
            cells.Add(new Vector2Int(1, 1));
            sp.shape = SpikePathShape.Surface;
            sp.surfaceTilemap = MakeTilemap(cells);
            sp.surfaceStart = new Vector2(10.5f, 6f);
            sp.surfaceClosed = true;
            sp.surfaceForward = false;
            sp.Rebuild();

            Assert.That(sp.SubPaths.Count, Is.EqualTo(1));
            Assert.That(sp.SubPaths[0].Closed, Is.True);
            Assert.That(sp.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(0));
        }

        [Test]
        public void ExistingShapes_Unchanged_BySurfaceFields()
        {
            sp.shape = SpikePathShape.Arc;
            sp.surfaceTilemap = MakeTilemap(TileRow(0, 5));
            sp.direction = SpikeDirection.Inward;
            sp.Rebuild();

            Assert.That(sp.EffectiveDirection, Is.EqualTo(SpikeDirection.Inward));
            Assert.That(sp.SubPaths[0].StartEnd, Is.EqualTo(SurfaceEndKind.None));
        }

        private sealed class Vector2ApproxComparer : IEqualityComparer<Vector2>
        {
            public static readonly Vector2ApproxComparer Instance = new Vector2ApproxComparer();
            public bool Equals(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-8f;
            public int GetHashCode(Vector2 v) => 0;
        }
    }
}
