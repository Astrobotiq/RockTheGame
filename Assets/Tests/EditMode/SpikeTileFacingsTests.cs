using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RockTheGame.Tests
{
    /// <summary>Karo dikenlerin yönü (tasarım §5, §7): gerçek karo asset'leri ve RoomNew'daki liste.</summary>
    public class SpikeTileFacingsTests
    {
        private const string RoomPath = "Assets/Prefab/New/Room/RoomNew.prefab";
        private static readonly Vector2 At = new Vector2(9000f, 9000f);

        private readonly List<Vector2> _facings = new List<Vector2>();
        private GameObject _grid;
        private Tilemap _tilemap;
        private SpikeTileFacings _spikes;

        [SetUp]
        public void SetUp()
        {
            _grid = new GameObject("SpikeTileTest", typeof(Grid));
            _grid.transform.position = At;
            var go = new GameObject("Spike", typeof(Tilemap), typeof(TilemapCollider2D));
            go.transform.SetParent(_grid.transform, false);
            _tilemap = go.GetComponent<Tilemap>();
            _spikes = go.AddComponent<SpikeTileFacings>();
            var room = AssetDatabase.LoadAssetAtPath<GameObject>(RoomPath);
            _spikes.tileFacings.AddRange(room.GetComponentInChildren<SpikeTileFacings>(true).tileFacings);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_grid);

        private static TileBase Tile(string path) => AssetDatabase.LoadAssetAtPath<TileBase>(path);
        private static TileBase Spike(string name) => Tile($"Assets/Tiles/Spike/{name}.asset");
        private static TileBase Ground => Tile("Assets/GymGround.asset");

        private void Paint(int x, int y, TileBase tile)
        {
            Assert.IsNotNull(tile);
            _tilemap.SetTile(new Vector3Int(x, y, 0), tile);
        }

        /// <summary>Kutu Grid'e göre (min, max) verilir.</summary>
        private List<Vector2> Touch(float minX, float minY, float maxX, float maxY)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(At.x + minX, At.y + minY, -0.5f), new Vector3(At.x + maxX, At.y + maxY, 0.5f));
            Assert.IsTrue(_spikes.TryGetContact(bounds, _facings, out Vector2 step));
            Assert.AreEqual(Vector2.zero, step);
            return _facings;
        }

        private static void AssertFacings(List<Vector2> actual, params Vector2[] expected)
        {
            string got = string.Join(" ", actual.Select(v => v.ToString("F3")));
            Assert.That(actual.Count, Is.EqualTo(expected.Length), got);
            foreach (Vector2 e in expected)
                Assert.That(actual.Any(a => Vector2.Angle(a, e) < 1f), Is.True, $"{e} yok: {got}");
        }

        [Test]
        public void RoomList_HasFourSpikeTiles()
        {
            Assert.IsTrue(_spikes.IsDirectional);
            Assert.AreEqual(4, _spikes.tileFacings.Count);
        }

        [TestCase("Idle", 0f, 1f)]
        [TestCase("down-Idle", 0f, -1f)]
        [TestCase("left-Idle", -1f, 0f)]
        [TestCase("right-Idle", 1f, 0f)]
        public void EachTile_FacesItsDirection(string name, float x, float y)
        {
            Paint(0, 0, Spike(name));

            AssertFacings(Touch(0.25f, 0.25f, 0.75f, 0.75f), new Vector2(x, y));
        }

        [Test]
        public void TilemapRotation_RotatesFacing()
        {
            Paint(0, 0, Spike("Idle"));
            _grid.transform.rotation = Quaternion.Euler(0f, 0f, 90f);

            // Dönünce hücre (0,0) Grid'in solunda, dikenler x = -0.37..0.
            AssertFacings(Touch(-0.75f, 0.25f, -0.25f, 0.75f), Vector2.left);
        }

        [Test]
        public void TwoFacings_BothReported_SameFacingOnce()
        {
            Paint(0, 0, Spike("Idle"));
            Paint(1, 0, Spike("Idle"));
            Paint(2, 0, Spike("left-Idle"));

            AssertFacings(Touch(0.5f, 0.2f, 2.8f, 0.8f), Vector2.up, Vector2.left);
        }

        [Test]
        public void UnlistedTile_Empty_AloneOrWithSpike()
        {
            Paint(0, 0, Ground);
            AssertFacings(Touch(0.25f, 0.25f, 0.75f, 0.75f));

            Paint(1, 0, Spike("Idle"));
            AssertFacings(Touch(0.75f, 0.2f, 1.5f, 0.8f));
        }

        [Test]
        public void ExactSpikeContact_IgnoresGroundWithinSlack()
        {
            Paint(0, 0, Spike("Idle"));
            Paint(1, 0, Ground);

            AssertFacings(Touch(0.4f, 0.2f, 0.99f, 0.8f), Vector2.up);
        }

        [Test]
        public void SlackContact_SpikeCounts_UntouchedGroundDoesNotClear()
        {
            // Diken ucu y = 0.375, zemin x = 1: kutu ikisine de 0.01-0.02 uzakta.
            Paint(0, 0, Spike("Idle"));
            Paint(1, 0, Ground);

            AssertFacings(Touch(0.4f, 0.39f, 0.99f, 1.39f), Vector2.up);
        }

        [Test]
        public void NoContact_Empty()
        {
            Paint(0, 0, Spike("Idle"));
            Paint(1, 0, Ground);

            AssertFacings(Touch(0.2f, 0.5f, 0.9f, 1.5f));
        }

        [TestCase("Idle")]
        [TestCase("down-Idle")]
        [TestCase("left-Idle")]
        [TestCase("right-Idle")]
        public void Contact_AgreesWithTilePhysicsShape(string name)
        {
            const float size = 0.06f, margin = 0.05f, grid = 0.05f;
            Paint(0, 0, Spike(name));
            var collider = _tilemap.GetComponent<TilemapCollider2D>();
            collider.ProcessTilemapChanges();
            Physics2D.SyncTransforms();

            int inside = 0, outside = 0;
            for (float x = -0.2f; x < 1.2f; x += grid)
                for (float y = -0.2f; y < 1.2f; y += grid)
                {
                    var center = At + new Vector2(x, y);
                    bool touches = Physics2D.OverlapBoxAll(center, Vector2.one * size, 0f).Contains(collider);
                    bool near = Physics2D.OverlapBoxAll(center, Vector2.one * (size + margin * 2f), 0f).Contains(collider);
                    bool found = Touch(x - size / 2f, y - size / 2f, x + size / 2f, y + size / 2f).Count > 0;
                    if (touches)
                    {
                        inside++;
                        Assert.IsTrue(found, $"Şekle değiyor, yön yok: {x:F2},{y:F2}");
                    }
                    else if (!near)
                    {
                        outside++;
                        Assert.IsFalse(found, $"Şekilden uzakta yön var: {x:F2},{y:F2}");
                    }
                }

            Assert.Greater(inside, 10);
            Assert.Greater(outside, 10);
        }
    }
}
