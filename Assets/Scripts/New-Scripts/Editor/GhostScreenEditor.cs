using New_Scripts.GhostScreens;
using New_Scripts.SelfRace;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Hayalet ekranının kayıt aracı: Play Mode'da "Son hareketi kaydet", Edit Mode'da kaydın bir anını gösteren zaman
    /// kaydırıcısı ve denetim uyarıları (docs/systems/ghost-screen.md).
    /// </summary>
    [CustomEditor(typeof(GhostScreen))]
    public sealed class GhostScreenEditor : UnityEditor.Editor
    {
        private float _time;
        private GhostScreen _previewing;
        private int _previewedVersion;

        private void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EndPreview();
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) EndPreview();
        }

        // Play Mode'da düğme kayıt birikince açılır.
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            var screen = (GhostScreen)target;
            // Panel ve tuş sırası alanları OnEnable'da okur; elle değişince yeniden kurulur.
            if (DrawDefaultInspector())
            {
                EndPreview();
                Rebuild(screen);
            }

            GhostDemoSO demo = screen.Demo;
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!Application.isPlaying || demo == null || !screen.HasRecentMotion))
            {
                if (GUILayout.Button("Son hareketi kaydet"))
                {
                    Save(demo, screen.RecentMotion());
                    Rebuild(screen);
                }
            }
            if (demo == null)
                EditorGUILayout.HelpBox("Kayıt için Demo alanına bir Ghost Demo asset'i ata (Play Mode dışında; " +
                                        "Play Mode'da atanan alan çıkışta kaybolur).", MessageType.Info);
            else if (!Application.isPlaying)
                DrawPreview(screen, demo);
            else
                EditorGUILayout.HelpBox("Hareketi yap, oyunu duraklat, düğmeye bas. Son 8 saniye alınır.", MessageType.None);

            foreach (string warning in GhostScreenAudit.Check(screen))
                EditorGUILayout.HelpBox(warning, MessageType.Warning);
        }

        /// <summary>
        /// Kaydı gösterime yazar ve yalnız o asset'i diske kaydeder. Kırpma ve yavaşlama eski kayda aittir, sıfırlanır.
        /// </summary>
        public static void Save(GhostDemoSO demo, GhostRecording recording)
        {
            if (demo == null || recording == null) return;

            Undo.RegisterCompleteObjectUndo(demo, "Son hareketi kaydet");
            demo.SetRecording(recording);
            demo.cues = GhostCueExtractor.Extract(recording);
            demo.refillTimes = GhostCueExtractor.ExtractRefills(recording);
            demo.trimStart = demo.trimEnd = 0f;
            demo.slowWindow = Vector2.zero;
            EditorUtility.SetDirty(demo);
            AssetDatabase.SaveAssetIfDirty(demo);
        }

        private void DrawPreview(GhostScreen screen, GhostDemoSO demo)
        {
            if (demo.Length <= 0f)
            {
                EditorGUILayout.HelpBox("Kayıt boş (ya da kırpma kaydın tamamını alıyor). Play Mode'da kaydet.",
                    MessageType.Info);
                EndPreview();
                return;
            }

            EditorGUI.BeginChangeCheck();
            _time = EditorGUILayout.Slider("Zaman (sn)", Mathf.Min(_time, demo.Length), 0f, demo.Length);
            bool scrubbed = EditorGUI.EndChangeCheck();

            // Kırpma, yavaşlama ya da Undo: iz havuzu ve tuş sırası baştan kurulur.
            bool stale = _previewing != null && EditorUtility.GetDirtyCount(demo) != _previewedVersion;
            if (!scrubbed && !stale) return;

            if (_previewing == null || stale) Rebuild(screen);
            _previewing = screen;
            _previewedVersion = EditorUtility.GetDirtyCount(demo);
            screen.Preview(_time);
            Refresh();

            if (screen.Ghost == null)
                Debug.LogWarning("Hayalet ekranı önizlemesi: açık sahnede oyuncu yok ya da ekran kapalı.", screen);
        }

        private void EndPreview()
        {
            if (_previewing != null) Rebuild(_previewing); // hayaleti, izi ve tuş satırını yok eder
            _previewing = null;
        }

        private static void Rebuild(GhostScreen screen)
        {
            screen.Configure(screen.Demo, screen.Rects, screen.Nodes);
            Refresh();
        }

        private static void Refresh()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }
    }
}
