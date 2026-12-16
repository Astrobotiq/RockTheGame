using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Gövde esnemesinin hesabı (Celeste Player.cs Sprite.Scale; docs/karakter-hissi-plani.md §1). Ölçek bir kerede
    /// ayarlanır, her karede iki eksen ayrı ayrı 1'e döner.
    /// </summary>
    public static class SquashMath
    {
        public static Vector2 Step(Vector2 scale, float rate, float dt) => new Vector2(
            Mathf.MoveTowards(scale.x, 1f, rate * dt),
            Mathf.MoveTowards(scale.y, 1f, rate * dt));

        /// <summary>Yere iniş (Celeste OnCollideV): düşüş hızı 0'da 1, <paramref name="fullSpeed"/> ve üstünde
        /// <paramref name="fullScale"/>.</summary>
        public static Vector2 LandingScale(float fallSpeed, float fullSpeed, Vector2 fullScale) =>
            Vector2.Lerp(Vector2.one, fullScale, fallSpeed / fullSpeed);

        /// <summary>Hızlı düşüş (Celeste NormalUpdate spriteLerp): MaxFall ile FastMaxFall'ın ortasında 0,
        /// FastMaxFall'da 1.</summary>
        public static float FastFallAmount(float fallSpeed, float maxFall, float fastMaxFall)
        {
            float half = (maxFall + fastMaxFall) * 0.5f;
            return Mathf.Clamp01((fallSpeed - half) / (fastMaxFall - half));
        }
    }
}
