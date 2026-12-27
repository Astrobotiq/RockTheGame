using System;
using System.Collections.Generic;
using New_Scripts.SelfRace;
using UnityEngine;

namespace New_Scripts.GhostScreens
{
    /// <summary>
    /// Kayıttan basılan tuşları çıkarır: yerden yukarı hızla ayrılma zıplama, boşalan kancanın dolması tutunma, dash
    /// sayacının değişmesi dash, duvara tutunmanın başlaması tırmanma, tırmanırken yukarı ve duvardan uzağa ayrılma duvar
    /// zıplaması. Tutunma ve tırmanmanın bittiği an da yazılır. Zamanlar kırpılmamış kayıt zamanıdır.
    /// </summary>
    public static class GhostCueExtractor
    {
        // Kenardan yürüyüp düşmek (hız <= 0) zıplama sayılmasın.
        private const float JumpSpeed = 1f;
        private const float DashMoved = 0.1f;
        // Duvar zıplaması hemen uzaklaşır; sonradan stick'le açılmak sayılmasın.
        private const float WallJumpWindow = 0.2f;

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
                if (before.IsGrounded && !now.IsGrounded && !now.IsDashing && now.VerticalVelocity > JumpSpeed
                    && !before.IsWallClimbing && !now.IsWallClimbing)
                    cues.Add(new GhostCue { Time = time, Step = GhostInputStep.Jump });
                if (!before.RightAnchor.HasValue && now.RightAnchor.HasValue)
                    cues.Add(Grab(time, GhostInputStep.GrabRight, now.Position, now.RightAnchor.Value,
                        EndOf(r, i, f => f.RightAnchor.HasValue)));
                if (!before.LeftAnchor.HasValue && now.LeftAnchor.HasValue)
                    cues.Add(Grab(time, GhostInputStep.GrabLeft, now.Position, now.LeftAnchor.Value,
                        EndOf(r, i, f => f.LeftAnchor.HasValue)));
                if (!before.IsWallClimbing && now.IsWallClimbing)
                    cues.Add(new GhostCue
                    {
                        Time = time, Step = GhostInputStep.Climb, AimDegrees = 90f,
                        EndTime = EndOf(r, i, f => f.IsWallClimbing)
                    });
                if (before.IsWallClimbing && !now.IsWallClimbing && IsWallJump(r, i))
                    cues.Add(new GhostCue
                    {
                        Time = time, Step = GhostInputStep.WallJump, AimDegrees = before.FacingRight ? 180f : 0f
                    });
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

        // Tutulan şeyin bittiği ilk karenin zamanı; kayıt boyunca sürüyorsa 0.
        private static float EndOf(GhostRecording r, int start, Predicate<RecordedFrame> held)
        {
            for (int i = start + 1; i < r.Frames.Count; i++)
                if (!held(r.Frames[i])) return i * r.FrameInterval;
            return 0f;
        }

        // Tırmanırken yüz duvara dönük. Climb hop duvara doğru gider, bırakıp düşen yükselmez.
        private static bool IsWallJump(GhostRecording r, int i)
        {
            RecordedFrame before = r.Frames[i - 1];
            RecordedFrame now = r.Frames[i];
            if (now.IsDashing || now.VerticalVelocity <= JumpSpeed) return false;

            float away = before.FacingRight ? -1f : 1f;
            int last = Mathf.Min(r.Frames.Count - 1, i + Mathf.CeilToInt(WallJumpWindow / r.FrameInterval));
            for (int j = i; j <= last; j++)
            {
                float moved = (r.Frames[j].Position.x - before.Position.x) * away;
                if (Mathf.Abs(moved) >= DashMoved) return moved > 0f;
            }
            return false;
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

        private static GhostCue Grab(float time, GhostInputStep step, Vector2 from, Vector2 anchor, float end) => new GhostCue
        {
            Time = time,
            Step = step,
            AimDegrees = Degrees(anchor - from),
            EndTime = end
        };
    }
}
