using System.Collections.Generic;
using New_Scripts.Flower;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Çiçek döngüsünü zaman şeridi olarak çizer: faz renkleri, altında tutulabilirlik çizgisi. Çiçek zamanlayıcısı
    /// penceresi ve <see cref="FlowerCycleEditor"/> ortak kullanır.
    /// </summary>
    public static class FlowerTimelineDrawing
    {
        public static readonly Color ClosedColor = new Color(0.30f, 0.30f, 0.33f);
        public static readonly Color OpeningColor = new Color(0.55f, 0.78f, 0.55f);
        public static readonly Color OpenColor = new Color(0.25f, 0.70f, 0.35f);
        public static readonly Color WarningColor = new Color(0.95f, 0.70f, 0.22f);
        public static readonly Color ClosingColor = new Color(0.85f, 0.30f, 0.28f);
        public static readonly Color GrabColor = new Color(0.55f, 0.90f, 1f);

        public static Color PhaseColor(FlowerPhase phase)
        {
            switch (phase)
            {
                case FlowerPhase.Opening: return OpeningColor;
                case FlowerPhase.Open: return OpenColor;
                case FlowerPhase.Warning: return WarningColor;
                case FlowerPhase.Closing: return ClosingColor;
                default: return ClosedColor;
            }
        }

        public static string PhaseName(FlowerPhase phase)
        {
            switch (phase)
            {
                case FlowerPhase.Opening: return "Açılıyor";
                case FlowerPhase.Open: return "Açık";
                case FlowerPhase.Warning: return "Uyarı";
                case FlowerPhase.Closing: return "Snap";
                default: return "Kapalı";
            }
        }

        /// <summary>Döngü içinde tutulabilir aralık: açılışın grabAt'ı ile snap'in coyote'u arası.</summary>
        public static void GrabWindow(FlowerCycleTimings tm, out float start, out float end)
        {
            start = tm.closed + Mathf.Min(tm.grabAt, tm.opening);
            end = tm.closed + tm.opening + tm.open + tm.warning + Mathf.Min(tm.coyote, tm.snap);
        }

        /// <summary>
        /// [t0, t1] zaman aralığındaki faz parçalarını verir (zaman: oda uyandığından beri saniye). Çiçek t anında döngünün
        /// t + offset saniyesindedir.
        /// </summary>
        public static void Segments(FlowerCycleTimings tm, float offset, float t0, float t1, List<(float a, float b, FlowerPhase phase)> result)
        {
            result.Clear();
            float len = Mathf.Max(0.01f, tm.CycleLength);
            float[] bounds =
            {
                0f, tm.closed, tm.closed + tm.opening, tm.closed + tm.opening + tm.open,
                tm.closed + tm.opening + tm.open + tm.warning, len
            };
            float u0 = t0 + offset, u1 = t1 + offset;
            for (int n = Mathf.FloorToInt(u0 / len); n * len < u1; n++)
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = Mathf.Max(u0, n * len + bounds[i]);
                    float b = Mathf.Min(u1, n * len + bounds[i + 1]);
                    if (b > a) result.Add((a - offset, b - offset, (FlowerPhase)i));
                }
            }
        }

        /// <summary>[t0, t1] aralığındaki tutulabilir parçalar.</summary>
        public static void GrabSegments(FlowerCycleTimings tm, float offset, float t0, float t1, List<(float a, float b)> result)
        {
            result.Clear();
            float len = Mathf.Max(0.01f, tm.CycleLength);
            GrabWindow(tm, out float gs, out float ge);
            float u0 = t0 + offset, u1 = t1 + offset;
            for (int n = Mathf.FloorToInt(u0 / len); n * len < u1; n++)
            {
                float a = Mathf.Max(u0, n * len + gs);
                float b = Mathf.Min(u1, n * len + ge);
                if (b > a) result.Add((a - offset, b - offset));
            }
        }

        private static readonly List<(float a, float b, FlowerPhase phase)> SegBuf = new List<(float, float, FlowerPhase)>();
        private static readonly List<(float a, float b)> GrabBuf = new List<(float, float)>();

        /// <summary>Şeridi <paramref name="rect"/> içine çizer: [t0, t1] yatay eksen. Altta 3 px tutulabilirlik çizgisi.</summary>
        public static void DrawBar(Rect rect, FlowerCycleTimings tm, float offset, float t0, float t1, bool labels = false)
        {
            float span = Mathf.Max(0.01f, t1 - t0);
            float X(float t) => rect.x + (t - t0) / span * rect.width;

            var bar = new Rect(rect.x, rect.y, rect.width, rect.height - 4f);
            Segments(tm, offset, t0, t1, SegBuf);
            foreach (var s in SegBuf)
            {
                var r = new Rect(X(s.a), bar.y, Mathf.Max(1f, X(s.b) - X(s.a)), bar.height);
                EditorGUI.DrawRect(r, PhaseColor(s.phase));
                if (labels && r.width > 44f)
                    GUI.Label(r, PhaseName(s.phase), LabelStyle);
            }

            GrabSegments(tm, offset, t0, t1, GrabBuf);
            foreach (var g in GrabBuf)
                EditorGUI.DrawRect(new Rect(X(g.a), rect.yMax - 3f, Mathf.Max(1f, X(g.b) - X(g.a)), 3f), GrabColor);
        }

        private static GUIStyle _labelStyle;
        private static GUIStyle LabelStyle => _labelStyle ??= new GUIStyle(EditorStyles.miniLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.05f, 0.05f, 0.05f) }
        };

        /// <summary>Lejant: faz renkleri ve tutulabilirlik çizgisi.</summary>
        public static void DrawLegend()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < 5; i++) Swatch(PhaseColor((FlowerPhase)i), PhaseName((FlowerPhase)i));
                Swatch(GrabColor, "Tutulabilir (alt çizgi)");
                GUILayout.FlexibleSpace();
            }
        }

        private static void Swatch(Color c, string label)
        {
            var r = GUILayoutUtility.GetRect(12f, 12f, GUILayout.Width(12f));
            r.y += 3f;
            r.height = 10f;
            EditorGUI.DrawRect(r, c);
            GUILayout.Label(label, EditorStyles.miniLabel, GUILayout.ExpandWidth(false));
            GUILayout.Space(6f);
        }
    }
}
