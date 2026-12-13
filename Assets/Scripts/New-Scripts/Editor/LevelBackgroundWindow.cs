using New_Scripts.Background;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Aktif sahnedeki kameranın "LevelBackground" quad'ının materyalini değiştirir.
    /// Liste Assets/Material/Background altındaki materyallerdir. Sahneyi kaydetmez; Ctrl+Z geri alır.
    /// </summary>
    public class LevelBackgroundWindow : EditorWindow
    {
        private const string MaterialFolder = "Assets/Material/Background";
        private const string QuadName = "LevelBackground";

        [MenuItem("Tools/Arka Plan Seçici")]
        private static void Open() => GetWindow<LevelBackgroundWindow>("Arka Plan");

        private void OnHierarchyChange() => Repaint();
        private void OnProjectChange() => Repaint();
        private void OnInspectorUpdate() => Repaint(); // Ctrl+Z ve elle yapılan değişiklikler de görünsün

        private void OnGUI()
        {
            Scene scene = SceneManager.GetActiveScene();
            EditorGUILayout.LabelField("Sahne", scene.name, EditorStyles.boldLabel);

            MeshRenderer background = FindBackground(scene);
            if (background == null)
            {
                EditorGUILayout.HelpBox($"Bu sahnede bir kameranın altında '{QuadName}' yok.", MessageType.Info);
                return;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                bool current = background.sharedMaterial == material;

                using (new EditorGUI.DisabledScope(current))
                {
                    string label = current ? $"{material.name}  (takılı)" : material.name;
                    if (GUILayout.Button(label, GUILayout.Height(28))) Apply(background, material);
                }
            }

            EditorGUILayout.HelpBox("Sahne kaydedilmez: beğenirsen Ctrl+S, geri almak için Ctrl+Z.", MessageType.None);
        }

        private static MeshRenderer FindBackground(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Camera camera in root.GetComponentsInChildren<Camera>(true))
            {
                Transform quad = camera.transform.Find(QuadName);
                if (quad != null && quad.TryGetComponent(out MeshRenderer renderer)) return renderer;
            }
            return null;
        }

        private static void Apply(MeshRenderer background, Material material)
        {
            Undo.RecordObject(background, "Arka plan materyali");
            background.sharedMaterial = material;
            if (background.TryGetComponent(out LevelBackdropStyle style)) style.Apply();

            // Play Mode'daki değişiklik zaten geçici; sahne yalnız Edit Mode'da işaretlenir.
            if (!Application.isPlaying)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(background);
                EditorSceneManager.MarkSceneDirty(background.gameObject.scene);
            }
            SceneView.RepaintAll();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }
}
