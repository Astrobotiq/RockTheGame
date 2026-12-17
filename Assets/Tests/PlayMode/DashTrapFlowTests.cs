using System.Collections;
using System.Collections.Generic;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.Multiplayer.Hud;
using New_Scripts.Multiplayer.Messages;
using New_Scripts.Multiplayer.Penalty;
using New_Scripts.Multiplayer.Session;
using New_Scripts.Multiplayer.Trap;
using New_Scripts.Player;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Dash tuzağı gerçek sahnede (docs/multiplayer-dash-tuzagi-plani.md) — İNSAN ONAYI BEKLİYOR (CLAUDE.md kural 3):
    /// tuzak büyürken öldürmez, sonra bir kez öldürür; başka ölümde ve oda sıfırlamada kalır; hak varken dash çizgi olur.
    /// </summary>
    public class DashTrapFlowTests
    {
        private const float Timeout = 10f;

        private PlayerController _player;
        private PlayerHealth _health;
        private RoomManager _roomManager;
        private RaceSession _session;
        private DashTrapField _field;
        private DashTrapRecorder _recorder;
        private readonly List<IRaceMessage> _sent = new List<IRaceMessage>();
        private int _deaths;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (Object.FindFirstObjectByType<PlayerController>() == null)
            {
                SceneManager.LoadScene("NewScene");
                yield return null;
                yield return new WaitForSeconds(0.5f);
            }

            _player = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            _roomManager = Object.FindFirstObjectByType<RoomManager>(FindObjectsInactive.Include);
            _health = _player.GetComponent<PlayerHealth>();
            _health.OnDeath += CountDeath;
            _sent.Clear();
            _deaths = 0;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _health.OnDeath -= CountDeath;
            if (_field != null) Object.Destroy(_field.gameObject);
            if (_recorder != null) Object.Destroy(_recorder.gameObject);
            yield return WaitRespawned();
        }

        private void CountDeath() => _deaths++;

        private static Room RoomById(int id)
        {
            foreach (var room in Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (room.RoomId == id) return room;
            return null;
        }

        private IEnumerator StartIn(int roomId)
        {
            yield return WaitRespawned();
            var room = RoomById(roomId);
            _roomManager.TransitionToRoom(room);
            _player.OnStartRespawn();
            _player.transform.position = room.InitialCheckpoint.transform.position;
            room.InitialCheckpoint.ActivateCheckpoint();
            _player.OnEndRespawn();
            yield return new WaitForSeconds(0.6f); // zemine insin

            _session = new RaceSession(RaceMode.Race);
            _session.OnLocalRoomEntered(roomId);
            _field = DashTrapField.Create(_session, _health, RoomById, Color.red, message => _sent.Add(message));
        }

        private IEnumerator WaitRespawned()
        {
            float end = Time.realtimeSinceStartup + Timeout;
            while ((!_player.gameObject.activeSelf || _player.IsPaused) && Time.realtimeSinceStartup < end) yield return null;
        }

        // Oyuncunun üstünden geçen yatay tuzak.
        private DashTrap SendTrapAt(Vector2 center, int roomId, int id)
        {
            _session.Receive(new DashTrapMessage
                { TrapId = id, RoomId = roomId, Start = center - Vector2.right * 2.5f, End = center + Vector2.right * 2.5f });
            return _field.Traps[_field.Traps.Count - 1];
        }

        [UnityTest]
        public IEnumerator Trap_InCurrentRoom_GrowsHarmlesslyThenKills()
        {
            yield return StartIn(3);

            var trap = SendTrapAt(_player.PlayerRigidbody.position, 3, 1);
            Assert.IsTrue(trap.IsGrowing);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, _deaths, "büyürken öldürmemeli");

            float end = Time.realtimeSinceStartup + 3f;
            while (_deaths == 0 && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(1, _deaths, "büyüyünce öldürmeli");
        }

        [UnityTest]
        public IEnumerator Trap_KillsOnlyOnce_AndReportsIt()
        {
            yield return StartIn(3);
            SendTrapAt(_player.PlayerRigidbody.position, 3, 7);

            float end = Time.realtimeSinceStartup + 4f;
            while (_deaths == 0 && Time.realtimeSinceStartup < end) yield return null;
            yield return WaitRespawned();
            yield return new WaitForSeconds(1f); // aynı yerde (checkpoint) doğdu

            Assert.AreEqual(1, _deaths, "aynı tuzak ikinci kez öldürmemeli");
            Assert.IsEmpty(_field.Traps);
            Assert.AreEqual(1, _sent.Count);
            Assert.AreEqual(7, ((TrapSprungMessage)_sent[0]).TrapId);
        }

        [UnityTest]
        public IEnumerator Trap_OtherDeath_AndRoomReset_LeaveItInPlace()
        {
            yield return StartIn(3);
            var trap = SendTrapAt(RoomById(2).InitialCheckpoint.transform.position, 2, 1);
            Assert.IsFalse(trap.IsGrowing, "başka odaya kurulan tuzak doğrudan tam boy");

            _health.Kill();
            yield return WaitRespawned();
            LevelResetManager.Instance.ResetAll();
            RoomStateReset.ResetRoom(RoomById(2));
            yield return null;

            Assert.AreEqual(1, _field.Traps.Count);
            Assert.IsTrue(trap != null);
            Assert.IsEmpty(_sent);
        }

        [UnityTest]
        public IEnumerator Trap_InSleepingRoom_SleepsWithItAndWakesDeadly()
        {
            yield return StartIn(3);
            var trap = SendTrapAt(RoomById(10).InitialCheckpoint.transform.position, 10, 1);

            Assert.IsFalse(trap.gameObject.activeInHierarchy, "uyuyan odada tuzak da uyur");
            _roomManager.TransitionToRoom(RoomById(10));
            yield return null;

            Assert.IsTrue(trap.gameObject.activeInHierarchy);
            Assert.IsTrue(trap.GetComponent<PolygonCollider2D>().enabled);
        }

        [UnityTest]
        public IEnumerator Dash_WithCharge_SendsTheTravelledLine()
        {
            yield return StartIn(3);
            _session.Receive(new RoomEnteredMessage { RoomId = 1 });
            for (int room = 1; room <= 3; room++) _session.OnLocalFlagReached(room);
            Assert.AreEqual(1, _session.LocalTrapCharges, "ön koşul: önde");
            var sent = new List<IRaceMessage>();
            _recorder = DashTrapRecorder.Create(_player, _session, RoomById, () => false, messages => sent.AddRange(messages));

            Vector2 start = _player.PlayerRigidbody.position;
            _player.TransitionToState(new DashState(_player, Vector2.up));
            yield return new WaitForSeconds(0.5f);

            Assert.AreEqual(1, sent.Count);
            var trap = (DashTrapMessage)sent[0];
            Assert.AreEqual(3, trap.RoomId);
            Assert.Less(Vector2.Distance(start, trap.Start), 0.2f, "başlangıç dash'in başladığı nokta");
            Assert.That(trap.End.y - trap.Start.y, Is.InRange(_player.Stats.DashDistance * 0.8f, _player.Stats.DashDistance * 1.1f));
            Assert.AreEqual(0, _session.LocalTrapCharges);
        }

        [UnityTest]
        public IEnumerator Track_TrapShowsSpikeMarkAndNoPenaltyBand()
        {
            var track = RaceTrackView.Create();
            try
            {
                var state = new RaceTrackState
                    { TotalRooms = 21, LocalRoom = 8, RivalRoom = 5, LocalFlags = 2, ShowFlags = true, LocalIsHost = true };
                track.Present(state);
                Assert.IsFalse(track.TrapMarkShown);

                state.LocalFlags = 0;
                state.LocalEarnedTrap = true;
                state.TrapCharges = 1;
                float end = Time.unscaledTime + 0.8f; // ceza bekleyişi 0,45 sn
                while (Time.unscaledTime < end)
                {
                    track.Present(state);
                    yield return null;
                }

                Assert.IsFalse(track.BandShown, "tuzakta ceza bandı olmamalı");
                Assert.IsTrue(track.TrapMarkShown);
                Assert.AreEqual("", track.TrapCountString);

                state.TrapCharges = 2;
                track.Present(state);
                Assert.AreEqual("x2", track.TrapCountString);

                state.TrapCharges = 0;
                track.Present(state);
                Assert.IsFalse(track.TrapMarkShown);

                track.ShowTrapSprung();
                yield return null;
                Assert.IsTrue(track.BandShown);
            }
            finally { Object.Destroy(track.gameObject); }
        }
    }
}
