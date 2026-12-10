using System.IO;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.SelfRace
{
    public class SelfRaceStoreTests
    {
        private string _dir;

        [SetUp]
        public void SetUp() => _dir = Path.Combine(Path.GetTempPath(), "rtg-selfrace-" + System.Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static GhostRecording Recording(float x)
        {
            var recording = new GhostRecording(0.1f) { Duration = 2.5f };
            recording.Frames.Add(new RecordedFrame { RoomId = 24, Position = new Vector2(x, 1f) });
            return recording;
        }

        [Test]
        public void SaveThenLoad_RoundTrips_AndOverwrites()
        {
            var store = new SelfRaceStore(_dir);
            Assert.IsFalse(store.TryLoad("room24", out _));

            store.Save("room24", Recording(1f));
            store.Save("room24", Recording(7f)); // kayıt bir kez; yeniden bitiş eskinin üstüne yazar

            Assert.IsTrue(store.TryLoad("room24", out var loaded));
            Assert.AreEqual(7f, loaded.Frames[0].Position.x);
            Assert.AreEqual(2.5f, loaded.Duration);
            Assert.IsFalse(File.Exists(store.PathFor("room24") + ".tmp"));
        }

        [Test]
        public void CorruptFile_LoadsAsMissing()
        {
            var store = new SelfRaceStore(_dir);
            Directory.CreateDirectory(_dir);
            File.WriteAllBytes(store.PathFor("room24"), new byte[] { 9, 9, 9 });
            Assert.IsFalse(store.TryLoad("room24", out var recording));
            Assert.IsNull(recording);
        }

        [Test]
        public void Delete_AndDeleteAll()
        {
            var store = new SelfRaceStore(_dir);
            store.Save("a", Recording(1f));
            store.Save("b", Recording(1f));
            store.Delete("a");
            Assert.IsFalse(store.Exists("a"));
            Assert.IsTrue(store.Exists("b"));
            Assert.AreEqual(1, store.DeleteAll());
            Assert.IsFalse(store.Exists("b"));
        }

        [Test]
        public void InvalidCourseId_Throws()
        {
            var store = new SelfRaceStore(_dir);
            Assert.Throws<System.ArgumentException>(() => store.PathFor(""));
            Assert.Throws<System.ArgumentException>(() => store.PathFor("a/b"));
        }
    }

    public class RoomSpaceTests
    {
        private GameObject _room24;
        private GameObject _room25;

        [SetUp]
        public void SetUp()
        {
            _room24 = new GameObject("room24");
            _room25 = new GameObject("room25");
            _room24.transform.position = new Vector3(0f, 0f, 0f);
            _room25.transform.position = new Vector3(120f, -40f, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_room24);
            Object.DestroyImmediate(_room25);
        }

        [Test]
        public void FrameRecordedInOneRoom_PlaysAtSameSpotInOther()
        {
            _room24.transform.position = new Vector3(10f, 5f, 0f);
            var world = new RecordedFrame
            {
                Position = new Vector2(13f, 7f), LeftAnchor = new Vector2(20f, 15f), RightAnchor = null, Speed = 4f
            };

            RecordedFrame local = RoomSpace.ToLocal(_room24.transform, world);
            Assert.AreEqual(new Vector2(3f, 2f), local.Position);
            Assert.AreEqual(new Vector2(10f, 10f), local.LeftAnchor);
            Assert.IsNull(local.RightAnchor);
            Assert.AreEqual(4f, local.Speed);

            var pose = new GhostPose { Position = local.Position, LeftAnchor = local.LeftAnchor, RightAnchor = new Vector2(1f, 1f) };
            GhostPose inRace = RoomSpace.ToWorld(_room25.transform, pose);
            Assert.AreEqual(new Vector2(123f, -38f), inRace.Position);
            Assert.AreEqual(new Vector2(130f, -30f), inRace.LeftAnchor);
            Assert.AreEqual(new Vector2(121f, -39f), inRace.RightAnchor);
        }
    }
}
