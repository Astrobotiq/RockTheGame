using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Kopan kavanozun kinematik düşüşünün saf matematiği (EditMode testli, FairyJarFallMathTests).
    /// Yerçekimi işareti <c>PlayerController.GravitySign</c> ile aynı: +1 aşağı, −1 yukarı.
    /// </summary>
    public static class FairyJarFallMath
    {
        /// <summary>Hızı ivmeyle artırır, <paramref name="maxSpeed"/> ile sınırlar.</summary>
        public static float Step(float speed, float gravity, float maxSpeed, float dt) => Mathf.Min(speed + gravity * dt, maxSpeed);

        public static Vector2 Direction(int gravitySign) => gravitySign < 0 ? Vector2.up : Vector2.down;

        /// <summary>Yön boyunca hiçbir şeye çarpmadan bu kadar yol alınca kavanoz havada kırılır.</summary>
        public static bool ExceededDistance(float travelled, float maxFallDistance) => travelled >= maxFallDistance;
    }
}
