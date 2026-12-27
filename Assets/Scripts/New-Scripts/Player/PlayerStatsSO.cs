using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Karakterin hareket, yetenek ve fizik parametrelerini barindiran, Inspector uzerinden anlik degistirilebilir veri kapsayici sinif.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerStats", menuName = "Player/Player Stats")]
    public class PlayerStatsSO : ScriptableObject
    {
        [Header("Celeste Core (CM3; docs/hareket-yeniden-yazim-plani.md)")]
        [Tooltip("Celeste uzunluk/hız/ivmelerinin RTG'ye çarpanı (tile 8 px = 1 birim, sonra × bu). 4/3.5: tam zıplama 4 birim. Süreler ölçeklenmez. Değiştirince sağ tık → 'Celeste değerlerini uygula'.")]
        public float CelesteScale = CelesteReference.DefaultScale;

        [Tooltip("Dijital koşu: stick X bu eşiğin üstündeyse tam hız (K1).")]
        public float MoveXThreshold = 0.3f;
        [Tooltip("Koşu hedef hızı (b/sn). Celeste MaxRun.")]
        public float MaxRun = U(CelesteReference.MaxRun);
        [Tooltip("Hedefe yaklaşma ivmesi (b/sn²). Celeste RunAccel.")]
        public float RunAccel = U(CelesteReference.RunAccel);
        [Tooltip("Hız MaxRun üstündeyken ve stick aynı yöndeyken sönüm (b/sn², K3). Celeste RunReduce.")]
        public float RunReduce = U(CelesteReference.RunReduce);
        [Tooltip("Havada ivme çarpanı (K2). Celeste AirMult.")]
        public float AirMult = CelesteReference.AirMult;

        [Tooltip("Zıplama dikey hızı (b/sn). Celeste JumpSpeed.")]
        public float JumpSpeed = U(CelesteReference.JumpSpeed);
        [Tooltip("Zıplamada dikey hızın sabit tutulduğu süre (sn); ShortHopEnabled kapalıyken tuştan bağımsız (H1). Celeste VarJumpTime.")]
        public float JumpHoldTime = CelesteReference.VarJumpTime;
        [Tooltip("Yerçekimi (b/sn², pozitif). Celeste Gravity. CM5'te Gravity'nin yerini alır.")]
        public float CoreGravity = U(CelesteReference.Gravity);
        [Tooltip("|vy| bunun altındayken yerçekimi yarıya iner (b/sn). Celeste HalfGravThreshold.")]
        public float HalfGravThreshold = U(CelesteReference.HalfGravThreshold);
        [Tooltip("Zıplarken stick yönüne eklenen yatay hız (b/sn, K5). Celeste JumpHBoost.")]
        public float JumpHBoost = U(CelesteReference.JumpHBoost);
        [Tooltip("Düşüş sınırı (b/sn, pozitif). Celeste MaxFall.")]
        public float MaxFall = U(CelesteReference.MaxFall);
        [Tooltip("Stick yerçekimi yönündeyken düşüş sınırı (b/sn, K6). Celeste FastMaxFall.")]
        public float FastMaxFall = U(CelesteReference.FastMaxFall);
        [Tooltip("Düşüş sınırının FastMaxFall'a yaklaşma ivmesi (b/sn²). Celeste FastMaxAccel.")]
        public float FastMaxAccel = U(CelesteReference.FastMaxAccel);
        [Tooltip("Açıkken zıplama tutması tuşa bağlıdır (Celeste kısa zıplaması); kapalıyken her zıplama tam (H1).")]
        public bool ShortHopEnabled = false;

        [Tooltip("Dash sonu hızı (b/sn). Celeste EndDashSpeed.")]
        public float EndDashSpeed = U(CelesteReference.EndDashSpeed);
        [Tooltip("Yukarı dash'te dash sonu hız çarpanı. Celeste EndDashUpMult.")]
        public float EndDashUpMult = CelesteReference.EndDashUpMult;
        [Tooltip("Dash buffer'ı (sn, D7).")]
        public float DashBufferTime = CelesteReference.DashBufferTime;
        [Tooltip("Dash başladıktan sonra yere değmenin hakkı yenilemediği süre (sn, D2).")]
        public float DashRefillCooldown = CelesteReference.DashRefillCooldown;
        [Tooltip("Stick bir eksene bu açıdan (derece) yakınsa dash tam o eksende (D5). 22.5 = eşit 8 sektör.")]
        [Range(22.5f, 40f)] public float DashAxisSnapAngle = 30f;

        [Tooltip("Kayma başlangıcında düşüş sınırı (b/sn, W11). Celeste WallSlideStartMax.")]
        public float WallSlideStartMax = U(CelesteReference.WallSlideStartMax);
        [Tooltip("Kayma düşüş sınırının MaxFall'a açıldığı süre (sn, W11). Celeste WallSlideTime.")]
        public float WallSlideTime = CelesteReference.WallSlideTime;
        [Tooltip("Tırmanma yukarı/aşağı hızı (b/sn). Celeste ClimbUpSpeed / ClimbDownSpeed.")]
        public float ClimbUpSpeed = U(CelesteReference.ClimbUpSpeed);
        public float ClimbDownSpeed = U(CelesteReference.ClimbDownSpeed);
        [Tooltip("Dayanıklılık bütçesi ve maliyetleri (Celeste birimi, ölçeklenmez; W1).")]
        public float ClimbMaxStamina = CelesteReference.ClimbMaxStamina;
        public float ClimbUpCost = CelesteReference.ClimbUpCost;
        public float ClimbStillCost = CelesteReference.ClimbStillCost;
        public float ClimbJumpCost = CelesteReference.ClimbJumpCost;
        [Tooltip("Kalan dayanıklılık bunun altındayken uyarı (yanıp sönme). Celeste ClimbTiredThreshold.")]
        public float ClimbTiredThreshold = CelesteReference.ClimbTiredThreshold;
        [Tooltip("Tırmanma zıplamasından sonra uzağa basınca iade penceresi (sn, W14). Celeste ClimbJumpBoostTime.")]
        public float ClimbJumpBoostTime = CelesteReference.ClimbJumpBoostTime;
        [Tooltip("Duvar zıplamasından sonra yatay girdinin dışarı zorlandığı süre (sn, W13). Celeste WallJumpForceTime.")]
        public float WallJumpForceTime = CelesteReference.WallJumpForceTime;
        [Tooltip("Duvar zıplaması yatay hızı (b/sn). Celeste WallJumpHSpeed.")]
        public float WallJumpHSpeed = U(CelesteReference.WallJumpHSpeed);
        [Tooltip("Climb hop yatay/dikey hızı (b/sn, W15). Celeste ClimbHopX / ClimbHopY.")]
        public float ClimbHopX = U(CelesteReference.ClimbHopX);
        public float ClimbHopY = U(CelesteReference.ClimbHopY);
        [Tooltip("Climb hop sonrası yatay girdinin yok sayıldığı süre (sn, W15). Celeste ClimbHopForceTime.")]
        public float ClimbHopForceTime = CelesteReference.ClimbHopForceTime;

        [Tooltip("Super yatay hızı (b/sn, HY9). Celeste SuperJumpH.")]
        public float SuperJumpH = U(CelesteReference.SuperJumpH);
        [Tooltip("Wallbounce dikey/yatay hızı (b/sn) ve tutma süresi (sn, HY10). Celeste SuperWallJump*.")]
        public float SuperWallJumpSpeed = U(CelesteReference.SuperWallJumpSpeed);
        public float SuperWallJumpH = U(CelesteReference.SuperWallJumpH);
        public float SuperWallJumpVarTime = CelesteReference.SuperWallJumpVarTime;

        [Tooltip("Launch pad fırlatma hızı (b/sn, H2). Tek ölçek, pad'de hız ayarı yok. Celeste yayı 26.4 yavaş hissettirdi; 36 (2026-12-15).")]
        public float LaunchPadSpeed = 36f;
        [Tooltip("Çapraz launch pad sonrası yatay girdinin yok sayıldığı süre (sn). Dikey pad'de uygulanmaz. Celeste Spring.SideBounce forceMoveX.")]
        public float LaunchPadLockout = CelesteReference.SpringForceTime;
        [Tooltip("Pad'e dash'le girilince fırlatma hızının çarpanı (docs/dash-pad-plani.md).")]
        public float LaunchPadDashMultiplier = 1.25f;
        [Tooltip("Dash kendi süresi dolarak bittikten sonra pad'in onu hâlâ dash'li saydığı süre (sn). Fizik adımında sayılır.")]
        public float LaunchPadDashGrace = 0.1f;
        [Tooltip("Dash'li fırlatmanın çarpma donması (sn).")]
        public float LaunchPadDashFreeze = 0.05f;
        [Header("Çömelme (KH6)")]
        [Tooltip("Çömelik kutu boyu / ayakta kutu boyu; ayak sabit kalır. Celeste 6/11.")]
        [Range(0.3f, 1f)] public float DuckHeightRatio = 0.55f;
        [Tooltip("Yerde çömelikken yatay hızın sönme ivmesi (b/sn²). Celeste DuckFriction.")]
        public float DuckFriction = U(CelesteReference.DuckFriction);
        [Tooltip("Tavan kenarında kalkmak için yanlara bakılan en fazla mesafe (b). Celeste DuckCorrectCheck.")]
        public float DuckCorrectCheck = U(CelesteReference.DuckCorrectCheck);
        [Tooltip("Kalkılabilecek yöne kayma hızı (b/sn). Celeste DuckCorrectSlide.")]
        public float DuckCorrectSlide = U(CelesteReference.DuckCorrectSlide);

        private static float U(float celestePixels) => CelesteReference.ToUnits(celestePixels, CelesteReference.DefaultScale);

        /// <summary>
        /// Celeste Core alanlarını Celeste değerleri × <see cref="CelesteScale"/> ile yeniden yazar.
        /// Eski sistemin hâlâ okuduğu alanlara (DashDistance, WallJumpCheckDistance ...) dokunmaz; onlar kendi CM task'ında taşınır.
        /// </summary>
        [ContextMenu("Celeste değerlerini uygula")]
        public void ApplyCelesteValues()
        {
            float s = CelesteScale;
            float Px(float px) => CelesteReference.ToUnits(px, s);
            MaxRun = Px(CelesteReference.MaxRun);
            RunAccel = Px(CelesteReference.RunAccel);
            RunReduce = Px(CelesteReference.RunReduce);
            AirMult = CelesteReference.AirMult;
            JumpSpeed = Px(CelesteReference.JumpSpeed);
            JumpHoldTime = CelesteReference.VarJumpTime;
            CoreGravity = Px(CelesteReference.Gravity);
            HalfGravThreshold = Px(CelesteReference.HalfGravThreshold);
            JumpHBoost = Px(CelesteReference.JumpHBoost);
            MaxFall = Px(CelesteReference.MaxFall);
            FastMaxFall = Px(CelesteReference.FastMaxFall);
            FastMaxAccel = Px(CelesteReference.FastMaxAccel);
            EndDashSpeed = Px(CelesteReference.EndDashSpeed);
            EndDashUpMult = CelesteReference.EndDashUpMult;
            DashBufferTime = CelesteReference.DashBufferTime;
            DashRefillCooldown = CelesteReference.DashRefillCooldown;
            WallSlideStartMax = Px(CelesteReference.WallSlideStartMax);
            WallSlideTime = CelesteReference.WallSlideTime;
            ClimbUpSpeed = Px(CelesteReference.ClimbUpSpeed);
            ClimbDownSpeed = Px(CelesteReference.ClimbDownSpeed);
            ClimbMaxStamina = CelesteReference.ClimbMaxStamina;
            ClimbUpCost = CelesteReference.ClimbUpCost;
            ClimbStillCost = CelesteReference.ClimbStillCost;
            ClimbJumpCost = CelesteReference.ClimbJumpCost;
            ClimbTiredThreshold = CelesteReference.ClimbTiredThreshold;
            ClimbJumpBoostTime = CelesteReference.ClimbJumpBoostTime;
            WallJumpForceTime = CelesteReference.WallJumpForceTime;
            WallJumpHSpeed = Px(CelesteReference.WallJumpHSpeed);
            ClimbHopX = Px(CelesteReference.ClimbHopX);
            ClimbHopY = Px(CelesteReference.ClimbHopY);
            ClimbHopForceTime = CelesteReference.ClimbHopForceTime;
            DuckFriction = Px(CelesteReference.DuckFriction);
            DuckCorrectCheck = Px(CelesteReference.DuckCorrectCheck);
            DuckCorrectSlide = Px(CelesteReference.DuckCorrectSlide);
            SuperJumpH = Px(CelesteReference.SuperJumpH);
            SuperWallJumpSpeed = Px(CelesteReference.SuperWallJumpSpeed);
            SuperWallJumpH = Px(CelesteReference.SuperWallJumpH);
            SuperWallJumpVarTime = CelesteReference.SuperWallJumpVarTime;
            LaunchPadLockout = CelesteReference.SpringForceTime;
            HyperSpeedX = Px(CelesteReference.SuperJumpH * CelesteReference.DuckSuperJumpXMult);
            HyperJumpYMultiplier = CelesteReference.DuckSuperJumpYMult;
        }

        [Header("Dual Swinging")]
        [Tooltip("Çift kanca yerçekimi (b/sn², pozitif). Tek kanca CoreGravity ile sallanır; çift kanca eski yumuşak hissini korur.")]
        public float SwingGravity = 25f;
        public float DualSpringStiffness = 40f;
        public float DualSpringDamping = 5.5f;
        public float DualSwingForceMultiplier = 20f;
        public float DualSwingCollisionRadius = 0.4f;

        [Header("Swinging")]
        [Tooltip("Yerden kanca (S12): kenardan yürüyüp node boşluk tarafındaysa ip bu kadar kısalır, geri sallanış kenara çarpmaz (birim; 0 = kapalı).")]
        public float TetherReelLength = 1f;
        [Tooltip("Yukarıdaki kısalmanın süresi (sn).")]
        public float TetherReelTime = 0.25f;
        public float SwingForceMultiplier = 10f;
        [Tooltip("Sallanırken stick X bunun altına inince bırakılmış sayılır; dönüş yönü yeniden okunur.")]
        public float SwingStickReleaseThreshold = 0.2f;
        public float MaxSwingSpeed = 17f;
        [Tooltip("Sallanma vitesi (SV): vites 1–4 için k. Sarkaç yerçekimi × k, MaxSwingSpeed × √k, pompa × k.")]
        public float[] SwingGearScales = { 0.25f, 0.5f, 0.75f, 1f };
        [Tooltip("Oyun açılışındaki sallanma vitesi (1–4).")]
        public int SwingGearDefault = 4;
        public float MaxWallAngle = 45f;
        
        [Header("Airborne & Gravity")]
        [Tooltip("Havada duvara carpinca yatay hiz sifirlanir; duvar bu sure (sn) icinde biterse hiz geri verilir (kose cikisi). 0 = geri verme.")]
        public float WallSpeedRetentionTime = 0.06f;

        [Header("Dash")]
        [Tooltip("Dash yeteneğinin kat edeceği toplam yatay/dikey mesafe (Birim).")]
        public float DashDistance = 5f;
        [Tooltip("Dash eyleminin başlangıcından bitişine kadar geçen süre (Saniye).")]
        public float DashDuration = 0.15f;
        [Tooltip("Dash ekran sarsıntısının gücü (impulse hızı); yön donmadan sonra okunan dash yönü.")]
        public float DashImpactMultiplier = 2f;
        [Tooltip("Dash takas bloğu malzemesini yararken hız çarpanı. Süre aynı kalır, mesafe kısalır. 1 = direnç yok.")]
        [Range(0.1f, 1f)]
        public float DashMaterialSpeedMultiplier = 0.5f;
        [Tooltip("Slingshot fırlatışı bu hızın altına inene kadar takas bloğu malzemesini taşır (birim/sn).")]
        public float SlingshotSwapMinSpeed = 20f;
        public float DashSpeed => DashDistance / DashDuration;

        [Header("Hyper")]
        [Tooltip("Hyper/wavedash denemesi: yerde çapraz aşağı dash + zıplama. Açık/kapalı karşılaştırması için.")]
        public bool HyperEnabled = true;
        [Tooltip("Hyper'ın yatay hızı (b/sn), stick açısından bağımsız. Celeste SuperJumpH × DuckSuperJumpXMult = 325 px/sn.")]
        public float HyperSpeedX = U(CelesteReference.SuperJumpH * CelesteReference.DuckSuperJumpXMult);
        [Tooltip("Zıplama hızının hyper'da kullanılan katı. Celeste DuckSuperJumpYMult.")]
        public float HyperJumpYMultiplier = CelesteReference.DuckSuperJumpYMult;
        [Tooltip("Dash başlayalı bu süre (sn) geçtiyse hyper yere iniş sayılır ve haklar yenilenir. DashDuration'dan küçük olmalı.")]
        public float HyperRefillDelay = 0.08f;
        [Tooltip("Hyper için dash yönünün aşağı ve yatay bileşenlerinin en azı (0.3 → yataydan ~17°–72° aşağı).")]
        public float HyperMinAxis = 0.3f;

        [Header("Moving Node")]
        [Tooltip("Hareketli node'dan bırakınca node hızının oyuncuya aktarılan oranı (docs/hareketli-node-tasarimi.md).")]
        public float MovingNodeLaunchMultiplier = 1f;
        [Tooltip("Hareketli node'dan bırakınca taşınan yatay hızın sıfıra indiği süre (sn). 0 = sönmez (duvar kuralı gibi).")]
        public float MovingNodeCarryDecayTime = 0.6f;
        [Tooltip("Node'un ivmesinin salınıma geçen oranı: 0 = node yalnızca taşır, 1 = tam fizik (pivot ivmesinin ters kuvveti).")]
        public float MovingNodeInertia = 0.6f;
        [Tooltip("Ataletin hesaplandığı node hızının bir saniyede en fazla ne kadar değişebileceği (b/sn²). Ani dönüşlerin darbesini birkaç adıma yayar.")]
        public float MovingNodeMaxPivotAccel = 60f;

        [Header("Slingshot")]
        [Tooltip("Sapan fırlatış hızı (b/sn): sapan büyük bir dash'tir, yerçekimsiz ve sabit hızlı (L7, KY7).")]
        public float SlingDashSpeed = 70f;
        [Tooltip("Sapan fırlatış süresi (sn); fizik adımının tam katı olmalı. Yol = hız × süre.")]
        public float SlingDashDuration = 0.3f;
        [Tooltip("Fırlatış bitince havaya geçiş hızı (b/sn); yerçekimine karşı bileşen EndDashUpMult katı (L7).")]
        public float SlingEndSpeed = 45f;
        public float SlingshotGrappleLockout = 0.25f;
        [Tooltip("Sapan firlatilmadan once geriye dogru cekilme suresi.")]
        public float SlingshotAnticipationDuration = 0.1f;
        [Tooltip("Geriye dogru cekilme (gerilme) hizi.")]
        public float SlingshotAnticipationSpeed = 10f;

        [Header("Wall Climb")]
        [Tooltip("Uyarı eşiğinde karakterin yanıp sönme hızı (Hz).")]
        public float StaminaFlashHzAtThreshold = 7f;
        [Tooltip("Enerji bittiğinde yanıp sönme hızı (Hz); eşikten sıfıra doğru hızlanır.")]
        public float StaminaFlashHzAtZero = 12f;
        [Tooltip("Flash'ın gövdeyi kırmızıya çekme oranı (1 = düz kırmızı).")]
        [Range(0f, 1f)] public float StaminaFlashAmount = 0.7f;
        public float WallSnapRaycastDistance = 2f;
        public float WallSnapSafetyOffset = 0.02f;
        [Tooltip("Tirmanirken/kayarken duvar bu mesafeye kadar uzaklasirsa karakter duvara cekilir ve temas kopmus sayilmaz.")]
        public float WallClimbContactTolerance = 0.15f;
        
        [Header("Wall Sliding")]
        [Tooltip("Havadayken duvar bu mesafe (birim) icindeyse ziplama duvar ziplamasi olur; temas ve stick sart degil, yukselirken de. Celeste 3 px = 0.43. 0 = kapali.")]
        public float WallJumpCheckDistance = 0.43f;
        
        [Header("Core Systems")]
        public float HitStopDuration = 0.15f;
        public float NodeCoincidenceThreshold = 0.5f;

        [Header("Assisted Aim")]
        [Tooltip("Assisted modda gidiş yönündeki node'un uzaklığı bu oranda kısa sayılır (0 = yalnızca en yakın).")]
        [Range(0f, 0.9f)] public float AutoAimVelocityBias = 0.25f;
        [Tooltip("Assisted modda seçili hedef, yeni aday ancak puanının bu katının altına inerse değişir (1 = histerezis yok).")]
        [Range(0.1f, 1f)] public float AutoAimSwitchRatio = 0.8f;
        
        [Header("Advanced Jump Physics")]
        
        [Header("Input Tolerances (Game Feel)")]
        public float CoyoteTimeDuration = 0.1f;
        public float JumpBufferDuration = 0.1f;
        [Tooltip("Havada/dash'te yukari giderken tavan kosesine bu kadar (birim) yakinsa yana kaydirip gecirir. Celeste 4 px = 0.5; 0.5 gamepad'de fazla kaygan geldi. 0 = kapali.")]
        public float CeilingCornerCorrection = 0.25f;
        [Tooltip("Dash'te yatay hareket bir koseye bu kadar (birim) yakinsa dikey kaydirip gecirir. Celeste 4 px = 0.5; 0.5 gamepad'de fazla kaygan geldi. 0 = kapali.")]
        public float DashCornerCorrection = 0.25f;
        
        [Header("Gravity Flip")]
        [Tooltip("Yerçekimi dönünce görselin yarım takla süresi (sn). Fizik anında döner.")]
        public float GravityFlipVisualDuration = 0.15f;
        [Tooltip("Yeni yerçekimi yönü bu kadar (sn) sabit kalmadan takla başlamaz (yalnızca görsel; sınırdaki titreme taklaya dönmesin). 0 = anında.")]
        public float GravityFlipSettleTime = 0.06f;
        
        [Header("Spiral Node")]
        [Tooltip("Spiral yönünde, hedef hızın altındayken teğet ivme. |Gravity|'den büyük olmalı (tam tur garantisi).")]
        public float SpiralDriveAccel = 60f;
        [Tooltip("Spiralin tersine giderken hızın spiral yönüne çevrildiği ivme. |Gravity|'den büyük olmalı.")]
        public float SpiralOpposeAccel = 45f;
        [Tooltip("Stick hedef hızı en fazla bu oranda artırır/azaltır (0.4 = ±%40). 1'in altında kalmalı: dönüşü asla durdurmaz.")]
        public float SpiralInputInfluence = 0.4f;
        [Tooltip("Hedef hızın üstündeyken yavaşlama ivmesi. 0 = fazla hız korunur.")]
        public float SpiralOverspeedDecay = 0f;
        [Tooltip("Gerçekleşen teğet hız komutun bu oranının altındaysa adım takılmış sayılır.")]
        public float SpiralBlockedRatio = 0.25f;
        [Tooltip("Art arda bu kadar takılmış adımda kanca kopar.")]
        public int SpiralBlockedSteps = 3;
        [Tooltip("Spiralden tetiği bırakınca spin teğeti yönünde eklenen hız (b/sn). SP8, docs/spiral-cikis-hizi.md.")]
        public float SpiralExitBoost = 6f;
        [Tooltip("Spiral bırakışından sonra havadaki frenin (stick boşken ya da sınır üstünde aynı yönde sönüm, RunMath.IsBraking) uygulanmadığı süre (sn). Yerçekimi değişmez.")]
        public float SpiralExitHoldTime = 0.45f;
        [Tooltip("Teğet hız / hedef hız bu oranın altındaysa (ya da spinin tersineyse) çıkış hızı verilmez.")]
        public float SpiralExitMinSpeedRatio = 0.5f;

        [Header("Directional Spikes")]
        [Tooltip("Tek yönlü dikenden uzaklaşan oyuncu ölmez. Kapalıyken her temas öldürür (docs/superpowers/specs/2026-12-27-yonlu-diken-design.md).")]
        public bool DirectionalSpikes = true;
        [Tooltip("Yönlü dikende yaşamak için aşılması gereken uzaklaşma hızı (birim/sn).")]
        public float SpikeAwaySpeed = 0.05f;

    }
}