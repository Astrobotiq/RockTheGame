using New_Scripts.Collectible;
using New_Scripts.Door;
using New_Scripts.LevelChange;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RockTheGame.Tests
{
    /// <summary>Kapı Scene görünümünde de telli görünür; önizleme sahneye ya da prefab'a kaydedilmez.</summary>
    public class DoorStringsPreviewTests
    {
        private Scene _scene;
        private GameObject _door;
        private DoorStringsVisual _visual;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/New/Door/Door.prefab");
            _door = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _scene);
            _visual = _door.GetComponentInChildren<DoorStringsVisual>(true);
        }

        [TearDown]
        public void TearDown() => EditorSceneManager.ClosePreviewScene(_scene);

        private Transform Square() => _door.GetComponentInChildren<DoorJuicyVisual>(true).GraphicTarget;

        private SpriteRenderer[] Sprites() => _visual.GetComponentsInChildren<SpriteRenderer>(true);

        [Test]
        public void Preview_DrawsBodyAndStrings_InsteadOfTheWhiteSquare()
        {
            _visual.RefreshPreview();

            Assert.IsFalse(Square().GetComponent<SpriteRenderer>().enabled, "beyaz kutu görünmez");
            Assert.AreEqual(1, _visual.StringCount, "anahtarsız, kapalı başlayan kapı: tek tel");
            Assert.AreEqual(3, Sprites().Length, "gövde + iki köprü");
            Assert.AreEqual(new Vector2(1f, 5f), Sprites()[0].size);
            // Scene'de anahtarlı kapı üstte kalmalı: oda 9'un (anahtarsız) kapısı oda 8'inkiyle aynı yerde durur.
            Assert.AreEqual(0, Sprites()[0].sortingOrder, "anahtarsız kapı önizlemede öne alınmaz");
        }

        [Test]
        public void Preview_IsNeverSaved_AndDoesNotMoveSerializedObjects()
        {
            Square().position += new Vector3(3f, 0f, 0f);
            _visual.RefreshPreview();
            _visual.RefreshPreview();

            Assert.AreEqual(3, Sprites().Length, "yeniden çizim kopya üretmez");
            Assert.AreEqual(Vector3.zero, _visual.transform.localPosition, "kayıtlı obje oynatılmaz");
            Assert.AreEqual(Square().position.x, Sprites()[0].transform.position.x, 1e-3f, "görsel kapıyı izler");
            foreach (var child in _visual.GetComponentsInChildren<Transform>(true))
                if (child != _visual.transform)
                    Assert.AreNotEqual(0, (int)(child.gameObject.hideFlags & HideFlags.DontSaveInEditor), child.name);
        }

        [Test]
        public void Preview_ColoursThePicks_WithoutTouchingTheSavedRenderer()
        {
            var room = new GameObject("Room", typeof(Room));
            SceneManager.MoveGameObjectToScene(room, _scene);
            _door.transform.SetParent(room.transform, true);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/New/Collectable/Collectable-Keyshard.prefab");
            var key = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _scene);
            key.transform.SetParent(room.transform, true);
            key.transform.position = new Vector3(-4f, 1f, 0f);

            var manager = new GameObject("Keys").AddComponent<RoomKeyManager>();
            SceneManager.MoveGameObjectToScene(manager.gameObject, _scene);
            manager.transform.SetParent(room.transform, true);
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("door").objectReferenceValue = _door.GetComponent<RoomDoor>();
            var keys = serialized.FindProperty("keys");
            keys.arraySize = 1;
            keys.GetArrayElementAtIndex(0).objectReferenceValue = key.GetComponent<Collectible>();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _visual.RefreshPreview();
            key.transform.position = new Vector3(-6f, 2f, 0f);
            _visual.RefreshPreview();

            var saved = key.GetComponent<SpriteRenderer>();
            Assert.AreEqual(Color.white, saved.color, "kayıtlı renderer'a renk yazılmaz");
            Assert.AreEqual(4, Sprites().Length, "gövde + iki köprü + tek pena kopyası");

            var copy = System.Array.Find(Sprites(), s => s.sprite == saved.sprite);
            Assert.IsNotNull(copy, "pena kopyası yok");
            Assert.AreEqual(_visual.ColorOf(key.GetComponent<Collectible>()), copy.color);
            Assert.AreNotEqual(Color.white, copy.color);
            Assert.AreEqual(key.transform.position, copy.transform.position, "kopya penayı izler");
            Assert.Greater(copy.sortingOrder, saved.sortingOrder);
            Assert.AreNotEqual(0, (int)(copy.gameObject.hideFlags & HideFlags.DontSaveInEditor));
        }

        [Test]
        public void Preview_FollowsDoorSettings()
        {
            _visual.RefreshPreview();

            var serialized = new SerializedObject(_door.GetComponent<RoomDoor>());
            serialized.FindProperty("startOpen").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _visual.RefreshPreview();

            Assert.AreEqual(3, _visual.StringCount, "açık başlayan anahtarsız kapı: üç tel");
            Assert.AreEqual(3, Sprites().Length);
        }
    }
}
