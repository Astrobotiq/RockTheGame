using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using New_Scripts.Editor;
using New_Scripts.Playtest;
using New_Scripts.SelfRace;
using NUnit.Framework;

namespace RockTheGame.Tests.Playtest
{
    /// <summary>PK4: oturumlardan oda oda sayılar (docs/playtest-kaydi-plani.md).</summary>
    public class PlaytestReportTests
    {
        private static PlaytestEvent Scene(float t, string mode = "single") =>
            new PlaytestEvent { type = PlaytestEvent.Scene, t = t, scene = "OyunSirasi", mode = mode };

        private static PlaytestEvent Room(float t, int id) =>
            new PlaytestEvent { type = PlaytestEvent.Room, t = t, roomId = id, room = "Oda-" + id };

        private static PlaytestEvent Death(float t, int id, float x, string cause = "hazard", string killer = "Diken") =>
            new PlaytestEvent { type = PlaytestEvent.Death, t = t, roomId = id, room = "Oda-" + id, x = x, cause = cause, killer = killer };

        private static PlaytestEvent End(float t) => new PlaytestEvent { type = PlaytestEvent.End, t = t };

        private static PlaytestSession Session(string tester, string name, params PlaytestEvent[] events) =>
            new PlaytestSession { Tester = tester, Name = name, Events = events.ToList() };

        private static PlaytestMoveBlock Moves(float start, float seconds)
        {
            var recording = new GhostRecording(0.5f);
            for (int i = 0; i < seconds / 0.5f; i++) recording.Frames.Add(new RecordedFrame());
            return new PlaytestMoveBlock(start, recording);
        }

        private static PlaytestRoomStats Find(PlaytestAnalysis analysis, int id) => analysis.Rooms.Single(r => r.RoomId == id);

        /// <summary>Ada: 1 → 2 → geri 1 → 2 → 3, oda 2'de iki ölüm ve bir Retry. Can: oda 2'de dört ölüp bırakır.</summary>
        private static PlaytestAnalysis TwoSessions() => PlaytestAnalysis.Run(new[]
        {
            Session("ada", "1", Scene(0f), Room(0f, 1), Room(10f, 2), Death(15f, 2, 5f), Death(20f, 2, 6f),
                Death(22f, 2, 0f, "retry", ""), Room(30f, 1), Room(35f, 2), Room(45f, 3), End(50f)),
            Session("can", "1", Scene(0f), Room(0f, 1), Death(3f, 1, 0f, "sun", ""), Room(20f, 2), Death(25f, 2, 5.5f),
                Death(30f, 2, 5.2f), Death(35f, 2, 40f, "hazard", "Asit"), Death(40f, 2, 5.1f))
        });

        [Test]
        public void CountsPerRoom()
        {
            PlaytestAnalysis analysis = TwoSessions();

            PlaytestRoomStats two = Find(analysis, 2);
            Assert.AreEqual(2, two.Entered.Count);
            Assert.AreEqual(6, two.Deaths.Count, "Retry ölüme katılmaz");
            Assert.AreEqual(1, two.Retries);
            Assert.AreEqual(3f, two.DeathsPerPlayer);
            Assert.AreEqual(0.5f, two.PassRate);
            Assert.AreEqual(30f, two.MedianPassSeconds, 1e-3f, "20 sn + geri dönüşten sonra 10 sn; oda 1'de geçen süre yok");
            CollectionAssert.AreEquivalent(new[] { "can" }, two.Quit);

            PlaytestRoomStats one = Find(analysis, 1);
            Assert.AreEqual(1f, one.PassRate);
            Assert.AreEqual(15f, one.MedianPassSeconds, 1e-3f, "10 ve 20'nin ortası");
            Assert.AreEqual(0.5f, one.DeathsPerPlayer);

            Assert.AreEqual(0f, Find(analysis, 3).PassRate);
            CollectionAssert.AreEquivalent(new[] { "ada" }, Find(analysis, 3).Quit);
            Assert.AreEqual(new[] { 2, 1, 3 }, analysis.Rooms.Select(r => r.RoomId).ToArray(), "oyuncu başına ölüme göre");
        }

        [Test]
        public void ClustersNearbyDeaths()
        {
            List<PlaytestDeathCluster> clusters = Find(TwoSessions(), 2).Clusters;

            Assert.AreEqual(2, clusters.Count);
            Assert.AreEqual(5, clusters[0].Deaths);
            Assert.AreEqual(2, clusters[0].Players);
            Assert.AreEqual("Diken", clusters[0].Reason);
            Assert.AreEqual(5.36f, clusters[0].Center.x, 1e-3f);
            Assert.AreEqual("Asit", clusters[1].Reason);
        }

