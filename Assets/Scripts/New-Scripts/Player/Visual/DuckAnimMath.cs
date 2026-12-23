using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Çömelmenin görünümü (BA5): iniş kareleri bir kez, sonra iki bekleme karesi arasında yavaş nefes. Oyuncu ve
    /// hayalet aynı hesabı kullanır.
    /// </summary>
    public static class DuckAnimMath
    {
        /// <summary>"comelik" alt klibinin kare sayısı (iniş 2 + bekleme 2).</summary>
        public const int Frames = 4;
        /// <summary>Her iniş karesinin süresi (sn); girdi gecikmiş gibi durmasın diye kısa.</summary>
        public const float EnterFrameSeconds = 0.045f;
        /// <summary>Her nefes karesinin süresi (sn).</summary>
        public const float BreathFrameSeconds = 0.5f;

        /// <summary>Klibin zamanı (0..1), çömelmenin süresinden.</summary>
        public static float Time(float elapsed)
        {
            float hold = elapsed - 2f * EnterFrameSeconds;
            int frame = hold < 0f
                ? (elapsed < EnterFrameSeconds ? 0 : 1)
                : 2 + (int)(hold / BreathFrameSeconds) % 2;
            return (frame + 0.5f) / Frames;
        }
    }
}
