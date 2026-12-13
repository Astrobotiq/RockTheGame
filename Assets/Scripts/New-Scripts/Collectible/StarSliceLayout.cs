using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Yıldızın bir parçası: merkezden bakan açı dilimi.
    /// Açılar derece, saat yönünün tersine (0 = +x); parça [FromAngle, ToAngle] yayını kaplar.
    /// </summary>
    public readonly struct StarSlice
    {
        public readonly float FromAngle;
        public readonly float ToAngle;

        public StarSlice(float fromAngle, float toAngle)
        {
            FromAngle = fromAngle;
            ToAngle = toAngle;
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
                slices[i] = new StarSlice(from, to);
                halves += size;
            }

            return slices;
        }
    }
}
