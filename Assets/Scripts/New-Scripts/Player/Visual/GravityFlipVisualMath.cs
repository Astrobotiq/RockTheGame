using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>Yerçekimi taklasının açı mantığı. Açı derece [0, 360); yön +1 saat yönünün tersi, −1 saat yönü.</summary>
    public static class GravityFlipVisualMath
    {
        /// <summary>Hedefe verilen yönde bir adım; yarım tur <paramref name="duration"/> saniye sürer, 0 = anında.</summary>
        public static float Step(float current, float target, int direction, float deltaTime, float duration)
        {
            float remaining = Mathf.Repeat((target - current) * direction, 360f);
            float step = duration > 0f ? 180f * deltaTime / duration : 360f;
            if (step >= remaining) return Mathf.Repeat(target, 360f);
            return Mathf.Repeat(current + direction * step, 360f);
        }

        /// <summary>
        /// Takla yalnızca gerçek yön görselin gösterdiğinden farklıysa ve yeni yön en az <paramref name="settleTime"/>
        /// saniye sabit kaldıysa başlar. Süre dolmadan eski yöne dönülürse (sınırda titreme) hiçbir şey olmaz.
        /// </summary>
        public static bool ShouldStartFlip(int currentSign, int shownSign, float stableSeconds, float settleTime) =>
            currentSign != shownSign && stableSeconds >= settleTime;

        /// <summary>
        /// Duruyorken hareket yönüne doğru ileri takla (sağa giderken saat yönü). Takla yarıdayken yön tekrar dönerse
        /// geldiği yoldan geri döner.
        /// </summary>
        public static int ChooseDirection(bool atRest, int moveSign, int previousDirection)
        {
            if (!atRest) return -previousDirection;
            return moveSign > 0 ? -1 : 1;
        }
    }
}
