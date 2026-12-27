using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace New_Scripts.Playtest
{
    [Serializable]
    public sealed class PlaytestRoomHash
    {
        public string prefab;
        public string hash;
    }

    /// <summary>
    /// Exe'nin yanındaki <c>playtest-build.json</c>: kaydın hangi build'den geldiği. Oda özetleri, odanın kayıttan sonra
    /// değişip değişmediğini söyler (docs/playtest-kaydi-plani.md, PK3).
    /// </summary>
    [Serializable]
    public sealed class PlaytestBuildInfo
    {
        public const string FileName = "playtest-build.json";

        public string builtAt;
        public string commit;
        /// <summary>Build alınırken commit edilmemiş değişiklik vardı: commit tek başına build'i anlatmaz.</summary>
        public bool hasLocalChanges;
        public List<PlaytestRoomHash> rooms = new List<PlaytestRoomHash>();

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Boş ya da bozuksa null.</summary>
        public static PlaytestBuildInfo FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonUtility.FromJson<PlaytestBuildInfo>(json); }
            catch (ArgumentException) { return null; }
        }

        /// <summary>Çalışan build'in bilgisi, JSON olarak; dosya yoksa ya da okunamıyorsa boş.</summary>
        public static string ReadBesideExe()
        {
            try { return File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", FileName)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return ""; }
        }
    }
}
