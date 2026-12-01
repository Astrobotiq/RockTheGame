using System.Collections;
using System.Reflection;
using New_Scripts.Collectible;
using New_Scripts.Death;
using New_Scripts.Door;
using New_Scripts.LevelChange;
using New_Scripts.Multiplayer.Penalty;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Kapı eylemi pena uçuşu kadar bekler (oda 8). docs/superpowers/specs/2026-11-30-door-strings-design.md.
    /// </summary>
    public class DoorKeyDelayTests
    {
        private const int RoomId = 8;
        private const float RespawnTimeout = 15f;

        private PlayerController _player;
        private Room _room;
        private RoomDoor _door;
        private RoomKeyManager _manager;
        private Collider2D _doorCollider;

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
            var roomManager = Object.FindFirstObjectByType<RoomManager>(FindObjectsInactive.Include);
            foreach (var room in Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (room.RoomId == RoomId) _room = room;
            Assert.IsNotNull(_room);

            roomManager.TransitionToRoom(_room);
            _player.OnStartRespawn();
            _player.transform.position = _room.InitialCheckpoint.transform.position;
            _player.OnEndRespawn();
            yield return null;

            RoomStateReset.ResetRoom(_room);
            _door = _room.GetComponentInChildren<RoomDoor>(true);
            _manager = _room.GetComponentInChildren<RoomKeyManager>(true);
            _doorCollider = (Collider2D)typeof(RoomDoor)
                .GetField("doorCollider", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_door);
            Assert.IsFalse(_door.IsOpen, "ön koşul: oda 8 kapısı kapalı");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            float end = Time.realtimeSinceStartup + RespawnTimeout;
            while ((!_player.gameObject.activeSelf || _player.IsPaused) && Time.realtimeSinceStartup < end)
                yield return null;
            RoomStateReset.ResetRoom(_room);
            yield return null;
        }

        private void CollectKeys()
        {
            var collect = typeof(Collectible).GetMethod("Collect", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var key in _manager.Keys) collect.Invoke(key, new object[] { _player });
        }

        private void Kill() => _player.GetComponent<PlayerHealth>().Kill();

        [UnityTest]
        public IEnumerator LastKey_OpensAfterFlight()
        {
            CollectKeys();
            Assert.IsTrue(_manager.IsActionPending, "eylem bekliyor");
            Assert.IsFalse(_door.IsOpen, "pena uçarken kapı kapalı");
            Assert.IsTrue(_doorCollider.enabled);

            yield return new WaitForSeconds(0.6f);

            Assert.IsTrue(_door.IsOpen);
            Assert.IsFalse(_manager.IsActionPending);
        }

        [UnityTest]
        public IEnumerator DeathDuringFlight_Uncommitted_Cancels()
        {
            CollectKeys();
            Kill();
            yield return new WaitForSeconds(1f);

            Assert.IsFalse(_manager.IsActionPending);
            Assert.IsFalse(_door.IsOpen, "kaydedilmemiş pena geri döner, kapı kıpırdamaz");
        }

        [UnityTest]
        public IEnumerator DeathDuringFlight_Committed_Opens()
        {
            CollectKeys();
            _room.InitialCheckpoint.ActivateCheckpoint();
            Assert.IsTrue(_manager.Keys[0].IsCommitted, "ön koşul: pena kaydedildi");

            Kill();

            Assert.IsTrue(_door.IsOpen, "kaydedilmiş penaların eylemi kaybolmaz");
            Assert.IsFalse(_manager.IsActionPending);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TimeScaleZero_HoldsFlight()
        {
            CollectKeys();
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(0.8f);

            Assert.IsTrue(_manager.IsActionPending, "pause sırasında pena uçmaz");
            Assert.IsFalse(_door.IsOpen);
        }

        [UnityTest]
        public IEnumerator Motion_DoesNotScaleCollider_AndOnlyAudibleCloseImpacts()
        {
            var motion = _door.GetComponentInChildren<DoorJuicyVisual>(true);
            var target = motion.GraphicTarget;
            Vector3 scale = target.localScale;
            int impacts = 0;
            void Count() => impacts++;
            motion.OnImpact += Count;

            _door.Open();
            for (float end = Time.time + 1.2f; Time.time < end;)
            {
                Assert.AreEqual(scale, target.localScale, "açılırken collider ölçeklenmez");
                yield return null;
            }

            _door.Close();
            for (float end = Time.time + 1f; Time.time < end;)
            {
                Assert.AreEqual(scale, target.localScale, "kapanırken collider ölçeklenmez");
                yield return null;
            }

            Assert.AreEqual(1, impacts, "kapanma yerine oturunca bir kez çarpar");

            _door.Open();
            yield return new WaitForSeconds(1.2f);
            _door.ResetToInitial();
            yield return new WaitForSeconds(1f);
            motion.OnImpact -= Count;

            Assert.AreEqual(1, impacts, "sessiz sıfırlama çarpma yayınlamaz");
        }

        private static void Collect(Collectible key, PlayerController player) =>
            typeof(Collectible).GetMethod("Collect", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(key, new object[] { player });

        private DoorStringsVisual Strings()
        {
            var strings = _door.GetComponentInChildren<DoorStringsVisual>(true);
            Assert.IsNotNull(strings, "kapının DoorStringsVisual'ı yok");
            return strings;
        }

        [UnityTest]
        public IEnumerator Strings_PickCutsItsOwnString_AndDeathRestoresIt()
        {
            var strings = Strings();
            yield return null;
            Assert.AreEqual(3, strings.StringCount);

            Collect(_manager.Keys[0], _player);
            yield return null;
            Assert.IsFalse(strings.IsCut(0), "pena uçarken tel sağlam");

            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(strings.IsCut(0));
            Assert.IsFalse(strings.IsCut(1));
            Assert.IsFalse(strings.IsCut(2));

            Kill();
            yield return null;
            yield return null;
            Assert.IsFalse(strings.IsCut(0), "kaydedilmemiş pena geri gelince teli de gelir");
        }

        [UnityTest]
        public IEnumerator Strings_StayCutAfterRoomSleeps_AndFlightDiesWithDeath()
        {
            var strings = Strings();
            Collect(_manager.Keys[1], _player);
            yield return new WaitForSeconds(0.6f);

            _door.gameObject.SetActive(false);
            yield return null;
            _door.gameObject.SetActive(true);
            Assert.IsTrue(strings.IsCut(1), "uyanınca animasyonsuz kopuk");

            Collect(_manager.Keys[0], _player);
            Kill();
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(strings.IsCut(0), "uçarken ölünen pena teli koparmaz");
            Assert.AreEqual(0, strings.GetComponentsInChildren<SpriteRenderer>(true).Length - 3,
                "uçan kopya kalmaz (gövde + iki köprü)");
        }

        [UnityTest]
        public IEnumerator Strings_PerDoorKind()
        {
            var roomManager = Object.FindFirstObjectByType<RoomManager>(FindObjectsInactive.Include);
            foreach (var (id, count) in new[] { (9, 3), (11, 2), (17, 1), (20, 3) })
            {
                Room target = null;
                foreach (var room in Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (room.RoomId == id) target = room;
                roomManager.TransitionToRoom(target);
                yield return null;
                yield return null;

                var door = target.GetComponentInChildren<RoomDoor>(true);
                var strings = door.GetComponentInChildren<DoorStringsVisual>(true);
                Assert.AreEqual(count, strings.StringCount, $"oda {id}");

                if (id == 17)
                {
                    Assert.IsFalse(strings.IsCut(0));
                    door.Open();
                    yield return null;
                    Assert.IsTrue(strings.IsCut(0), "tur kapısı açılınca tel kopar");
                    door.Close();
                    yield return null;
                }

                if (id == 9) Assert.IsFalse(strings.IsCut(0), "penasız kapının teli kopmaz");
            }
        }

        [UnityTest]
        public IEnumerator Picks_WearTheColourOfTheirString()
        {
            var strings = Strings();
            yield return null;

            var seen = new System.Collections.Generic.HashSet<Color>();
            foreach (var key in _manager.Keys)
            {
                var pick = key.GetComponent<SpriteRenderer>();
                Assert.AreEqual(strings.ColorOf(key), pick.color);
                Assert.AreNotEqual(Color.white, pick.color);
                Assert.AreEqual("Pick", pick.sprite.name);
                seen.Add(pick.color);
            }

            Assert.AreEqual(3, seen.Count, "her penanın kendi rengi var");
        }

        [UnityTest]
        public IEnumerator RoomReset_CancelsPending()
        {
            CollectKeys();
            RoomStateReset.ResetRoom(_room);
            yield return new WaitForSeconds(1f);

            Assert.IsFalse(_manager.IsActionPending);
            Assert.IsFalse(_door.IsOpen);
        }
    }
}
