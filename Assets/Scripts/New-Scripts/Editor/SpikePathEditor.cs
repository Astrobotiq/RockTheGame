using New_Scripts.Death;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
        private static readonly Color KillColor = new Color(0.9f, 0.1f, 0.1f, 0.25f);
        private static readonly Color SizeHandleColor = Color.white;
        private static readonly Color RangeHandleColor = Color.yellow;

        private SpikePath Path => (SpikePath)target;

        public override void OnInspectorGUI()
        {
            SpikePath path = Path;

            var style = (SpikeStyle)GUILayout.Toolbar((int)path.style, StyleNames, GUILayout.Height(32));
            if (style != path.style) Apply(path, "Diken stili", () => path.style = style);
            EditorGUILayout.Space();

            serializedObject.Update();
            Field("shape", "Şekil");
            switch (path.shape)
            {
                case SpikePathShape.Arc:
                    Field("radii", "Yarıçap (x, y)");
                    break;
                case SpikePathShape.RoundedBox:
                    Field("halfSize", "Yarı boy");
                    Field("cornerRadius", "Köşe yarıçapı");
                    break;
                default:
                    Field("lineLength", "Çizgi boyu");
                    break;
            }

            Field("visibleRanges", path.shape == SpikePathShape.Line ? "Görünür aralıklar (birim)" : "Görünür aralıklar (derece)");
            Field("direction", "Yön");
            Field("spikeHeight", "Diken boyu");
            Field("spacing", "Aralık");
            Field("coreThickness", "Gövde kalınlığı");
            Field("taperLength", "Uç incelmesi");
            EditorGUILayout.Space();
            Field("fitTarget", "Hedef");
            Field("fitGap", "Hedefle boşluk");
            Field("settings", "Ortak ayarlar");
            serializedObject.ApplyModifiedProperties();

            DrawFitButton(path);
            DrawWarnings(path);
        }

        private void Field(string name, string label)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty(name), new GUIContent(label), true);
        }

        private static void DrawFitButton(SpikePath path)
        {
            using (new EditorGUI.DisabledScope(path.shape == SpikePathShape.Line || path.fitTarget == null || path.settings == null))
            {
                if (GUILayout.Button("Hedefe otur", GUILayout.Height(26))) FitToTarget(path);
            }
        }

        private static void DrawWarnings(SpikePath path)
        {
            if (path.shape == SpikePathShape.RoundedBox && !Mathf.Approximately(path.EffectiveCornerRadius, path.cornerRadius))
                EditorGUILayout.HelpBox($"Köşe yarıçapı {path.EffectiveCornerRadius:0.##} değerine sınırlandı.", MessageType.Warning);

            Vector3 scale = path.transform.lossyScale;
            if (!Mathf.Approximately(scale.x, 1f) || !Mathf.Approximately(scale.y, 1f))
                EditorGUILayout.HelpBox("Ölçek 1 olmalı; boyu yarıçapla ayarla.", MessageType.Warning);

            if (path.InnerExtentClamped)
                EditorGUILayout.HelpBox("İki yana/içe diken bu yarıçapta iç tarafı doldurur; Dışa kullan ya da yarıçapı büyüt.", MessageType.Warning);
        }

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
                if (path.shape == SpikePathShape.Arc) path.radii = size;
                else path.halfSize = size;
            });
            return true;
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
                if (Event.current.type == EventType.Repaint) DrawKillBand(path);
                DrawSizeHandles(path);
                DrawRangeHandles(path);
            }
        }

        private static void DrawKillBand(SpikePath path)
        {
            if (path.settings == null) return;

            Vector2 band = path.CurrentKillBand;
            Handles.color = KillColor;
            foreach (SubPath sub in path.SubPaths)
            {
                var points = SpikePathMath.OffsetAndTrim(sub, band.x, band.y + path.settings.endInset);
                for (int i = 1; i < points.Count; i++)
                {
                    Vector2 along = (points[i] - points[i - 1]).normalized;
                    Vector3 side = new Vector2(-along.y, along.x) * band.y;
                    Vector3 a = points[i - 1];
                    Vector3 b = points[i];
                    Handles.DrawAAConvexPolygon(a + side, b + side, b - side, a - side);
                }

                if (sub.Closed || points.Count < 2) continue;
                Handles.DrawSolidDisc(points[0], Vector3.forward, band.y);
                Handles.DrawSolidDisc(points[points.Count - 1], Vector3.forward, band.y);
            }
        }

        private static void DrawSizeHandles(SpikePath path)
        {
            Handles.color = SizeHandleColor;
            switch (path.shape)
            {
                case SpikePathShape.Arc:
                    if (Slide(new Vector2(path.radii.x, 0f), Vector3.right, out Vector2 x))
                        Apply(path, "Yarıçap", () => path.radii.x = Mathf.Max(0.1f, x.x));
                    if (Slide(new Vector2(0f, path.radii.y), Vector3.up, out Vector2 y))
                        Apply(path, "Yarıçap", () => path.radii.y = Mathf.Max(0.1f, y.y));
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
