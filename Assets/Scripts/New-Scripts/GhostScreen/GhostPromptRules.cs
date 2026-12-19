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
        /// <summary>Yalnız stick'te: kancanın atıldığı yön.</summary>
        public float? AimDegrees;
    }

    public static class GhostPromptRules
    {
        /// <summary>
        /// Cue'lardan ikon sırası. <see cref="NodeAimMode.Classic"/>'te her tutunmanın stick'i tetiğinden önce gelir;
        /// <see cref="NodeAimMode.Auto"/>'da oyuncu nişan almadığı için stick gösterilmez.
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

                bool right = cue.Step == GhostInputStep.GrabRight;
                if (aim == NodeAimMode.Classic && (right || cue.Step == GhostInputStep.GrabLeft))
                    row.Add(new GhostPrompt
                    {
                        Icon = right ? UIAnimations.RS_All : UIAnimations.LS_All,
                        LitTime = cue.Time,
                        AimDegrees = cue.AimDegrees
                    });

                row.Add(new GhostPrompt { Icon = Button(cue.Step), LitTime = cue.Time });
            }
            return row;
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
