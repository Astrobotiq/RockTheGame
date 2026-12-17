#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using New_Scripts.Death;
using New_Scripts.FakeReset;
using New_Scripts.LevelChange;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Sahte sıfırlama akışı gerçek oyuncu ve RespawnManager ile (docs/systems/fake-reset.md):
    /// öl ×N → sahte odada yeniden doğ → şaka odasına gir → sayaç donar, bir daha F'ye atma yok.
    /// Üç test odası prefab'ı sahneye test koyar; ana sahne odalarına dokunmaz.
    /// </summary>
    public class FakeResetFlowTests
    {
        private const string Folder = "Assets/Prefab/New/Room/Test/";
        private const string StatePath = "Assets/Scripts/New-Scripts/SO/FakeResetState.asset";
        private const string ChannelPath = "Assets/Scripts/New-Scripts/SO/CheckpointEvent.asset";
        private const float RespawnTimeout = 12f;

        private PlayerController _player;
        private PlayerHealth _health;
        private RespawnManager _respawn;
        private FakeResetStateSO _state;
        private TransformEventChannelSO _channel;
        private Room _counterRoom, _jokeRoom;
        private Transform _fakeSpawn;
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly List<Transform> _raised = new List<Transform>();
        private int _savedStartCount;
        private Transform _savedRespawnPoint;
        private FieldInfo _respawnField;
        private FieldInfo _isRespawning;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (Object.FindFirstObjectByType<PlayerController>() == null)
            {
                SceneManager.LoadScene("NewScene");
                yield return null;
                yield return new WaitForSeconds(0.5f);
            }

            _player = Object.FindFirstObjectByType<PlayerController>();
            _health = _player.GetComponent<PlayerHealth>();
            _respawn = Object.FindFirstObjectByType<RespawnManager>(FindObjectsInactive.Include);
            Assert.IsNotNull(_health);
            Assert.IsNotNull(_respawn);

            _respawnField = typeof(RespawnManager).GetField("_currentRespawnPoint", BindingFlags.Instance | BindingFlags.NonPublic);
            _isRespawning = typeof(PlayerController).GetField("_isRespawning", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(_respawnField);
            Assert.IsNotNull(_isRespawning);
            _savedRespawnPoint = (Transform)_respawnField.GetValue(_respawn);

            _state = AssetDatabase.LoadAssetAtPath<FakeResetStateSO>(StatePath);
            _channel = AssetDatabase.LoadAssetAtPath<TransformEventChannelSO>(ChannelPath);
            Assert.IsNotNull(_state);
            Assert.IsNotNull(_channel);

            // Başlangıç sayısını kısalt (her ölüm ~birkaç sn sürer); asset TearDown'da geri yazılır.
            var so = new SerializedObject(_state);
            _savedStartCount = so.FindProperty("startCount").intValue;
            so.FindProperty("startCount").intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            _state.ResetState();

            _counterRoom = Spawn("RoomNew-FakeResetCounter").GetComponent<Room>();
            Spawn("RoomNew-FakeResetLevel1");
            _jokeRoom = Spawn("RoomNew-FakeResetJoke").GetComponent<Room>();
            _fakeSpawn = FakeResetSpawn.Current;
            Assert.IsNotNull(_fakeSpawn, "Sahte oda doğma noktası kayıtlı değil");

            _raised.Clear();
            _channel.OnEventRaised += _raised.Add;
            _counterRoom.SetAsCurrent();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _channel.OnEventRaised -= _raised.Add;
            yield return WaitRespawnDone();
            _respawnField.SetValue(_respawn, _savedRespawnPoint);
            foreach (var go in _spawned)
                if (go != null) Object.Destroy(go);
            _spawned.Clear();

            var so = new SerializedObject(_state);
            so.FindProperty("startCount").intValue = _savedStartCount;
            so.ApplyModifiedPropertiesWithoutUndo();
            _state.ResetState();

            _player.transform.position = new Vector2(5000f, 5000f);
            _player.PlayerRigidbody.position = new Vector2(5000f, 5000f);
            Physics2D.SyncTransforms();
            yield return null;
        }

        private GameObject Spawn(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab");
            Assert.IsNotNull(prefab, name);
            var go = Object.Instantiate(prefab);
            _spawned.Add(go);
            return go;
        }

        private IEnumerator Die()
        {
            _health.Kill();
            yield return WaitRespawnDone();
        }

        private IEnumerator WaitRespawnDone()
        {
            // Ölüm hemen _isRespawning'i açmaz (iris sonrası); önce başlamasını, sonra bitmesini bekle.
            float deadline = Time.realtimeSinceStartup + RespawnTimeout;
            while (!(bool)_isRespawning.GetValue(_player) && Time.realtimeSinceStartup < deadline && !_health.gameObject.activeSelf)
                yield return null;
            while ((bool)_isRespawning.GetValue(_player) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(Time.realtimeSinceStartup < deadline, "Respawn zaman aşımı");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Deaths_CountDown_TriggerAtZero_ThenRevealFreezesTheCounter()
        {
            Assert.AreEqual(2, _state.Remaining);

            yield return Die();
            Assert.AreEqual(1, _state.Remaining);
            Assert.AreEqual(FakeResetPhase.Counting, _state.Phase);
            Assert.AreEqual(0, _raised.Count, "Sayı 0'a inmeden respawn noktası değişmemeli");

            yield return Die();
            Assert.AreEqual(0, _state.Remaining);
            Assert.AreEqual(FakeResetPhase.Triggered, _state.Phase);
            Assert.IsNotEmpty(_raised);
            // F'nin checkpoint'i de oyuncu doğunca kanala aynı noktayı yazar; yalnız F noktası yayınlanmalı.
            Assert.IsTrue(_raised.TrueForAll(t => t == _fakeSpawn), "Yalnız sahte oda noktası yayınlanmalı");
            Assert.Less(Vector2.Distance(_player.transform.position, _fakeSpawn.position), 3f,
                "Oyuncu sahte odanın doğma noktasında doğmalı");

            _jokeRoom.SetAsCurrent();
            Assert.AreEqual(FakeResetPhase.Revealed, _state.Phase);

            _counterRoom.SetAsCurrent();
            yield return Die();
            Assert.AreEqual(0, _state.Remaining, "Revealed sonrası sayaç donar");
            Assert.IsTrue(_raised.TrueForAll(t => t == _fakeSpawn), "Revealed sonrası F'den başka noktaya atma yok");
            Assert.AreSame(_fakeSpawn, _respawnField.GetValue(_respawn), "Respawn F'de kalır");
        }

        [UnityTest]
        public IEnumerator DeathsOutsideTheCounterRoom_AreNotCounted()
        {
            _counterRoom.Sleep();
            yield return Die();

            Assert.AreEqual(2, _state.Remaining);
        }
    }
}
#endif
