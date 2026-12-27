using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using New_Scripts.Playtest;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Tester'lardan gelen kayıtları okuyup <c>playtest-verisi/rapor.md</c> yazar (docs/playtest-kaydi-plani.md, PK4).
    /// Klasör düzeni: <c>playtest-verisi/&lt;tester&gt;/…</c>; altındaki bütün oturumlar bulunur.
    /// </summary>
    public static class PlaytestReport
    {
        public const string DataFolder = "playtest-verisi";
        public const string ReportFile = "rapor.md";
        private const int ClustersPerRoom = 5;

        private static readonly NumberFormatInfo Numbers = new NumberFormatInfo { NumberDecimalSeparator = "," };

        [MenuItem("Rock The Game/Playtest/Rapor çıkar")]
        public static string Create()
        {
            string root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, DataFolder);
            string result = Create(root);
            Debug.Log($"[Playtest] {result}");
            return result;
        }

        public static string Create(string root)
        {
            List<PlaytestSession> sessions = Load(root);
            if (sessions.Count == 0) return $"Kayıt bulunamadı. Gelen klasörleri buraya koy: {root}/<tester adı>/";
            string path = Path.Combine(root, ReportFile);
            File.WriteAllText(path, ToMarkdown(PlaytestAnalysis.Run(sessions)));
            return $"{sessions.Count} oturum okundu, rapor: {path}";
        }

        /// <summary>Kökün altındaki her klasör bir tester. Aynı oturum iki kez kopyalandıysa bir kez sayılır.</summary>
        public static List<PlaytestSession> Load(string root)
        {
            var sessions = new List<PlaytestSession>();
            if (!Directory.Exists(root)) return sessions;
            var ids = new HashSet<string>();
            foreach (string tester in Directory.GetDirectories(root).OrderBy(d => d, StringComparer.Ordinal))
            foreach (string file in Directory.GetFiles(tester, PlaytestLogWriter.EventsFile, SearchOption.AllDirectories)
                         .OrderBy(f => f, StringComparer.Ordinal))
            {
                List<PlaytestEvent> events = PlaytestEventCodec.Read(File.ReadAllLines(file));
                if (events.Count == 0) continue;
                string id = events[0].sessionId;
                if (!string.IsNullOrEmpty(id) && !ids.Add(id)) continue;
                string directory = Path.GetDirectoryName(file);
                string moves = Path.Combine(directory, PlaytestLogWriter.MovesFile);
                sessions.Add(new PlaytestSession
                {
                    Tester = Path.GetFileName(tester),
                    Name = Path.GetFileName(directory),
                    Events = events,
                    Moves = File.Exists(moves) ? PlaytestMoves.Read(File.ReadAllBytes(moves)) : new List<PlaytestMoveBlock>()
                });
            }
            return sessions;
        }

        public static string ToMarkdown(PlaytestAnalysis analysis)
        {
            var text = new StringBuilder();
            int testers = analysis.Sessions.Select(s => s.Session.Tester).Distinct().Count();
            text.Append("# Playtest raporu\n\n");
            text.Append($"{testers} tester, {analysis.Sessions.Count} oturum, ");
            text.Append($"{Duration(analysis.Sessions.Sum(s => s.PlayedSeconds))} oynanış.\n\n");

            List<string> builds = analysis.Sessions.Select(s => BuildName(s.Session)).Distinct().ToList();
            text.Append($"Build: {string.Join("; ", builds)}\n\n");
            if (builds.Count > 1)
                text.Append("> **Dikkat:** Kayıtlar farklı build'lerden. Arada değişen odaların sayıları birbirine karışır.\n\n");
            if (analysis.SkippedMultiplayerScenes > 0)
                text.Append($"> Çok oyunculu {analysis.SkippedMultiplayerScenes} bölüm sayılmadı.\n\n");

            Rooms(text, analysis);
            Clusters(text, analysis);
            Sessions(text, analysis);
            return text.ToString();
        }

        private static void Rooms(StringBuilder text, PlaytestAnalysis analysis)
        {
            text.Append("## Odalar\n\n");
            text.Append("Oyuncu başına ölüme göre sıralı. Süreler oyun saatidir (pause sayılmaz). Retry, menüden yeniden başlatmadır ve ölüme katılmaz.\n\n");
            text.Append("| Oda | Giren | Oyuncu başına ölüm | Ölüm | Retry | Geçen | Ortanca geçme süresi | Burada bırakan | En sık neden | |\n");
            text.Append("|---|---|---|---|---|---|---|---|---|---|\n");
            foreach (PlaytestRoomStats room in analysis.Rooms)
            {
                string passed = $"{room.PassSeconds.Count}/{room.Entered.Count} (%{Mathf.RoundToInt(room.PassRate * 100f)})";
                string time = room.PassSeconds.Count > 0 ? Duration(room.MedianPassSeconds) : "–";
                string reason = room.Deaths.Count > 0 ? PlaytestAnalysis.MostCommonReason(room.Deaths.Select(d => d.death)) : "–";
                string note = room.Entered.Count < PlaytestAnalysis.EnoughPlayers ? "az veri" : "";
                text.Append($"| {RoomName(room)} | {room.Entered.Count} | **{Number(room.DeathsPerPlayer)}** | {room.Deaths.Count} | " +
                            $"{room.Retries} | {passed} | {time} | {room.Quit.Count} | {Cell(reason)} | {note} |\n");
            }
            text.Append("\n\"Geçen\", odadan daha önce girmediği bir odaya çıkandır. Oyunun son odası bu yüzden hep geçilmemiş görünür; orada bırakan, oyunu bitirmiş olabilir.\n\n");
        }

        private static void Clusters(StringBuilder text, PlaytestAnalysis analysis)
        {
            text.Append("## Ölüm noktaları\n\n");
            text.Append($"Birbirine {Number(PlaytestAnalysis.ClusterRadius)} birimden yakın ölümler tek satır. Konum, odanın kendi koordinatında.\n\n");
            bool any = false;
            foreach (PlaytestRoomStats room in analysis.Rooms)
            {
                List<PlaytestDeathCluster> clusters = room.Clusters.Where(c => c.Deaths > 1).Take(ClustersPerRoom).ToList();
                if (clusters.Count == 0) continue;
                any = true;
                text.Append($"**{RoomName(room)}** ({room.Deaths.Count} ölüm)\n\n");
                foreach (PlaytestDeathCluster c in clusters)
                    text.Append($"- {c.Reason}, ({Number(c.Center.x)}; {Number(c.Center.y)}): {c.Deaths} ölüm, {c.Players} oyuncu\n");
                text.Append("\n");
            }
            if (!any) text.Append("Aynı yerde birden çok ölüm yok.\n\n");
        }

        private static void Sessions(StringBuilder text, PlaytestAnalysis analysis)
        {
            text.Append("## Oturumlar\n\n");
            text.Append("| Tester | Oturum | Build | Oynanış | Görülen oda | Ölüm | Son oda | Son odada geçen | Kapanış |\n");
            text.Append("|---|---|---|---|---|---|---|---|---|\n");
            foreach (PlaytestSessionSummary s in analysis.Sessions)
                text.Append($"| {Cell(s.Session.Tester)} | {Cell(s.Session.Name)} | {BuildName(s.Session)} | {Duration(s.PlayedSeconds)} | " +
                            $"{s.RoomsSeen} | {s.Deaths} | {(s.LastRoom != null ? RoomName(s.LastRoom) : "–")} | " +
                            $"{(s.LastRoom != null ? Duration(s.LastRoomSeconds) : "–")} | " +
                            $"{(s.ClosedCleanly ? "normal" : "çöktü ya da zorla kapandı")} |\n");
        }

        private static string BuildName(PlaytestSession session)
        {
            PlaytestEvent start = session.Events.FirstOrDefault(e => e.type == PlaytestEvent.Session);
            PlaytestBuildInfo info = PlaytestBuildInfo.FromJson(start?.build);
            if (info == null || string.IsNullOrEmpty(info.builtAt)) return "bilinmiyor";
            return $"{info.builtAt} ({info.commit}{(info.hasLocalChanges ? " + değişiklik" : "")})";
        }

        private static string RoomName(PlaytestRoomStats room) => $"{Cell(room.Name)} (id {room.RoomId})";

        // Tablo hücresini bölmesin.
        private static string Cell(string value) => (value ?? "").Replace("|", "/").Replace("\r", " ").Replace("\n", " ");

        private static string Number(float value) => value.ToString("0.0", Numbers);

        private static string Duration(float seconds)
        {
            int total = Mathf.RoundToInt(seconds);
            if (total < 60) return $"{total} sn";
            if (total < 3600) return $"{total / 60} dk {total % 60} sn";
            return $"{total / 3600} sa {total / 60 % 60} dk";
        }
    }
}
