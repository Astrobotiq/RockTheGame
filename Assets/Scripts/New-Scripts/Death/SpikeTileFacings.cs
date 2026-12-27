using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace New_Scripts.Death
{
    /// <summary>
    /// Karo dikenlerin baktığı yönler (yönlü diken tasarımı §3, §5). <see cref="CompositeCollider2D"/> hangi karoya
    /// dokunulduğunu söylemediği için oyuncu kutusunun altındaki karoların fizik şekilleri ayrıca sınanır.
    /// Listede olmayan karo (zemin karosu gibi) her temasta öldürür.
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public class SpikeTileFacings : MonoBehaviour, IDirectionalHazard
    {
        // Fizik motoru teması geometriden bu kadar önce bildirebilir; kesin kesişim yoksa kutu bu payla genişletilir.
        private const float ContactSlack = 0.03f;

        [Serializable]
        public struct TileFacing
        {
            public TileBase tile;
            [Tooltip("Dikenin ucunun baktığı yön, Tilemap yerel uzayında.")]
            public Vector2 facing;
        }

        public List<TileFacing> tileFacings = new List<TileFacing>();

        // Sprite fizik şekilleri (birim, pivota göre); tetikleyicide yalnız ilk görülen sprite için bellek ayrılır.
        private readonly Dictionary<Sprite, Vector2[][]> _shapes = new Dictionary<Sprite, Vector2[][]>();
        private readonly Vector2[] _box = new Vector2[4];
        private Vector2[][] _gridShape;
        private Tilemap _tilemap;

        public bool IsDirectional => tileFacings.Count > 0;

        public bool TryGetContact(Bounds playerBox, List<Vector2> facings, out Vector2 hazardStep)
        {
            // Tilemap durağandır.
            hazardStep = Vector2.zero;
            facings.Clear();
            if (_tilemap == null) _tilemap = GetComponent<Tilemap>();
            if (!FindContacts(playerBox, 0f, facings)) FindContacts(playerBox, ContactSlack, facings);
            return true;
        }

        // Pay denemesi yalnız listedeki karolara bakar: dokunulmayan komşu zemin karosu yönü silmez.
        private bool FindContacts(Bounds box, float slack, List<Vector2> facings)
        {
            Vector3 min = box.min - new Vector3(slack, slack, 0f), max = box.max + new Vector3(slack, slack, 0f);
            float z = transform.position.z;
            var c0 = new Vector3(min.x, min.y, z);
            var c1 = new Vector3(max.x, min.y, z);
            var c2 = new Vector3(max.x, max.y, z);
            var c3 = new Vector3(min.x, max.y, z);

            Vector3Int a = LocalCell(c0), b = LocalCell(c1), c = LocalCell(c2), d = LocalCell(c3);
            // Bir hücre pay: karo şekli hücreden taşabilir.
            Vector3Int from = Vector3Int.Min(Vector3Int.Min(a, b), Vector3Int.Min(c, d)) - new Vector3Int(1, 1, 0);
            Vector3Int to = Vector3Int.Max(Vector3Int.Max(a, b), Vector3Int.Max(c, d)) + new Vector3Int(1, 1, 0);

            Matrix4x4 toWorld = transform.localToWorldMatrix;
            bool any = false;
            for (int y = from.y; y <= to.y; y++)
                for (int x = from.x; x <= to.x; x++)
                {
                    var cell = new Vector3Int(x, y, a.z);
                    TileBase tile = _tilemap.GetTile(cell);
                    if (tile == null) continue;
                    bool listed = TryGetFacing(tile, out Vector2 facing);
                    if (!listed && slack > 0f) continue;

                    Vector2[][] shapes = ShapesAt(cell);
                    if (shapes == null) continue;

                    Matrix4x4 tileMatrix = _tilemap.orientationMatrix * _tilemap.GetTransformMatrix(cell);
                    Matrix4x4 toShape = (toWorld *
                                         Matrix4x4.Translate(_tilemap.CellToLocalInterpolated(cell + _tilemap.tileAnchor)) *
                                         tileMatrix).inverse;
                    _box[0] = toShape.MultiplyPoint3x4(c0);
                    _box[1] = toShape.MultiplyPoint3x4(c1);
                    _box[2] = toShape.MultiplyPoint3x4(c2);
                    _box[3] = toShape.MultiplyPoint3x4(c3);
                    if (!Overlaps(shapes)) continue;

                    if (!listed)
                    {
                        facings.Clear();
                        return true;
                    }

                    any = true;
                    AddFacing(facings, ((Vector2)transform.TransformVector(tileMatrix.MultiplyVector(facing))).normalized);
                }

            return any;
        }

        private Vector3Int LocalCell(Vector3 world) => _tilemap.LocalToCell(transform.InverseTransformPoint(world));

        private bool Overlaps(Vector2[][] shapes)
        {
            foreach (Vector2[] shape in shapes)
                if (PolygonOverlap.Overlaps(_box, shape)) return true;
            return false;
        }

        private bool TryGetFacing(TileBase tile, out Vector2 facing)
        {
            foreach (TileFacing entry in tileFacings)
                if (entry.tile == tile)
                {
                    facing = entry.facing;
                    return true;
                }

            facing = Vector2.zero;
            return false;
        }

        // null: karonun collider'ı yok.
        private Vector2[][] ShapesAt(Vector3Int cell)
        {
            Tile.ColliderType type = _tilemap.GetColliderType(cell);
            if (type == Tile.ColliderType.None) return null;

            Sprite sprite = type == Tile.ColliderType.Sprite ? _tilemap.GetSprite(cell) : null;
            if (sprite == null) return GridShape();
            if (_shapes.TryGetValue(sprite, out Vector2[][] shapes)) return shapes;

            int count = sprite.GetPhysicsShapeCount();
            shapes = count > 0 ? new Vector2[count][] : GridShape();
            var points = new List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                sprite.GetPhysicsShape(i, points);
                shapes[i] = points.ToArray();
            }

            _shapes.Add(sprite, shapes);
            return shapes;
        }

        // Hücrenin tamamı, karo çapasına göre.
        private Vector2[][] GridShape()
        {
            if (_gridShape != null) return _gridShape;
            Vector2 size = _tilemap.layoutGrid.cellSize;
            Vector2 min = -Vector2.Scale(_tilemap.tileAnchor, size);
            return _gridShape = new[]
            {
                new[] { min, min + new Vector2(size.x, 0f), min + size, min + new Vector2(0f, size.y) }
            };
        }

        private static void AddFacing(List<Vector2> facings, Vector2 facing)
        {
            foreach (Vector2 f in facings)
                if (Vector2.Dot(f, facing) > 0.9999f) return;
            facings.Add(facing);
        }
    }
}
