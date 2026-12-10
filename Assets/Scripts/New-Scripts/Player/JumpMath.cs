using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Havadaki dikey hızın tek kuralı (Celeste StNormal; bozulmamali-davranislar.md H1, H2, K5, K6).
    /// Hızlar "yukarı" uzayındadır: + yerçekimine karşı, − yerçekimi yönünde; ters yerçekimini çağıran aynalar.
    /// </summary>
    public static class JumpMath
    {
        /// <summary>Zıplama tutması ve yarım yerçekimi tuşa bakar mı (H1): <c>ShortHopEnabled</c> kapalıyken hep "basılı".</summary>
        public static bool HoldsJump(bool shortHopEnabled, bool jumpHeld) => !shortHopEnabled || jumpHeld;

        /// <summary>
        /// Düşüş sınırı (K6): stick yerçekimi yönündeyken ve düşüş normal sınıra varmışken <paramref name="fastMaxFall"/>'a,
        /// değilse <paramref name="maxFall"/>'a <paramref name="fastMaxAccel"/> ile yaklaşır. Sınırlar pozitif.
        /// </summary>
        public static float MaxFallStep(float currentMaxFall, bool stickTowardGravity, float up, float maxFall,
            float fastMaxFall, float fastMaxAccel, float dt)
        {
            float target = stickTowardGravity && -up >= maxFall ? fastMaxFall : maxFall;
            return Mathf.MoveTowards(currentMaxFall, target, fastMaxAccel * dt);
        }

        /// <summary>
        /// Bir adımlık yerçekimi (H2): hız düşüş sınırına (<c>-maxFall</c>) <paramref name="gravity"/> ile yaklaşır;
        /// |hız| <paramref name="halfGravThreshold"/> altındaysa ve <paramref name="holdsJump"/> ise yarım yerçekimi (tepe).
        /// Sınırın ötesindeki hız (hızlı düşüşten çıkış) aynı ivmeyle sınıra döner.
        /// </summary>
        public static float GravityStep(float up, float maxFall, float gravity, float halfGravThreshold, bool holdsJump, float dt)
        {
            float mult = holdsJump && Mathf.Abs(up) < halfGravThreshold ? 0.5f : 1f;
            return Mathf.MoveTowards(up, -maxFall, gravity * mult * dt);
        }

        /// <summary>Zıplama tutması (H1): süre bitene kadar yukarı hız tutma hızının altına düşmez.</summary>
        public static float HoldStep(float up, float holdSpeedUp) => Mathf.Max(up, holdSpeedUp);

        /// <summary>Zıplamanın stick yönüne verdiği ek yatay hız (K5).</summary>
        public static float HBoost(float velocityX, int moveX, float jumpHBoost) => velocityX + jumpHBoost * moveX;
    }
}
