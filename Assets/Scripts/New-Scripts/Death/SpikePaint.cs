using System.Collections.Generic;
using New_Scripts.Animation;
using New_Scripts.Pause;
using New_Scripts.Player.IFramePauseable;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace New_Scripts.Death
{
    /// <summary>
    /// Oyuncuyu öldüren dikenin uçları boyanır (Efekt Stüdyosu "diken"). Diken yolunda boya shader'da (SpikePath),
    /// karo dikeninde uçların üstüne damla mesh'i. Aynı anda tek boya: yenisi eskisini siler. Öldürme alanı değişmez.
    /// </summary>
    public sealed class SpikePaint : MonoBehaviour
    {
        private const float Px = 1f / 16f;
        // Karo dikeni (Pixel Adventure): karoda iki diken, merkezden ±4 px; 7 px boy, 3,5 px yarı genişlik.
        private const float TileSpikeOffset = 4f * Px;
        private const float TileSpikeHeight = 7f * Px;
        private const float TileSpikeSlope = 0.5f;
        private const float TileTip = -1f * Px;
        private const float OutlineWidth = 0.05f;

        private static readonly int PaintPointId = Shader.PropertyToID("_PaintPoint");
        private static readonly int PaintColorId = Shader.PropertyToID("_PaintColor");
        private static readonly int PaintTimeId = Shader.PropertyToID("_PaintTime");

        private struct Tip
        {
            public Vector2 Position, Direction;
            public float Distance;
        }

        private static SpikePaint _instance;

        private readonly List<Tip> _tips = new List<Tip>();
        private readonly List<Vector2> _shape = new List<Vector2>();
        private readonly Vector2[] _loop = new Vector2[6];
        private MaterialPropertyBlock _block;
        private MeshRenderer _path;
        private FxMesh _mesh;
        private Vector2 _point;
        private float _age;

        public static void Show(Transform zone, Bounds hit)
        {
            if (!Application.isPlaying) return;
            bool isPath = zone.TryGetComponent(out SpikePath _);
            if (!isPath && !zone.TryGetComponent(out Tilemap _)) return;

            if (_instance == null) _instance = new GameObject("SpikePaint").AddComponent<SpikePaint>();
            _instance.Begin(zone, hit.center);
        }

        private void Begin(Transform zone, Vector2 point)
        {
            Clear();
            _point = point;
            _age = 0f;

            if (zone.TryGetComponent(out SpikePath _))
            {
                _path = zone.GetComponent<MeshRenderer>();
            }
            else
            {
                var tilemap = zone.GetComponent<Tilemap>();
                CollectTips(tilemap, point, HazardFxSettingsSO.Load().paintRadius);
                if (_tips.Count == 0) return;
                var like = zone.GetComponent<TilemapRenderer>();
                _mesh = FxMesh.Create("SpikePaintDrops", zone, like != null ? like.sortingLayerName : "Platform",
                    like != null ? like.sortingOrder : 1);
                // Dikenle ayni sira, kameraya biraz yakin: dikenin onunde, borunun (2) arkasinda.
                _mesh.transform.position += Vector3.back * 0.01f;
            }

            enabled = true;
            Draw();
        }

        private void Clear()
        {
            if (_path != null) SetPath(0f, 0f);
            if (_mesh != null) Destroy(_mesh.gameObject);
            _path = null;
            _mesh = null;
            _tips.Clear();
            enabled = false;
        }

        private void Update()
        {
            if (HitStopEvents.IsActive || PauseManager.BlocksGameplay) return;
            _age += Time.deltaTime;
            if (_path == null && _mesh == null) { enabled = false; return; }
            Draw();
            // Son kare çizildi: boya kurudu, bir sonraki ölüme kadar iş yok.
            if (_age >= HazardFxSettingsSO.Load().paintTime) enabled = false;
        }

        private void Draw()
        {
            var settings = HazardFxSettingsSO.Load();
            float q = Mathf.Min(1f, _age / settings.paintTime);
            if (_path != null)
            {
                SetPath(settings.paintRadius, q);
                return;
            }

            _mesh.Clear();
            Transform space = _mesh.transform;
            foreach (var tip in _tips)
            {
                float h = HazardFxMath.PaintHeight(q, tip.Distance) * TileSpikeHeight;
                if (h <= 0.02f) continue;
                Vector2 down = -tip.Direction, side = new Vector2(tip.Direction.y, -tip.Direction.x);
                float half = h * TileSpikeSlope;
                _loop[0] = Local(space, tip.Position - down * 0.02f);
                _loop[1] = Local(space, tip.Position + down * h - side * half);
                _loop[2] = Local(space, tip.Position + down * (h * 0.8f) - side * (half * 0.4f));
                _loop[3] = Local(space, tip.Position + down * (h * 1.15f) + side * 0.01f);
                _loop[4] = Local(space, tip.Position + down * (h * 0.8f) + side * (half * 0.48f));
                _loop[5] = Local(space, tip.Position + down * h + side * half);
                _mesh.Outline(_loop, 6, OutlineWidth, InkWire.Ink);
                _mesh.Fan(Local(space, tip.Position + down * (h * 0.5f)), _loop, 6, settings.paintColor);
            }

            _mesh.Apply();
        }

        private static Vector2 Local(Transform space, Vector2 world) => space.InverseTransformPoint(world);

        // SpikePath özellik bloğunu okuyup üstüne yazar; boya değerleri yeniden kurulumda da korunur.
        private void SetPath(float radius, float q)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            _path.GetPropertyBlock(_block);
            _block.SetVector(PaintPointId, new Vector4(_point.x, _point.y, radius, 0f));
            _block.SetColor(PaintColorId, HazardFxSettingsSO.Load().paintColor);
            _block.SetFloat(PaintTimeId, q);
            _path.SetPropertyBlock(_block);
        }

        /// <summary>Ölüm noktasının çevresindeki diken uçları. Yön karonun çarpışma şeklinden: diken kütlenin karşısına bakar.</summary>
        private void CollectTips(Tilemap tilemap, Vector2 point, float radius)
        {
            Vector3Int center = tilemap.WorldToCell(point);
            int reach = Mathf.CeilToInt(radius) + 1;
            for (int y = -reach; y <= reach; y++)
            for (int x = -reach; x <= reach; x++)
            {
                var cell = new Vector3Int(center.x + x, center.y + y, 0);
                Sprite sprite = tilemap.GetSprite(cell);
                if (sprite == null || !TryDirection(sprite, out Vector2 direction)) continue;

                Vector2 middle = tilemap.GetCellCenterWorld(cell);
                var side = new Vector2(direction.y, -direction.x);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 position = middle + side * (i * TileSpikeOffset) + direction * TileTip;
                    float distance = Mathf.Abs(Vector2.Dot(position - point, side));
                    if (distance > radius || Mathf.Abs(Vector2.Dot(position - point, direction)) > 1.2f) continue;
                    _tips.Add(new Tip { Position = position, Direction = direction, Distance = distance });
                }
            }
        }

        private bool TryDirection(Sprite sprite, out Vector2 direction)
        {
            direction = default;
            if (sprite.GetPhysicsShapeCount() == 0) return false;
            sprite.GetPhysicsShape(0, _shape);
            Vector2 sum = Vector2.zero;
            foreach (var point in _shape) sum += point;
            Vector2 mass = sum / _shape.Count;
            // Tam kare (duvar) karonun ağırlık merkezi ortadadır: diken değil.
            if (mass.magnitude < 2f * Px) return false;
            direction = Mathf.Abs(mass.x) > Mathf.Abs(mass.y)
                ? new Vector2(-Mathf.Sign(mass.x), 0f)
                : new Vector2(0f, -Mathf.Sign(mass.y));
            return true;
        }
    }
}
