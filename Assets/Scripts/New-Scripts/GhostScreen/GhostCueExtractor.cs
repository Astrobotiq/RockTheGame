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
        private const float DashMoved = 0.1f;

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
                    cues.Add(new GhostCue { Time = time, Step = GhostInputStep.Dash, AimDegrees = DashAim(r, i) });
            }
            return cues;
        }

        /// <summary>
        /// Sapan hakkının havada geri geldiği anlar (kelebek gibi bir yenileyici), kırpılmamış kayıt zamanında.
        /// Yere inince gelen yenilenme sayılmaz.
        /// </summary>
        public static List<float> ExtractRefills(GhostRecording r)
        {
            var times = new List<float>();
            if (r == null) return times;

            for (int i = 1; i < r.Frames.Count; i++)
            {
                RecordedFrame before = r.Frames[i - 1];
                RecordedFrame now = r.Frames[i];
                if (before.IsHidden || now.IsHidden) continue;
                if (before.SlingshotExhausted && !now.SlingshotExhausted && !now.IsGrounded)
                    times.Add(i * r.FrameInterval);
            }
            return times;
        }

        // Dash hit-stop'la başlar: yön, konumun kımıldadığı ilk karede okunur.
        private static float DashAim(GhostRecording r, int start)
        {
            Vector2 from = r.Frames[start].Position;
            for (int i = start + 1; i < r.Frames.Count; i++)
            {
                Vector2 delta = r.Frames[i].Position - from;
                if (delta.sqrMagnitude >= DashMoved * DashMoved) return Degrees(delta);
            }
            return r.Frames[start].FacingRight ? 0f : 180f;
        }

        private static float Degrees(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        private static GhostCue Grab(float time, GhostInputStep step, Vector2 from, Vector2 anchor) => new GhostCue
        {
            Time = time,
            Step = step,
            AimDegrees = Degrees(anchor - from)
        };
    }
}
