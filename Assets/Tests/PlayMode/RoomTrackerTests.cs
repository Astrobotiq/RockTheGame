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
        private readonly System.Collections.Generic.List<RoomExitMarker> _markers = new System.Collections.Generic.List<RoomExitMarker>();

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
            foreach (var marker in _markers)
                if (marker != null) Object.Destroy(marker.gameObject);
            _markers.Clear();
            yield return null;

            // Sıradaki test temiz başlasın: bekleyen geçiş bitsin, oyuncu oda 1'e dönsün (izleyici sonradan geçiş başlatmasın).
            yield return WaitIdle();
            PlaceIn(RoomById(1));
            yield return WaitIdle();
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

        // ---- Çıkış işaretleri (OG4) ----

        private RoomExitMarker MakeMarker(Room parent, Vector2 center, ExitMarkerMode mode, Room target = null, Checkpoint cp = null)
        {
            var go = new GameObject("TestMarker");
            go.transform.SetParent(parent.transform, true);
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = new Vector2(8f, 8f);
            var marker = go.AddComponent<RoomExitMarker>();
            marker.Configure(mode, target, cp);
            Physics2D.SyncTransforms();
            _markers.Add(marker);
            return marker;
        }

        private static void ResetCheckpoint(Checkpoint c) =>
            typeof(Checkpoint).GetField("_isActivated", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(c, false);

        [UnityTest]
        public IEnumerator MarkerNoTransition_BlocksTransition()
        {
            Room one = RoomById(1), two = RoomById(2);
            PlaceIn(one);
            yield return WaitIdle();

            Vector2 inTwo = two.InitialCheckpoint.transform.position;
            var marker = MakeMarker(one, inTwo, ExitMarkerMode.NoTransition);
            // Oda 2 oda 1'in komşusu değil (uzakta, uyuyor): oyuncu checkpoint'te zemin bulamayıp düşer. 8x8 kutudan
            // çıkarsa işaret artık uygulanmaz ve geçiş başlar; test düşüşe dayanıklı olsun diye kutu büyük.
            marker.GetComponent<BoxCollider2D>().size = new Vector2(60f, 60f);
            Teleport(inTwo);
            _tracker.Evaluate();

            // Oda 2 oda 1'in komşusu değil, uyuyor: zemini yok. Oyuncu serbest düşüşle 0.3 sn'de ~4 birim
            // iner ve 8x8 kutudan çıkar; o zaman geçiş doğrudur. İşaretin içinde kalmayı ölçmek için her adımda geri koy.
            float t = 0f;
            while (t < 0.3f)
            {
                Teleport(inTwo);
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
            }

            bool transitioned = _coordinator.IsTransitioning;
            int current = _roomManager.CurrentRoom.RoomId;
            Object.Destroy(marker.gameObject);
            Assert.IsFalse(transitioned);
            Assert.AreEqual(1, current);
        }

        [UnityTest]
        public IEnumerator MarkerToRoom_ForcesTarget()
        {
            Room one = RoomById(1), two = RoomById(2), three = RoomById(3);
            PlaceIn(one);
            yield return WaitIdle();

            Vector2 inTwo = two.InitialCheckpoint.transform.position;
            var marker = MakeMarker(one, inTwo, ExitMarkerMode.ToRoom, three);
            // Üçe geçilince oyuncu hâlâ 2'nin içinde olduğundan izleyici sonra 2'ye döner; ilk değişim ölçülür.
            int firstChange = -1;
            void OnChanged(Room r) { if (firstChange < 0) firstChange = r.RoomId; }
            _roomManager.CurrentRoomChanged += OnChanged;
            Teleport(inTwo);
            _tracker.Evaluate();

            float t = 0f;
            while (firstChange < 0 && t < Timeout) { t += Time.deltaTime; yield return null; }
            _roomManager.CurrentRoomChanged -= OnChanged;
            int current = firstChange;
            Object.Destroy(marker.gameObject);
            Assert.AreEqual(3, current);
        }

        [UnityTest]
        public IEnumerator MarkerCheckpoint_OverridesNearest()
        {
            Room one = RoomById(1), two = RoomById(2);
            PlaceIn(one);
            yield return WaitIdle();

            Vector2 inTwo = two.InitialCheckpoint.transform.position;
            Checkpoint nearest = two.FindNearestCheckpoint(inTwo);
            Checkpoint other = RoomById(5).InitialCheckpoint;
            ResetCheckpoint(nearest);
            ResetCheckpoint(other);

            var marker = MakeMarker(one, inTwo, ExitMarkerMode.ToRoom, two, other);
            Teleport(inTwo);
            _tracker.Evaluate();

            float t = 0f;
            while (_roomManager.CurrentRoom == one && t < Timeout) { t += Time.deltaTime; yield return null; }
            Object.Destroy(marker.gameObject);
            Assert.IsTrue(IsActivated(other), "işaretin checkpoint'i etkinleşmeli");
            Assert.IsFalse(IsActivated(nearest), "en yakın checkpoint etkinleşmemeli");
        }

        [UnityTest]
        public IEnumerator OpenTop_LeavingBounds_KeepsRoom()
        {
            Room one = RoomById(1);
            PlaceIn(one);
            yield return WaitIdle();

            _roomManager.TryGetShape(1, out RoomShape shape);
            Rect area = shape.Areas[0];
            // Oda 1'in üstünde oda yok: sınırın 5 birim üstüne çıkmak geçiş de ölüm de getirmez.
            Teleport(new Vector2(area.center.x, area.yMax + 5f));
            _tracker.Evaluate();
            yield return new WaitForSeconds(0.2f);

            Assert.IsFalse(_coordinator.IsTransitioning);
            Assert.AreEqual(1, _roomManager.CurrentRoom.RoomId);
            Assert.IsTrue(_player.gameObject.activeSelf, "oyuncu ölmemeli");
        }
    }
}
