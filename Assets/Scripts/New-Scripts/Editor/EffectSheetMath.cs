using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Efekt Stüdyosu kare şeridinin saf hesabı: bütün karelerin ortak dolu alanı ve yeniden dizilmesi.
    /// Pikseller Texture2D düzenindedir (sol alt köşeden, satır satır).
    /// </summary>
    public static class EffectSheetMath
    {
        private const int Padding = 2;

        /// <summary>
        /// Bütün karelerde ortak olan dolu dikdörtgen, hücre içi piksel. Kenar payı eklenir, boyutlar 4'ün katına çıkar
        /// (blok sıkıştırma). Boş şeritte sıfır boyutlu döner.
        /// </summary>
        public static RectInt SharedBounds(Color32[] pixels, int width, int cell)
        {
            int minX = cell, minY = cell, maxX = -1, maxY = -1;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a == 0) continue;
                int x = i % width % cell, y = i / width % cell;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            if (maxX < 0) return new RectInt(0, 0, 0, 0);

            (int x0, int w) = Fit(minX, maxX, cell);
            (int y0, int h) = Fit(minY, maxY, cell);
            return new RectInt(x0, y0, w, h);
        }

        private static (int start, int size) Fit(int min, int max, int cell)
        {
            int start = Mathf.Max(0, min - Padding);
            int size = Mathf.Min(cell, (Mathf.Min(cell, max + 1 + Padding) - start + 3) / 4 * 4);
            return (Mathf.Min(start, cell - size), size);
        }

        /// <summary>Her hücreden aynı dikdörtgeni alıp aynı sütun düzeninde yan yana dizer.</summary>
        public static Color32[] Crop(Color32[] pixels, int width, int cell, RectInt bounds)
        {
            int columns = width / cell, rows = pixels.Length / width / cell, outWidth = columns * bounds.width;
            var result = new Color32[outWidth * rows * bounds.height];
            for (int row = 0; row < rows; row++)
            for (int y = 0; y < bounds.height; y++)
            for (int column = 0; column < columns; column++)
                System.Array.Copy(pixels, (row * cell + bounds.y + y) * width + column * cell + bounds.x,
                    result, (row * bounds.height + y) * outWidth + column * bounds.width, bounds.width);
            return result;
        }

        /// <summary>Kırpılan alanın merkezi, hücre merkezine (efektin çıkış noktası) göre, birim.</summary>
        public static Vector2 CenterOffset(RectInt bounds, int cell, float pixelsPerUnit) =>
            (bounds.center - Vector2.one * (cell * 0.5f)) / pixelsPerUnit;
    }
}
