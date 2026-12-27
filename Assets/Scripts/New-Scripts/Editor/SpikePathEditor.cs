using New_Scripts.Death;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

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
        private static readonly string[] ShapeNames = { "Yay / Oval", "Kutu", "Çizgi", "Duvar" };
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
        private static readonly Color SizeHandleColor = Color.white;
        private static readonly Color RangeHandleColor = Color.yellow;
        private static readonly Color SurfaceStartColor = Color.cyan;
        private static readonly Color SurfaceEndColor = new Color(1f, 0.5f, 0.1f);
        private static readonly Color PocketColor = Color.yellow;
        private const float PocketLineWidth = 5f;

        private static bool _showAdvanced;
        private bool _oval;

        private SpikePath Path => (SpikePath)target;

        public override void OnInspectorGUI()
        {
            SpikePath path = Path;
            serializedObject.Update();

            EnumToolbar("style", StyleNames, 32f);

            DrawShapeSection();
            if (path.shape != SpikePathShape.Surface) DrawRangeSection();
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
                    case SpikePathShape.Surface:
                        DrawSurfaceSection();
                        break;
                    default:
                        Slider(Prop("lineLength"), "Çizgi boyu", 0.5f, 30f, 0.1f);
                        break;
                }
            }
        }

        private string _surfaceMessage;

        private void DrawSurfaceSection()
        {
            SpikePath path = Path;
            EditorGUILayout.PropertyField(Prop("surfaceTilemap"), new GUIContent("Karo haritası (Ground)"));
            if (path.surfaceTilemap == null)
                EditorGUILayout.HelpBox("Karo haritası yok: yol çıkarılamıyor. \"Duvara yeniden otur\" odanın Ground'unu bulup atar.", MessageType.Warning);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Diğer yandan dolaş", GUILayout.Height(22f)))
                    Prop("surfaceForward").boolValue = !Prop("surfaceForward").boolValue;
                EditorGUILayout.PropertyField(Prop("surfaceClosed"), new GUIContent("Kapalı döngü"));
            }

            if (GUILayout.Button("Duvara yeniden otur", GUILayout.Height(22f)))
            {
                serializedObject.ApplyModifiedProperties();
                bool ok = SpikeSurfaceEditing.Resit(path, out _surfaceMessage);
                if (!ok) Debug.LogWarning($"{path.name}: Duvara yeniden otur yapılamadı: {_surfaceMessage}", path);
                _surfaceMessageIsError = !ok;
                serializedObject.Update();
            }
            if (!string.IsNullOrEmpty(_surfaceMessage))
                EditorGUILayout.HelpBox(_surfaceMessage, _surfaceMessageIsError ? MessageType.Warning : MessageType.Info);

            SpikeSurfaceEditing.View view = SpikeSurfaceEditing.GetView(path);
            if (view == null) return;
            if (path.surfaceClosed)
            {
                EditorGUILayout.LabelField($"Kapalı döngü, {view.Path.Length:0.#} birim.", EditorStyles.miniLabel);
                return;
            }
            EditorGUILayout.LabelField(
                $"{view.Path.Length:0.#} birim. Başlangıç: {SpikeSurfaceEditing.EndKindLabel(view.StartKind)}, bitiş: {SpikeSurfaceEditing.EndKindLabel(view.EndKind)}.",
                EditorStyles.miniLabel);
            if (view.HasPocketAtStart)
                EditorGUILayout.HelpBox($"Başlangıçtan önce {view.StartBare:0.#} birimlik çıplak yüz kalıyor: oyuncu durabilir. Ucu köşeye ya da en az 1 birim uzağa al.", MessageType.Warning);
            if (view.HasPocketAtEnd)
                EditorGUILayout.HelpBox($"Bitişten sonra {view.EndBare:0.#} birimlik çıplak yüz kalıyor: oyuncu durabilir. Ucu köşeye ya da en az 1 birim uzağa al.", MessageType.Warning);
        }

        private bool _surfaceMessageIsError;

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
            bool surface = (SpikePathShape)Prop("shape").enumValueIndex == SpikePathShape.Surface;
            using (Section("Dikenler"))
            {
                // Duvar şeklinde diken daima dışa ve incelme sabit (0.8): yön ve uç incelmesi gösterilmez.
                if (!surface) EnumToolbar("direction", line ? LineDirectionNames : DirectionNames, 24f);
                EditorGUILayout.PropertyField(Prop("alwaysKills"), new GUIContent("Her temasta öldür"));
                Slider(Prop("spikeHeight"), "Diken boyu", 0f, 2f, 0f);
                Slider(Prop("spacing"), "Diken aralığı", 0.2f, 2f, 0.05f);
                Slider(Prop("coreThickness"), "Gövde kalınlığı", 0f, 2f, 0f);
                if (!surface) Slider(Prop("taperLength"), "Uç incelmesi", 0f, 3f, 0f);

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
            if (path.shape == SpikePathShape.Line || path.shape == SpikePathShape.Surface) return;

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
                foreach (PolygonCollider2D edge in path.GetComponents<PolygonCollider2D>())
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
                if (path.shape == SpikePathShape.Surface)
                {
                    DrawSurfaceHandles(path);
                    return;
                }
                DrawSizeHandles(path, _oval);
                DrawRangeHandles(path);
            }
        }

        // Gizmo olarak çizilir: obje seçiliyken Scene view'da ve Gizmos açık Game view'da, Edit ve Play Mode'da.
        // Alan yeniden hesaplanmaz, objedeki gerçek collider'lardan okunur: fizikte öldüren PolygonCollider2D bandı.
        [DrawGizmo(GizmoType.Selected | GizmoType.Active)]
        private static void DrawKillArea(SpikePath path, GizmoType gizmoType)
        {
            if (Event.current.type != EventType.Repaint) return;

            using (new Handles.DrawingScope(Matrix4x4.identity))
            {
                CompareFunction previousTest = Handles.zTest;
                Handles.zTest = CompareFunction.Always;
                foreach (PolygonCollider2D poly in path.GetComponents<PolygonCollider2D>())
                {
                    if (poly.enabled) DrawBand(poly);
                }
                if (path.shape == SpikePathShape.Surface) DrawPockets(path);
                Handles.zTest = previousTest;
            }
        }

        // İçbükey bant dışbükey parçalara bölünmüş hâliyle (GetShapes) doldurulur; çevre çizgisi yol halkalarından.
        private static void DrawBand(PolygonCollider2D poly)
        {
            var group = new PhysicsShapeGroup2D();
            poly.GetShapes(group);
            var vertices = new System.Collections.Generic.List<Vector2>();
            Handles.color = KillFillColor;
            for (int i = 0; i < group.shapeCount; i++)
            {
                group.GetShapeVertices(i, vertices);
                if (vertices.Count < 3) continue;
                var world = new Vector3[vertices.Count];
                for (int v = 0; v < world.Length; v++) world[v] = group.localToWorldMatrix.MultiplyPoint3x4(vertices[v]);
                Handles.DrawAAConvexPolygon(world);
            }

            Handles.color = KillLineColor;
            for (int p = 0; p < poly.pathCount; p++)
            {
                Vector2[] local = poly.GetPath(p);
                var ring = new Vector3[local.Length + 1];
                for (int i = 0; i < local.Length; i++) ring[i] = poly.transform.TransformPoint(local[i] + poly.offset);
                ring[local.Length] = ring[0];
                Handles.DrawAAPolyLine(KillLineWidth, ring);
            }
        }

        // Çıplak yüz cebi: yolun bittiği yerden sonra aynı yüzde 1 birimden kısa kalan, oyuncunun durabileceği yer.
        private static void DrawPockets(SpikePath path)
        {
            SpikeSurfaceEditing.View view = SpikeSurfaceEditing.GetView(path);
            if (view == null || path.surfaceClosed) return;

            SurfaceLoop loop = view.Outline.Loops[view.From.Loop];
            bool forward = path.surfaceForward;
            // Başlangıçtan önce s yürüyüşün tersine, bitişten sonra yürüyüş yönüne gider.
            if (view.HasPocketAtStart) DrawPocket(path, view, loop, view.From.S, view.StartBare, !forward);
            if (view.HasPocketAtEnd) DrawPocket(path, view, loop, view.To.S, view.EndBare, forward);
        }

        private static void DrawPocket(SpikePath path, SpikeSurfaceEditing.View view, SurfaceLoop loop, float s, float length, bool increasing)
        {
            Vector2 a = SpikeSurfaceMath.PointAt(loop, s);
            Vector2 b = SpikeSurfaceMath.PointAt(loop, increasing ? s + length : s - length);
            // Dolu taraf s artarken sağdadır: dışa yön, artış yönünün solu.
            Vector2 along = (increasing ? b - a : a - b).normalized;
            Vector2 outward = new Vector2(-along.y, along.x) * 0.15f;

            Vector3 wa = path.transform.TransformPoint(a + outward + view.Offset);
            Vector3 wb = path.transform.TransformPoint(b + outward + view.Offset);
            Handles.color = PocketColor;
            Handles.DrawAAPolyLine(PocketLineWidth, wa, wb);
            Handles.DrawSolidDisc(wb, Vector3.forward, HandleUtility.GetHandleSize(wb) * 0.06f);
            Vector3 mid = (wa + wb) * 0.5f + (Vector3)(outward.normalized * 0.45f);
            Handles.Label(mid, $"! {length:0.#} birim çıplak yüz");
        }

        // Başlangıç ve bitiş: dış hat üstünde kayar, 0.5'e yapışır, köşeye yakınken köşeye çekilir. Uç türü yanında etiket.
        private static void DrawSurfaceHandles(SpikePath path)
        {
            SpikeSurfaceEditing.View view = SpikeSurfaceEditing.GetView(path);
            if (view == null) return;

            int count = path.surfaceClosed ? 1 : 2;
            for (int end = 0; end < count; end++)
            {
                bool isStart = end == 0;
                Vector2 local = (isStart ? view.From.Position : view.To.Position) + view.Offset;
                Handles.color = isStart ? SurfaceStartColor : SurfaceEndColor;

                if (Drag(local, out Vector2 moved))
                {
                    // Açık yolda uç, diğer ucun döngüsünde kalır (iki uç farklı döngüde olursa yol kurulamaz).
                    int onlyLoop = path.surfaceClosed ? -1 : (isStart ? view.To.Loop : view.From.Loop);
                    if (SpikeSurfaceMath.TrySnap(view.Outline, moved - view.Offset, out SurfacePoint snapped, SpikeSurfaceEditing.CornerPull, onlyLoop))
                    {
                        Vector2 next = snapped.Position + view.Offset;
                        Apply(path, isStart ? "Duvar başlangıcı" : "Duvar bitişi", () =>
                        {
                            if (isStart) path.surfaceStart = next;
                            else path.surfaceEnd = next;
                        });
                    }
                }

                string kind = SpikeSurfaceEditing.EndKindLabel(isStart ? view.StartKind : view.EndKind);
                string label = path.surfaceClosed ? "başlangıç" : (isStart ? "başlangıç: " : "bitiş: ") + kind;
                Handles.Label(local + Vector2.up * HandleUtility.GetHandleSize(local) * 0.18f, label);
            }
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

        [MenuItem("GameObject/RockTheGame/Diken Yolu (Duvar)", false, 11)]
        private static void CreateSurface(MenuCommand command)
        {
            var context = command.context as GameObject;
            if (context == null) context = Selection.activeGameObject;

            // Referans: seçili obje (oda kökü değilse), yoksa Scene view merkezi.
            Vector2 reference = SceneView.lastActiveSceneView != null ? (Vector2)SceneView.lastActiveSceneView.pivot : Vector2.zero;
            if (context != null && context.GetComponent<Room>() == null) reference = context.transform.position;

            Tilemap ground = SpikeSurfaceEditing.FindGround(context, reference, out string error);
            SpikePath path = ground != null ? SpikeSurfaceEditing.Create(ground, reference, out error) : null;
            if (path == null)
            {
                Debug.LogWarning($"Diken Yolu (Duvar): {error}");
                EditorUtility.DisplayDialog("Diken Yolu (Duvar)", error, "Tamam");
                return;
            }
            Selection.activeGameObject = path.gameObject;
        }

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
