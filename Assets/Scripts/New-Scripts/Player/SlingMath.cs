using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Sapanın saf kuralı: sapan "büyük dash"tır (bozulmamali-davranislar.md L6, L7; kanca v3,
    /// docs/kanca-yeniden-yazim-plani.md KY7). Yön oyuncudan node'un merkezine (stick yönü değiştirmez), fırlatış yerçekimsiz,
    /// sabit hız ve sabit süre.
    /// </summary>
    public static class SlingMath
    {
        /// <summary>Fırlatış bu oranın altında ilerlerse bir yüzeye çarpmış sayılır (L7).</summary>
        public const float BlockedRatio = 0.5f;

        /// <summary>
        /// L6: fırlatış yönü oyuncunun konumundan node'un merkezine çizilen çizgidir; stick yönü değiştirmez
        /// (geliştirici, 2026-12-11: sol stick sol kolun nişanı da olduğu için stick'le yön seçmek sapanı yamuk atıyordu).
        /// Node oyuncunun tam üstündeyse (sıfır vektör) yukarı.
        /// </summary>
        public static Vector2 Direction(Vector2 toNode) =>
            toNode.sqrMagnitude > 1e-8f ? toNode.normalized : Vector2.up;

        /// <summary>L7: fırlatışın aldığı yol (fizik adımı tam katı süre varsayılır).</summary>
        public static float Distance(float speed, float duration) => speed * duration;

        /// <summary>
        /// Kameranın göstereceği varış: fırlatışın tam yolu; yolda <paramref name="hitDistance"/> ötede bir yüzey
        /// varsa orada kısalır (yoksa <see cref="float.PositiveInfinity"/>).
        /// </summary>
        public static Vector2 LandingPoint(Vector2 start, Vector2 direction, float speed, float duration, float hitDistance) =>
            start + direction * Mathf.Min(Distance(speed, duration), hitDistance);

        /// <summary>
        /// L7: fırlatış sonu hızı. Yön × <paramref name="endSpeed"/>; yerçekimine karşı bileşen <paramref name="upMult"/>
        /// katı (dash'teki EndDashUpMult gibi), aşağı ve yatay bileşenler aynen.
        /// </summary>
        public static Vector2 EndVelocity(Vector2 direction, float endSpeed, float upMult, int gravitySign)
        {
            Vector2 velocity = direction * endSpeed;
            if (velocity.y * gravitySign > 0f) velocity.y *= upMult;
            return velocity;
        }

        /// <summary>L7: gerçekleşen hız fırlatış yönünde komutun <see cref="BlockedRatio"/>'sunun altındaysa yüzeye çarpıldı.</summary>
        public static bool IsBlocked(Vector2 direction, float commandedSpeed, Vector2 actualVelocity) =>
            Vector2.Dot(actualVelocity, direction) < commandedSpeed * BlockedRatio;
    }
}
