using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.LevelDesign
{
    /// <summary>
    /// Ölçülmüş ulaşım yollarının deposu. PlayMode yakalayıcısı (Tests/PlayMode/ReachPathCapture) doldurur,
    /// ReachProbe sahnede çizer. Elle düzenlenmez: ayarlar değişince yeniden ölçülür.
    /// </summary>
    [CreateAssetMenu(fileName = "ReachPaths", menuName = "Level Design/Reach Path Library")]
    public class ReachPathLibrarySO : ScriptableObject
    {
        public List<ReachPath> Paths = new List<ReachPath>();

        [Tooltip("Ölçüm tarihi (ISO 8601).")]
        public string CapturedAt;

        [Tooltip("Ölçüm anındaki PlayerStatsSO parmak izi (PlayerStatsFingerprint).")]
        public string StatsFingerprint;

        public bool IsStale(Player.PlayerStatsSO stats) =>
            string.IsNullOrEmpty(StatsFingerprint) || StatsFingerprint != PlayerStatsFingerprint.Compute(stats);

        public ReachPath Find(string id) => Paths.Find(p => p.Id == id);
    }
}
