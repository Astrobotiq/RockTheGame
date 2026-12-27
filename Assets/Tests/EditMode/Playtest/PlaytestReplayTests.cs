using System.Collections.Generic;
using System.Linq;
using New_Scripts.Editor;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Playtest;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.Playtest
{
    /// <summary>PK5: ölümden önceki hareketin sahneye oturması (docs/systems/playtest-kaydi.md).</summary>
    public class PlaytestReplayTests
    {
        private readonly Dictionary<int, Transform> _rooms = new Dictionary<int, Transform>();

        [SetUp]
        public void SetUp()
        {
            AddRoom(1, new Vector2(100f, 0f));
            AddRoom(2, new Vector2(140f, 10f));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Transform room in _rooms.Values) Object.DestroyImmediate(room.gameObject);
            _rooms.Clear();
        }

        private void AddRoom(int id, Vector2 position)
        {
            _rooms[id] = new GameObject("Oda-" + id).transform;
            _rooms[id].position = position;
        }

        private Transform Room(int id) => _rooms.TryGetValue(id, out Transform room) ? room : null;

        /// <summary>2 saniye: ilk yarısı <paramref name="firstRoom"/> odasında x = 30…, ikinci yarısı oda 2'de x = 0…; ölüm (12, 3).</summary>
        private static PlaytestDeath Death(int firstRoom)
        {
            var recording = new GhostRecording(0.1f);
            for (int i = 0; i < 20; i++)
                recording.Frames.Add(new RecordedFrame
                {
                    RoomId = i < 10 ? firstRoom : 2,
                    Position = new Vector2(i < 10 ? 30f + i : i - 10, i < 10 ? 10f : 0f),
                    RightAnchor = new Vector2(1f, 2f)
                });
            var session = new PlaytestSession { Tester = "ada", Name = "1" };
            session.Moves.Add(new PlaytestMoveBlock(0f, recording));
            return new PlaytestDeath
            {
                Session = session, Scene = "OyunSirasi",
                Event = new PlaytestEvent { type = PlaytestEvent.Death, t = 1.95f, roomId = 2, x = 12f, y = 3f }
            };
        }

        [Test]
        public void ToWorld_SpansTwoRooms_AndEndsAtTheDeathPoint()
        {
            GhostRecording world = PlaytestReplay.ToWorld(Death(1), Room);

            Assert.AreEqual(21, world.Frames.Count);
            Assert.AreEqual(new Vector2(130f, 10f), world.Frames[0].Position);
            Assert.AreEqual(new Vector2(139f, 10f), world.Frames[9].Position);
            Assert.AreEqual(new Vector2(140f, 10f), world.Frames[10].Position, "oda değişiminde sıçrama yok");
            Assert.AreEqual(new Vector2(101f, 2f), world.Frames[0].RightAnchor);
            Assert.AreEqual(new Vector2(141f, 12f), world.Frames[10].RightAnchor);

            Assert.IsTrue(GhostRecordingSampler.TrySample(world, world.Duration, out GhostPose end));
            Assert.AreEqual(new Vector2(152f, 13f), end.Position);
        }

        [Test]
        public void ToWorld_DropsFramesBeforeAMissingRoom()
        {
            GhostRecording world = PlaytestReplay.ToWorld(Death(99), Room);

            Assert.AreEqual(11, world.Frames.Count);
            Assert.AreEqual(new Vector2(140f, 10f), world.Frames[0].Position);
        }

        [Test]
        public void ToWorld_WithoutDeathRoomOrMoves_IsNull()
        {
            PlaytestDeath death = Death(1);
            Assert.IsNull(PlaytestReplay.ToWorld(death, id => null));
            death.Session.Moves.Clear();
            Assert.IsNull(PlaytestReplay.ToWorld(death, Room));
        }

        [Test]
        public void TrySample_FastDashAt15Hz_IsNotATeleport()
        {
            var recording = new GhostRecording(1f / 15f);
            foreach (float x in new[] { 0f, 4f, 20f }) recording.Frames.Add(new RecordedFrame { Position = new Vector2(x, 0f) });

            PlaytestReplay.TrySample(recording, 0.5f / 15f, out GhostPose dash);
            PlaytestReplay.TrySample(recording, 1.5f / 15f, out GhostPose teleport);

            Assert.AreEqual(2f, dash.Position.x, 1e-3f);
            Assert.AreEqual(4f, teleport.Position.x, 1e-3f);
        }

        [Test]
        public void Deaths_SkipMultiplayer_AndKeepTheirScene()
        {
            PlaytestEvent Scene(string name, string mode) => new PlaytestEvent { type = PlaytestEvent.Scene, scene = name, mode = mode };
            PlaytestEvent Die(int room) => new PlaytestEvent { type = PlaytestEvent.Death, roomId = room };
            var session = new PlaytestSession();
            session.Events.AddRange(new[] { Scene("A", "single"), Die(1), Scene("A", "multiplayer"), Die(2), Scene("B", "single"), Die(3) });

            List<PlaytestDeath> deaths = PlaytestReplay.Deaths(new[] { session });

            Assert.AreEqual(new[] { "A1", "B3" }, deaths.Select(d => d.Scene + d.Event.roomId).ToArray());
        }

        [Test]
        public void RoomChanged_ComparesWithTheBuild()
        {
            var build = new PlaytestBuildInfo();
            build.rooms.Add(new PlaytestRoomHash { prefab = "RoomNew-7 Variant", hash = "eski" });

            Assert.AreEqual(false, PlaytestReplay.RoomChanged(build, "RoomNew-7", _ => "eski"));
            Assert.AreEqual(true, PlaytestReplay.RoomChanged(build, "RoomNew-7", _ => "yeni"));
            Assert.IsNull(PlaytestReplay.RoomChanged(build, "RoomNew-8", _ => "yeni"));
            Assert.IsNull(PlaytestReplay.RoomChanged(null, "RoomNew-7", _ => "yeni"));
        }
    }
}
