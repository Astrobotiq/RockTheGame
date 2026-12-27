using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.Playtest;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>PK2: gerçek sahnede oturum kaydı (docs/playtest-kaydi-plani.md).</summary>
    public class PlaytestRecorderTests : PlayerRuleTestBase
    {
        private string _root;
        private PlaytestRecorder _recorder;

        [SetUp]
        public void CreateRoot() => _root = Path.Combine(Path.GetTempPath(), "rtg-playtest-" + System.Guid.NewGuid().ToString("N"));

        [TearDown]
        public void DeleteRoot()
        {
            if (_recorder != null) Object.DestroyImmediate(_recorder.gameObject);
            if (File.Exists(_root)) File.Delete(_root);
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        [UnityTest]
        public IEnumerator RoomsAndDeath_AreWrittenInOrder_WithMovesUpToTheDeath()
        {
            var manager = Object.FindFirstObjectByType<RoomManager>();
            var health = Player.GetComponent<PlayerHealth>();
            Room original = manager.CurrentRoom;
            Room first = manager.GetRoom(1), second = manager.GetRoom(2);
            manager.TransitionToRoom(first);

            var log = PlaytestLogWriter.TryCreate("oturum", _root);
            string directory = log.Directory;
            _recorder = PlaytestRecorder.Create(log, "test");
            yield return new WaitForSeconds(0.5f);

            // Oyuncu odaların dışında, Origin'de: izleyici oda değiştirmez, geçişi test yapar.
            manager.TransitionToRoom(second);
            yield return new WaitForSeconds(6f); // bir bloktan uzun
            Vector2 deathPoint = RoomSpace.ToLocal(second.transform, (Vector2)Player.transform.position);
            health.NoteCause(PlayerHealth.CauseSun);
            health.Kill();

            float t = 0f;
            while (!Player.gameObject.activeInHierarchy && t < 8f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(Player.gameObject.activeInHierarchy, "oyuncu yeniden doğmadı");
            yield return new WaitForSeconds(3f); // yeniden doğuş sekansı bitsin
            Object.Destroy(_recorder.gameObject);
            yield return null;
            manager.TransitionToRoom(original);

            List<PlaytestEvent> events = PlaytestEventCodec.Read(File.ReadAllLines(Path.Combine(directory, PlaytestLogWriter.EventsFile)));
            CollectionAssert.AreEqual(
                new[] { PlaytestEvent.Session, PlaytestEvent.Scene, PlaytestEvent.Room, PlaytestEvent.Room, PlaytestEvent.Death },
                events.Take(5).Select(e => e.type).ToArray());
            Assert.AreEqual(PlaytestEvent.End, events[events.Count - 1].type);
            Assert.AreEqual(1, events[2].roomId);
            Assert.AreEqual(2, events[3].roomId);
            Assert.AreEqual(first.name, events[3].previousRoom);

            PlaytestEvent death = events[4];
            Assert.AreEqual(2, death.roomId);
            Assert.AreEqual(PlayerHealth.CauseSun, death.cause);
            Assert.AreEqual(deathPoint.x, death.x, 0.01f);
            Assert.AreEqual(deathPoint.y, death.y, 0.01f);
            Assert.AreEqual(6f, death.roomSeconds, 0.5f);

            List<PlaytestMoveBlock> blocks = PlaytestMoves.Read(File.ReadAllBytes(Path.Combine(directory, PlaytestLogWriter.MovesFile)));
            Assert.Greater(blocks.Count, 1);
            Assert.AreEqual(1f / 15f, blocks[0].Recording.FrameInterval, 1e-4f);
            for (int i = 1; i < blocks.Count; i++)
                Assert.AreEqual(blocks[i - 1].StartTime + blocks[i - 1].Recording.Frames.Count / 15f, blocks[i].StartTime, 0.01f,
                    "bloklar arasında boşluk yok");

            GhostRecording slice = PlaytestMoves.SliceBeforeDeath(blocks, death.t, 10f, out float start);
            Assert.IsNotNull(slice);
            Assert.AreEqual(6.5f, slice.Duration, 0.7f, "kayıt ölümden 6,5 sn önce başladı");
            Assert.AreEqual(death.t, start + slice.Duration, 0.15f, "son kare ölüm anında");
            RecordedFrame last = slice.Frames[slice.Frames.Count - 1];
            Assert.AreEqual(2, last.RoomId);
            Assert.Less(Vector2.Distance(deathPoint, last.Position), 3f);
        }

        [UnityTest]
        public IEnumerator UnwritableFolder_FallsBack_AndBrokenLogDoesNotStopTheGame()
        {
            // Kök yerinde bir dosya var: altında klasör açılamaz.
            File.WriteAllText(_root, "");
            LogAssert.Expect(LogType.Warning, new Regex(@"\[Playtest\]"));
            Assert.IsNull(PlaytestLogWriter.TryCreate("oturum", _root));

            string second = _root + "-yedek";
            try
            {
                LogAssert.Expect(LogType.Warning, new Regex(@"\[Playtest\]"));
                PlaytestLogWriter log = PlaytestLogWriter.TryCreate("oturum", _root, second);
                Assert.IsNotNull(log, "ikinci köke yazmalı");

                _recorder = PlaytestRecorder.Create(log, "test");
                yield return new WaitForSeconds(0.2f);
                log.Dispose(); // yazma hatası sonrası durum
                yield return null;
                yield return null;
                Assert.IsFalse(_recorder.enabled, "kayıt kapanır");
                Assert.IsTrue(Player.gameObject.activeInHierarchy);
            }
            finally
            {
                if (_recorder != null) Object.DestroyImmediate(_recorder.gameObject);
                if (Directory.Exists(second)) Directory.Delete(second, true);
            }
        }
    }
}
