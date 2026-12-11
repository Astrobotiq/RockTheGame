using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Tek kanca sarkacının saf kuralı (bozulmamali-davranislar.md S5–S8, kanca v3; docs/kanca-yeniden-yazim-plani.md KY3).
    /// Oyuncu ip boyunda bir yay üzerinde ilerler: açı doğrudan yay üzerinde döndürülür, hız teğet boyunca bir sayıdır.
    /// Eski yöntem (teğete düz ilerle, çembere geri oturt, hızı yeni teğete izdüşür) her adımda enerji kaybediyordu
    /// (1.5 birimlik ipte 40 hızda adım başına ~%9). Adım başına dönülen açı <see cref="MaxSubstepAngle"/>'ı aşarsa
    /// adım alt adımlara bölünür; yarı örtük Euler enerjiyi tam tur boyunca korur (S6).
    ///
    /// Teğet kuralı SwingingState ile aynı: <c>r = (oyuncu − çapa) / L</c>, teğet <c>t = (−r.y, r.x)</c> (r'nin 90° CCW'si);
    /// pozitif teğet hızı oyuncuyu çapa etrafında saat yönünün tersine döndürür.
    /// </summary>
    public static class SwingMath
    {
        /// <summary>Bir alt adımda dönülecek en büyük açı (radyan). Küçüldükçe enerji hatası küçülür.</summary>
        public const float MaxSubstepAngle = 0.02f;

        /// <summary>Alt adım sayısının üst sınırı (çok kısa ipte çok yüksek hız için güvenlik).</summary>
        public const int MaxSubsteps = 64;

        /// <summary>Çapadan oyuncuya birim vektörün teğeti (90° CCW).</summary>
        public static Vector2 Tangent(Vector2 anchor, Vector2 position)
        {
            Vector2 r = (position - anchor).normalized;
            return new Vector2(-r.y, r.x);
        }

        /// <summary>S7: kancaya girerken hızın ipe teğet bileşeni korunur, ip doğrultusundaki bileşen atılır.</summary>
        public static float EntryTangentSpeed(Vector2 velocity, Vector2 anchor, Vector2 position) =>
            Vector2.Dot(velocity, Tangent(anchor, position));

        /// <summary>
        /// S8: stick'le pompalamak hızı yalnızca <paramref name="maxSpeed"/>'e kadar artırır; yerçekimiyle kazanılan
        /// hız kesilmez (sınırın üstündeyken pompa hızı artıramaz ama yavaşlatabilir).
        /// </summary>
        public static float Pump(float tangentSpeed, float pumpDelta, float maxSpeed)
        {
            float pumped = tangentSpeed + pumpDelta;
            if (Mathf.Abs(pumped) < maxSpeed) return pumped;
            // Sınırın üstüne çıkaracak pompa en fazla sınıra kadar götürür; hızı düşüren pompa her zaman uygulanır.
            if (Mathf.Abs(pumped) < Mathf.Abs(tangentSpeed)) return pumped;
            return Mathf.Abs(tangentSpeed) >= maxSpeed ? tangentSpeed : Mathf.Sign(pumped) * maxSpeed;
        }

        /// <summary>
        /// S5, S6: bir fizik adımı. Yerçekimi (<paramref name="gravity"/>, dünya vektörü) teğet bileşeniyle hızı değiştirir,
        /// oyuncu yay üzerinde ilerler, yarıçap <paramref name="ropeLength"/>'te kalır.
        /// </summary>
        public static void Step(Vector2 anchor, ref Vector2 position, ref float tangentSpeed, float ropeLength,
            Vector2 gravity, float dt)
        {
            if (ropeLength < 1e-4f)
            {
                position = anchor;
                return;
            }

            // Alt adım sayısı: bu adımda dönülecek açıya göre (hız yerçekimiyle değişse de tahmin yeterli).
            float estimate = (Mathf.Abs(tangentSpeed) + gravity.magnitude * dt) * dt / ropeLength;
            int n = Mathf.Clamp(Mathf.CeilToInt(estimate / MaxSubstepAngle), 1, MaxSubsteps);
            float h = dt / n;

            Vector2 r = (position - anchor) / ropeLength;
            float rLen = r.magnitude;
            r = rLen > 1e-6f ? r / rLen : Vector2.down;

            for (int i = 0; i < n; i++)
            {
                Vector2 t = new Vector2(-r.y, r.x);
                tangentSpeed += Vector2.Dot(gravity, t) * h;          // yarı örtük Euler: önce hız
                float angle = tangentSpeed * h / ropeLength;          // sonra yeni hızla açı
                float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                r = r * cos + t * sin;                                // r'yi açı kadar döndür (t, r'nin 90° CCW'si)
            }

            position = anchor + r * ropeLength;
        }

        /// <summary>Sarkacın, ipin yerçekimi tarafındaki dipten bu hızla çıkabileceği yükseklik (S5): v²/2g.</summary>
        public static float RiseHeight(float speed, float gravity) => gravity > 0f ? speed * speed / (2f * gravity) : 0f;

        // --- Sallanma vitesi (SV1): yalnızca sarkacın ritmi; bırakış uçuşu dünya yerçekiminde kalır (H2). ---

        /// <summary>Vitesli sarkaç yerçekimi: g × k.</summary>
        public static float GearGravity(float coreGravity, float k) => coreGravity * k;

        /// <summary>Vitesli azami sallanma hızı: yay şekli aynı kalsın diye √k ile ölçeklenir.</summary>
        public static float GearMaxSpeed(float maxSpeed, float k) => maxSpeed * Mathf.Sqrt(k);

        /// <summary>Vitesli pompa ivmesi: yerçekimine oranı sabit kalsın diye k ile ölçeklenir.</summary>
        public static float GearPump(float force, float k) => force * k;

        /// <summary>Vitesli salınım süresi: vites 4'teki süre / √k (kol sarkacı, SV5).</summary>
        public static float GearPeriod(float basePeriod, float k) => basePeriod / Mathf.Sqrt(k);
    }
}
