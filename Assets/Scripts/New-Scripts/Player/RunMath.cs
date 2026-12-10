using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Yerde ve havada yatay hareketin tek kuralı (Celeste StNormal; bozulmamali-davranislar.md K1–K4).
    /// Hız hedefe (<c>moveX × maxRun</c>) ivmeyle yaklaşır; sınırın üstündeyken stick aynı yöndeyse daha yavaş söner.
    /// </summary>
    public static class RunMath
    {
        /// <summary>Dijital koşu girdisi (K1): stick eşiğin üstündeyse ±1, değilse 0. Eğiklik hızı değiştirmez.</summary>
        public static int MoveX(float stickX, float threshold) =>
            stickX >= threshold ? 1 : stickX <= -threshold ? -1 : 0;

        /// <summary>
        /// Bir adımlık yatay hız (K2, K3). <paramref name="mult"/> havada <see cref="PlayerStatsSO.AirMult"/>, yerde 1.
        /// Hız <paramref name="maxRun"/> üstündeyken ve <paramref name="moveX"/> aynı yöndeyse <paramref name="reduce"/>,
        /// diğer her durumda (durmak, dönmek, hızlanmak) <paramref name="accel"/> kullanılır.
        /// </summary>
        public static float Step(float velocityX, int moveX, float maxRun, float accel, float reduce, float mult, float dt)
        {
            float target = maxRun * moveX;
            bool overspeedSameDirection = moveX != 0 && Mathf.Abs(velocityX) > maxRun && (int)Mathf.Sign(velocityX) == moveX;
            float rate = (overspeedSameDirection ? reduce : accel) * mult;
            return Mathf.MoveTowards(velocityX, target, rate * dt);
        }

        /// <summary>
        /// Kanca uçuşu (KA2, docs/kanca-ayar-plani.md): <paramref name="maxRun"/> üstündeki yatay hız stick boşken ya da aynı
        /// yöndeyken <paramref name="flightReduce"/> ile (AirMult'suz, son değer) <paramref name="maxRun"/>'a doğru söner. Stick
        /// ters yöndeyse ya da hız sınırın altındaysa normal <see cref="Step"/> çalışır (ters stick fren yapar).
        /// </summary>
        public static float GrappleFlightStep(float velocityX, int moveX, float maxRun, float accel, float reduce, float mult,
            float flightReduce, float dt)
        {
            int dir = (int)Mathf.Sign(velocityX);
            if (Mathf.Abs(velocityX) <= maxRun || moveX == -dir)
                return Step(velocityX, moveX, maxRun, accel, reduce, mult, dt);
            return Mathf.MoveTowards(velocityX, dir * maxRun, flightReduce * dt);
        }

        /// <summary>Bu adım hızı düşürür mü (stick boş ya da sınır üstünde aynı yön); spiral çıkışının fren tutması (SP8) bunu atlar.</summary>
        public static bool IsBraking(float velocityX, int moveX, float maxRun) =>
            moveX == 0 || (Mathf.Abs(velocityX) > maxRun && (int)Mathf.Sign(velocityX) == moveX);
    }
}
