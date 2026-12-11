using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Yıldızın bir parçası: merkezden bakan açı dilimi ve birim yıldızdaki (dış yarıçap 1) ağırlık merkezi.
    /// Açılar derece, saat yönünün tersine (0 = +x); parça [FromAngle, ToAngle] yayını kaplar.
    /// </summary>
    public readonly struct StarSlice
    {
        public readonly float FromAngle;
        public readonly float ToAngle;
        public readonly Vector2 Centroid;

        public StarSlice(float fromAngle, float toAngle, Vector2 centroid)
        {
            FromAngle = fromAngle;
            ToAngle = toAngle;
            Centroid = centroid;
        }
    }

    /// <summary>
    /// Yıldızı parça sayısına göre böler (docs/yildiz-toplanabilir-plani.md "Parça sayısı değişken"). Sınırlar 36°'de bir:
    /// vadi (iç köşe) ve sırt (uç). 5 parçaya kadar yalnızca vadilerden kesilir; 6–10'da ilk n−5 kol sırtından ikiye bölünür.
    /// İlk kesik yukarı-sol vadi, parçalar saat yönünde.
    /// </summary>
    public static class StarSliceLayout
    {
        public const int MaxPieces = 10;
        public const float InnerRadius = 0.5f;
        private const int Arms = 5;
        private const float FirstValley = 126f;
        private const float HalfArm = 36f;

        public static StarSlice[] Build(int pieceCount)
        {
            int count = Mathf.Clamp(pieceCount, 0, MaxPieces);
            var slices = new StarSlice[count];
            int halves = 0; // ilk vadiden bu yana kullanılan yarım kol
            for (int i = 0; i < count; i++)
            {
                int size;
                if (count <= Arms) size = 2 * (Arms / count + (i < Arms % count ? 1 : 0));
                else size = i < 2 * (count - Arms) ? 1 : 2;

                float to = FirstValley - halves * HalfArm;
                float from = to - size * HalfArm;
                slices[i] = new StarSlice(from, to, Centroid(from, size));
                halves += size;
            }

            return slices;
        }

        // Dilim çokgeni merkez + yay üstündeki yıldız köşeleri; alan ağırlıklı üçgen toplamı.
        private static Vector2 Centroid(float fromAngle, int halfArms)
        {
            Vector2 weighted = Vector2.zero;
            float area = 0f;
            Vector2 a = Corner(fromAngle);
            for (int i = 1; i <= halfArms; i++)
            {
                Vector2 b = Corner(fromAngle + i * HalfArm);
                float cross = a.x * b.y - a.y * b.x;
                weighted += (a + b) * (cross / 3f);
                area += cross;
                a = b;
            }

            return weighted / area;
        }

        // 36°'lik köşeler: uçlar 90 + 72k, vadiler 54 + 72k.
        private static Vector2 Corner(float angle)
        {
            bool tip = Mathf.Abs(Mathf.Repeat(angle - 90f + HalfArm, 2f * HalfArm) - HalfArm) < 1f;
            float r = tip ? 1f : InnerRadius;
            float rad = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * r;
        }
    }
}
