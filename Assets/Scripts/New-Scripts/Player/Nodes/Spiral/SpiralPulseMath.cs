using UnityEngine;

namespace New_Scripts.Player.Nodes.Spiral
{
    /// <summary>
    /// Spiral çizgisinde yürüyen şişkinliğin saf hesabı (tools/efekt-studyosu/js/dunya.js: D.sarmal).
    /// q = geçen süre / yürüme süresi; direction: +1 tutunma (dışa), −1 bırakma (içe).
    /// </summary>
    public static class SpiralPulseMath
    {
        /// <summary>Bu q'dan sonra şişkinlik görünür alanın dışındadır.</summary>
        public const float End = 1.2f;

        /// <summary>Şişkinliğin yeri: 0 merkez, 1 dış kenar.</summary>
        public static float Position(float q, int direction) => direction > 0 ? q * 1.25f : 1.1f - q * 1.25f;

        /// <summary>Merkez noktanın büyüme çarpanı: tutunmada başta, bırakmada dalga merkeze varınca.</summary>
        public static float DotScale(float q, int direction, float size)
        {
            float u = direction > 0 ? q / 0.3f : (q - 0.7f) / 0.35f;
            return u <= 0f || u >= 1f ? 1f : 1f + 0.35f * size * Mathf.Sin(u * Mathf.PI);
        }
    }
}
