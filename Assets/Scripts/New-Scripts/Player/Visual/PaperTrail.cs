using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace New_Scripts.Player.Visual
{
    /// <summary>İzin çizimi (tools/efekt-studyosu/js/core.js, trail).</summary>
    public enum TrailShape
    {
        /// <summary>Kâğıt kesik: dişli kenar, üç katman.</summary>
        Paper,
        /// <summary>Kurdele: birbirine dolanan, mürekkep kenarlı teller.</summary>
        Ribbon,
        /// <summary>Fırça: kuruyup kopan ince kıllar.</summary>
        Brush
    }

    /// <summary>Efekt Stüdyosu izinin ayarı. Uzunluklar birim, değerler sitedeki onaylı ayarın karşılığı.</summary>
    [Serializable]
    public class PaperTrailStyle
    {
        public TrailShape Shape = TrailShape.Paper;
        [Tooltip("İzin bir noktasının ömrü (sn).")]
        public float Seconds = 0.325f;
        [Tooltip("Oyuncunun yanındaki yarı genişlik (b). Hız çarpanı (0.35–1.15) bunun üstüne gelir.")]
        public float HalfWidth = 0.66f;
        [Tooltip("Eskidikçe genişleme (1 = yok).")]
        public float Spread = 1.1f;
        [Tooltip("Kenardaki bir dişin boyu; kurdelede telin tam dalga boyu (b).")]
        public float ToothLength = 1.7625f;
        [Tooltip("Dişin derinliği, genişliğe oranı.")]
        [Range(0f, 1f)] public float ToothDepth = 0.301f;
        [Tooltip("Kâğıt kenarın kalınlığı (b); mürekkep çizgi bunun dışında aynı kalınlıkta. Kurdelede yalnız mürekkep çizgi.")]
        public float PaperEdge = 0.0525f;
        [Tooltip("Kurdele telinin ya da fırça kılının sayısı.")]
        public int Strands = 3;
        [Tooltip("Kurdele telinin yarı kalınlığı, genişliğe oranı.")]
        [Range(0f, 1f)] public float StrandWidth = 0.3f;
        [Tooltip("Fırça kıllarının eskidikçe kopma olasılığı.")]
        [Range(0f, 1f)] public float Dryness = 0.09f;
        [Tooltip("Fırça kıllarının dizilişi.")]
        public int Seed = 52;
        public Color Outer = new Color32(0xFF, 0x51, 0xDE, 0xFF);
        public Color Middle = new Color32(0xFF, 0x67, 0x36, 0xFF);
        public Color Core = new Color32(0xFF, 0xF1, 0x57, 0xFF);
        public Color Paper = new Color32(0xFF, 0xF8, 0xE6, 0xFF);
        public Color Ink = new Color32(0x1D, 0x1A, 0x24, 0xFF);
        [Tooltip("İki gövde kopyası arası (sn); 0 = kopya yok. Kopyanın ömrü Seconds'ın 1.1 katı.")]
        public float CopyInterval;
        [Tooltip("Bir hareketteki en fazla kopya; 0 = sınırsız.")]
        public int CopyLimit;

        public float CopySeconds => Seconds * 1.1f;
        public Color CopyColor(int index) => (index % 3) switch { 0 => Core, 1 => Middle, _ => Outer };

        /// <summary>Tek renk, kopyasız iz (hayalet). Rengi malzeme verir (GhostEffect.shader); köşe alfası 1 = dolu, 0 = mürekkep
        /// çizginin yerindeki boşluk. Önde görünen şerit önce çizilir.</summary>
        public bool IsFlat { get; private set; }

        /// <summary>Bu izin düz renkli hâli; kendisi değişmez.</summary>
        /// <param name="size">Genişliğin oranı.</param>
        /// <param name="life">Ömrün oranı.</param>
        public PaperTrailStyle Flat(float size, float life)
        {
            var flat = (PaperTrailStyle)MemberwiseClone();
            flat.IsFlat = true;
            flat.HalfWidth *= size;
            flat.Seconds *= life;
            flat.CopyInterval = 0f;
            return flat;
        }
    }

    /// <summary>
    /// Dişli kâğıt şerit, kurdele ya da fırça izi (<see cref="TrailShape"/>). TrailRenderer değil: desen dünyada sabit durur ve
    /// katmanlar farklı yaşta biter. Bir örnek tek kesintisiz izdir; yeni hareket yeni örnek ister.
    /// </summary>
    public sealed class PaperTrail
    {
        private const float SampleStep = 0.09f;
        private const float FullSpeed = 25f; // bu hızda (b/sn) genişlik çarpanı 1
        private const float MinWidth = 0.35f;
        /// <summary>Bunun altında (b/sn) iz en dar hâlinde; gövde kopyası da çıkmaz, duran oyuncunun arkasında birikirdi.</summary>
        public const float SlowSpeed = FullSpeed * MinWidth;

        private static readonly Color Solid = Color.white;
        private static readonly Color Gap = new Color(1f, 1f, 1f, 0f);

        private struct Point
        {
            public Vector2 Position;
            public float Age;      // sn
            public float Distance; // izin başından beri yol
            public float Speed;    // genişlik çarpanı
        }

        private readonly GameObject _go;
        private readonly MeshRenderer _renderer;
        private readonly Mesh _mesh;
        private readonly PaperTrailStyle _style;

        // Eskiden yeniye.
        private readonly List<Point> _points = new List<Point>();
        private readonly List<Point> _samples = new List<Point>();
        // Çizilen şeridin her örnekteki iki kenarı: yoldan sola uzaklık (b).
        private readonly List<Vector2> _edges = new List<Vector2>();
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();

        public PaperTrail(Transform parent, PaperTrailStyle style, Material material, string sortingLayer, int sortingOrder)
        {
            _style = style;
            _go = new GameObject("PaperTrail");
            _go.transform.SetParent(parent, false);
            _mesh = new Mesh { name = "PaperTrail", hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.sortingLayerName = sortingLayer;
            _renderer.sortingOrder = sortingOrder;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
        }

        public bool IsAlive => _points.Count > 0;

        public void Dispose()
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(_mesh);
            else UnityEngine.Object.DestroyImmediate(_mesh);
        }

        /// <summary>İzi hemen siler (ışınlanma, gizlenme).</summary>
        public void Clear()
        {
            _points.Clear();
            _renderer.enabled = false;
        }

        /// <summary>İzin ucuna yeni nokta. <paramref name="deltaTime"/> önceki noktadan beri geçen süre.</summary>
        public void Add(Vector2 position, float deltaTime)
        {
            var point = new Point { Position = position, Speed = 1f };
            int last = _points.Count - 1;
            if (last >= 0)
            {
                float moved = Vector2.Distance(_points[last].Position, position);
                if (moved < 1e-4f) return;
                point.Distance = _points[last].Distance + moved;
                point.Speed = deltaTime > 0f ? Mathf.Clamp(moved / deltaTime / FullSpeed, MinWidth, 1.15f) : _points[last].Speed;
                if (last == 0)
                {
                    Point first = _points[0];
                    first.Speed = point.Speed;
                    _points[0] = first;
                }
            }
            _points.Add(point);
        }

        /// <summary>İzi yaşlandırır; ömrü dolan noktaları atar.</summary>
        /// <param name="keepHead">Uç nokta bu karede eklendi, yaşlanmaz.</param>
        public void Age(float deltaTime, bool keepHead = false)
        {
            int aging = _points.Count - (keepHead ? 1 : 0);
            for (int i = 0; i < aging; i++)
            {
                Point p = _points[i];
                p.Age += deltaTime;
                _points[i] = p;
            }

            // Ömrü dolan son nokta kalır: kuyruğun tam yeri onunla sonraki nokta arasında bulunur.
            int expired = 0;
            while (expired < _points.Count && _points[expired].Age >= _style.Seconds) expired++;
            if (expired == _points.Count) _points.Clear();
            else if (expired > 1) _points.RemoveRange(0, expired - 1);
        }

        /// <summary>Mesh'i bu karenin noktalarından kurar.</summary>
        public void Rebuild()
        {
            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();
            Resample();
            if (_samples.Count > 1 && _samples[_samples.Count - 1].Distance - _samples[0].Distance >= 0.05f)
            {
                switch (_style.Shape)
                {
                    case TrailShape.Ribbon: AddRibbon(); break;
                    case TrailShape.Brush: AddBrush(); break;
                    default: AddPaper(); break;
                }
            }

            _renderer.enabled = _vertices.Count > 0;
            _mesh.Clear();
            if (_vertices.Count == 0) return;
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
        }

        /// <summary>Noktaları yol boyunca sık ve dünyaya sabit aralıkla örnekler: oyuncu ilerlerken eski kenar kıpırdamaz.</summary>
        private void Resample()
        {
            _samples.Clear();
            for (int i = 1; i < _points.Count; i++)
            {
                Point a = _points[i - 1], b = _points[i];
                if (a.Age > _style.Seconds) a = Between(a, b, Mathf.InverseLerp(a.Age, b.Age, _style.Seconds));
                if (_samples.Count == 0) _samples.Add(a);

                float length = b.Distance - a.Distance;
                for (float d = (Mathf.Floor(a.Distance / SampleStep) + 1f) * SampleStep; d < b.Distance - 1e-3f; d += SampleStep)
                    if (d > a.Distance + 1e-3f) _samples.Add(Between(a, b, (d - a.Distance) / length));
                _samples.Add(b);
            }
        }

        private static Point Between(Point a, Point b, float t) => new Point
        {
            Position = Vector2.Lerp(a.Position, b.Position, t),
            Age = Mathf.Lerp(a.Age, b.Age, t),
            Distance = Mathf.Lerp(a.Distance, b.Distance, t),
            Speed = Mathf.Lerp(a.Speed, b.Speed, t)
        };

        private void AddPaper()
        {
            float edge = _style.PaperEdge;
            SetPaperEdges(1f, 0.5f);
            if (_style.IsFlat)
            {
                AddStrip(0, edge, Solid);
                return;
            }
            AddStrip(0, edge * 2f, _style.Ink);
            AddStrip(0, edge, _style.Paper);
            AddStrip(0, 0f, _style.Outer);
            SetPaperEdges(0.66f, 0.66f);
            AddStrip(FirstYoungerThan(0.88f), 0f, _style.Middle);
            SetPaperEdges(0.34f, 0.34f);
            AddStrip(FirstYoungerThan(0.7f), 0f, _style.Core);
        }

        /// <param name="scale">Genişliğin oranı.</param>
        /// <param name="shift">Alt kenarın dişleri üsttekinden bu kadar (b) kayık.</param>
        private void SetPaperEdges(float scale, float shift)
        {
            _edges.Clear();
            foreach (Point p in _samples)
            {
                float width = Width(p) * scale;
                _edges.Add(new Vector2(width * Tooth(p.Distance), -width * Tooth(p.Distance + shift)));
            }
        }

        /// <summary>Teller yol boyunca dolanır; eskidikçe birbirinden açılır, üstteki en uzun yaşar.</summary>
        private void AddRibbon()
        {
            for (int i = 0; i < _style.Strands; i++)
            {
                int strand = _style.IsFlat ? i : _style.Strands - 1 - i;
                float phase = strand * 2f * Mathf.PI / _style.Strands;
                _edges.Clear();
                foreach (Point p in _samples)
                {
                    float turn = p.Distance / _style.ToothLength * Mathf.PI;
                    float center = Mathf.Sin(turn * 2f + phase) * _style.HalfWidth * p.Speed * 0.72f
                                   * Mathf.Min(1f, 0.25f + Age01(p) * 1.6f);
                    float half = Width(p) * _style.StrandWidth * (0.45f + 0.55f * Mathf.Abs(Mathf.Cos(turn + strand))) + 0.012f;
                    _edges.Add(new Vector2(center + half, center - half));
                }

                int first = FirstYoungerThan(1f - strand * 0.14f);
                if (_style.IsFlat)
                {
                    AddStrip(first, 0f, Solid);
                    AddStrip(first, _style.PaperEdge, Gap);
                    continue;
                }
                AddStrip(first, _style.PaperEdge, _style.Ink);
                AddStrip(first, 0f, (strand % 3) switch { 0 => _style.Outer, 1 => _style.Core, _ => _style.Middle });
            }
        }

        /// <summary>Her kıl kendi yaşında biter; eskidikçe yer yer kopar. Kopukların yeri yola bağlı, titremez.</summary>
        private void AddBrush()
        {
            int count = _style.Strands;
            for (int b = 0; b < count; b++)
            {
                float side = count > 1 ? b / (count - 1f) * 2f - 1f : 0f;
                float ageLimit = 0.5f + 0.5f * Noise(_style.Seed + b * 3);
                float half = 1.25f / count * (0.6f + 0.6f * Noise(b + _style.Seed));
                _edges.Clear();
                foreach (Point p in _samples)
                {
                    float age = Age01(p);
                    float width = Width(p.Speed, age * 0.5f);
                    float bristle = width * half * Mathf.Sqrt(Mathf.Max(0f, 1f - age / ageLimit)) + 0.004f;
                    _edges.Add(new Vector2(side * width + bristle, side * width - bristle));
                }

                Color color = _style.IsFlat ? Solid : b % 3 == 1 ? _style.Outer : b % 5 == 3 ? _style.Middle : _style.Ink;
                int start = -1;
                for (int i = 0; i <= _samples.Count; i++)
                {
                    bool drawn = i < _samples.Count && Age01(_samples[i]) < ageLimit
                                 && Noise(Mathf.FloorToInt(_samples[i].Distance * 2.2f) + b * 31 + _style.Seed)
                                 >= _style.Dryness * Age01(_samples[i]) * 1.6f;
                    if (drawn && start < 0) start = i;
                    if (drawn || start < 0) continue;
                    AddStrip(start, 0f, color, i - 1);
                    start = -1;
                }
            }
        }

        /// <summary>Sitedeki rnd: 0..1, aynı sayıya hep aynı değer.</summary>
        private static float Noise(int n)
        {
            double s = Math.Sin(n * 127.1 + 3.7) * 43758.5453;
            return (float)(s - Math.Floor(s));
        }

        private int FirstYoungerThan(float ageLimit)
        {
            int first = 0;
            while (first < _samples.Count && Age01(_samples[first]) > ageLimit) first++;
            return first;
        }

        /// <summary><see cref="_edges"/> arasını doldurur.</summary>
        /// <param name="outset">Her yönde dışa taşma (kenar çizgisi).</param>
        /// <param name="last">Son örnek; verilmezse izin ucu.</param>
        private void AddStrip(int first, float outset, Color color, int last = -1)
        {
            if (last < 0) last = _samples.Count - 1;
            if (last - first < 1) return;

            int start = _vertices.Count;
            if (outset > 0f) AddCap(first, -1f, outset, color);
            for (int i = first; i <= last; i++) AddPair(i, 0f, outset, color);
            if (outset > 0f) AddCap(last, 1f, outset, color);

            for (int v = start; v + 3 < _vertices.Count; v += 2)
            {
                _triangles.Add(v); _triangles.Add(v + 2); _triangles.Add(v + 1);
                _triangles.Add(v + 1); _triangles.Add(v + 2); _triangles.Add(v + 3);
            }
        }

        /// <summary>Kenar çizgisinin yuvarlak ucu.</summary>
        private void AddCap(int index, float side, float outset, Color color)
        {
            const int steps = 3;
            for (int k = 1; k <= steps; k++)
            {
                float angle = (side < 0f ? steps - k + 1 : k) * Mathf.PI * 0.5f / steps;
                AddPair(index, side * Mathf.Sin(angle) * outset, Mathf.Cos(angle) * outset, color);
            }
        }

        private void AddPair(int index, float along, float outset, Color color)
        {
            int before = Mathf.Max(index - 1, 0), after = Mathf.Min(index + 1, _samples.Count - 1);
            Vector2 tangent = (_samples[after].Position - _samples[before].Position).normalized;
            Vector2 normal = new Vector2(-tangent.y, tangent.x);
            Vector2 center = _samples[index].Position + tangent * along;
            Vector2 edge = _edges[index], grow = new Vector2(outset, outset);
            if (outset > 0f && _style.Shape == TrailShape.Ribbon)
            {
                // Tel yola eğik gider: çizgi yola dik ölçülünce eğim kadar kalın olmalı ki tele dik kalınlığı aynı kalsın.
                Vector2 slope = (_edges[after] - _edges[before]) / Mathf.Max(1e-3f, _samples[after].Distance - _samples[before].Distance);
                grow.x *= Mathf.Min(3f, Mathf.Sqrt(1f + slope.x * slope.x));
                grow.y *= Mathf.Min(3f, Mathf.Sqrt(1f + slope.y * slope.y));
            }
            _vertices.Add(center + normal * (edge.x + grow.x));
            _vertices.Add(center + normal * (edge.y - grow.y));
            _colors.Add(color);
            _colors.Add(color);
        }

        private float Age01(Point p) => Mathf.Clamp01(p.Age / _style.Seconds);

        private float Width(Point p) => Width(p.Speed, Age01(p));

        private float Width(float speed, float age) =>
            _style.HalfWidth * speed * Mathf.Sqrt(1f - age) * (1f + (_style.Spread - 1f) * age);

        /// <summary>Kenarın diş çarpanı: yol boyunca 1 − derinlik ile 1 arasında üçgen dalga.</summary>
        private float Tooth(float distance) =>
            1f - _style.ToothDepth * Mathf.Abs(Mathf.Repeat(distance / _style.ToothLength, 1f) * 2f - 1f);
    }
}
