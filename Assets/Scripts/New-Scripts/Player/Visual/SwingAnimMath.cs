using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Sallanma döngüsünün ilerlemesi (0..1; 0..0.5 öne, 0.5..1 geri). Sarkacın faz düzleminden okunur:
    /// açı ve teğet hız, bakılan yöne göre. Uçta hız sıfırdan geçerken faz takılmadan akar.
    /// </summary>
    public static class SwingAnimMath
    {
        public const float ForwardBottom = 0.25f;
        /// <summary>Bunun altındaki salınımda (ipte asılı durma) faz olduğu yerde kalır.</summary>
        public const float MinAmplitude = 0.12f;

        /// <param name="fromAnchor">Çapadan oyuncuya.</param>
        /// <param name="facing">Dünyada bakılan yön: +1 sağ, -1 sol.</param>
        public static float Phase(Vector2 fromAnchor, Vector2 velocity, float gravity, int gravitySign, int facing, float previous)
        {
            float length = fromAnchor.magnitude;
            if (length < 0.01f || gravity <= 0f) return previous;
            fromAnchor.y *= gravitySign;
            velocity.y *= gravitySign;

            var tangent = new Vector2(-fromAnchor.y, fromAnchor.x) / length;
            float x = Vector2.Dot(velocity, tangent) * facing / Mathf.Sqrt(gravity * length);
            float y = fromAnchor.x / length * facing;
            if (x * x + y * y < MinAmplitude * MinAmplitude) return previous;

            return Mathf.Repeat(ForwardBottom + Mathf.Atan2(y, x) / (2f * Mathf.PI), 1f);
        }
    }
}
