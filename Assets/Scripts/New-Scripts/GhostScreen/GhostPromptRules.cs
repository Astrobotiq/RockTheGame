using System.Collections.Generic;
using New_Scripts.Player;

namespace New_Scripts.GhostScreens
{
    /// <summary>Ekrandaki tuş sırasında bir ikon.</summary>
    public struct GhostPrompt
    {
        public UIAnimations Icon;
        /// <summary>İkonun yandığı an; verilen cue'ların zaman tabanında.</summary>
        public float LitTime;
        /// <summary>Sonraki adımdan ayıran ">" işareti.</summary>
        public bool ArrowAfter;
        /// <summary>İki bumper arasındaki "/" işareti.</summary>
        public bool SlashAfter;
        /// <summary>Aynı adımın bumper'ı ile stick'i arasındaki küçük boşluk.</summary>
        public bool GapAfter;
        /// <summary>Basılı tutulan tuş (bumper, tetik): altında çizgi olur.</summary>
        public bool Hold;
        /// <summary>Bırakıldığı an, <see cref="LitTime"/> ile aynı tabanda; 0 = bırakılmaz.</summary>
        public float EndTime;
        /// <summary>Yalnız stick'te: itildiği yön.</summary>
        public float? AimDegrees;
        /// <summary>Bir dash adımının ilk ikonu: satır bölünürken yeni satır burada başlar.</summary>
        public bool StartsDash;
    }

    public static class GhostPromptRules
    {
        /// <summary>
        /// Cue'lardan ikon sırası. <see cref="NodeAimMode.Classic"/>'te her tutunmanın stick'i tetiğinden, dash'in sol
        /// stick'i tuşundan önce gelir; <see cref="NodeAimMode.Auto"/>'da oyuncu nişan almadığı için stick gösterilmez.
        /// Tırmanma (bumper, sonra sol stick yukarı) ve duvar zıplaması (sol stick, sonra A) nişan değil yön ister:
        /// stick iki modda da görünür.
        /// </summary>
        public static List<GhostPrompt> Build(IReadOnlyList<GhostCue> cues, NodeAimMode aim,
            GhostClimbButton climbButton = GhostClimbButton.Both)
        {
            var row = new List<GhostPrompt>();
            if (cues == null) return row;

            foreach (var cue in cues)
            {
                if (row.Count > 0)
                {
                    GhostPrompt last = row[row.Count - 1];
                    last.ArrowAfter = true;
                    row[row.Count - 1] = last;
                }

                if (cue.Step == GhostInputStep.Climb)
                {
                    AddClimb(row, cue, climbButton);
                    continue;
                }

                bool dash = cue.Step == GhostInputStep.Dash;
                bool stick = cue.Step == GhostInputStep.WallJump
                             || (aim == NodeAimMode.Classic && cue.Step != GhostInputStep.Jump);
                if (stick)
                    row.Add(new GhostPrompt
                    {
                        Icon = cue.Step == GhostInputStep.GrabRight ? UIAnimations.RS_All : UIAnimations.LS_All,
                        LitTime = cue.Time,
                        EndTime = cue.EndTime,
                        AimDegrees = cue.AimDegrees,
                        StartsDash = dash
                    });

                row.Add(new GhostPrompt
                {
                    Icon = Button(cue.Step),
                    LitTime = cue.Time,
                    EndTime = cue.EndTime,
                    Hold = cue.Step == GhostInputStep.GrabRight || cue.Step == GhostInputStep.GrabLeft,
                    StartsDash = dash && !stick
                });
            }
            return row;
        }

        private static void AddClimb(List<GhostPrompt> row, GhostCue cue, GhostClimbButton button)
        {
            var bumper = new GhostPrompt { LitTime = cue.Time, EndTime = cue.EndTime, Hold = true };
            if (button != GhostClimbButton.Right)
            {
                bumper.Icon = UIAnimations.LB_Button;
                bumper.SlashAfter = button == GhostClimbButton.Both;
                bumper.GapAfter = button == GhostClimbButton.Left;
                row.Add(bumper);
            }
            if (button != GhostClimbButton.Left)
            {
                bumper.Icon = UIAnimations.RB_Button;
                bumper.SlashAfter = false;
                bumper.GapAfter = true;
                row.Add(bumper);
            }
            row.Add(new GhostPrompt
            {
                Icon = UIAnimations.LS_All, LitTime = cue.Time, EndTime = cue.EndTime, AimDegrees = cue.AimDegrees
            });
        }

        /// <summary>
        /// Sırayı en çok <paramref name="rowCount"/> satıra böler: her yeni satır bir dash'te başlar. Satır sonunda
        /// ">" kalmaz.
        /// </summary>
        public static List<List<GhostPrompt>> SplitRows(IReadOnlyList<GhostPrompt> prompts, int rowCount)
        {
            var rows = new List<List<GhostPrompt>>();
            var row = new List<GhostPrompt>();
            foreach (var prompt in prompts)
            {
                if (prompt.StartsDash && row.Count > 0 && rows.Count + 1 < rowCount)
                {
                    GhostPrompt last = row[row.Count - 1];
                    last.ArrowAfter = false;
                    row[row.Count - 1] = last;
                    rows.Add(row);
                    row = new List<GhostPrompt>();
                }
                row.Add(prompt);
            }
            if (row.Count > 0) rows.Add(row);
            return rows;
        }

        private static UIAnimations Button(GhostInputStep step)
        {
            switch (step)
            {
                case GhostInputStep.GrabRight: return UIAnimations.RT_Button;
                case GhostInputStep.GrabLeft: return UIAnimations.LT_Button;
                case GhostInputStep.Dash: return UIAnimations.X_Button;
                // WallJump da A.
                default: return UIAnimations.A_Button;
            }
        }
    }
}
