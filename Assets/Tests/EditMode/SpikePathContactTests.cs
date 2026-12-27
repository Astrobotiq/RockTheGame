using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RockTheGame.Tests
{
    /// <summary>Yönlü diken: dokunulan yüzlerin yönü ve bant geometrisiyle uyum (tasarım §5, §7).</summary>
    public class SpikePathContactTests
    {
        private SpikePath sp;
        private SpikePathSettingsSO settings;
        private GameObject _grid;
        private readonly List<Vector2> _facings = new List<Vector2>();

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<SpikePathSettingsSO>();
            settings.softKillFraction = 0.35f;
            sp = new GameObject("SpikeContactTest").AddComponent<SpikePath>();
            sp.settings = settings;
            sp.spikeHeight = 0.6f;
            sp.coreThickness = 0.24f;
            sp.direction = SpikeDirection.Outward;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(sp.gameObject);
            if (_grid != null) Object.DestroyImmediate(_grid);
            Object.DestroyImmediate(settings);
        }

        private List<Vector2> Touch(float x, float y, float size = 0.5f)
        {
            sp.TryGetContact(new Bounds(new Vector3(x, y), new Vector3(size, size, 1f)), _facings, out _);
            return _facings;
        }

        private static void AssertFacings(List<Vector2> actual, params Vector2[] expected)
        {
            string got = string.Join(" ", actual.Select(v => v.ToString("F3")));
            Assert.That(actual.Count, Is.EqualTo(expected.Length), got);
            foreach (Vector2 e in expected)
                Assert.That(actual.Any(a => Vector2.Angle(a, e) < 4f), Is.True, $"{e} yok: {got}");
        }

        private void Line()
        {
            sp.shape = SpikePathShape.Line;
            sp.lineLength = 6f;
            sp.Rebuild();
        }

        // Tilemap (10, 5) kaymasıyla: hücre (x,y) yerelde (10+x, 5+y).
        private void Surface(Vector2 start, Vector2 end, bool closed, params Vector2Int[] cells)
        {
            _grid = new GameObject("GridTest", typeof(Grid));
            var tm = new GameObject("TilemapTest", typeof(Tilemap)).GetComponent<Tilemap>();
            tm.transform.SetParent(_grid.transform, false);
            tm.transform.position = new Vector3(10f, 5f, 0f);
            var tile = ScriptableObject.CreateInstance<Tile>();
            foreach (var c in cells) tm.SetTile(new Vector3Int(c.x, c.y, 0), tile);
            sp.shape = SpikePathShape.Surface;
            sp.surfaceTilemap = tm;
            sp.surfaceStart = start;
            sp.surfaceEnd = end;
            sp.surfaceClosed = closed;
            sp.Rebuild();
            Assert.That(sp.SubPaths.Count, Is.EqualTo(1));
        }

        private static Vector2Int C(int x, int y) => new Vector2Int(x, y);
        private static Vector2Int[] Step() => new[] { C(0, 0), C(1, 0), C(2, 0), C(3, 0), C(1, 1) };

        [Test]
        public void Line_FacesNormal_FromBothSides_InwardReverses()
        {
            Line();
            AssertFacings(Touch(0f, 0.4f), Vector2.up);
            AssertFacings(Touch(0f, -0.3f), Vector2.up);
            AssertFacings(Touch(0f, 2f));

            sp.direction = SpikeDirection.Inward;
            sp.Rebuild();
            AssertFacings(Touch(0f, -0.4f), Vector2.down);
        }

        [Test]
        public void IsDirectional_NotForBoth_OrAlwaysKills()
        {
            sp.shape = SpikePathShape.Line;
            Assert.That(sp.IsDirectional, Is.True);
            sp.alwaysKills = true;
            Assert.That(sp.IsDirectional, Is.False);
            sp.alwaysKills = false;
            sp.direction = SpikeDirection.Both;
            Assert.That(sp.IsDirectional, Is.False);
            sp.shape = SpikePathShape.Surface; // Duvar'da yön alanı yok sayılır
            Assert.That(sp.IsDirectional, Is.True);
        }

        [Test]
        public void Arc_FacesRadially_InwardTowardCenter()
        {
            sp.radii = new Vector2(3f, 3f);
            sp.Rebuild();
            Vector2 diagonal = new Vector2(1f, 1f).normalized;
            AssertFacings(Touch(diagonal.x * 3.3f, diagonal.y * 3.3f, 0.2f), diagonal);

            sp.direction = SpikeDirection.Inward;
            sp.Rebuild();
            AssertFacings(Touch(diagonal.x * 2.7f, diagonal.y * 2.7f, 0.2f), -diagonal);
        }

        [Test]
        public void RotatedObject_FacingRotatesWithIt()
        {
            Line();
            sp.transform.SetPositionAndRotation(new Vector3(4f, 2f), Quaternion.Euler(0f, 0f, 90f));
            AssertFacings(Touch(3.6f, 3f), Vector2.left);
            AssertFacings(Touch(4f, 7f));
        }

        [Test]
        public void NoStepStartPose_ContactMovementUnknown_ButFacingsFilled()
        {
            Line();
            bool known = sp.TryGetContact(new Bounds(new Vector3(0f, 0.4f), Vector3.one * 0.5f), _facings, out Vector2 step);
            Assert.That(known, Is.False);
            Assert.That(step, Is.EqualTo(Vector2.zero));
            AssertFacings(_facings, Vector2.up);
        }

        [Test]
        public void HazardStep_FollowsMoveAndRotation_JumpIsUnknown()
        {
            Matrix4x4 before = Matrix4x4.identity;
            var moved = Matrix4x4.Translate(new Vector3(0.1f, -0.2f));
            Assert.That(SpikePath.TryHazardStep(before, moved, new Vector2(2f, 0f), out Vector2 step), Is.True);
            Assert.That(Vector2.Distance(step, new Vector2(0.1f, -0.2f)), Is.LessThan(1e-5f));

            var turned = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 10f));
            Assert.That(SpikePath.TryHazardStep(before, turned, new Vector2(2f, 0f), out step), Is.True);
            Assert.That(step.y, Is.EqualTo(2f * Mathf.Sin(10f * Mathf.Deg2Rad)).Within(1e-4f));

            var jumped = Matrix4x4.Translate(new Vector3(2.1f, 0f));
            Assert.That(SpikePath.TryHazardStep(before, jumped, Vector2.zero, out step), Is.False);
            Assert.That(step, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Surface_OuterCornerFan_SingleDiagonalFacing()
        {
            Surface(new Vector2(10.5f, 6f), new Vector2(16f, 5.3f), false,
                C(0, 0), C(1, 0), C(2, 0), C(3, 0), C(4, 0), C(5, 0));
            AssertFacings(Touch(16.25f, 6.25f, 0.3f), new Vector2(1f, 1f).normalized);
            AssertFacings(Touch(13f, 6.3f), Vector2.up);
        }

        [Test]
        public void Surface_InnerCorner_BothFaces()
        {
            Surface(new Vector2(10.1f, 6f), new Vector2(11.5f, 7f), false, Step());
            AssertFacings(Touch(10.75f, 6.25f), Vector2.up, Vector2.left);
            AssertFacings(Touch(10.3f, 6.25f, 0.3f), Vector2.up);
            AssertFacings(Touch(10.75f, 6.7f, 0.3f), Vector2.left);
        }

        [Test]
        public void Surface_WallEnd_IsNotACorner()
        {
            Surface(new Vector2(10.1f, 6f), new Vector2(11f, 6f), false, Step());
            Assert.That(sp.SubPaths[0].StartEnd == SurfaceEndKind.Wall || sp.SubPaths[0].EndEnd == SurfaceEndKind.Wall, Is.True);
            AssertFacings(Touch(10.75f, 6.25f), Vector2.up);
        }

        [Test]
        public void Surface_ClosedLoop_SeamGivesOneFacing_CornersGiveTwo()
        {
            Surface(new Vector2(10.5f, 6f), Vector2.zero, true, Step());
            AssertFacings(Touch(10.45f, 6.3f, 0.15f), Vector2.up); // dikişin üstünde; bloğun yüz bandı 10.55'te başlar
            AssertFacings(Touch(10.75f, 6.25f), Vector2.up, Vector2.left);
            AssertFacings(Touch(12.25f, 6.25f), Vector2.up, Vector2.right);
        }

        [Test]
        public void Surface_ClosedLoop_SingleInnerCorner_BothFaces()
        {
            Surface(new Vector2(11.5f, 6f), Vector2.zero, true, C(0, 0), C(1, 0), C(0, 1));
            AssertFacings(Touch(11.25f, 6.25f), Vector2.up, Vector2.right);
            AssertFacings(Touch(11.53f, 6.3f, 0.15f), Vector2.up); // dikişin üstünde; bloğun yüz bandı 11.45'te biter
            AssertFacings(Touch(10.5f, 4.7f, 0.3f), Vector2.down);
        }

        // ---------------------------------------------------------------- Collider ile uyum

        private static bool BoxHitsPolygon(PolygonCollider2D poly, Vector2 center, float half)
        {
            var min = center - Vector2.one * half;
            var max = center + Vector2.one * half;
            bool inside = false;
            for (int p = 0; p < poly.pathCount; p++)
            {
                Vector2[] path = poly.GetPath(p);
                for (int i = 0, j = path.Length - 1; i < path.Length; j = i++)
                {
                    Vector2 a = poly.transform.TransformPoint(path[i]);
                    Vector2 b = poly.transform.TransformPoint(path[j]);
                    if (SegmentHitsBox(a, b, min, max)) return true;
                    if (a.y > center.y != b.y > center.y && center.x < (b.x - a.x) * (center.y - a.y) / (b.y - a.y) + a.x)
                        inside = !inside;
                }
            }

            return inside;
        }

        // Liang-Barsky.
        private static bool SegmentHitsBox(Vector2 a, Vector2 b, Vector2 min, Vector2 max)
        {
            float t0 = 0f, t1 = 1f;
            Vector2 d = b - a;
            for (int axis = 0; axis < 2; axis++)
            {
                if (Mathf.Abs(d[axis]) < 1e-9f)
                {
                    if (a[axis] < min[axis] || a[axis] > max[axis]) return false;
                    continue;
                }

                float near = (min[axis] - a[axis]) / d[axis], far = (max[axis] - a[axis]) / d[axis];
                t0 = Mathf.Max(t0, Mathf.Min(near, far));
                t1 = Mathf.Min(t1, Mathf.Max(near, far));
            }

            return t0 <= t1;
        }

        // Alanı kutu örnekleriyle tarar: poligona belirgin giren temas verir, belirgin uzak olan vermez.
        private void AssertMatchesCollider()
        {
            var polys = sp.GetComponents<PolygonCollider2D>().Where(c => c.enabled).ToArray();
            Assert.That(polys, Is.Not.Empty);
            var world = polys.SelectMany(c => Enumerable.Range(0, c.pathCount).SelectMany(i => c.GetPath(i))
                .Select(v => (Vector2)c.transform.TransformPoint(v))).ToList();
            var bounds = new Bounds(world[0], Vector3.zero);
            foreach (var v in world) bounds.Encapsulate(v);

            const float half = 0.15f, step = 0.11f;
            int hits = 0, misses = 0;
            for (float x = bounds.min.x - 0.5f; x <= bounds.max.x + 0.5f; x += step)
            for (float y = bounds.min.y - 0.5f; y <= bounds.max.y + 0.5f; y += step)
            {
                var center = new Vector2(x, y);
                bool touched = Touch(x, y, half * 2f).Count > 0;
                if (polys.Any(p => BoxHitsPolygon(p, center, half - 0.01f)))
                {
                    hits++;
                    Assert.That(touched, Is.True, $"poligonda var, temas yok: {center:F3}");
                }
                else if (!polys.Any(p => BoxHitsPolygon(p, center, half + 0.05f)))
                {
                    misses++;
                    Assert.That(touched, Is.False, $"poligonda yok, temas var: {center:F3}");
                }
            }

            Assert.That(hits, Is.GreaterThan(0));
            Assert.That(misses, Is.GreaterThan(0));
        }

        [Test]
        public void Matches_Collider_TaperedLine() { Line(); AssertMatchesCollider(); }

        [Test]
        public void Matches_Collider_InwardArcs()
        {
            sp.direction = SpikeDirection.Inward;
            sp.visibleRanges = new List<Vector2> { new(0, 120), new(180, 300) };
            sp.Rebuild();
            AssertMatchesCollider();
        }

        [Test]
        public void Matches_Collider_RotatedBox()
        {
            sp.shape = SpikePathShape.RoundedBox;
            sp.Rebuild();
            sp.transform.SetPositionAndRotation(new Vector3(4f, 2f), Quaternion.Euler(0f, 0f, 30f));
            AssertMatchesCollider();
        }

        [Test]
        public void Matches_Collider_SurfaceCorners()
        {
            Surface(new Vector2(10.1f, 6f), new Vector2(14f, 5.3f), false, Step());
            AssertMatchesCollider();
        }

        [Test]
        public void Matches_Collider_SurfaceClosed()
        {
            Surface(new Vector2(10.5f, 6f), Vector2.zero, true, Step());
            AssertMatchesCollider();
        }
    }
}
