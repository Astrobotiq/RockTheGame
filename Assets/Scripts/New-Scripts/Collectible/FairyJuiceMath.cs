using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>Peri ve kavanoz juice'unun saf hesapları (EditMode testli).</summary>
    public static class FairyJuiceMath
    {
        /// <summary>Doğma "pop"u: 0 → 1.2 (sürenin %65'inde) → 1.</summary>
        public static float PopScale(float t01)
        {
            const float peak = 0.65f;
            const float over = 1.2f;
            float t = Mathf.Clamp01(t01);
            return t < peak ? Mathf.Lerp(0f, over, t / peak) : Mathf.Lerp(over, 1f, (t - peak) / (1f - peak));
        }

        /// <summary><paramref name="axis"/> yönünden en çok <paramref name="halfAngleDeg"/> sapan birim vektör; u 0..1.</summary>
        public static Vector2 ConeDirection(Vector2 axis, float halfAngleDeg, float u)
        {
            Vector2 a = axis.sqrMagnitude > 1e-8f ? axis.normalized : Vector2.up;
            float angle = Mathf.Lerp(-halfAngleDeg, halfAngleDeg, Mathf.Clamp01(u)) * Mathf.Deg2Rad;
            float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
            return new Vector2(a.x * c - a.y * s, a.x * s + a.y * c);
        }

        /// <summary>Sönümlü yayın bir adımı (hedefe doğru); büyük dt'de patlamasın diye adım sınırlı.</summary>
        public static void Spring(ref Vector2 value, ref Vector2 velocity, Vector2 target, float stiffness, float damping, float dt)
        {
            dt = Mathf.Min(dt, 1f / 30f);
            velocity += ((target - value) * stiffness - velocity * damping) * dt;
            value += velocity * dt;
        }
    }
}
