using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Kavanoz zincirlerinin Verlet ipi (docs/peri-kavanoz-etkilesim-ses-plani.md A2–A3). Saf C#, EditMode testli.
    /// <list type="bullet">
    /// <item>0. parçacık kavanozdur; her ip tavan ucundan (sabit) kavanoza <c>segments</c> parçadır. V'de iki ip aynı kavanoz
    /// parçacığını paylaşır.</item>
    /// <item>Kavanozun hareketini yalnızca her tavan ucuna olan ip boyu sınırlar (tek yönlü: uzaklaşamaz, yaklaşabilir). Tek zincirde
    /// gerçek sarkaç; V'de itilen kavanoz bir ipi gevşetip kalkar, sonra geri düşer (iki gergin ip 2D'de kavanozu kilitler).</item>
    /// <item>İpin ara noktaları kavanozu etkilemez, onu izler (görsel): ağır cam, hafif boncuk ipi. Ara noktaların kavanozu çekmesi
    /// V'de kavanozu yanlış bir dengede asılı bırakıyordu.</item>
    /// <item>Kavanozun dinlenme noktasından sapması <c>maxJarOffset</c> ile sınırlı (level tasarımı öngörülebilir kalsın).</item>
    /// <item><see cref="ReleaseJar"/>: kavanoz ipten ayrılır (kırılma ya da kopma), ipler tavandan serbest sarkar.</item>
    /// </list>
    /// </summary>
    /// <summary>Eski konumdan yenisine yüzey arar; bulursa temas noktası ve yüzey normali.</summary>
    public delegate bool SurfaceCast(Vector2 from, Vector2 to, out Vector2 point, out Vector2 normal);

    public sealed class FairyJarRope
    {
        public const int JarIndex = 0;

        private struct Link
        {
            public int A, B;
            public float Length;
        }

        private readonly Vector2[] _pos, _prev, _rest;
        private readonly float[] _invMass;
        private readonly List<Link> _links = new List<Link>();
        private readonly int[][] _ropes;
        private readonly float[] _linkLength;
        private Vector2[] _anchors;
        private float[] _ropeLength;

        public bool JarAttached { get; private set; } = true;
        public int RopeCount => _ropes.Length;
        public int ParticleCount => _pos.Length;
        public Vector2 JarRest => _rest[JarIndex];
        public Vector2 JarPosition => _pos[JarIndex];

        /// <param name="anchors">Tavan uçları (dünya). 1 tane = tek zincir, 2 tane = V.</param>
        /// <param name="jar">Zincirin kavanoza bağlandığı nokta (dünya), dinlenme konumu.</param>
        /// <param name="segments">İp başına parça sayısı (≥ 1).</param>
        public FairyJarRope(IReadOnlyList<Vector2> anchors, Vector2 jar, int segments)
        {
            segments = Mathf.Max(1, segments);
            int ropeCount = anchors.Count;
            int count = 1 + ropeCount * segments; // kavanoz + her ip için tavan ucu ve ara noktalar
            _pos = new Vector2[count];
            _prev = new Vector2[count];
            _rest = new Vector2[count];
            _invMass = new float[count];
            _ropes = new int[ropeCount][];
            _linkLength = new float[ropeCount];

            _rest[JarIndex] = jar;
            _invMass[JarIndex] = 1f;
            _anchors = new Vector2[ropeCount];
            _ropeLength = new float[ropeCount];
            int next = 1;
            for (int r = 0; r < ropeCount; r++)
            {
                var rope = new int[segments + 1];
                for (int k = 0; k < segments; k++)
                {
                    int i = next++;
                    rope[k] = i;
                    _rest[i] = Vector2.Lerp(anchors[r], jar, k / (float)segments);
                    _invMass[i] = k == 0 ? 0f : 1f; // tavan ucu sabit
                }
                rope[segments] = JarIndex;
                _ropes[r] = rope;
                _linkLength[r] = Vector2.Distance(anchors[r], jar) / segments;
                _anchors[r] = anchors[r];
                _ropeLength[r] = Vector2.Distance(anchors[r], jar);
                for (int k = 0; k < segments; k++)
                {
                    int a = rope[k], b = rope[k + 1];
                    _links.Add(new Link { A = a, B = b, Length = Vector2.Distance(_rest[a], _rest[b]) });
                }
            }
            Reset();
        }

        /// <summary>Dinlenme pozu, hız sıfır, kavanoz bağlı.</summary>
        public void Reset()
        {
            for (int i = 0; i < _pos.Length; i++) _pos[i] = _prev[i] = _rest[i];
            JarAttached = true;
        }

        /// <summary>Kavanozu ipten ayırır; iplerin kavanoz ucu serbest kalır.</summary>
        public void ReleaseJar()
        {
            JarAttached = false;
        }

        public Vector2 GetPosition(int index) => _pos[index];

        /// <summary>Bir ipin noktaları tavandan kavanoza (kavanoz ayrıldıysa son nokta serbest uç, kavanoz dahil değil).</summary>
        public int GetRopePoints(int rope, Vector2[] buffer)
        {
            int[] r = _ropes[rope];
            int n = JarAttached ? r.Length : r.Length - 1;
            for (int k = 0; k < n; k++) buffer[k] = _pos[r[k]];
            return n;
        }

        public int RopePointCapacity => _ropes.Length > 0 ? _ropes[0].Length : 0;

        /// <summary>Bir ipin k. noktasının parçacık indeksi (0 = tavan ucu, son = kavanoz).</summary>
        public int RopeParticle(int rope, int k) => _ropes[rope][k];

        public Vector2 GetVelocity(int index, float dt) => dt > 0f ? (_pos[index] - _prev[index]) / dt : Vector2.zero;

        /// <summary>Parçacığa hız ekler (sabit uçlar ve ayrılmış kavanoz etkilenmez).</summary>
        public void AddVelocity(int index, Vector2 velocity, float dt)
        {
            if (!IsFree(index)) return;
            _prev[index] -= velocity * dt;
        }

        /// <summary>Parçacığın hızını ayarlar (üst sınırlı itme için).</summary>
        public void SetVelocity(int index, Vector2 velocity, float dt)
        {
            if (!IsFree(index)) return;
            _prev[index] = _pos[index] - velocity * dt;
        }

        public bool IsFree(int index) => _invMass[index] > 0f && (index != JarIndex || JarAttached);

        /// <summary>
        /// Bir fizik adımı. <paramref name="damping"/> saniye başına hız sönümü (üstel), <paramref name="gravity"/> ivme vektörü.
        /// </summary>
        public void Step(float dt, Vector2 gravity, float damping, int iterations, float maxJarOffset)
        {
            if (dt <= 0f) return;
            float keep = Mathf.Exp(-Mathf.Max(0f, damping) * dt);
            Vector2 g = gravity * (dt * dt);
            for (int i = 0; i < _pos.Length; i++)
            {
                if (!IsFree(i)) continue;
                Vector2 v = (_pos[i] - _prev[i]) * keep;
                _prev[i] = _pos[i];
                _pos[i] += v + g;
            }

            for (int it = 0; it < Mathf.Max(1, iterations); it++)
            {
                if (JarAttached)
                {
                    ClampJar(maxJarOffset);
                    for (int r = 0; r < _anchors.Length; r++) KeepWithin(JarIndex, _anchors[r], _ropeLength[r]);
                }
                for (int n = 0; n < _links.Count; n++)
                {
                    Link link = _links[n];
                    // Kavanoz ipten etkilenmez (ağır cam); ip kavanozu izler.
                    float wa = link.A != JarIndex && IsFree(link.A) ? _invMass[link.A] : 0f;
                    float wb = link.B != JarIndex && IsFree(link.B) ? _invMass[link.B] : 0f;
                    // Ayrılmış kavanoza giden bağ yok sayılır.
                    if (!JarAttached && (link.A == JarIndex || link.B == JarIndex)) continue;
                    float w = wa + wb;
                    if (w <= 0f) continue;
                    Vector2 d = _pos[link.B] - _pos[link.A];
                    float len = d.magnitude;
                    if (len <= link.Length || len < 1e-6f) continue; // ip yalnızca çeker
                    Vector2 corr = d * ((len - link.Length) / (len * w));
                    _pos[link.A] += corr * wa;
                    _pos[link.B] -= corr * wb;
                }
            }

            // Son geçişler (FABRIK benzeri): ara noktalar önce kavanozdan yukarı, sonra tavandan aşağı komşusuna parça boyundan uzak
            // olamaz. Tek yönlü geçiş yan yerçekiminde kavanoz ucundaki parçayı uzatıyor, V ipi dışa bükülüyordu.
            for (int round = 0; round < 3; round++)
                for (int r = 0; r < _ropes.Length; r++)
                {
                    int[] rope = _ropes[r];
                    float len = _linkLength[r];
                    if (JarAttached)
                        for (int k = rope.Length - 2; k >= 1; k--) KeepWithin(rope[k], _pos[rope[k + 1]], len);
                    for (int k = 1; k < rope.Length - 1; k++) KeepWithin(rope[k], _pos[rope[k - 1]], len);
                }
        }

        /// <summary>
        /// Yüzey çarpışması (FJB3): ip noktası bu adımda bir yüzeyin içine girdiyse (<paramref name="cast"/> eski konumdan yenisine
        /// bir yüzey bulursa) yüzeyin <paramref name="radius"/> önüne konur, yüzeye doğru hızı silinir, teğet hızı
        /// <paramref name="friction"/> kadar azalır. Kavanoz noktası hariç (onu <see cref="FairyJar"/> kırar). <see cref="Step"/>'ten sonra.
        /// </summary>
        public void ResolveCollisions(SurfaceCast cast, float radius, float friction)
        {
            if (cast == null) return;
            for (int i = 0; i < _pos.Length; i++)
            {
                if (i == JarIndex || !IsFree(i)) continue;
                Vector2 from = _prev[i], to = _pos[i];
                if ((to - from).sqrMagnitude < 1e-12f || !cast(from, to, out Vector2 point, out Vector2 normal)) continue;
                _pos[i] = point + normal * radius;
                Vector2 v = _pos[i] - from;
                float vn = Vector2.Dot(v, normal);
                if (vn < 0f) v -= normal * vn;
                v *= 1f - Mathf.Clamp01(friction);
                _prev[i] = _pos[i] - v;
            }
        }

        private void KeepWithin(int index, Vector2 center, float maxDistance)
        {
            Vector2 d = _pos[index] - center;
            if (d.sqrMagnitude > maxDistance * maxDistance) _pos[index] = center + d.normalized * maxDistance;
        }

        private void ClampJar(float maxOffset)
        {
            Vector2 off = _pos[JarIndex] - _rest[JarIndex];
            if (off.sqrMagnitude <= maxOffset * maxOffset) return;
            _pos[JarIndex] = _rest[JarIndex] + off.normalized * maxOffset;
        }
    }
}
