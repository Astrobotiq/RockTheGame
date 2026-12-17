using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>
    /// Kronometre diskinin sprite'ı: gosterge-isaret.html C yönündeki ızgara bire bir (9 sütun × 10 satır; üstte düğme, 9×9 disk,
    /// kâğıt renginde ibreler), çevresinde 1 piksel kâğıt kenar ve sağ-alta 1 piksel hafif gölge. 1 doku pikseli = 1 CRT pikseli.
    /// </summary>
    public static class GhostMarkerSprite
    {
        // '#' mürekkep, 'o' kâğıt (ibre), '.' boş.
        private static readonly string[] Grid =
        {
            "...###...",
            "..#####..",
            ".#######.",
            "####o####",
            "####o####",
            "####ooo##",
            "#########",
            "#########",
            ".#######.",
            "..#####.."
        };

        public static int GlyphRows => Grid.Length;
        public static int GlyphColumns => Grid[0].Length;

        /// <summary>Izgarayı kenar ve gölgeyle dokuya çevirir; pivot, disk gövdesinin alt-orta noktasıdır.</summary>
        public static Sprite Build(Color ink, Color paper, Color shadow, float pixelsPerUnit, out Texture2D texture)
        {
            int cols = GlyphColumns, rows = GlyphRows;
            int width = cols + 3, height = rows + 3; // 1 kenar her yanda + 1 gölge sağ/alta
            var pixels = new Color32[width * height];
            var solid = new bool[width, height];
            var cell = new char[width, height]; // ty yukarıdan aşağı sayılır

            for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                char c = Grid[y][x];
                if (c == '.') continue;
                cell[x + 1, y + 1] = c;
                solid[x + 1, y + 1] = true;
            }

            var withEdge = new bool[width, height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (solid[x, y]) { withEdge[x, y] = true; continue; }
                for (int dy = -1; dy <= 1 && !withEdge[x, y]; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height || !solid[nx, ny]) continue;
                    withEdge[x, y] = true;
                    break;
                }
            }

            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Color color = Color.clear;
                if (solid[x, y]) color = cell[x, y] == 'o' ? paper : ink;
                else if (withEdge[x, y]) color = paper;
                else if (x > 0 && y > 0 && withEdge[x - 1, y - 1]) color = shadow;
                // doku satır 0 altta: ty yukarıdan aşağı olduğundan çevrilir
                pixels[(height - 1 - y) * width + x] = color;
            }

            texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "GhostMarker",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);

            // pivot: disk gövdesinin alt kenarı (kenar ve gölge 2 piksel aşağıda kalır), yatayda ızgara ortası
            var pivot = new Vector2((1f + cols * 0.5f) / width, 2f / height);
            return Sprite.Create(texture, new Rect(0, 0, width, height), pivot, pixelsPerUnit);
        }
    }
}
