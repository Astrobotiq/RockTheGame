using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Uçurum kenarında dengede durma ve duvarı itme (BA6): yalnız görünüm. Karar saf; fizik sorgusu
    /// <see cref="KinematicPhysicsHandler.HasFooting"/>. Oyuncu ve hayalet ortak kullanır.
    /// </summary>
    public static class LedgeAnimMath
    {
        /// <summary>Zemine göre yatay hız bunun altındaysa hareketsiz.</summary>
        public const float StillSpeed = 0.1f;
        /// <summary>
        /// Gövde merkezinden bakılan yöne bu kadar ileride zemin yoksa o ayak boşta. Şeritte uçurum x = 36 pikselinde
        /// (merkezden 0,17 birim); Celeste'in teeter'ı da merkezin hemen önüne bakar.
        /// </summary>
        public const float FrontProbe = 0.15f;
        /// <summary>Kenarda sallanırken ön nokta bu kadar daha ileri alınır: eşikte titreme olmasın.</summary>
        public const float ProbeHysteresis = 0.1f;
        /// <summary>Arkada dolu sayılan nokta: zemin sensörünün kutusu (±0,45) kadar geride.</summary>
        public const float BackProbe = 0.45f;
        /// <summary>
        /// Uçurum sayılan en az derinlik. Karo 1 birim: tek karelik basamak ve çukur (1) ile eğim tetiklemez,
        /// iki karelik boşluk tetikler.
        /// </summary>
        public const float DropDepth = 1.5f;
        /// <summary>Arkadaki zemin bu kadar yakında olmalı.</summary>
        private const float FootDepth = 0.2f;
        /// <summary>Sorgu ayak hizasının bu kadar üstünden başlar (eğim, cilt payı).</summary>
        private const float ProbeLift = 0.1f;
        private const float HalfBox = 0.5f;

        public static bool IsStill(bool onGround, bool ducking, int stickDirection, float velocityX) =>
            onGround && !ducking && stickDirection == 0 && Mathf.Abs(velocityX) < StillSpeed;

        public static bool IsLedge(bool frontFooting, bool backFooting) => !frontFooting && backFooting;

        /// <summary>İtilen duvarın yönü (-1, +1), itme yoksa 0.</summary>
        /// <param name="canPush">Yerde, çömelik değil, başka bir hareket yok.</param>
        /// <param name="velocityX">Zemine göre yatay hız; duvardan uzaklaşırken (dönüş kayması) itilmez.</param>
        public static int PushDirection(bool canPush, int stickDirection, bool leftWall, bool rightWall, float velocityX)
        {
            if (!canPush || stickDirection == 0 || velocityX * stickDirection < -StillSpeed) return 0;
            return (stickDirection < 0 ? leftWall : rightWall) ? stickDirection : 0;
        }

        /// <summary>Hareketsiz karakter uçurum kenarında mı: en çok iki raycast, bellek ayırmaz.</summary>
        /// <param name="facing">Bakılan yön, dünyada (-1, +1).</param>
        public static bool Probe(KinematicPhysicsHandler physics, Vector2 center, int facing, int gravitySign,
            bool onLedge)
        {
            var feet = center + new Vector2(0f, -gravitySign * (HalfBox - ProbeLift));
            float front = FrontProbe + (onLedge ? ProbeHysteresis : 0f);
            if (physics.HasFooting(feet + new Vector2(facing * front, 0f), gravitySign, ProbeLift + DropDepth)) return false;
            return IsLedge(false,
                physics.HasFooting(feet - new Vector2(facing * BackProbe, 0f), gravitySign, ProbeLift + FootDepth));
        }
    }
}
