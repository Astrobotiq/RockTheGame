using New_Scripts.Death;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace New_Scripts.Editor
{
    /// <summary>
    /// SpikePath araçları: tek tıkla stil, şekle göre alanlar, uyarılar, "Hedefe otur", sahne tutamaçları
    /// (boy ve görünür aralık uçları), öldürme bandı çizimi ve GameObject menüsü.
    /// </summary>
    [CustomEditor(typeof(SpikePath))]
    public class SpikePathEditor : UnityEditor.Editor
    {
        private const string MaterialPath = "Assets/Material/Hazard/M_SpikePath.mat";
        private const string SettingsPath = "Assets/Scripts/New-Scripts/Death/SO/SpikePathSettings.asset";

        private static readonly string[] StyleNames = { "Yumuşak", "Kuvars" };
        private static readonly string[] ShapeNames = { "Yay / Oval", "Kutu", "Çizgi" };
        private static readonly string[] ArcModeNames = { "Daire", "Oval" };
        private static readonly string[] DirectionNames = { "İki yana", "Dışa", "İçe" };
        private static readonly string[] LineDirectionNames = { "İki yana", "Üste", "Alta" };
        private static readonly (string, Vector2)[] RangePresets =
        {
            ("Üst yarım", new Vector2(0f, 180f)),
            ("Alt yarım", new Vector2(180f, 360f)),
            ("Sol yarım", new Vector2(90f, 270f)),
            ("Sağ yarım", new Vector2(270f, 450f))
        };
        private const float NumberWidth = 52f;
        private const float Gap = 6f;
        private static readonly Color KillFillColor = new Color(0.95f, 0.1f, 0.1f, 0.4f);
        private static readonly Color KillLineColor = new Color(0.6f, 0f, 0f, 1f);
        private const float KillLineWidth = 3f;
        private const int CapSegments = 16;
        private static readonly Color SizeHandleColor = Color.white;
        private static readonly Color RangeHandleColor = Color.yellow;

        private static bool _showAdvanced;
        private bool _oval;

        private SpikePath Path => (SpikePath)target;

        public override void OnInspectorGUI()
        {
            SpikePath path = Path;
            serializedObject.Update();

            EnumToolbar("style", StyleNames, 32f);

            DrawShapeSection();
            DrawRangeSection();
            DrawSpikeSection();
            DrawFitSection(path);

            _showAdvanced = EditorGUILayout.Foldout(_showAdvanced, "Gelişmiş", true);
            if (_showAdvanced || path.settings == null)
                EditorGUILayout.ObjectField(Prop("settings"), new GUIContent("Ortak ayarlar"));

            // Kurulum OnValidate üzerinden bir sonraki editör adımında yenilenir.
            serializedObject.ApplyModifiedProperties();

            DrawWarnings(path);
        }

        private void DrawShapeSection()
        {
            using (Section("Şekil"))
            {
                EnumToolbar("shape", ShapeNames, 24f);
                switch ((SpikePathShape)Prop("shape").enumValueIndex)
                {
                    case SpikePathShape.Arc:
                        DrawArcSize();
                        break;
                    case SpikePathShape.RoundedBox:
                        SerializedProperty half = Prop("halfSize");
                        // İnspector tam boyu gösterir, bileşen yarı boyu saklar.
                        Slider(half.FindPropertyRelative("x"), "Genişlik", 0.2f, 24f, 0.2f, 2f);
                        Slider(half.FindPropertyRelative("y"), "Yükseklik", 0.2f, 24f, 0.2f, 2f);
                        Vector2 size = half.vector2Value;
                        Slider(Prop("cornerRadius"), "Köşe yuvarlaklığı", 0f, Mathf.Min(size.x, size.y), 0f);
                        break;
                    default:
                        Slider(Prop("lineLength"), "Çizgi boyu", 0.5f, 30f, 0.1f);
                        break;
                }
            }
        }

        private void DrawArcSize()
        {
            SerializedProperty radii = Prop("radii");
            SerializedProperty x = radii.FindPropertyRelative("x");
            SerializedProperty y = radii.FindPropertyRelative("y");

            // Oval seçildiyse, sürüklerken x = y'ye denk gelse de oval kalır.
            if (!Mathf.Approximately(x.floatValue, y.floatValue)) _oval = true;

            int mode = GUILayout.Toolbar(_oval ? 1 : 0, ArcModeNames, EditorStyles.miniButton);
            if (mode != (_oval ? 1 : 0))
            {
                _oval = mode == 1;
                if (!_oval) y.floatValue = x.floatValue;
            }

            if (_oval)
            {
                Slider(x, "Yatay yarıçap", 0.5f, 12f, 0.1f);
                Slider(y, "Dikey yarıçap", 0.5f, 12f, 0.1f);
            }
            else
            {
                EditorGUI.BeginChangeCheck();
                Slider(x, "Yarıçap", 0.5f, 12f, 0.1f);
                if (EditorGUI.EndChangeCheck()) y.floatValue = x.floatValue;
            }
        }

        private void DrawRangeSection()
        {
            bool line = (SpikePathShape)Prop("shape").enumValueIndex == SpikePathShape.Line;
            float length = Prop("lineLength").floatValue;
            SerializedProperty ranges = Prop("visibleRanges");

            using (Section("Görünür parçalar"))
            {
                if (!line)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Tam", EditorStyles.miniButtonLeft)) ranges.arraySize = 0;
                        foreach ((string name, Vector2 range) in RangePresets)
                        {
                            if (!GUILayout.Button(name, EditorStyles.miniButtonMid)) continue;
                            ranges.arraySize = 1;
                            ranges.GetArrayElementAtIndex(0).vector2Value = range;
                        }
                    }
                }

                if (ranges.arraySize == 0)
                    EditorGUILayout.LabelField("Şeklin tamamı görünür.", EditorStyles.miniLabel);

                int remove = -1;
                for (int i = 0; i < ranges.arraySize; i++)
                {
                    using (new EditorGUILayout.VerticalScope(GUI.skin.box))
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            EditorGUILayout.LabelField($"Parça {i + 1}", EditorStyles.miniBoldLabel);
                            if (GUILayout.Button("Sil", EditorStyles.miniButton, GUILayout.Width(40f))) remove = i;
                        }

                        if (line) LineRange(ranges.GetArrayElementAtIndex(i), length);
                        else AngleRange(ranges.GetArrayElementAtIndex(i));
                    }
                }

                if (remove >= 0) ranges.DeleteArrayElementAtIndex(remove);

                if (GUILayout.Button("+ Parça ekle"))
                {
                    int count = ranges.arraySize;
                    Vector2 next;
                    if (line) next = count == 0 ? new Vector2(0f, length) : new Vector2(length * 0.5f, length);
                    else if (count == 0) next = new Vector2(200f, 340f);
                    else
                    {
                        float from = Mathf.Repeat(ranges.GetArrayElementAtIndex(count - 1).vector2Value.y + 20f, 360f);
                        next = new Vector2(from, from + 60f);
                    }

                    ranges.arraySize = count + 1;
                    ranges.GetArrayElementAtIndex(count).vector2Value = next;
                }

                if (!line) EditorGUILayout.LabelField("0° sağ, 90° üst, 180° sol, 270° alt", EditorStyles.centeredGreyMiniLabel);
            }
        }

        // Saklanan değer (başlangıç, bitiş) derecesi; inspector başlangıç + yay uzunluğu olarak gösterir.
        private static void AngleRange(SerializedProperty range)
        {
            Vector2 value = range.vector2Value;
            float sweep = value.y - value.x;
            if (sweep < 0f) sweep = Mathf.Repeat(sweep, 360f);

            EditorGUI.BeginChangeCheck();
            float start = SliderRow(EditorGUILayout.GetControlRect(), new GUIContent("Başlangıç (°)"),
                value.x, Mathf.Repeat(value.x, 360f), 0f, 360f, 1f);
            if (EditorGUI.EndChangeCheck()) range.vector2Value = new Vector2(start, start + sweep);

            EditorGUI.BeginChangeCheck();
            float next = SliderRow(EditorGUILayout.GetControlRect(), new GUIContent("Yay uzunluğu (°)"),
                sweep, sweep, 0f, 360f, 1f);
            if (EditorGUI.EndChangeCheck())
            {
                float from = range.vector2Value.x;
                range.vector2Value = new Vector2(from, from + Mathf.Clamp(next, 0f, 360f));
            }
        }

        private static void LineRange(SerializedProperty range, float length)
        {
            Vector2 value = range.vector2Value;
            Rect rect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), new GUIContent("Soldan (birim)"));
            var fromRect = new Rect(rect.x, rect.y, NumberWidth, rect.height);
            var toRect = new Rect(rect.xMax - NumberWidth, rect.y, NumberWidth, rect.height);
            var sliderRect = new Rect(fromRect.xMax + Gap, rect.y, rect.width - 2f * (NumberWidth + Gap), rect.height);

            float from = value.x, to = value.y;
            EditorGUI.BeginChangeCheck();
            EditorGUI.MinMaxSlider(sliderRect, ref from, ref to, 0f, length);
            if (EditorGUI.EndChangeCheck()) range.vector2Value = new Vector2(Round(from, 0.1f), Round(to, 0.1f));

            EditorGUI.BeginChangeCheck();
            from = EditorGUI.FloatField(fromRect, range.vector2Value.x);
            to = EditorGUI.FloatField(toRect, range.vector2Value.y);
            if (EditorGUI.EndChangeCheck()) range.vector2Value = new Vector2(from, to);
        }

        private void DrawSpikeSection()
        {
            bool line = (SpikePathShape)Prop("shape").enumValueIndex == SpikePathShape.Line;
            using (Section("Dikenler"))
            {
                EnumToolbar("direction", line ? LineDirectionNames : DirectionNames, 24f);
                Slider(Prop("spikeHeight"), "Diken boyu", 0f, 2f, 0f);
                Slider(Prop("spacing"), "Diken aralığı", 0.2f, 2f, 0.05f);
                Slider(Prop("coreThickness"), "Gövde kalınlığı", 0f, 2f, 0f);
                Slider(Prop("taperLength"), "Uç incelmesi", 0f, 3f, 0f);

                if (GUILayout.Button("Varsayılan ölçüler", EditorStyles.miniButton))
                {
                    Prop("spikeHeight").floatValue = 1f;
                    Prop("spacing").floatValue = 0.6f;
                    Prop("coreThickness").floatValue = 0.16f;
                    Prop("taperLength").floatValue = 1.2f;
                }
            }
        }

        private void DrawFitSection(SpikePath path)
        {
            if (path.shape == SpikePathShape.Line) return;

            using (Section("Hedefe otur"))
            {
                EditorGUILayout.ObjectField(Prop("fitTarget"), new GUIContent("Hedef"));
                Slider(Prop("fitGap"), "Hedefle boşluk", 0f, 3f, float.NegativeInfinity);

                bool ready = Prop("fitTarget").objectReferenceValue != null && path.settings != null;
                using (new EditorGUI.DisabledScope(!ready))
                {
                    if (GUILayout.Button(Prop("fitTarget").objectReferenceValue != null ? "Hedefe otur" : "Hedefe otur (önce hedef ata)", GUILayout.Height(26f)))
                    {
                        serializedObject.ApplyModifiedProperties();
                        FitToTarget(path);
                        serializedObject.Update();
                    }
                }
            }
        }

        private static void DrawWarnings(SpikePath path)
        {
            if (path.settings == null &&
                WarningWithFix("Ortak ayarlar atanmamış: diken yolu öldürmüyor.", "Ata", MessageType.Error))
                Apply(path, "Ortak ayarlar", () => path.settings = AssetDatabase.LoadAssetAtPath<SpikePathSettingsSO>(SettingsPath));

            if (path.shape == SpikePathShape.RoundedBox && !Mathf.Approximately(path.EffectiveCornerRadius, path.cornerRadius))
                EditorGUILayout.HelpBox($"Köşe yarıçapı {path.EffectiveCornerRadius:0.##} değerine sınırlandı.", MessageType.Warning);

            Vector3 scale = path.transform.lossyScale;
            if (!Mathf.Approximately(scale.x, 1f) || !Mathf.Approximately(scale.y, 1f))
            {
                if (WarningWithFix("Ölçek 1 olmalı; boyu yarıçapla ayarla.", "Ölçeği 1 yap", MessageType.Warning))
                {
                    Undo.RecordObject(path.transform, "Ölçek");
                    path.transform.localScale = Vector3.one;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(path.transform);
                }
            }

            if (path.InnerExtentClamped &&
                WarningWithFix("İki yana/içe diken bu yarıçapta iç tarafı doldurur; yarıçapı büyüt ya da Dışa kullan.", "Dışa yap", MessageType.Warning))
                Apply(path, "Yön", () => path.direction = SpikeDirection.Outward);
        }

        private static bool WarningWithFix(string message, string button, MessageType type)
        {
            EditorGUILayout.HelpBox(message, type);
            return GUILayout.Button(button, EditorStyles.miniButton);
        }

        // ---- İnspector yardımcıları ----

        private SerializedProperty Prop(string name) => serializedObject.FindProperty(name);

        private static EditorGUILayout.VerticalScope Section(string title)
        {
            EditorGUILayout.Space(4f);
            var scope = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            return scope;
        }

        private void EnumToolbar(string name, string[] names, float height)
        {
            SerializedProperty property = Prop(name);
            Rect rect = EditorGUILayout.GetControlRect(false, height);
            EditorGUI.BeginProperty(rect, GUIContent.none, property);
            EditorGUI.BeginChangeCheck();
            int index = GUI.Toolbar(rect, property.enumValueIndex, names);
            if (EditorGUI.EndChangeCheck()) property.enumValueIndex = index;
            EditorGUI.EndProperty();
        }

        // Kaydırıcı sık kullanılan aralığı kapsar; yanındaki kutuya aralık dışı değer de yazılabilir.
        // factor: gösterilen değer = saklanan değer * factor.
        private static void Slider(SerializedProperty property, string label, float min, float max, float hardMin, float factor = 1f)
        {
            Rect rect = EditorGUILayout.GetControlRect();
            GUIContent content = EditorGUI.BeginProperty(rect, new GUIContent(label, property.tooltip), property);
            EditorGUI.BeginChangeCheck();
            float shown = property.floatValue * factor;
            float next = SliderRow(rect, content, shown, shown, min, max, 0.01f);
            if (EditorGUI.EndChangeCheck()) property.floatValue = Mathf.Max(hardMin, next) / factor;
            EditorGUI.EndProperty();
        }

        private static float SliderRow(Rect rect, GUIContent label, float value, float knob, float min, float max, float step)
        {
            rect = EditorGUI.PrefixLabel(rect, label);
            var sliderRect = new Rect(rect.x, rect.y, rect.width - NumberWidth - Gap, rect.height);
            var numberRect = new Rect(rect.xMax - NumberWidth, rect.y, NumberWidth, rect.height);

            // PrefixLabel girintiyi uygular; alt kontroller ikinci kez girintilenmesin.
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            EditorGUI.BeginChangeCheck();
            float dragged = GUI.HorizontalSlider(sliderRect, Mathf.Clamp(knob, min, Mathf.Max(min, max)), min, max);
            if (EditorGUI.EndChangeCheck()) value = Round(dragged, step);
            value = EditorGUI.FloatField(numberRect, value);

            EditorGUI.indentLevel = indent;
            return value;
        }

        private static float Round(float value, float step) => (float)System.Math.Round(Mathf.Round(value / step) * (double)step, 3);

        /// <summary>Şeklin boyunu hedefe göre ayarlar: öldürme alanı hedeften en az fitGap uzakta kalır.</summary>
        private static bool FitToTarget(SpikePath path)
        {
            if (path.shape == SpikePathShape.Line || path.fitTarget == null || path.settings == null) return false;
            if (!TryGetExtents(path.fitTarget, out Vector2 extents)) return false;

            float kill = path.settings.KillFraction(path.style);
            var size = new Vector2(
                SpikePathMath.FitCenterline(extents.x, path.fitGap, path.direction, path.coreThickness, path.spikeHeight, kill),
                SpikePathMath.FitCenterline(extents.y, path.fitGap, path.direction, path.coreThickness, path.spikeHeight, kill));

            Apply(path, "Hedefe otur", () =>
            {
                SetSize(path, size);
                RefineToColliders(path, size);
            });
            return true;
        }

        private static void SetSize(SpikePath path, Vector2 size)
        {
            if (path.shape == SpikePathShape.Arc) path.radii = size;
            else path.halfSize = size;
        }

        // Sınır kutusu tahmini köşeli, dönük ya da diken yolu hedefte şaşar: boy oranı korunarak şekil büyütülüp
        // küçültülür, ta ki öldürme alanı ile hedefin gerçek collider'ları arasındaki en kısa mesafe fitGap olana dek.
        private static void RefineToColliders(SpikePath path, Vector2 size)
        {
            var targets = new System.Collections.Generic.List<Collider2D>();
            foreach (Collider2D c in path.fitTarget.GetComponents<Collider2D>())
                if (c.enabled && c.gameObject != path.gameObject) targets.Add(c);
            if (targets.Count == 0) return;

            float GapAt(float scale)
            {
                SetSize(path, size * scale);
                path.Rebuild();
                Physics2D.SyncTransforms();
                float best = float.PositiveInfinity;
                foreach (EdgeCollider2D edge in path.GetComponents<EdgeCollider2D>())
                {
                    if (!edge.enabled) continue;
                    foreach (Collider2D target in targets)
                    {
                        ColliderDistance2D d = Physics2D.Distance(edge, target);
                        if (d.isValid) best = Mathf.Min(best, d.distance);
                    }
                }
                return best;
            }

            if (float.IsPositiveInfinity(GapAt(1f))) { SetSize(path, size); return; }
            SetSize(path, size * SpikePathMath.SolveIncreasing(GapAt, path.fitGap, 1f));
        }

        private static bool TryGetExtents(Component fitTarget, out Vector2 extents)
        {
            if (fitTarget.TryGetComponent(out CircleCollider2D circle))
            {
                Vector3 scale = circle.transform.lossyScale;
                float radius = circle.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
                extents = new Vector2(radius, radius);
                return true;
            }

            var targetRenderer = fitTarget as Renderer;
            var targetCollider = fitTarget as Collider2D;
            if (targetRenderer == null && targetCollider == null && !fitTarget.TryGetComponent(out targetRenderer))
                fitTarget.TryGetComponent(out targetCollider);

            if (targetRenderer != null) extents = targetRenderer.bounds.extents;
            else if (targetCollider != null) extents = targetCollider.bounds.extents;
            else extents = Vector2.zero;
            return targetRenderer != null || targetCollider != null;
        }

        private static void Apply(SpikePath path, string undoName, System.Action change)
        {
            Undo.RecordObject(path, undoName);
            change();
            path.Rebuild();
            EditorUtility.SetDirty(path);
            PrefabUtility.RecordPrefabInstancePropertyModifications(path);
        }

        // ---- Sahne ----

        private void OnSceneGUI()
        {
            SpikePath path = Path;
            using (new Handles.DrawingScope(path.transform.localToWorldMatrix))
            {
                DrawSizeHandles(path, _oval);
                DrawRangeHandles(path);
            }
        }

        // Gizmo olarak çizilir: obje seçiliyken Scene view'da ve Gizmos açık Game view'da, Edit ve Play Mode'da.
        // Alan yeniden hesaplanmaz, objedeki gerçek collider'lardan okunur: fizikte öldüren kapsül zinciri.
        [DrawGizmo(GizmoType.Selected | GizmoType.Active)]
        private static void DrawKillArea(SpikePath path, GizmoType gizmoType)
        {
            if (Event.current.type != EventType.Repaint) return;

            using (new Handles.DrawingScope(Matrix4x4.identity))
            {
                CompareFunction previousTest = Handles.zTest;
                Handles.zTest = CompareFunction.Always;
                foreach (EdgeCollider2D edge in path.GetComponents<EdgeCollider2D>())
                {
                    if (edge.enabled) DrawCapsuleChain(edge);
                }
                Handles.zTest = previousTest;
            }
        }

        private static void DrawCapsuleChain(EdgeCollider2D edge)
        {
            Vector2[] local = edge.points;
            int count = local.Length;
            if (count < 2) return;

            var points = new Vector3[count];
            for (int i = 0; i < count; i++) points[i] = edge.transform.TransformPoint(local[i] + edge.offset);

            // edgeRadius transform ölçeğinden etkilenmez.
            float radius = edge.edgeRadius;
            bool closed = (points[0] - points[count - 1]).sqrMagnitude < 1e-6f;
            var left = new Vector3[count];
            var right = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                int previous = i > 0 ? i - 1 : closed ? count - 2 : 0;
                int next = i < count - 1 ? i + 1 : closed ? 1 : count - 1;
                Vector3 tangent = (points[next] - points[previous]).normalized;
                Vector3 side = new Vector3(-tangent.y, tangent.x) * radius;
                left[i] = points[i] + side;
                right[i] = points[i] - side;
            }

            Handles.color = KillFillColor;
            for (int i = 1; i < count; i++) Handles.DrawAAConvexPolygon(left[i - 1], left[i], right[i], right[i - 1]);

            Handles.color = KillLineColor;
            Handles.DrawAAPolyLine(KillLineWidth, left);
            Handles.DrawAAPolyLine(KillLineWidth, right);

            if (closed) return;
            // Uç yarım daireleri: yolun dışına doğru, bir kenardan ötekine.
            DrawCap(points[count - 1], right[count - 1] - points[count - 1]);
            DrawCap(points[0], left[0] - points[0]);
        }

        private static void DrawCap(Vector3 center, Vector3 from)
        {
            var arc = new Vector3[CapSegments + 1];
            for (int i = 0; i <= CapSegments; i++) arc[i] = center + Quaternion.Euler(0f, 0f, 180f * i / CapSegments) * from;

            Handles.color = KillFillColor;
            Handles.DrawSolidArc(center, Vector3.forward, from, 180f, from.magnitude);
            Handles.color = KillLineColor;
            Handles.DrawAAPolyLine(KillLineWidth, arc);
        }

        private static void DrawSizeHandles(SpikePath path, bool oval)
        {
            Handles.color = SizeHandleColor;
            switch (path.shape)
            {
                case SpikePathShape.Arc:
                    bool circle = !oval && Mathf.Approximately(path.radii.x, path.radii.y);
                    if (Slide(new Vector2(path.radii.x, 0f), Vector3.right, out Vector2 x))
                    {
                        float r = Mathf.Max(0.1f, x.x);
                        Apply(path, "Yarıçap", () => path.radii = new Vector2(r, circle ? r : path.radii.y));
                    }
                    if (Slide(new Vector2(0f, path.radii.y), Vector3.up, out Vector2 y))
                    {
                        float r = Mathf.Max(0.1f, y.y);
                        Apply(path, "Yarıçap", () => path.radii = new Vector2(circle ? r : path.radii.x, r));
                    }
                    break;
                case SpikePathShape.RoundedBox:
                    if (Drag(path.halfSize, out Vector2 corner))
                        Apply(path, "Yarı boy", () => path.halfSize = Vector2.Max(corner, new Vector2(0.1f, 0.1f)));
                    break;
                default:
                    foreach (float end in new[] { -1f, 1f })
                    {
                        if (Slide(new Vector2(end * path.lineLength * 0.5f, 0f), Vector3.right, out Vector2 p))
                            Apply(path, "Çizgi boyu", () => path.lineLength = Mathf.Max(0.1f, p.x * end * 2f));
                    }
                    break;
            }
        }

        private static void DrawRangeHandles(SpikePath path)
        {
            Handles.color = RangeHandleColor;
            for (int i = 0; i < path.visibleRanges.Count; i++)
            {
                for (int end = 0; end < 2; end++)
                {
                    float value = path.visibleRanges[i][end];
                    if (!Drag(RangeEndPoint(path, value), out Vector2 p)) continue;

                    float next;
                    if (path.shape == SpikePathShape.Line)
                    {
                        next = Mathf.Clamp(Mathf.Round((p.x + path.lineLength * 0.5f) * 10f) / 10f, 0f, path.lineLength);
                    }
                    else
                    {
                        // Açı önceki değerin yakınında kalsın (200 iken -160'a sıçramasın).
                        float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                        next = Mathf.Round(value + Mathf.DeltaAngle(value, angle));
                    }

                    int index = i, component = end;
                    Apply(path, "Görünür aralık", () =>
                    {
                        Vector2 range = path.visibleRanges[index];
                        range[component] = next;
                        path.visibleRanges[index] = range;
                    });
                }
            }
        }

        private static Vector2 RangeEndPoint(SpikePath path, float value)
        {
            switch (path.shape)
            {
                case SpikePathShape.Arc:
                    return SpikePathMath.OvalPointAtPolarAngle(path.radii.x, path.radii.y, value);
                case SpikePathShape.RoundedBox:
                    return SpikePathMath.RoundedBoxPointAtPolarAngle(path.halfSize, path.EffectiveCornerRadius, value);
                default:
                    return new Vector2(Mathf.Clamp(value, 0f, path.lineLength) - path.lineLength * 0.5f, 0f);
            }
        }

        private static bool Slide(Vector2 position, Vector3 direction, out Vector2 moved)
        {
            EditorGUI.BeginChangeCheck();
            moved = Handles.Slider(position, direction, HandleSize(position), Handles.DotHandleCap, 0f);
            return EditorGUI.EndChangeCheck();
        }

        private static bool Drag(Vector2 position, out Vector2 moved)
        {
            EditorGUI.BeginChangeCheck();
            moved = Handles.FreeMoveHandle(position, HandleSize(position), Vector3.zero, Handles.DotHandleCap);
            return EditorGUI.EndChangeCheck();
        }

        private static float HandleSize(Vector3 position) => HandleUtility.GetHandleSize(position) * 0.06f;

        // ---- Menü ----

        [MenuItem("GameObject/RockTheGame/Diken Yolu", false, 10)]
        private static void Create(MenuCommand command)
        {
            var parent = command.context as GameObject;
            if (parent == null) parent = Selection.activeGameObject;

            var go = new GameObject("SpikePath");
            if (parent != null)
            {
                GameObjectUtility.SetParentAndAlign(go, parent);
            }
            else
            {
                StageUtility.PlaceGameObjectInCurrentStage(go);
                if (SceneView.lastActiveSceneView != null)
                    go.transform.position = (Vector2)SceneView.lastActiveSceneView.pivot;
            }

            go.layer = LayerMask.NameToLayer("Death");
            Undo.RegisterCreatedObjectUndo(go, "Diken Yolu");

            var path = go.AddComponent<SpikePath>();
            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            meshRenderer.sortingLayerName = "Platform";
            meshRenderer.sortingOrder = 1;
            path.settings = AssetDatabase.LoadAssetAtPath<SpikePathSettingsSO>(SettingsPath);
            path.radii = new Vector2(3f, 3f);
            path.visibleRanges.Add(new Vector2(200f, 340f));
            path.Rebuild();
            // DeathZone bir Collider2D ister: Rebuild'den sonra eklenir.
            go.AddComponent<DeathZone>();

            if (parent != null)
            {
                Component fitTarget = parent.GetComponent<Collider2D>();
                if (fitTarget == null) fitTarget = parent.GetComponent<Renderer>();
                path.fitTarget = fitTarget;
                FitToTarget(path);
            }

            Selection.activeGameObject = go;
        }
    }
}
