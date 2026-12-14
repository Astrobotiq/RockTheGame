using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Mekanik paletinin saf mantığı: hangi prefab hangi grupta, arama, son kullanılanlar, yarım birime yuvarlama.
    /// Belge: docs/systems/level-tools.md.
    /// </summary>
    public static class MechanicPaletteCatalog
    {
        public const string Root = "Assets/Prefab/New/";
        public const int MaxRecent = 8;

        /// <summary><see cref="Root"/> altında palete giren klasörler; paletteki grup sırası da budur.</summary>
        public static readonly IReadOnlyList<string> Folders = new[]
        {
            "Node", "Platforms", "Death", "Collectable", "Clock", "Clockwork", "Door", "Gravity",
            "Bauhaus/Platform", "Bauhaus/Background"
        };

        public const string BlocksGroup = "Bauhaus blokları";
        public const string BackgroundGroup = "Bauhaus arka plan";

        /// <summary>Grup başlığı klasör adından farklı olanlar.</summary>
        private static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
            { { "Bauhaus/Platform", BlocksGroup }, { "Bauhaus/Background", BackgroundGroup } };

        /// <summary>Kayıtlı damgaların klasörü; palette en sondaki <see cref="StampsGroup"/> grubudur.</summary>
        public const string StampsFolder = Root + "LevelDesign/Stamps/";
        public const string StampsGroup = "Damgalar";

        public static bool IsStamp(string assetPath) => assetPath.StartsWith(StampsFolder, StringComparison.Ordinal);

        /// <summary>Prefab yollarını klasörüne göre gruplar (alt klasörler dahil), damgalar sonda. Boş gruplar dönmez.</summary>
        public static IReadOnlyList<(string group, IReadOnlyList<string> paths)> Group(IEnumerable<string> assetPaths)
        {
            var prefabs = assetPaths
                .Where(p => p.StartsWith(Root, StringComparison.Ordinal) && p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var groups = new List<(string, IReadOnlyList<string>)>();
            foreach (string folder in Folders)
            {
                var paths = prefabs.Where(p => p.StartsWith($"{Root}{folder}/", StringComparison.Ordinal)).ToList();
                if (paths.Count > 0) groups.Add((Titles.TryGetValue(folder, out string title) ? title : folder, paths));
            }
            var stamps = prefabs.Where(IsStamp).ToList();
            if (stamps.Count > 0) groups.Add((StampsGroup, stamps));
            return groups;
        }

        public static Vector2 SnapToHalf(Vector2 point) =>
            new Vector2(Mathf.Floor(point.x * 2f + 0.5f) * 0.5f, Mathf.Floor(point.y * 2f + 0.5f) * 0.5f);

        /// <summary>Kullanılan prefab'ı listenin başına alır; tekrar yok, en çok <see cref="MaxRecent"/>.</summary>
        public static List<string> PushRecent(IEnumerable<string> recent, string path) =>
            recent.Where(p => p != path).Prepend(path).Take(MaxRecent).ToList();

        /// <summary>Arama kutusu: prefab adında geçiyor mu (büyük/küçük harf fark etmez). Boş arama hepsini geçirir.</summary>
        public static bool Matches(string assetPath, string query) =>
            string.IsNullOrWhiteSpace(query) ||
            Path.GetFileNameWithoutExtension(assetPath).IndexOf(query.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
