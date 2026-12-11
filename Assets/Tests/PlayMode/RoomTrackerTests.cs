using System.Collections;
using System.Reflection;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Oda sınırı geçişi (RoomTracker) gerçek sahnede. docs/oda-gecis-uygulama-plani.md → OG3.
    /// </summary>
    public class RoomTrackerTests
    {
        private const float Timeout = 8f;

        private PlayerController _player;
        private RoomManager _roomManager;
        private RoomTracker _tracker;
        private RoomTransitionCoordinator _coordinator;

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
            _coordinator = Object.FindFirstObjectByType<RoomTransitionCoordinator>(FindObjectsInactive.Include);
            Assert.IsNotNull(_player);
            Assert.IsNotNull(_roomManager);
            Assert.IsNotNull(_coordinator);
            _tracker = _roomManager.GetComponent<RoomTracker>();
            Assert.IsNotNull(_tracker, "RoomManager izleyiciyi kendisi eklemeli");

            // Önceki testin geçişi bitsin.
            float t = 0f;
            while (_coordinator.IsTransitioning && t < Timeout) { t += Time.deltaTime; yield return null; }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!_player.gameObject.activeSelf) _player.gameObject.SetActive(true);
            yield return null;
        }

        private static Room RoomById(int id)
        {
            foreach (var room in Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (room.RoomId == id) return room;
            Assert.Fail($"Oda {id} sahnede yok");
            return null;
        }

        private void PlaceIn(Room room)
        {
            _roomManager.TransitionToRoom(room);
            _player.OnStartRespawn();
            _player.transform.position = room.InitialCheckpoint.transform.position;
            _player.OnEndRespawn();
        }

        private IEnumerator WaitIdle()
        {
            yield return null;
            float t = 0f;
            while (_coordinator.IsTransitioning && t < Timeout) { t += Time.deltaTime; yield return null; }
            yield return null;
        }

        private void Teleport(Vector2 position)
        {
            _player.transform.position = position;
            Physics2D.SyncTransforms();
        }

        private static bool IsActivated(Checkpoint checkpoint) =>
            (bool)typeof(Checkpoint).GetField("_isActivated", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(checkpoint);

        [UnityTest]
        public IEnumerator WalkAcrossSeam_ChangesCurrentRoom()
        {
            Room one = RoomById(1), two = RoomById(2);
            PlaceIn(one);
            yield return WaitIdle();

            Vector2 inTwo = two.InitialCheckpoint.transform.position;
            Teleport(inTwo);
            _tracker.Evaluate();

            float t = 0f;
            while (_roomManager.CurrentRoom != two && t < Timeout) { t += Time.deltaTime; yield return null; }

            Assert.AreEqual(2, _roomManager.CurrentRoom.RoomId);
            Assert.IsTrue(IsActivated(two.FindNearestCheckpoint(inTwo)), "oda 2'nin en yakın checkpoint'i etkinleşmeli");
        }

        [UnityTest]
        public IEnumerator Tracker_WhileTransitioning_DoesNothing()
        {
            Room one = RoomById(1), two = RoomById(2), three = RoomById(3);
            PlaceIn(one);
            yield return WaitIdle();

            Teleport(two.InitialCheckpoint.transform.position);
            _tracker.Evaluate();
            Assert.IsTrue(_coordinator.IsTransitioning, "geçiş başlamalı");

            // Geçiş sürerken oyuncu oda 3'e taşınır; izleyici karışmamalı.
            Teleport(three.InitialCheckpoint.transform.position);
            _tracker.Evaluate();

            float t = 0f;
            while (_roomManager.CurrentRoom == one && t < Timeout) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(2, _roomManager.CurrentRoom.RoomId, "hedef değişmemeli");
        }

        [UnityTest]
        public IEnumerator Respawn_InOtherRoom_SnapsWithoutPan()
        {
            Room one = RoomById(1), two = RoomById(2);
            PlaceIn(two);
            yield return WaitIdle();

            var respawn = Object.FindFirstObjectByType<RespawnManager>(FindObjectsInactive.Include);
            typeof(RespawnManager).GetField("_currentRespawnPoint", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(respawn, one.InitialCheckpoint.transform);

            _player.GetComponent<PlayerHealth>().Kill();

            bool everTransitioned = false;
            float t = 0f;
            while ((!_player.gameObject.activeSelf || _player.IsPaused) && t < 15f)
            {
                everTransitioned |= _coordinator.IsTransitioning;
                t += Time.deltaTime;
                yield return null;
            }

            Assert.AreEqual(1, _roomManager.CurrentRoom.RoomId, "respawn odası güncel oda olmalı");
            Assert.IsFalse(everTransitioned, "kamera kayması (geçiş) olmamalı");
        }
    }
}
