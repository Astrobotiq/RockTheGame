#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using New_Scripts.Multiplayer.Lobby;
using UnityEditor;

namespace New_Scripts.Playtest
{
    /// <summary>
    /// Uzaktaki tester'a yollanacak build: <c>Builds/Playtest/</c>. Multiplayer build'inden farkı <c>PLAYTEST_LOG</c>
    /// tanımı (<see cref="PlaytestRecorder"/> kendini başlatır), build bilgisi ve OKU-BENI.
    /// </summary>
    public static class PlaytestBuild
    {
        public const string OutputDirectory = "Builds/Playtest";
        public const string RoomFolder = "Assets/Prefab/New/Room";

        [MenuItem("Rock The Game/Build/Windows (playtest)")]
        public static string BuildWindows()
        {
            // Build uzun sürer: bilgi, build'e giren hali anlatsın diye başta toplanır.
            PlaytestBuildInfo info = CollectInfo();
            return MultiplayerBuild.Build(OutputDirectory, new[] { "PLAYTEST_LOG" }, () => WriteExtras(info));
        }

        public static PlaytestBuildInfo CollectInfo()
        {
            var info = new PlaytestBuildInfo
            {
                builtAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                commit = Git("rev-parse --short HEAD"),
                hasLocalChanges = Git("status --porcelain") != ""
            };
            foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { RoomFolder })
                         .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal))
                info.rooms.Add(new PlaytestRoomHash { prefab = Path.GetFileNameWithoutExtension(path), hash = HashRoom(path) });
            return info;
        }

        /// <summary>
        /// Oda prefab'ının özeti; varyantı olduğu oda prefab'ları da dahil (oda 25, oda 24 değişince değişir).
        /// Odanın dışındaki parçaların (platform, diken prefab'ı) değişmesi özete girmez.
        /// </summary>
        public static string HashRoom(string prefabPath)
        {
            IEnumerable<string> files = AssetDatabase.GetDependencies(prefabPath, true)
                .Where(p => p.StartsWith(RoomFolder, StringComparison.Ordinal) && p.EndsWith(".prefab", StringComparison.Ordinal))
                .OrderBy(p => p, StringComparer.Ordinal);
            using var sha = SHA1.Create();
            var all = new StringBuilder();
            foreach (string file in files) all.Append(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file))));
            byte[] combined = sha.ComputeHash(Encoding.ASCII.GetBytes(all.ToString()));
            return BitConverter.ToString(combined, 0, 6).Replace("-", "").ToLowerInvariant();
        }

        /// <summary>Komutun çıktısı; git yoksa ya da hata verirse "unknown".</summary>
        private static string Git(string arguments)
        {
            try
            {
                using var process = Process.Start(new ProcessStartInfo("git", arguments)
                {
                    UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true
                });
                string output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();
                return process.ExitCode == 0 ? output : "unknown";
            }
            catch (System.ComponentModel.Win32Exception) { return "unknown"; }
        }

        private static void WriteExtras(PlaytestBuildInfo info)
        {
            File.WriteAllText(Path.Combine(OutputDirectory, PlaytestBuildInfo.FileName), info.ToJson());
            File.WriteAllText(Path.Combine(OutputDirectory, "OKU-BENI.txt"),
                "Rock The Game - playtest\r\n\r\n" +
                "1. Klasörü zipten çıkarın (zipin içinden açmayın).\r\n" +
                "2. Gamepad bağlayıp RockTheGame.exe'yi açın, Tek kişilik'i seçin.\r\n" +
                "3. İstediğiniz kadar oynayın.\r\n\r\n" +
                "KAYIT: Bu sürüm oynayışınızı kaydeder: karakterin hareketleri, girdiğiniz odalar, nerede öldüğünüz\r\n" +
                "ve süreler. Adınız, sesiniz, ekranınız ya da bilgisayarınızdaki başka bir şey kaydedilmez.\r\n" +
                "Hiçbir şey internete gönderilmez; kayıt yalnız bu bilgisayarda durur.\r\n\r\n" +
                "Bitince bu klasördeki " + PlaytestRecorder.FolderName + " klasörünü zipleyip geliştiriciye yollayın.\r\n" +
                "O klasör yoksa şuraya bakın (Win+R'ye yapıştırın):\r\n" +
                "%USERPROFILE%\\AppData\\LocalLow\\Astrobotiq\\RockTheGame\\" + PlaytestRecorder.FolderName + "\r\n");

            // Kendi deneme kayıtların tester'a giden zipe karışmasın; silmek kullanıcının işi.
            if (Directory.Exists(Path.Combine(OutputDirectory, PlaytestRecorder.FolderName)))
                UnityEngine.Debug.LogWarning($"[Build] {OutputDirectory}/{PlaytestRecorder.FolderName} içinde eski kayıtlar var; " +
                                             "tester'a yollamadan önce zipin dışında bırak.");
        }
    }
}
#endif
