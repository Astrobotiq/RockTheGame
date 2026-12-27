using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using New_Scripts.GhostScreens;
using New_Scripts.Player;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RockTheGame.Tests
{
    /// <summary>Ekrandaki tuş sırasının yanması ve ayara bağlılığı (docs/hayalet-ekran-plani.md, HE5).</summary>
    public class GhostScreenPromptsTests
    {
        private const float Step = 0.05f;
        private const string PlayerPrefabPath = "Assets/Prefab/New/Player/Player.prefab";

        private readonly List<Object> _spawned = new List<Object>();
        private GhostScreen _screen;
        private GhostScreenPrompts _prompts;
        private GhostDemoSO _demo;
        private bool _hadKey;
        private int _savedKey;
        private NodeAimMode _savedMode;

        [SetUp]
        public void SetUp()
        {
            // Ayar kullanıcının PlayerPrefs'ine yazar: önce sakla.
            _hadKey = PlayerPrefs.HasKey(GameplaySettingsSO.NodeAimModeKey);
            _savedKey = PlayerPrefs.GetInt(GameplaySettingsSO.NodeAimModeKey);
            _savedMode = GameplaySettingsSO.Instance.NodeAimMode;
            GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Classic;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            _spawned.Add(Object.Instantiate(prefab));
            _demo = ScriptableObject.CreateInstance<GhostDemoSO>();
            _spawned.Add(_demo);
            var recording = new GhostRecording(0.1f) { Duration = 2f };
            for (int i = 0; i <= 20; i++) recording.Frames.Add(new RecordedFrame { Position = new Vector2(i, 0f) });
            _demo.SetRecording(recording);
            _demo.trimStart = 0.2f;
            _demo.trimEnd = 0.3f; // oynatılan 1.5 sn
            _demo.cues = new List<GhostCue>
            {
                new GhostCue { Time = 0.1f, Step = GhostInputStep.Dash },  // kırpılan baş
                new GhostCue { Time = 0.5f, Step = GhostInputStep.Jump },
                new GhostCue { Time = 1.0f, Step = GhostInputStep.GrabRight, AimDegrees = 45f },
                new GhostCue { Time = 1.9f, Step = GhostInputStep.Dash }   // kırpılan son
            };

            var go = new GameObject("screen");
            _spawned.Add(go);
            _screen = go.AddComponent<GhostScreen>();
            _screen.Configure(_demo, new[] { new Rect(0f, 0f, 20f, 12f) }, Array.Empty<Transform>(), new[] { new Vector2(1f, 11f) });
            _prompts = go.GetComponent<GhostScreenPrompts>();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = _spawned.Count - 1; i >= 0; i--)
                    if (_spawned[i] != null) Object.DestroyImmediate(_spawned[i]);
                _spawned.Clear();
                GameplaySettingsSO.Instance.NodeAimMode = _savedMode;
            }
            finally
            {
                if (_hadKey) PlayerPrefs.SetInt(GameplaySettingsSO.NodeAimModeKey, _savedKey);
                else PlayerPrefs.DeleteKey(GameplaySettingsSO.NodeAimModeKey);
                PlayerPrefs.Save();
            }
        }

        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / Step); i > 0; i--) _screen.Tick(Step);
        }

        private UIAnimations[] Icons => _prompts.Row.Select(p => p.Icon).ToArray();
        private float[] Alphas => _prompts.Icons.Select(i => i.color.a).ToArray();

        private static GameObject RowRoot => Resources.FindObjectsOfTypeAll<GameObject>()
            .SingleOrDefault(g => g.name == GhostScreenPrompts.RowObjectName);

        private int Subscriptions()
        {
            var field = typeof(GameplaySettingsSO).GetField("Changed", BindingFlags.NonPublic | BindingFlags.Instance);
            var handlers = (Delegate)field.GetValue(GameplaySettingsSO.Instance);
            return handlers?.GetInvocationList().Count(d => ReferenceEquals(d.Target, _prompts)) ?? 0;
        }

        [Test]
        public void Row_UsesTrimmedCuesAndTimes()
        {
            Run(0.1f);

            CollectionAssert.AreEqual(new[] { UIAnimations.A_Button, UIAnimations.RS_All, UIAnimations.RT_Button }, Icons);
            Assert.AreEqual(0.3f, _prompts.Row[0].LitTime, 1e-4f);
            Assert.AreEqual(0.8f, _prompts.Row[1].LitTime, 1e-4f);
            Assert.AreEqual(1f, _prompts.Icons[0].bounds.center.x, 1e-4f);
            Assert.AreEqual(11f, _prompts.Icons[0].bounds.center.y, 1e-4f);
            foreach (var renderer in RowRoot.GetComponentsInChildren<SpriteRenderer>())
            {
                Assert.IsNotNull(renderer.sprite, renderer.name);
                Assert.AreEqual("Background", renderer.sortingLayerName);
                Assert.AreEqual(900, renderer.sortingOrder);
                Assert.AreNotEqual(0u, renderer.renderingLayerMask & 8u);
                if (renderer.name != "Aim" && renderer.name != "Next") continue;
                foreach (var icon in _prompts.Icons)
                    Assert.AreNotSame(icon.sharedMaterial, renderer.sharedMaterial, "ortak materyal dokuları karıştırır");
                Texture2D arrow = renderer.sprite.texture;
                Assert.AreEqual(0f, arrow.GetPixelBilinear(0.1f, 0.9f).a, "gövdenin üstü boş: ok biçimi");
                Assert.AreEqual(1f, arrow.GetPixelBilinear(0.1f, 0.5f).a, "gövde");
                Assert.AreEqual(1f, arrow.GetPixelBilinear(0.6f, 0.8f).a, "uç");
            }
        }

        [Test]
        public void Icons_LightWithTheGhost_PopAndSettle_AndStartOverEveryLoop()
        {
            Run(0.1f);
            float rest = _prompts.Icons[0].transform.localScale.x;
            CollectionAssert.AreEqual(new[] { 0.32f, 0.32f, 0.32f }, Alphas);

            Run(0.3f);
            CollectionAssert.AreEqual(new[] { 1f, 0.32f, 0.32f }, Alphas);
            Assert.Greater(_prompts.Icons[0].transform.localScale.x, rest * 1.05f);

            Run(0.6f);
            CollectionAssert.AreEqual(new[] { 1f, 1f, 1f }, Alphas);
            Assert.AreEqual(rest, _prompts.Icons[0].transform.localScale.x, rest * 0.02f);

            Run(GhostDemoClock.Period(_demo) - 1f);
            CollectionAssert.AreEqual(new[] { 0.32f, 0.32f, 0.32f }, Alphas);
            Assert.AreEqual(rest, _prompts.Icons[0].transform.localScale.x, 1e-4f);
        }

        [Test]
        public void ChangingAimMode_RebuildsRowAtOnce()
        {
            Run(1f);
            GameObject before = RowRoot;

            GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Auto;

            CollectionAssert.AreEqual(new[] { UIAnimations.A_Button, UIAnimations.RT_Button }, Icons);
            Assert.IsTrue(before == null);
            CollectionAssert.AreEqual(new[] { 1f, 1f }, Alphas, "yanık olan yanık kalır");
            Assert.AreEqual(3, RowRoot.GetComponentsInChildren<SpriteRenderer>().Length, "iki ikon ve aradaki ok");
        }

        [Test]
        public void Disabled_HidesRowAndUnsubscribes([Values(0, 1, 2)] int what)
        {
            Run(1f);
            Assert.AreEqual(1, Subscriptions());

            void Toggle(bool on)
            {
                if (what == 0) _screen.gameObject.SetActive(on);
                else if (what == 1) _screen.enabled = on;
                else _prompts.enabled = on;
            }

            Toggle(false);
            Assert.AreEqual(0, Subscriptions());
            Assert.IsNull(RowRoot);

            Toggle(true);
            Run(0.1f);
            Assert.AreEqual(1, Subscriptions());
            Assert.AreEqual(3, _prompts.Icons.Count);
        }

        [Test]
        public void Destroyed_TakesRowAndSubscriptionWithIt()
        {
            Run(0.5f);

            Object.DestroyImmediate(_screen.gameObject);

            Assert.IsNull(RowRoot);
            Assert.AreEqual(0, Subscriptions());
        }

        private IEnumerable<SpriteRenderer> Parts(string name) =>
            RowRoot.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == name);

        private void ClimbDemo(bool showHolds)
        {
            _demo.showHolds = showHolds;
            _demo.cues = new List<GhostCue>
            {
                new GhostCue { Time = 0.5f, Step = GhostInputStep.Climb, AimDegrees = 90f, EndTime = 1.0f },
            };
            _screen.Configure(_demo, new[] { new Rect(0f, 0f, 20f, 12f) }, Array.Empty<Transform>(), new[] { new Vector2(1f, 11f) });
        }

        [Test]
        public void ShowHolds_LineUnderEachBumper_LightsWithIt_AndBothGoOutAtRelease()
        {
            ClimbDemo(true);
            Run(0.1f);

            var lines = Parts("Hold").ToArray();
            Assert.AreEqual(2, lines.Length, "LB ve RB; stick'in çizgisi yok");
            Assert.AreEqual(1, Parts("Slash").Count());
            for (int i = 0; i < lines.Length; i++)
            {
                Assert.AreEqual(1.1f, lines[i].bounds.size.x, 1e-3f);
                Assert.AreEqual(0.13f, lines[i].bounds.size.y, 1e-3f);
                Assert.AreEqual(_prompts.Icons[i].bounds.center.x, lines[i].bounds.center.x, 1e-3f);
                Assert.AreEqual(11f - 0.88f, lines[i].bounds.max.y, 1e-3f);
                Assert.AreEqual(0.35f, lines[i].color.a, 1e-2f);
                foreach (var icon in _prompts.Icons) Assert.AreNotSame(icon.sharedMaterial, lines[i].sharedMaterial);
                foreach (var arrow in Parts("Aim")) Assert.AreNotSame(arrow.sharedMaterial, lines[i].sharedMaterial);
            }

            Run(0.4f); // tutuluyor (saat 0.5)
            CollectionAssert.AreEqual(new[] { 1f, 1f, 1f }, Alphas);
            Assert.IsTrue(Parts("Hold").All(l => l.color == (Color)new Color32(0xff, 0xdf, 0x3a, 0xff)));

            Run(0.5f); // bırakıldı (saat 1.0, cue 0.8'de biter)
            CollectionAssert.AreEqual(new[] { 0.32f, 0.32f, 0.32f }, Alphas);
            Assert.IsTrue(Parts("Hold").All(l => Mathf.Abs(l.color.a - 0.35f) < 1e-2f));
        }

        [Test]
        public void WithoutShowHolds_NoLine_AndStaysLit()
        {
            ClimbDemo(false);

            Run(1f);

            Assert.IsEmpty(Parts("Hold"));
            CollectionAssert.AreEqual(new[] { 1f, 1f, 1f }, Alphas);
        }

        [Test]
        public void Playback_CreatesNoNewObjects()
        {
            Run(0.1f);
            int objects = Resources.FindObjectsOfTypeAll<GameObject>().Length;
            int sprites = Resources.FindObjectsOfTypeAll<Sprite>().Length;

            Run(GhostDemoClock.Period(_demo) * 2f);

            Assert.AreEqual(objects, Resources.FindObjectsOfTypeAll<GameObject>().Length);
            Assert.AreEqual(sprites, Resources.FindObjectsOfTypeAll<Sprite>().Length);
        }
    }
}
