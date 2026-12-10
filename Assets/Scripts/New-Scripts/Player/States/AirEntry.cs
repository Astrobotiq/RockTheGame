using UnityEngine;

namespace New_Scripts.Player.States
{
    /// <summary>
    /// Havaya giriş profili: <see cref="NormalState"/>'e başlangıç hızına ek olarak zıplama tutmasını, kilitleri, coyote'u
    /// ve taşıma hızını verir. Yerçekimi bütün profillerde aynı kuraldır (<see cref="JumpMath"/>, H2; CM6, 10 Aralık 2026).
    /// docs/systems/movement-core.md'deki "havaya giriş" tablosu bu fabrikaların listesidir; yeni bir havaya geçiş ya mevcut
    /// bir profili seçer ya da buraya yeni bir profil ekler.
    ///
    /// | Profil              | Zıplama tutması | Ayrıca                                  | Kural    |
    /// |---------------------|-----------------|-----------------------------------------|----------|
    /// | Jump                | var             |                                         | H1       |
    /// | WalkOff             | yok             | coyote (zıplanırsa tutmalı coyote)      | H1       |
    /// | WallJump            | var             | yatay kilit (stick boşsa yok), taşıma   | W5, W13  |
    /// | ClimbJump           | var             | iade penceresi (stick boşsa), taşıma    | W5, W14  |
    /// | ClimbHop            | yok             | hop bekleme, nötr girdi, taşıma         | W15      |
    /// | Hyper               | var             | IsHyper (super de)                      | HY       |
    /// | Wallbounce          | var (kendi süresi) |                                      | HY10     |
    /// | SwingRelease, SlingshotLaunch | yok   | taşıma (sönümlü), kanca uçuşu (KA2), slingshot kanca kilidi | H2, L5 |
    /// | LaunchPad           | yok             |                                         | H2       |
    /// | SpiralRelease       | yok             | AirBrakeHoldTime boyunca fren yok, sonra kanca uçuşu | SP5, SP8 |
    /// | DualRelease         | yok             | taşıma, kanca uçuşu                     | H2, KA2  |
    /// | Fall, WallDrop      | yok             | taşıma                                  | H2, W12  |
    /// </summary>
    public readonly struct AirEntry
    {
        public readonly float GrappleLockout;
        public readonly float Coyote;
        public readonly float HorizontalLockout;
        public readonly Vector2 CarriedVelocity;
        /// <summary>Taşınan yatay hızın sıfıra indiği süre (sn); 0 = sönmez (duvardan ayrılma kuralı).
        /// Yalnızca hareketli node bırakışları verir (docs/hareketli-node-tasarimi.md).</summary>
        public readonly float CarriedDecayTime;
        /// <summary>Oyuncunun kendi zıplaması: başlangıçtaki yukarı hız JumpHoldTime boyunca tutulur (H1).</summary>
        public readonly bool VariableJump;
        /// <summary>Bu süre (sn) boyunca havadaki fren (RunMath.IsBraking: stick boş ya da sınır üstü aynı yön) uygulanmaz; yalnızca spiral çıkışı verir (SP8).</summary>
        public readonly float AirBrakeHoldTime;
        /// <summary>Hyper uçuşu (iz efekti, HY kuralları). Yalnızca <see cref="Hyper"/> verir.</summary>
        public readonly bool IsHyper;
        /// <summary>W14 iade penceresi: yön (duvardan uzağa, 0 = yok) ve süre. Yalnızca stick boşken <see cref="ClimbJump"/> verir.</summary>
        public readonly int WallBoostDirection;
        public readonly float WallBoostTime;
        /// <summary>W15 hop bekleme: gövde duvarın üstüne çıkınca verilecek yatay hız ve yönü (0 = yok). Yalnızca <see cref="ClimbHop"/>.</summary>
        public readonly int HopWaitDirection;
        public readonly float HopWaitSpeed;
        /// <summary>Bu süre (sn) boyunca yatay stick boş sayılır: hava sürtünmesi çalışır (Celeste forceMoveX = 0). Yalnızca <see cref="ClimbHop"/>.</summary>
        public readonly float NeutralInputTime;
        /// <summary>Zıplama tutma süresi (sn); 0 = JumpHoldTime. Wallbounce kendi süresini verir (HY10).</summary>
        public readonly float JumpHoldTime;
        /// <summary>Kanca uçuşu (KA2): MaxRun üstündeki yatay hız RunMath.GrappleFlightStep ile söner. Kancadan gönüllü çıkışlar verir.</summary>
        public readonly bool GrappleFlight;
        /// <summary>Zıplama tutması tuştan bağımsız (Celeste AutoJump): kısa zıplama açıkken de tam zıplama, yere inene kadar.
        /// Yalnızca <see cref="RoomTransitionUp"/> verir.</summary>
        public readonly bool AutoJump;

        private AirEntry(float grappleLockout = 0f, float coyote = 0f, float horizontalLockout = 0f,
            Vector2 carriedVelocity = default, bool variableJump = false, float carriedDecayTime = 0f, float airBrakeHoldTime = 0f,
            bool isHyper = false, int wallBoostDirection = 0, float wallBoostTime = 0f, int hopWaitDirection = 0,
            float hopWaitSpeed = 0f, float neutralInputTime = 0f, float jumpHoldTime = 0f, bool grappleFlight = false, bool autoJump = false)
        {
            AutoJump = autoJump;
            GrappleFlight = grappleFlight;
            JumpHoldTime = jumpHoldTime;
            NeutralInputTime = neutralInputTime;
            HopWaitDirection = hopWaitDirection;
            HopWaitSpeed = hopWaitSpeed;
            WallBoostDirection = wallBoostDirection;
            WallBoostTime = wallBoostTime;
            GrappleLockout = grappleLockout;
            Coyote = coyote;
            HorizontalLockout = horizontalLockout;
            CarriedVelocity = carriedVelocity;
            VariableJump = variableJump;
            CarriedDecayTime = carriedDecayTime;
            AirBrakeHoldTime = airBrakeHoldTime;
            IsHyper = isHyper;
        }

        /// <summary>Yukarı oda geçişi (Celeste BeforeUpTransition): tam zıplama, tuş basılı olmasa da tutulur (AutoJump).</summary>
        public static AirEntry RoomTransitionUp() => new AirEntry(variableJump: true, autoJump: true);

        /// <summary>Yerden zıplama (boost'lu yüzeyde de; yüzey hızı çağıranın verdiği hıza eklidir).</summary>
        public static AirEntry Jump() => new AirEntry(variableJump: true);

        /// <summary>Hyper / wavedash: yerden zıplamayla aynı kural, ayrıca <see cref="IsHyper"/>.</summary>
        public static AirEntry Hyper() => new AirEntry(variableJump: true, isHyper: true);

        /// <summary>Wallbounce (HY10, Celeste SuperWallJump): duvardan dışarı, kendi tutma süresiyle; iz efekti hyper'ınki.</summary>
        public static AirEntry Wallbounce(float jumpHoldTime) =>
            new AirEntry(variableJump: true, isHyper: true, jumpHoldTime: jumpHoldTime);

        /// <summary>Kenardan yürüyerek düşme: coyote açık (zıplanırsa coyote zıplaması olur).</summary>
        public static AirEntry WalkOff(float coyote) => new AirEntry(coyote: coyote);

        /// <summary>Kayarken ya da havadan duvar zıplaması: duvardan dışarı, kısa yatay girdi kilidi.</summary>
        public static AirEntry WallJump(float horizontalLockout, Vector2 carriedVelocity) =>
            new AirEntry(horizontalLockout: horizontalLockout, carriedVelocity: carriedVelocity, variableJump: true);

        /// <summary>Tırmanırken dikey zıplama. Yükselirken yeniden tutunulmaz (NormalState), kilit gerekmez.
        /// <paramref name="wallBoostDirection"/> ≠ 0 ise W14 iade penceresi açılır.</summary>
        public static AirEntry ClimbJump(Vector2 carriedVelocity, int wallBoostDirection = 0, float wallBoostTime = 0f) =>
            new AirEntry(carriedVelocity: carriedVelocity, variableJump: true,
                wallBoostDirection: wallBoostDirection, wallBoostTime: wallBoostDirection != 0 ? wallBoostTime : 0f);

        /// <summary>Climb hop (W15): tutma yok, yatay hız hop beklemesiyle, kısa süre stick boş sayılır, taşıyan duvarın hızı.</summary>
        public static AirEntry ClimbHop(int hopWaitDirection, float hopWaitSpeed, float neutralInputTime, Vector2 carriedVelocity) =>
            new AirEntry(neutralInputTime: neutralInputTime, carriedVelocity: carriedVelocity,
                hopWaitDirection: hopWaitDirection, hopWaitSpeed: hopWaitSpeed);

        /// <summary>Tek kancayı bırakma: tutma yok (H2), kanca uçuşu (KA2).
        /// Hareketli node'dan bırakınca node'un hızı <paramref name="carriedVelocity"/> ile taşınır.</summary>
        public static AirEntry SwingRelease(Vector2 carriedVelocity = default, float carriedDecayTime = 0f) =>
            new AirEntry(carriedVelocity: carriedVelocity, carriedDecayTime: carriedDecayTime, grappleFlight: true);

        /// <summary>Çift kancada iki tetiği birden bırakma: tutma yok, kanca uçuşu (KA2), node hızlarının ortalaması taşınır.</summary>
        public static AirEntry DualRelease(Vector2 carriedVelocity = default, float carriedDecayTime = 0f) =>
            new AirEntry(carriedVelocity: carriedVelocity, carriedDecayTime: carriedDecayTime, grappleFlight: true);

        /// <summary>Spiral node'dan gönüllü bırakış (SP8, docs/spiral-cikis-hizi.md): SwingRelease kuralı, ayrıca
        /// <paramref name="airBrakeHoldTime"/> boyunca havada fren yok. Yerçekimi değişmez.</summary>
        public static AirEntry SpiralRelease(Vector2 carriedVelocity, float carriedDecayTime, float airBrakeHoldTime) =>
            new AirEntry(carriedVelocity: carriedVelocity, carriedDecayTime: carriedDecayTime, airBrakeHoldTime: airBrakeHoldTime,
                grappleFlight: true);

        /// <summary>Slingshot fırlatışının sonu ya da erken bırakma (L5): tutma yok, kanca kilidi.</summary>
        public static AirEntry SlingshotLaunch(float grappleLockout, Vector2 carriedVelocity = default, float carriedDecayTime = 0f) =>
            new AirEntry(grappleLockout: grappleLockout, carriedVelocity: carriedVelocity, carriedDecayTime: carriedDecayTime,
                grappleFlight: true);

        /// <summary>Launch pad: tutma yok (H2).</summary>
        public static AirEntry LaunchPad() => new AirEntry();

        /// <summary>Tutmasız düşüş: dash sonu, kanca kopması, respawn.</summary>
        public static AirEntry Fall(Vector2 carriedVelocity = default, float carriedDecayTime = 0f) =>
            new AirEntry(carriedVelocity: carriedVelocity, carriedDecayTime: carriedDecayTime);

        /// <summary>Duvardan bırakma/düşme: tutma yok, taşıyan duvarın hızı, tutunma kilidi yok (W12). Coyote yok:
        /// hemen ardından basılan zıplamayı havadan duvar zıplaması karşılar (W9).</summary>
        public static AirEntry WallDrop(Vector2 carriedVelocity) =>
            new AirEntry(carriedVelocity: carriedVelocity);
    }
}
