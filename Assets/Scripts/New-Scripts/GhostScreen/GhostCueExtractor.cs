using System.Collections.Generic;
using New_Scripts.SelfRace;
using UnityEngine;

namespace New_Scripts.GhostScreens
{
    /// <summary>
    /// Kayıttan basılan tuşları çıkarır: yerden yukarı hızla ayrılma zıplama, boşalan kancanın dolması tutunma, dash
    /// sayacının değişmesi dash. Zamanlar kırpılmamış kayıt zamanıdır.
    /// </summary>
    public static class GhostCueExtractor
    {
        // Kenardan yürüyüp düşmek (hız <= 0) zıplama sayılmasın.
        private const float JumpSpeed = 1f;

        public static List<GhostCue> Extract(GhostRecording r)
        {
            var cues = new List<GhostCue>();
            if (r == null) return cues;

            for (int i = 1; i < r.Frames.Count; i++)
            {
                RecordedFrame before = r.Frames[i - 1];
                RecordedFrame now = r.Frames[i];
                // Ölüm/respawn karesiyle karşılaştırma tuş değildir.
                if (before.IsHidden || now.IsHidden) continue;

                float time = i * r.FrameInterval;
                if (before.IsGrounded && !now.IsGrounded && !now.IsDashing && now.VerticalVelocity > JumpSpeed)
                    cues.Add(new GhostCue { Time = time, Step = GhostInputStep.Jump });
                if (!before.RightAnchor.HasValue && now.RightAnchor.HasValue)
                    cues.Add(Grab(time, GhostInputStep.GrabRight, now.Position, now.RightAnchor.Value));
                if (!before.LeftAnchor.HasValue && now.LeftAnchor.HasValue)
                    cues.Add(Grab(time, GhostInputStep.GrabLeft, now.Position, now.LeftAnchor.Value));
                if (now.DashCount != before.DashCount)
                    cues.Add(new GhostCue { Time = time, Step = GhostInputStep.Dash });
            }
            return cues;
        }

        private static GhostCue Grab(float time, GhostInputStep step, Vector2 from, Vector2 anchor) => new GhostCue
        {
            Time = time,
            Step = step,
            AimDegrees = Mathf.Atan2(anchor.y - from.y, anchor.x - from.x) * Mathf.Rad2Deg
        };
    }
}
