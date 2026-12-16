using System.Collections.Generic;
using New_Scripts.Clockwork;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace New_Scripts.Editor
{
    /// <summary>
    /// İnen saatler (<see cref="ClockDrop"/>) için level tasarım yardımı. Scene view'da her saatin iniş yolu ve bitişteki
    /// soluk hayaleti hep görünür. "Saat zamanı" overlay'i ile zaman kaydırılır ya da oynatılır: o saniyede her saatin
    /// nerede olacağı ikinci bir hayaletle gösterilir. Hiçbir obje taşınmaz, sahne ya da prefab kirlenmez; Play Mode'da kapalıdır.
    /// Aynı saat hareketli platformları da sürer (<see cref="PlatformMotionPreview"/>).
    /// </summary>
    [InitializeOnLoad]
    public static class ClockDropPreview
    {
        private static readonly Color PathColor = new Color(1f, 0.8f, 0.2f, 0.9f);
        private static readonly Color EndColor = new Color(1f, 0.55f, 0.1f, 1f);
        private static readonly Color NowColor = new Color(0.3f, 0.9f, 1f, 1f);
        private static readonly Color AcidColor = new Color(0.78f, 1f, 0.44f, 1f);
        private const float EndGhostAlpha = 0.3f;
        private const float NowGhostAlpha = 0.65f;
        private const float NodeRadius = 0.6f;

        private static readonly List<ClockDrop> Drops = new List<ClockDrop>();
        private static readonly Dictionary<Sprite, Mesh> Meshes = new Dictionary<Sprite, Mesh>();
        private static bool _dirty = true;
        private static Material _ghostMaterial;
        private static MaterialPropertyBlock _block;
        private static double _lastTick;

        /// <summary>Oyuncu odaya girdikten sonra geçen, önizlenen süre (saniye).</summary>
        public static float Time { get; set; }
        public static bool ShowNow { get; set; } = true;
        public static bool ShowEnd { get; set; } = true;
        public static bool Playing { get; set; }

        static ClockDropPreview()
        {
            SceneView.duringSceneGui += OnSceneGui;
            EditorApplication.hierarchyChanged += () => _dirty = true;
            EditorSceneManager.sceneOpened += (_, _) => _dirty = true;
            EditorApplication.update += Tick;
        }

        /// <summary>Açık sahnelerdeki inen saatler (prefab modu dahil); hiyerarşi değişince yeniden toplanır.</summary>
        public static IReadOnlyList<ClockDrop> All
        {
            get
            {
                if (_dirty)
                {
                    _dirty = false;
                    Drops.Clear();
                    PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
                    if (stage != null) Drops.AddRange(stage.prefabContentsRoot.GetComponentsInChildren<ClockDrop>(true));
                    else Drops.AddRange(Object.FindObjectsByType<ClockDrop>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
                }
                Drops.RemoveAll(d => d == null);
                return Drops;
            }
        }

        /// <summary>Kaydıracın üst sınırı: en uzun iniş ya da görünümdeki odanın en uzun platform devri.</summary>
        public static float MaxDuration
        {
            get
            {
                float max = PlatformMotionPreview.LongestPeriod;
                foreach (ClockDrop drop in All) max = Mathf.Max(max, drop.Duration);
                return max;
            }
        }

        private static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            float dt = (float)(now - _lastTick);
            _lastTick = now;
            if (!Playing) return;
            if (EditorApplication.isPlaying) { Playing = false; return; }

            Time += dt;
            if (Time >= MaxDuration) { Time = MaxDuration; Playing = false; }
            ClockDropTimeOverlay.Sync();
            SceneView.RepaintAll();
        }

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected)]
        private static void DrawGizmos(ClockDrop drop, GizmoType type)
        {
            Vector2 start = drop.StartPosition;
            Vector2 end = drop.PositionAt(drop.Duration);
            bool selected = (type & GizmoType.Selected) != 0;

            Handles.color = PathColor;
            Handles.DrawDottedLine(start, end, selected ? 6f : 3f);
            Handles.color = EndColor;
            Handles.DrawWireDisc(end, Vector3.forward, NodeRadius, selected ? 3f : 1.5f);
            Handles.Label(end + new Vector2(NodeRadius, NodeRadius), $"{drop.Duration:0.#} sn", EditorStyles.boldLabel);

            // Saatin tabanının asite değdiği an: node'un o anki yerinde yatay çentik.
            ClockAcidSink sink = drop.AcidSink;
            float contact = sink != null ? sink.ContactTime(start, drop.DropDistance, drop.Duration) : -1f;
            if (contact > 0f)
            {
                Vector2 at = drop.PositionAt(contact);
                Handles.color = AcidColor;
                Handles.DrawLine(at - new Vector2(NodeRadius * 1.5f, 0f), at + new Vector2(NodeRadius * 1.5f, 0f), selected ? 3f : 1.5f);
                Handles.Label(at + new Vector2(NodeRadius * 1.5f, 0f), $"asit {contact:0.#} sn", EditorStyles.miniBoldLabel);
            }

            if (EditorApplication.isPlaying || !ShowNow) return;
            Vector2 now = drop.PositionAt(Time);
            Handles.color = NowColor;
            Handles.DrawWireDisc(now, Vector3.forward, NodeRadius, 3f);
        }

        private static void OnSceneGui(SceneView view)
        {
            if (Event.current.type != EventType.Repaint || EditorApplication.isPlaying) return;
            if (!ShowEnd && !ShowNow) return;

            foreach (ClockDrop drop in All)
            {
                if (!drop.gameObject.activeInHierarchy) continue;
                Vector2 start = drop.StartPosition;
                if (ShowEnd) DrawGhost(drop.transform, Matrix4x4.Translate(drop.PositionAt(drop.Duration) - start), EndGhostAlpha, view.camera);
                if (ShowNow && Time > 0f) DrawGhost(drop.transform, Matrix4x4.Translate(drop.PositionAt(Time) - start), NowGhostAlpha, view.camera);
            }
        }

        /// <summary>
        /// <paramref name="root"/> altındaki bütün sprite'ları <paramref name="shift"/> ile taşınmış, saydam olarak sahne
        /// kamerasına çizer. <paramref name="ownShaders"/> açıksa sprite shader'ı olan renderer kendi materyaliyle çizilir
        /// (tehlike görselleri düz sprite olarak beyaz kare kalır).
        /// </summary>
        internal static void DrawGhost(Transform root, Matrix4x4 shift, float alpha, Camera camera, bool ownShaders = false)
        {
            if (_ghostMaterial == null)
            {
                _ghostMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
                _block = new MaterialPropertyBlock();
            }

            foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!renderer.enabled || renderer.sprite == null) continue;
                Mesh mesh = MeshFor(renderer.sprite);
                Color color = renderer.color;
                color.a *= alpha;
                Material own = renderer.sharedMaterial;
                bool useOwn = ownShaders && own != null && own.HasProperty("_RendererColor")
                              && !own.shader.name.StartsWith("Universal Render Pipeline/");
                _block.Clear();
                _block.SetTexture("_MainTex", renderer.sprite.texture);
                _block.SetColor(useOwn ? "_RendererColor" : "_Color", color);
                Vector3 flip = new Vector3(renderer.flipX ? -1f : 1f, renderer.flipY ? -1f : 1f, 1f);
                Matrix4x4 matrix = shift * renderer.transform.localToWorldMatrix * Matrix4x4.Scale(flip);
                Graphics.DrawMesh(mesh, matrix, useOwn ? own : _ghostMaterial, 0, camera, 0, _block);
            }
        }

        private static Mesh MeshFor(Sprite sprite)
        {
            if (Meshes.TryGetValue(sprite, out Mesh mesh) && mesh != null) return mesh;

            Vector2[] vertices2 = sprite.vertices;
            var vertices = new Vector3[vertices2.Length];
            for (int i = 0; i < vertices2.Length; i++) vertices[i] = vertices2[i];
            ushort[] triangles16 = sprite.triangles;
            var triangles = new int[triangles16.Length];
            for (int i = 0; i < triangles16.Length; i++) triangles[i] = triangles16[i];

            var colors = new Color32[vertices.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, 255, 255); // sprite shader'ları köşe rengiyle çarpar
            mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave, vertices = vertices, uv = sprite.uv, colors32 = colors, triangles = triangles };
            Meshes[sprite] = mesh;
            return mesh;
        }
    }

    /// <summary>Scene view overlay'i: önizlenen zamanı kaydırma, oynatma ve hayaletleri açıp kapama. Sahnede inen saat ya da hareketli platform varsa görünür.</summary>
    [Overlay(typeof(SceneView), "Saat zamanı", true)]
    public class ClockDropTimeOverlay : Overlay, ITransientOverlay
    {
        private static readonly List<ClockDropTimeOverlay> Open = new List<ClockDropTimeOverlay>();

        private Slider _slider;
        private Label _label;
        private Button _play;

        public bool visible => !EditorApplication.isPlaying && (ClockDropPreview.All.Count > 0 || PlatformMotionPreview.Any);

        public override void OnCreated() => Open.Add(this);

        public override void OnWillBeDestroyed() => Open.Remove(this);

        /// <summary>Zaman koddan değişince (oynatma) açık overlay'leri günceller.</summary>
        public static void Sync()
        {
            foreach (ClockDropTimeOverlay overlay in Open) overlay.Refresh();
        }

        public override VisualElement CreatePanelContent()
        {
            var root = new VisualElement { style = { width = 260 } };

            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
            _play = new Button(TogglePlay) { style = { width = 60 } };
            var reset = new Button(() => SetTime(0f)) { text = "Başa" };
            var end = new Button(() => SetTime(ClockDropPreview.MaxDuration)) { text = "Sona" };
            _label = new Label { style = { unityFontStyleAndWeight = FontStyle.Bold, marginLeft = 6 } };
            row.Add(_play);
            row.Add(reset);
            row.Add(end);
            row.Add(_label);
            root.Add(row);

            _slider = new Slider(0f, Mathf.Max(ClockDropPreview.MaxDuration, 0.1f));
            _slider.RegisterValueChangedCallback(e =>
            {
                ClockDropPreview.Playing = false;
                SetTime(e.newValue);
            });
            root.Add(_slider);

            var now = new Toggle("O anki konum") { value = ClockDropPreview.ShowNow };
            now.RegisterValueChangedCallback(e => { ClockDropPreview.ShowNow = e.newValue; SceneView.RepaintAll(); });
            var endGhost = new Toggle("Bitiş konumu") { value = ClockDropPreview.ShowEnd };
            endGhost.RegisterValueChangedCallback(e => { ClockDropPreview.ShowEnd = e.newValue; SceneView.RepaintAll(); });
            root.Add(now);
            root.Add(endGhost);

            Refresh();
            return root;
        }

        private void TogglePlay()
        {
            if (!ClockDropPreview.Playing && ClockDropPreview.Time >= ClockDropPreview.MaxDuration) ClockDropPreview.Time = 0f;
            ClockDropPreview.Playing = !ClockDropPreview.Playing;
            Sync();
        }

        private static void SetTime(float time)
        {
            ClockDropPreview.Time = Mathf.Clamp(time, 0f, ClockDropPreview.MaxDuration);
            Sync();
            SceneView.RepaintAll();
        }

        private void Refresh()
        {
            if (_slider == null) return;
            _slider.highValue = Mathf.Max(ClockDropPreview.MaxDuration, 0.1f);
            _slider.SetValueWithoutNotify(ClockDropPreview.Time);
            _label.text = $"{ClockDropPreview.Time:0.0} sn";
            _play.text = ClockDropPreview.Playing ? "Durdur" : "Oynat";
        }
    }
}
