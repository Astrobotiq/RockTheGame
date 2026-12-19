using System.Collections.Generic;
using System.Text.RegularExpressions;
using New_Scripts.GhostScreens;
using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests
{
    public class GhostScreenPanelTests
    {
        // L biçimi: solda alçak, sağda yüksek kanat (oda yerelinde).
        private static readonly Rect[] LShape = { new Rect(0f, 0f, 11f, 10f), new Rect(11f, 0f, 19f, 15f) };

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private Transform _room;
        private GhostScreenPanel _panel;
        private Material _material;

        [SetUp]
        public void SetUp()
        {
            _room = Spawn("room").transform;
            _room.position = new Vector3(100f, -20f, 0f);
            _panel = Spawn("panel").AddComponent<GhostScreenPanel>();
            _material = new Material(Shader.Find("Unlit/GhostScreenPanel") ?? Shader.Find("Sprites/Default"));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _spawned) Object.DestroyImmediate(go);
            _spawned.Clear();
            Object.DestroyImmediate(_material);
        }

        private GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        private Mesh PanelMesh => _panel.GetComponent<MeshFilter>().sharedMesh;

        [Test]
        public void Configure_LShape_BuildsTwoQuadsAtWorldPosition()
        {
            _panel.transform.position = new Vector3(3f, 4f, 0f);
            _panel.Configure(_room, LShape, new Transform[0]);

            Assert.AreEqual(8, PanelMesh.vertexCount);
            Assert.AreEqual(12, PanelMesh.triangles.Length);
            Bounds bounds = _panel.GetComponent<MeshRenderer>().bounds;
            Assert.AreEqual(100f, bounds.min.x, 0.001f);
            Assert.AreEqual(-20f, bounds.min.y, 0.001f);
            Assert.AreEqual(130f, bounds.max.x, 0.001f);
            Assert.AreEqual(-5f, bounds.max.y, 0.001f);
        }

        [Test]
        public void Configure_PutsRendererOnGhostScreenLayerBehindTheGame()
        {
            _panel.Configure(_room, LShape, new Transform[0]);

            var renderer = _panel.GetComponent<MeshRenderer>();
            Assert.AreEqual("Background", renderer.sortingLayerName);
            Assert.AreEqual(100, renderer.sortingOrder);
            Assert.AreNotEqual(0u, renderer.renderingLayerMask & 8u);
        }

        [Test]
        public void ApplyClip_WritesWorldRects()
        {
            _panel.Configure(_room, LShape, new Transform[0]);
            _panel.ApplyClip(_material);

            Assert.AreEqual(2f, _material.GetFloat("_RoomClipRectCount"));
            Vector4[] rects = _material.GetVectorArray("_RoomClipRects");
            Assert.AreEqual(new Vector4(100f, -20f, 111f, -10f), rects[0]);
            Assert.AreEqual(new Vector4(111f, -20f, 130f, -5f), rects[1]);
        }

        [Test]
        public void Configure_MoreThanEightRects_WarnsAndUsesFirstEight()
        {
            var rects = new List<Rect>();
            for (int i = 0; i < 9; i++) rects.Add(new Rect(i, 0f, 1f, 1f));

            LogAssert.Expect(LogType.Warning, new Regex("dikdörtgen"));
            _panel.Configure(_room, rects, new Transform[0]);
            _panel.ApplyClip(_material);

            Assert.AreEqual(32, PanelMesh.vertexCount);
            Assert.AreEqual(8f, _material.GetFloat("_RoomClipRectCount"));
        }

        [Test]
        public void Configure_MoreThanEightNodes_WarnsAndUsesFirstEight()
        {
            var nodes = new List<Transform>();
            for (int i = 0; i < 9; i++) nodes.Add(Spawn("node").transform);

            LogAssert.Expect(LogType.Warning, new Regex("node"));
            _panel.Configure(_room, LShape, nodes);

            Assert.AreEqual(8f, _panel.GetComponent<MeshRenderer>().sharedMaterial.GetFloat("_GhostNodeCount"));
        }

        [Test]
        public void SetGrabbed_MarksOnlyThatNode()
        {
            var node = Spawn("node").transform;
            node.position = new Vector3(105f, -12f, 0f);
            _panel.Configure(_room, LShape, new[] { node, Spawn("other").transform });

            _panel.SetGrabbed(0, true);

            Vector4[] written = _panel.GetComponent<MeshRenderer>().sharedMaterial.GetVectorArray("_GhostNodes");
            Assert.AreEqual(new Vector4(105f, -12f, 1f, 0f), written[0]);
            Assert.AreEqual(0f, written[1].z);
        }

        [Test]
        public void Panel_RegistersAsScreenWhileEnabled()
        {
            // EditMode'da OnEnable yalnız ExecuteAlways ile çalışır.
            Assert.IsTrue(GhostScreenCasters.Any);
            _panel.gameObject.SetActive(false);
            Assert.IsFalse(GhostScreenCasters.Any);
        }
    }
}
