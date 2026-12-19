using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using New_Scripts.GhostScreens;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Player;
using New_Scripts.Player.Visual;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RockTheGame.Tests
{
    /// <summary>Ekranın oynatması ve pozlardan kalan iz (docs/hayalet-ekran-plani.md, HE4).</summary>
    public class GhostScreenTests
    {
        private const float Step = 0.05f;
        private const string PlayerPrefabPath = "Assets/Prefab/New/Player/Player.prefab";

        private readonly List<Object> _spawned = new List<Object>();
        private GhostScreen _screen;
        private Transform _node;
        private GhostDemoSO _demo;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            _spawned.Add(Object.Instantiate(prefab));

            _node = Spawn("node").transform;
            _node.position = new Vector3(10f, 5f, 0f);
            _demo = ScriptableObject.CreateInstance<GhostDemoSO>();
            _spawned.Add(_demo);
            _demo.SetRecording(Recording());
            _screen = Spawn("screen").AddComponent<GhostScreen>();
            Configure(_demo);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _spawned.Count - 1; i >= 0; i--)
                if (_spawned[i] != null) Object.DestroyImmediate(_spawned[i]);
            _spawned.Clear();
        }

        private GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        private void Configure(GhostDemoSO demo) =>
            _screen.Configure(demo, new[] { new Rect(0f, 0f, 20f, 12f) }, new[] { _node });

        // 2 sn: ilk yarı yerde yavaş; t = 1'den sonra hızlı (sapan), sağ kanca node'da.
        private static GhostRecording Recording()
        {
            var r = new GhostRecording(0.1f) { Duration = 2f };
            for (int i = 0; i <= 20; i++)
            {
                bool fired = i >= 10;
                r.Frames.Add(new RecordedFrame
                {
                    Position = new Vector2(2f + i * 0.5f, 3f),
                    FacingRight = true,
                    Speed = fired ? 70f : 5f,
                    RightAnchor = fired ? new Vector2(10.3f, 5f) : (Vector2?)null
                });
            }
            return r;
        }

        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / Step); i > 0; i--) _screen.Tick(Step);
        }

        private Renderer[] GhostRenderers => _screen.Ghost.GetComponentsInChildren<Renderer>(true);

        private bool Grabbed => _screen.GetComponent<MeshRenderer>().sharedMaterial.GetVectorArray("_GhostNodes")[0].z > 0.5f;

        [Test]
        public void NullDemo_DrawsOnlyThePanel()
        {
            Configure(null);

            Assert.DoesNotThrow(() => Run(1f));

            Assert.IsNull(_screen.Ghost);
            Assert.AreEqual(0, _screen.VisiblePoses);
            Assert.IsTrue(GhostScreenCasters.Any);
        }

        [Test]
        public void Playing_ShowsGhostAtRecordedPosition()
        {
            Run(0.5f);

            Assert.AreEqual(4.5f, _screen.Ghost.transform.position.x, 0.01f);
            Assert.IsTrue(GhostRenderers.Any(r => r.enabled));
        }

        [Test]
        public void FastFrames_FlashWiresAndGrabNode()
        {
            Run(0.5f);
            Assert.AreEqual(0f, _screen.Ghost.BodyMaterial.GetFloat("_Flash"));
            Assert.IsFalse(Grabbed);

            Run(0.8f);

            Assert.AreEqual(1f, _screen.Ghost.BodyMaterial.GetFloat("_Flash"));
            Assert.IsTrue(Grabbed);
        }

        [Test]
        public void Trail_SitsBetweenPanelAndGhost_KeepsValuesOfItsMoment_AndFades()
        {
            Run(1.2f); // parlama 1.0'da başladı: hem parlak hem sönük poz var

            var poses = _screen.TrailGroups.Where(g => g.gameObject.activeSelf).ToList();
            Assert.GreaterOrEqual(poses.Count, 5);
            var block = new MaterialPropertyBlock();
            var flashes = new List<float>();
            var origins = new List<float>();
            var alphaByOrder = new SortedDictionary<int, float>();
            foreach (var pose in poses)
            {
                Assert.AreEqual("Background", pose.sortingLayerName);
                Assert.Greater(pose.sortingOrder, 100);
                Assert.Less(pose.sortingOrder, 200);
                var body = pose.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "Body");
                Assert.AreNotEqual(0u, body.renderingLayerMask & 8u);
                Assert.AreSame(_screen.Ghost.BodyMaterial, body.sharedMaterial);
                body.GetPropertyBlock(block);
                flashes.Add(block.GetFloat("_Flash"));
                origins.Add(block.GetVector("_WireOrigin").x);
                Assert.AreEqual(body.transform.position.x, block.GetVector("_WireOrigin").x, 0.001f);
                alphaByOrder.Add(pose.sortingOrder, body.color.a);
                foreach (var line in pose.GetComponentsInChildren<LineRenderer>(true))
                    Assert.AreEqual(LineTextureMode.Tile, line.textureMode);
            }
            CollectionAssert.Contains(flashes, 0f, "parlamadan önceki poz parlamaz");
            CollectionAssert.Contains(flashes, 1f);
            Assert.Greater(origins.Distinct().Count(), 3);
            var alphas = alphaByOrder.Values.ToList();
            CollectionAssert.IsOrdered(alphas, "yeni poz üstte ve daha opak");
            Assert.LessOrEqual(alphas.Last(), 0.75f);
        }

        [Test]
        public void AfterTheEnd_GhostHidesAndTrailFades_ThenItStartsOver()
        {
            Run(2.3f);
            Assert.IsFalse(GhostRenderers.Any(r => r.enabled), "kayıt bitti");
            Assert.Greater(_screen.VisiblePoses, 0);
            Assert.IsFalse(Grabbed);

            Run(0.5f);
            Assert.AreEqual(0, _screen.VisiblePoses, "hepsi söndü");

            Run(GhostDemoClock.Period(_demo) - 2.8f + 0.2f);
            Assert.AreEqual(0.2f, _screen.Elapsed, 0.051f);
            Assert.IsTrue(GhostRenderers.Any(r => r.enabled));
        }

        [Test]
        public void Disabled_HidesGhostAndRendering_ReenabledStartsOver([Values] bool wholeObject)
        {
            Run(1.2f);

            if (wholeObject) _screen.gameObject.SetActive(false);
            else _screen.enabled = false;

            Assert.IsFalse(GhostRenderers.Any(r => r.enabled));
            Assert.AreEqual(0, _screen.VisiblePoses);
            Assert.IsFalse(GhostScreenCasters.Any);
            if (!wholeObject) Assert.IsTrue(_screen.GetComponent<MeshRenderer>().forceRenderingOff);

            if (wholeObject) _screen.gameObject.SetActive(true);
            else _screen.enabled = true;

            Assert.AreEqual(0f, _screen.Elapsed);
            Assert.AreEqual(0, _screen.VisiblePoses);
            Assert.IsFalse(Grabbed);
            Assert.IsTrue(GhostScreenCasters.Any);
            Assert.IsFalse(_screen.GetComponent<MeshRenderer>().forceRenderingOff);
        }

        // Editörde bir asset içe aktarılınca materyallerin Properties'te olmayan değerleri silinir (sayı 0'a döner).
        [Test]
        public void LostClipValues_ComeBackNextFrame()
        {
            Run(0.2f);
            var panel = _screen.GetComponent<GhostScreenPanel>();
            var materials = new List<Material>(_screen.Ghost.Materials) { panel.GetComponent<MeshRenderer>().sharedMaterial };
            foreach (var material in materials) material.SetFloat("_RoomClipRectCount", 0f);

            typeof(GhostScreenPanel).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(panel, null);
            Run(Step);

            foreach (var material in materials)
                Assert.AreEqual(1f, material.GetFloat("_RoomClipRectCount"), material.shader.name);
        }

        [Test]
        public void Playback_CreatesNoNewObjectsOrMaterials()
        {
            Run(0.1f);
            int materials = Resources.FindObjectsOfTypeAll<Material>().Length;
            int objects = Resources.FindObjectsOfTypeAll<GameObject>().Length;

            Run(GhostDemoClock.Period(_demo) * 2f);

            Assert.AreEqual(materials, Resources.FindObjectsOfTypeAll<Material>().Length);
            Assert.AreEqual(objects, Resources.FindObjectsOfTypeAll<GameObject>().Length);
        }

        [Test]
        public void Destroyed_TakesGhostAndTrailWithIt()
        {
            Run(0.5f);
            GhostView ghost = _screen.Ghost;
            SortingGroup pose = _screen.TrailGroups.First();

            Object.DestroyImmediate(_screen.gameObject);

            Assert.IsTrue(ghost == null);
            Assert.IsTrue(pose == null);
        }
    }
}
