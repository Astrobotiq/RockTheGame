using New_Scripts.Flower;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Level designer için sade çiçek döngüsü inspector'ı: ritim, döngü şeridi, faz kayması. Özel süre ve oyun hissi
    /// değerleri (bırakma itişi, hit-stop) katlanmış bölümlerde.
    /// </summary>
    [CustomEditor(typeof(FlowerCycle)), CanEditMultipleObjects]
    public class FlowerCycleEditor : UnityEditor.Editor
    {
        private static bool _rhythmFoldout;
        private static bool _advancedFoldout;

        private SerializedProperty _rhythm, _override, _timings, _offset, _collider, _impulse, _hitStop, _hitStopSeconds;
        private UnityEditor.Editor _rhythmEditor;

        private void OnEnable()
        {
            _rhythm = serializedObject.FindProperty("rhythm");
            _override = serializedObject.FindProperty("overrideTimings");
            _timings = serializedObject.FindProperty("timings");
            _offset = serializedObject.FindProperty("phaseOffset");
            _collider = serializedObject.FindProperty("nodeCollider");
            _impulse = serializedObject.FindProperty("releaseImpulse");
            _hitStop = serializedObject.FindProperty("snapHitStop");
            _hitStopSeconds = serializedObject.FindProperty("snapHitStopSeconds");
        }

        private void OnDisable()
        {
            if (_rhythmEditor != null) DestroyImmediate(_rhythmEditor);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var flower = (FlowerCycle)target;

            EditorGUILayout.PropertyField(_rhythm, new GUIContent("Ritim", _rhythm.tooltip));
            bool usesRhythm = !_override.boolValue && _rhythm.objectReferenceValue != null && !_rhythm.hasMultipleDifferentValues;
            if (_rhythm.objectReferenceValue == null && !_rhythm.hasMultipleDifferentValues)
                EditorGUILayout.HelpBox("Ritim yok: bu çiçeğin kendi süreleri kullanılıyor.", MessageType.None);

            // Döngü şeridi: tek bir döngü; sarı çizgi oda uyandığında çiçeğin başladığı an (faz kayması).
            if (!serializedObject.isEditingMultipleObjects)
            {
                var tm = flower.Timings;
                float len = Mathf.Max(0.01f, tm.CycleLength);
                EditorGUILayout.Space(2f);
                Rect bar = GUILayoutUtility.GetRect(10f, 22f, GUILayout.ExpandWidth(true));
                FlowerTimelineDrawing.DrawBar(bar, tm, 0f, 0f, len, labels: true);
                float x = bar.x + Mathf.Repeat(_offset.floatValue, len) / len * bar.width;
                EditorGUI.DrawRect(new Rect(x - 1f, bar.y - 2f, 2f, bar.height + 4f), new Color(1f, 0.92f, 0.3f));
                FlowerTimelineDrawing.GrabWindow(tm, out float gs, out float ge);
                EditorGUILayout.LabelField($"Döngü {len:0.00} sn · tutulabilir {ge - gs:0.00} sn · sarı çizgi: odaya girişte başladığı yer",
                    EditorStyles.miniLabel);

                EditorGUI.BeginChangeCheck();
                float v = EditorGUILayout.Slider(new GUIContent("Faz kayması (sn)", _offset.tooltip), Mathf.Repeat(_offset.floatValue, len), 0f, len);
                if (EditorGUI.EndChangeCheck()) _offset.floatValue = v;
            }
            else
            {
                EditorGUILayout.PropertyField(_offset, new GUIContent("Faz kayması (sn)", _offset.tooltip));
            }

            if (GUILayout.Button("Çiçek Zamanlayıcısını Aç (odadaki tüm çiçekler)", GUILayout.Height(24f)))
                FlowerTimelineWindow.OpenFor(flower);

            EditorGUILayout.Space(6f);
            EditorGUILayout.PropertyField(_override, new GUIContent("Bu çiçeğe özel süre", _override.tooltip));
            if (_override.boolValue || _rhythm.objectReferenceValue == null)
            {
                EditorGUI.indentLevel++;
                DrawTimings(_timings);
                if (_rhythm.objectReferenceValue is FlowerRhythmSO src && GUILayout.Button("Ritimden kopyala"))
                {
                    foreach (var t in targets)
                    {
                        var so = new SerializedObject(t);
                        CopyTimings(src.timings, so.FindProperty("timings"));
                        so.ApplyModifiedProperties();
                    }
                    serializedObject.Update();
                }
                EditorGUI.indentLevel--;
            }
            else if (usesRhythm)
            {
                _rhythmFoldout = EditorGUILayout.Foldout(_rhythmFoldout, "Ritmi düzenle (bu ritmi kullanan BÜTÜN çiçekler değişir)", true);
                if (_rhythmFoldout)
                {
                    EditorGUI.indentLevel++;
                    CreateCachedEditor(_rhythm.objectReferenceValue, null, ref _rhythmEditor);
                    _rhythmEditor.OnInspectorGUI();
                    EditorGUI.indentLevel--;
                }
            }

            EditorGUILayout.Space(6f);
            _advancedFoldout = EditorGUILayout.Foldout(_advancedFoldout, "Gelişmiş (his ve bağlantılar)", true);
            if (_advancedFoldout)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(_impulse);
                EditorGUILayout.PropertyField(_hitStop);
                if (_hitStop.boolValue) EditorGUILayout.PropertyField(_hitStopSeconds);
                EditorGUILayout.PropertyField(_collider);
                EditorGUI.indentLevel--;
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static void DrawTimings(SerializedProperty timings)
        {
            var it = timings.Copy();
            var end = it.GetEndProperty();
            if (!it.NextVisible(true)) return;
            while (!SerializedProperty.EqualContents(it, end))
            {
                EditorGUILayout.PropertyField(it, true);
                if (!it.NextVisible(false)) break;
            }
        }

        private static void CopyTimings(FlowerCycleTimings tm, SerializedProperty p)
        {
            p.FindPropertyRelative("closed").floatValue = tm.closed;
            p.FindPropertyRelative("opening").floatValue = tm.opening;
            p.FindPropertyRelative("open").floatValue = tm.open;
            p.FindPropertyRelative("warning").floatValue = tm.warning;
            p.FindPropertyRelative("snap").floatValue = tm.snap;
            p.FindPropertyRelative("hint").floatValue = tm.hint;
            p.FindPropertyRelative("grabAt").floatValue = tm.grabAt;
            p.FindPropertyRelative("coyote").floatValue = tm.coyote;
        }
    }
}