        [Test]
        public void SummarisesSessions()
        {
            PlaytestAnalysis analysis = TwoSessions();

            PlaytestSessionSummary ada = analysis.Sessions[0], can = analysis.Sessions[1];
            Assert.IsTrue(ada.ClosedCleanly);
            Assert.AreEqual(3, ada.RoomsSeen);
            Assert.AreEqual(50f, ada.PlayedSeconds, 1e-3f);
            Assert.IsFalse(can.ClosedCleanly);
            Assert.AreEqual(2, can.LastRoom.RoomId);
            Assert.AreEqual(20f, can.LastRoomSeconds, 1e-3f);
        }

        [Test]
        public void QuitRoom_IsFromTheLastSessionOnly()
        {
            PlaytestAnalysis analysis = PlaytestAnalysis.Run(new[]
            {
                Session("ada", "2026-12-28", Scene(0f), Room(0f, 1), Room(5f, 2), Room(9f, 3)),
                Session("ada", "2026-12-27", Scene(0f), Room(0f, 1), Room(5f, 2))
            });

            Assert.IsEmpty(Find(analysis, 2).Quit);
            CollectionAssert.AreEquivalent(new[] { "ada" }, Find(analysis, 3).Quit);
            Assert.AreEqual(1, Find(analysis, 1).Entered.Count, "iki oturum, bir oyuncu");
        }

        [Test]
        public void MultiplayerScenes_AreSkipped()
        {
            PlaytestAnalysis analysis = PlaytestAnalysis.Run(new[]
            {
                Session("ada", "1", Scene(0f, "multiplayer"), Room(0f, 1), Death(2f, 1, 0f), Scene(10f), Room(10f, 2), End(20f))
            });

            Assert.AreEqual(1, analysis.SkippedMultiplayerScenes);
            Assert.AreEqual(2, analysis.Rooms.Single().RoomId);
            Assert.AreEqual(10f, analysis.Sessions[0].PlayedSeconds, 1e-3f);
        }

        [Test]
        public void MenuTime_IsNotPlayTime_AndCrashCountsMovesAfterLastEvent()
        {
            var menu = Session("ada", "1", Scene(0f), Room(0f, 1), End(500f));
            menu.Moves.Add(Moves(0f, 20f)); // sonra ana menüde bekledi
            var crash = Session("can", "1", Scene(0f), Room(0f, 1));
            crash.Moves.Add(Moves(0f, 30f));

            PlaytestAnalysis analysis = PlaytestAnalysis.Run(new[] { menu, crash });

            Assert.AreEqual(20f, analysis.Sessions[0].LastRoomSeconds, 1e-3f);
            Assert.AreEqual(30f, analysis.Sessions[1].LastRoomSeconds, 1e-3f);
        }

        [Test]
        public void Report_FromFiles_SkipsCopiedSession()
        {
            string root = Path.Combine(Path.GetTempPath(), "rtg-rapor-" + Guid.NewGuid().ToString("N"));
            try
            {
                foreach (string folder in new[] { "ada/PlaytestKayitlari", "ada/PlaytestKayitlari - Kopya", "can/zip/PlaytestKayitlari" })
                {
                    using PlaytestLogWriter log = PlaytestLogWriter.TryCreate("oturum", Path.Combine(root, folder));
                    log.Write(new PlaytestEvent { type = PlaytestEvent.Session, sessionId = folder.Substring(0, 3) });
                    log.Write(Scene(0f));
                    log.Write(Room(0f, 1));
                    log.Write(Death(1f, 1, 2f, "hazard", "Diken|sol"));
                    log.Write(Moves(0f, 5f));
                }

                StringAssert.StartsWith("2 oturum", PlaytestReport.Create(root));
                string report = File.ReadAllText(Path.Combine(root, PlaytestReport.ReportFile));

                StringAssert.Contains("2 tester, 2 oturum, 10 sn", report);
                StringAssert.Contains("| Oda-1 (id 1) | 2 | **1,0** | 2 | 0 | 0/2 (%0) | – | 2 | Diken/sol | az veri |", report);
                StringAssert.Contains("2 ölüm, 2 oyuncu", report);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void Report_NoData_WritesNothing()
        {
            string root = Path.Combine(Path.GetTempPath(), "rtg-rapor-yok-" + Guid.NewGuid().ToString("N"));

            StringAssert.StartsWith("Kayıt bulunamadı", PlaytestReport.Create(root));
            Assert.IsFalse(Directory.Exists(root));
        }
    }
}
