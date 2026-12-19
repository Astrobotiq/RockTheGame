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
        /// <summary>Yalnız stick'te: kancanın ya da dash'in atıldığı yön.</summary>
        public float? AimDegrees;
        /// <summary>Bir dash adımının ilk ikonu: satır bölünürken yeni satır burada başlar.</summary>
        public bool StartsDash;
    }

    public static class GhostPromptRules
    {
        /// <summary>
        /// Cue'lardan ikon sırası. <see cref="NodeAimMode.Classic"/>'te her tutunmanın stick'i tetiğinden, dash'in sol
        /// stick'i tuşundan önce gelir; <see cref="NodeAimMode.Auto"/>'da oyuncu nişan almadığı için stick gösterilmez.
        /// </summary>
        public static List<GhostPrompt> Build(IReadOnlyList<GhostCue> cues, NodeAimMode aim)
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

                bool dash = cue.Step == GhostInputStep.Dash;
                bool stick = aim == NodeAimMode.Classic && cue.Step != GhostInputStep.Jump;
                if (stick)
                    row.Add(new GhostPrompt
                    {
                        Icon = cue.Step == GhostInputStep.GrabRight ? UIAnimations.RS_All : UIAnimations.LS_All,
                        LitTime = cue.Time,
                        AimDegrees = cue.AimDegrees,
                        StartsDash = dash
                    });

                row.Add(new GhostPrompt { Icon = Button(cue.Step), LitTime = cue.Time, StartsDash = dash && !stick });
            }
            return row;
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
                default: return UIAnimations.A_Button;
            }
        }
    }
}
