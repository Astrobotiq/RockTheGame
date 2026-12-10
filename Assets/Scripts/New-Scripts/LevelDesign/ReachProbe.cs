using System.Collections.Generic;
using New_Scripts.Player;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace New_Scripts.LevelDesign
{
    /// <summary>
    /// Seviye tasarımı ölçüm noktası (docs/ulasim-yollari-plani.md): ölçülmüş ulaşım yollarını Scene view'da bu noktadan
    /// çizer. Konum = oyuncunun merkezi; kutunun sağ yüzünü (sola bakarken sol yüzünü) platform kenarına, duvar yollarında
    /// duvara oturt. Oyunda hiçbir şey yapmaz.
    /// </summary>
    public class ReachProbe : MonoBehaviour
    {
        private const string StatsAssetPath = "Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset";
        private static readonly Vector2 PlayerSize = Vector2.one;

        [SerializeField] private ReachPathLibrarySO library;

        [Header("Hangi yollar")]
        [SerializeField] private bool showJump = true;
        [SerializeField] private bool showGroundDash = true;
        [SerializeField] private bool showAirDash = true;
        [SerializeField] private bool showHyper = true;
        [SerializeField] private bool showWall;
        [SerializeField] private bool showFall = true;
        [Tooltip("Doluysa yalnızca bu Id'ler çizilir (kategori ayarları yok sayılır). Ör. jump-full-run")]
        [SerializeField] private string[] onlyIds = new string[0];

        [Header("Görünüm")]
        [Tooltip("Yolları x'te aynalar: sola zıplama, soldaki duvar.")]
        [SerializeField] private bool faceLeft;
        [Tooltip("Yol boyunca oyuncu boyutunda kutular: tavan ve köşe boşluğu için.")]
        [SerializeField] private bool showPlayerBoxes = true;
        [SerializeField, Min(0.02f)] private float boxInterval = 0.1f;
        [Tooltip("Tepe ve mesafe etiketleri; yalnızca prob seçiliyken.")]
        [SerializeField] private bool showLabels = true;
        [SerializeField, Range(0.05f, 1f)] private float unselectedAlpha = 0.45f;

        public ReachPathLibrarySO Library => library;

#if UNITY_EDITOR
        private PlayerStatsSO _stats;
        private double _nextStaleCheck;
        private bool _stale;

        private void OnDrawGizmos() => Draw(selected: false);

        private void OnDrawGizmosSelected() => Draw(selected: true);

        private void Draw(bool selected)
        {
            Vector2 origin = transform.position;
            float alpha = selected ? 1f : unselectedAlpha;

            // Seçmek için tıklanabilir gövde + kenarı gösteren çizgi.
            Gizmos.color = new Color(1f, 1f, 1f, 0.12f * alpha);
            Gizmos.DrawCube(origin, PlayerSize);
            Gizmos.color = new Color(1f, 1f, 1f, alpha);
            Gizmos.DrawWireCube(origin, PlayerSize);
            float edgeX = origin.x + (faceLeft ? -0.5f : 0.5f);
            Gizmos.DrawLine(new Vector3(edgeX, origin.y - 0.5f), new Vector3(edgeX, origin.y - 1.1f));

            if (library == null)
            {
                if (selected) Handles.Label(origin + Vector2.up, "ReachProbe: Library boş");
                return;
            }

            foreach (var path in library.Paths)
            {
                if (!IsShown(path) || path.Points == null || path.Points.Length < 2) continue;
                DrawPath(path, origin, alpha, selected);
            }

            if (selected && IsStale())
            {
                var style = new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = new Color(1f, 0.3f, 0.3f) } };
                Handles.Label(origin + new Vector2(-0.5f, 1.6f), "Ölçüm eski: yeniden ölç", style);
            }
        }

        private void DrawPath(ReachPath path, Vector2 origin, float alpha, bool selected)
        {
            Color color = path.Color;
            color.a = alpha;

            var line = new Vector3[path.Points.Length];
            for (int i = 0; i < line.Length; i++) line[i] = ReachProbeMath.ToWorld(path.Points[i], origin, faceLeft);

            Handles.color = color;
            Handles.DrawAAPolyLine(selected ? 3f : 2f, line);

            if (showPlayerBoxes && selected)
            {
                Gizmos.color = new Color(color.r, color.g, color.b, 0.35f);
                foreach (int i in ReachProbeMath.BoxIndices(path.Points.Length, path.StepSeconds, boxInterval))
                    Gizmos.DrawWireCube(line[i], PlayerSize);
            }

            if (!showLabels || !selected) return;

            Vector2 apex = ReachPathMetrics.Apex(path.Points);
            bool hasDistance = ReachPathMetrics.TryDistanceAtStartHeight(path.Points, out float distance);
            Vector2 apexWorld = ReachProbeMath.ToWorld(apex, origin, faceLeft);

            Gizmos.color = color;
            Gizmos.DrawSphere(apexWorld, 0.12f);
            if (hasDistance)
            {
                Vector2 landWorld = ReachProbeMath.ToWorld(new Vector2(distance, 0f), origin, faceLeft);
                Gizmos.DrawLine(landWorld + Vector2.down * 0.3f, landWorld + Vector2.up * 0.3f);
            }

            var style = new GUIStyle(EditorStyles.miniBoldLabel) { normal = { textColor = color } };
            Handles.Label(apexWorld + new Vector2(0.15f, 0.6f),
                ReachProbeMath.Label(path.DisplayName, apex, hasDistance, distance), style);
        }

        private bool IsShown(ReachPath path)
        {
            if (onlyIds != null && onlyIds.Length > 0)
                return System.Array.IndexOf(onlyIds, path.Id) >= 0;

            switch (path.Category)
            {
                case ReachPathCategory.Jump: return showJump;
                case ReachPathCategory.GroundDash: return showGroundDash;
                case ReachPathCategory.AirDash: return showAirDash;
                case ReachPathCategory.Hyper: return showHyper;
                case ReachPathCategory.Wall: return showWall;
                case ReachPathCategory.Fall: return showFall;
                default: return true;
            }
        }

        /// <summary>Sahnedeki oyuncunun ayarları, yoksa proje asset'i. Parmak izi saniyede bir hesaplanır.</summary>
        private bool IsStale()
        {
            if (EditorApplication.timeSinceStartup < _nextStaleCheck) return _stale;
            _nextStaleCheck = EditorApplication.timeSinceStartup + 1.0;

            if (_stats == null)
            {
                var player = FindFirstObjectByType<PlayerController>();
                _stats = player != null && player.Stats != null
                    ? player.Stats
                    : AssetDatabase.LoadAssetAtPath<PlayerStatsSO>(StatsAssetPath);
            }

            _stale = _stats != null && library.IsStale(_stats);
            return _stale;
        }
#endif
    }
}
