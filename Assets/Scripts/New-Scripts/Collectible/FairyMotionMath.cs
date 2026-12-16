using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>Perinin hedef etrafındaki hareket modu.</summary>
    public enum FairyMode
    {
        Orbit,
        Hover
    }

    /// <summary>Perinin durumu: kavanozda → uçuyor → canlı (toplanabilir) ya da gitti (dash ile kırılan kavanozdan, toplanamaz).</summary>
    public enum FairyState
    {
        InJar,
        Flying,
        Live,
        Gone,
        /// <summary>Tutorial'ın gizlediği peri (oda 10 kelebeği): görünmez, toplanamaz, kendiliğinden belirmez.</summary>
        Hidden
    }

    /// <summary>
    /// Perinin saf hareket matematiği (EditMode testli, FairyMotionMathTests). Konumlar dünya uzayında, süreler saniye.
    /// </summary>
    public static class FairyMotionMath
    {
        /// <summary>Merkez etrafında yörünge. t=0'da merkezin sağında; açısal hız pozitifse saat yönünün tersine döner.</summary>
        public static Vector2 OrbitPosition(Vector2 center, float radius, float angularSpeedDeg, float time)
        {
            float a = angularSpeedDeg * time * Mathf.Deg2Rad;
            return center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }

        /// <summary>
        /// Merkezin yanında süzülme: ağırlıkla dikey salınım, yatayda yarı frekansta küçük bir kayma.
        /// 0.6² + 0.8² = 1 olduğu için merkeze uzaklık hiçbir zaman genliği aşmaz.
        /// </summary>
        public static Vector2 HoverPosition(Vector2 center, float amplitude, float frequency, float time)
        {
            float w = 2f * Mathf.PI * frequency * time;
            return center + new Vector2(0.6f * Mathf.Sin(0.5f * w), 0.8f * Mathf.Sin(w)) * amplitude;
        }

        /// <summary>
        /// Bırakılan perinin hedefe kavisli uçuşu. Ease-out ilerleme; kavis, yolun ortasında yola dik yönde <paramref name="arcHeight"/>'ın
        /// 0.75 katına kadar çıkar (4e(1−e) tepesi e=0.5'te 1, ease-out t=0.5'te e=0.75). Yol soldan sağa gidiyorsa kavis yukarı bakar.
        /// </summary>
        public static Vector2 FlyArc(Vector2 from, Vector2 to, float arcHeight, float t01)
        {
            float t = Mathf.Clamp01(t01);
            float e = 1f - (1f - t) * (1f - t);
            Vector2 d = to - from;
            Vector2 perp = d.sqrMagnitude > 1e-8f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
            return Vector2.Lerp(from, to, e) + perp * (arcHeight * 4f * e * (1f - e));
        }

        /// <summary>Toplanan perinin yeniden belirme süresi; uçuş sürüyorsa varmadan canlanmaz.</summary>
        public static float RespawnWait(float respawnDelay, float flightDuration) => Mathf.Max(respawnDelay, flightDuration);
    }
}
