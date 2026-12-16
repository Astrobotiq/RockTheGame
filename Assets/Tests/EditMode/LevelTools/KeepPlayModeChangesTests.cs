using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using New_Scripts.Editor;
using New_Scripts.LevelChange;
using New_Scripts.Platform;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RockTheGame.Tests.LevelTools
{
    /// <summary>
    /// "Play değişikliğini tut" (OA21). Objeler geçici bir önizleme sahnesinde kurulur: açık sahne kirlenmez.
    /// </summary>
    public class KeepPlayModeChangesTests
    {
        private Scene _scene;

        [SetUp]
        public void SetUp() => _scene = EditorSceneManager.NewPreviewScene();

        [TearDown]
        public void TearDown() => EditorSceneManager.ClosePreviewScene(_scene);

        private GameObject Create(string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, _scene);
            return go;
        }

        private static void Set(Object target, string property, System.Action<SerializedProperty> write)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty p = serialized.FindProperty(property);
            Assert.IsNotNull(p, $"{target.GetType().Name}.{property} alanı bulunamadı");
            write(p);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Get(Object target, string property) =>
            new SerializedObject(target).FindProperty(property);

        [TestCase(typeof(Transform))]
        [TestCase(typeof(LinearPingPongStrategy))]
        [TestCase(typeof(TransformPingPongStrategy))]
        [TestCase(typeof(AcceleratingPingPongStrategy))]
        [TestCase(typeof(CircularMovementStrategy))]
        [TestCase(typeof(SinePingPongStrategy))]
        [TestCase(typeof(PlatformController))]
        [TestCase(typeof(SpikePath))]
        [TestCase(typeof(CameraOverrideZone))]
        public void IsAllowed_ListedTypes(System.Type type) => Assert.IsTrue(KeepPlayModeChanges.IsAllowed(type));

        [TestCase(typeof(RectTransform))]
        [TestCase(typeof(SpriteRenderer))]
        [TestCase(typeof(Rigidbody2D))]
        [TestCase(typeof(BoxCollider2D))]
        [TestCase(typeof(TriggeredPlatformController))]
        [TestCase(typeof(Room))]
        public void IsAllowed_EverythingElseIsRejected(System.Type type) =>
            Assert.IsFalse(KeepPlayModeChanges.IsAllowed(type));

        [Test]
        public void Capture_TakesOnlyAllowedComponentsOfThatObject()
        {
            GameObject platform = Create("Platform");
            platform.AddComponent<SpriteRenderer>();
            platform.AddComponent<PlatformController>(); // Rigidbody2D'yi de ekler
            platform.AddComponent<LinearPingPongStrategy>();
            Create("Child").transform.SetParent(platform.transform);

            var types = KeepPlayModeChanges.Capture(platform).Select(s => s.component.GetType()).ToArray();

            CollectionAssert.AreEquivalent(
                new[] { typeof(Transform), typeof(PlatformController), typeof(LinearPingPongStrategy) }, types);
        }

        [Test]
        public void Apply_BringsBackCapturedValues()
        {
            GameObject platform = Create("Platform");
            var strategy = platform.AddComponent<LinearPingPongStrategy>();
            platform.transform.localPosition = new Vector3(3f, 4f, 0f);
            Set(strategy, "endPoint", p => p.vector2Value = new Vector2(10f, 2f));
            var held = KeepPlayModeChanges.Capture(platform);

            platform.transform.localPosition = Vector3.zero;
            Set(strategy, "endPoint", p => p.vector2Value = Vector2.zero);
            int changed = KeepPlayModeChanges.Apply(held);

            Assert.AreEqual(1, changed, "iki bileşen, tek obje");
            Assert.AreEqual(new Vector3(3f, 4f, 0f), platform.transform.localPosition);
            Assert.AreEqual(new Vector2(10f, 2f), Get(strategy, "endPoint").vector2Value);
        }

        [Test]
        public void Apply_KeepsSceneReferences()
        {
            GameObject platform = Create("Platform");
            Transform start = Create("Start").transform;
            Transform end = Create("End").transform;
            var strategy = platform.AddComponent<TransformPingPongStrategy>();
            Set(strategy, "startTransform", p => p.objectReferenceValue = start);
            Set(strategy, "endTransform", p => p.objectReferenceValue = end);
            Set(strategy, "period", p => p.floatValue = 6f);
            var held = KeepPlayModeChanges.Capture(platform);

            Set(strategy, "period", p => p.floatValue = 1f);
            KeepPlayModeChanges.Apply(held);

            Assert.AreEqual(6f, Get(strategy, "period").floatValue);
            Assert.AreSame(start, Get(strategy, "startTransform").objectReferenceValue);
            Assert.AreSame(end, Get(strategy, "endTransform").objectReferenceValue);
        }

        [Test]
        public void Apply_BringsBackAssetReferences()
        {
            string[] guids = AssetDatabase.FindAssets("t:SpikePathSettingsSO");
            Assert.IsNotEmpty(guids, "projede SpikePathSettingsSO yok");
            var asset = AssetDatabase.LoadAssetAtPath<SpikePathSettingsSO>(AssetDatabase.GUIDToAssetPath(guids[0]));
            var path = Create("Spikes").AddComponent<SpikePath>();
            path.settings = asset;
            var held = KeepPlayModeChanges.Capture(path.gameObject);

            path.settings = null;
            KeepPlayModeChanges.Apply(held);

            Assert.AreSame(asset, path.settings);
        }

        [Test]
        public void Apply_NothingDifferent_ChangesNothing()
        {
            GameObject platform = Create("Platform");
            platform.AddComponent<LinearPingPongStrategy>();

            Assert.AreEqual(0, KeepPlayModeChanges.Apply(KeepPlayModeChanges.Capture(platform)));
        }

        [Test]
        public void Apply_IsASingleUndoStep()
        {
            GameObject a = Create("A");
            GameObject b = Create("B");
            a.transform.localPosition = Vector3.one;
            b.transform.localPosition = Vector3.one * 2f;
            var held = new List<KeepPlayModeChanges.Snapshot>();
            held.AddRange(KeepPlayModeChanges.Capture(a));
            held.AddRange(KeepPlayModeChanges.Capture(b));
            a.transform.localPosition = Vector3.zero;
            b.transform.localPosition = Vector3.zero;
            Undo.IncrementCurrentGroup();

            Assert.AreEqual(2, KeepPlayModeChanges.Apply(held));
            Undo.PerformUndo();

            Assert.AreEqual(Vector3.zero, a.transform.localPosition);
            Assert.AreEqual(Vector3.zero, b.transform.localPosition);
        }

        // Play sahnesi prefab bağlantısını taşımaz: oradaki kimlik (hedef XOR prefab), prefab alanı 0'dır.
        [TestCase(5393019645780359753UL, 232033790062063419UL, 5393019645780359753UL, 232033790062063419UL, true)]
        [TestCase(5393019645780359753UL, 232033790062063419UL, 5180600185498648U, 0UL, false)]
        [TestCase(1234UL, 0UL, 1234UL, 0UL, true)]
        [TestCase(6UL, 3UL, 5UL, 0UL, true)]
        [TestCase(6UL, 3UL, 6UL, 0UL, false)]
        public void SameObject_MatchesEditIdWithPlayId(ulong editObject, ulong editPrefab, ulong heldObject,
            ulong heldPrefab, bool expected)
        {
            Assert.AreEqual(expected, KeepPlayModeChanges.SameObject(editObject, editPrefab, heldObject, heldPrefab));
        }
    }
}
