using New_Scripts.Flower;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Sade çiçek görünümü inspector'ı: görünüm SO'su, yön ve önizleme açıklığı. Şekil/animasyon değerleri görünüm
    /// SO'sunda; katlanmış bölümden düzenlenir (o görünümü kullanan bütün çiçekler değişir).
    /// </summary>
    [CustomEditor(typeof(FlowerBloom)), CanEditMultipleObjects]
    public class FlowerBloomEditor : UnityEditor.Editor
    {
        private static bool _styleFoldout;

        private SerializedProperty _style, _open, _orientation;
        private UnityEditor.Editor _styleEditor;

        private void OnEnable()
        {
            _style = serializedObject.FindProperty("style");
            _open = serializedObject.FindProperty("open");
            _orientation = serializedObject.FindProperty("orientationDeg");
        }

        private void OnDisable()
        {
            if (_styleEditor != null) DestroyImmediate(_styleEditor);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_style, new GUIContent("Görünüm", _style.tooltip));
            if (_style.objectReferenceValue == null && !_style.hasMultipleDifferentValues)
                EditorGUILayout.HelpBox("Görünüm atanmamış: çiçek çizilmez. FlowerStyle_Pasiflora gibi bir görünüm seç.", MessageType.Warning);

            EditorGUILayout.Slider(_orientation, -180f, 180f, new GUIContent("Yön (derece)", _orientation.tooltip));
            EditorGUILayout.PropertyField(_open, new GUIContent("Önizleme açıklığı", "Yalnızca editörde: 0 kapalı, 1 açık. Oyunda döngü sürer."));

            EditorGUILayout.Space(6f);
            if (_style.objectReferenceValue != null && !_style.hasMultipleDifferentValues)
            {
                _styleFoldout = EditorGUILayout.Foldout(_styleFoldout, "Görünümü düzenle (bu görünümü kullanan BÜTÜN çiçekler değişir)", true);
                if (_styleFoldout)
                {
                    EditorGUILayout.HelpBox(
                        "Yaprak/katman sayısı, materyal ya da taç şeridi değişince Rebuild gerekir: bunu Node-Flower prefab'ını " +
                        "açıp orada yap, sahnedeki örneklerde değil.", MessageType.Info);
                    EditorGUI.indentLevel++;
                    CreateCachedEditor(_style.objectReferenceValue, null, ref _styleEditor);
                    _styleEditor.OnInspectorGUI();
                    EditorGUI.indentLevel--;
                }
            }

            serializedObject.ApplyModifiedProperties();

            if (!serializedObject.isEditingMultipleObjects && GUILayout.Button("Rebuild"))
            {
                var bloom = (FlowerBloom)target;
                if (PrefabUtility.IsPartOfPrefabInstance(bloom) &&
                    !EditorUtility.DisplayDialog("Rebuild", "Bu bir prefab örneği: Rebuild modeli örnekte yeniden kurar ve " +
                        "prefab override'ı bırakır. Prefab'ın kendisinde yapmak daha temiz. Yine de devam edilsin mi?", "Devam", "Vazgeç"))
                    return;
                bloom.Rebuild();
                EditorUtility.SetDirty(bloom);
                if (bloom.gameObject.scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(bloom.gameObject.scene);
            }
        }
    }

    /// <summary>Ritim SO'sunda döngü şeridi: sürelerin oranı bir bakışta görünsün.</summary>
    [CustomEditor(typeof(FlowerRhythmSO))]
    public class FlowerRhythmSOEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var tm = ((FlowerRhythmSO)target).timings;
            float len = Mathf.Max(0.01f, tm.CycleLength);
            Rect bar = GUILayoutUtility.GetRect(10f, 22f, GUILayout.ExpandWidth(true));
            FlowerTimelineDrawing.DrawBar(bar, tm, 0f, 0f, len, labels: true);
            FlowerTimelineDrawing.GrabWindow(tm, out float gs, out float ge);
            EditorGUILayout.LabelField($"Döngü {len:0.00} sn · tutulabilir {ge - gs:0.00} sn", EditorStyles.miniLabel);
            DrawDefaultInspector();
        }
    }
}
