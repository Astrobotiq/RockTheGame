using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>İnen saatin asite batışının saf hesapları (docs/saat-asit-batis-plani.md, EditMode testli).</summary>
    public static class ClockAcidMath
    {
        /// <summary>
        /// Alt kenarı <paramref name="startBottom"/>'da başlayıp <paramref name="duration"/>'da <paramref name="dropDistance"/>
        /// inen saatin yüzeye (<paramref name="surfaceY"/>) değdiği an. Zaten asitteyse 0, hiç değmiyorsa -1.
        /// </summary>
        public static float ContactTime(float startBottom, float surfaceY, float dropDistance, float duration)
        {
            float gap = startBottom - surfaceY;
            if (gap <= 0f) return 0f;
            if (gap > dropDistance || dropDistance <= 0f) return -1f;
            return gap / dropDistance * duration;
        }

        /// <summary>
        /// Node'a tutunup asılı kalan oyuncunun asite değmeyeceği en büyük uzaklık (docs/saat-guvenli-alan-plani.md).
        /// İp boyu tutunma anındaki uzaklığa sabit olduğundan en alçak nokta node.y − d; yön önemsiz, alan bir daire.
        /// 0 ile <paramref name="range"/> arasına kırpılır.
        /// </summary>
        public static float SafeGrabRadius(float nodeY, float deathTopY, float playerHalfHeight, float range) =>
            Mathf.Clamp(nodeY - deathTopY - playerHalfHeight, 0f, Mathf.Max(range, 0f));

        /// <summary>Saatin yüzeyin altında kalan payı: 0 = değmiyor, 1 = tepesi de altında.</summary>
        public static float SubmergedFraction(float bottom, float top, float surfaceY) =>
            Mathf.Clamp01((surfaceY - bottom) / Mathf.Max(top - bottom, 1e-4f));

        /// <summary>
        /// Girişte sekme (dünya birimi, yukarı pozitif); <paramref name="age"/> temastan beri geçen süre. İki parça:
        /// yüzeyde bir an yavaşlayıp sonra yetişme (gecikme, <paramref name="speed"/> × <paramref name="lag"/> sn kadar
        /// tepe yapar, <paramref name="lagTime"/>'da) ve sönen bir sekme (<paramref name="bob"/> genlik).
        /// Temastan önce ve sönünce 0, böylece inişin son konumu değişmez.
        /// </summary>
        public static float SinkBounce(float age, float speed, float lag, float lagTime, float bob, float bobFreq, float bobDecay)
        {
            if (age <= 0f) return 0f;
            float tau = Mathf.Max(lagTime, 1e-3f);
            float delay = speed * lag * (age / tau) * Mathf.Exp(1f - age / tau);
            float spring = bob * Mathf.Exp(-bobDecay * age) * Mathf.Sin(bobFreq * age);
            return delay + spring;
        }

        /// <summary>Glup kubbesinin yüksekliği (px): <paramref name="duration"/> boyunca yarım sinüs, sonra 0.</summary>
        public static float DomeHeight(float age, float duration, float height)
        {
            if (age < 0f || age >= duration) return 0f;
            return height * Mathf.Sin(age / Mathf.Max(duration, 1e-4f) * Mathf.PI);
        }

        /// <summary>
        /// Üçgenlenmiş bir şeklin (sprite meshi, dünya uzayında) <paramref name="y"/> satırındaki yatay uzantısı.
        /// Satır şekli kesmiyorsa false.
        /// </summary>
        public static bool RowExtent(Vector2[] vertices, ushort[] triangles, float y, out float minX, out float maxX)
        {
            minX = float.MaxValue;
            maxX = float.MinValue;
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                for (int e = 0; e < 3; e++)
                {
                    Vector2 a = vertices[triangles[i + e]];
                    Vector2 b = vertices[triangles[i + (e + 1) % 3]];
                    if ((a.y - y) * (b.y - y) > 0f) continue;   // kenar satırı kesmiyor
                    float x = Mathf.Approximately(a.y, b.y) ? Mathf.Min(a.x, b.x) : Mathf.Lerp(a.x, b.x, (y - a.y) / (b.y - a.y));
                    float x2 = Mathf.Approximately(a.y, b.y) ? Mathf.Max(a.x, b.x) : x;
                    if (x < minX) minX = x;
                    if (x2 > maxX) maxX = x2;
                }
            }
            return minX <= maxX;
        }
    }
}
