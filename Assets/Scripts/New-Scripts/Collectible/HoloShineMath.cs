using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>Yıldızın holo parıltısı: ekran hızından yoğunluk ve bant fazı.</summary>
    public static class HoloShineMath
    {
        public static float Target(float screenSpeed, float idle, float gain, float max) =>
            Mathf.Clamp(idle + gain * screenSpeed, idle, max);

        public static float Smooth(float current, float target, float dt, float timeConstant) =>
            timeConstant <= 0f ? target : Mathf.Lerp(current, target, 1f - Mathf.Exp(-dt / timeConstant));

        /// <summary>Faz 0–1 arasında döner; hareket yönü bandı o yöne kaydırır.</summary>
        public static float AdvancePhase(float phase, Vector2 screenVelocity, float dt, Vector2 directionScale,
            float speedScale, float idleDrift)
        {
            float rate = Vector2.Dot(screenVelocity, directionScale) + screenVelocity.magnitude * speedScale + idleDrift;
            return Mathf.Repeat(phase + rate * dt, 1f);
        }
    }
}
