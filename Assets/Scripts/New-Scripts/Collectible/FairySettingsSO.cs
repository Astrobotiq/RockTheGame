using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Peri ve cam kavanoz ayarları (docs/superpowers/specs/2026-11-29-fairy-jar-design.md). Değerler başlangıç önerisidir,
    /// gamepad testiyle ayarlanır (CLAUDE.md kural 4).
    /// </summary>
    [CreateAssetMenu(fileName = "FairySettings", menuName = "RockTheGame/Collectible/Fairy Settings")]
    public class FairySettingsSO : ScriptableObject
    {
        [Header("Yörünge")]
        [Tooltip("Hedef etrafındaki yörünge yarıçapı (birim).")]
        public float OrbitRadius = 1.2f;
        [Tooltip("Yörünge açısal hızı (derece/sn).")]
        public float OrbitSpeedDeg = 120f;

        [Header("Süzülme")]
        [Tooltip("Süzülmenin merkezden en büyük uzaklığı (birim).")]
        public float HoverAmplitude = 0.15f;
        [Tooltip("Süzülme frekansı (Hz).")]
        public float HoverFrequency = 1.5f;

        [Header("Uçuş")]
        [Tooltip("Kavanozdan hedefe uçuş süresi (sn).")]
        public float FlightDuration = 0.6f;
        [Tooltip("Uçuş kavisinin yüksekliği (birim).")]
        public float FlightArcHeight = 1.5f;

        [Header("Yeniden doğma")]
        [Tooltip("Toplanan perinin yeniden toplanabilir olma süresi (sn). Bugünkü çilekle aynı.")]
        public float RespawnDelay = 3f;
        [Tooltip("Dash ile kırılan kavanozdan çıkan perinin solarak yukarı uçtuğu mesafe (birim); uçuş süresi FlightDuration.")]
        public float FlyAwayDistance = 6f;

        [Header("Kavanoz")]
        [Tooltip("Zinciri kopan kavanozun düşüş ivmesi (birim/sn²).")]
        public float JarFallGravity = 40f;
        [Tooltip("Düşen kavanozun en yüksek hızı (birim/sn).")]
        public float JarMaxFallSpeed = 30f;
        [Tooltip("Dash ile kırılınca hit-stop süresi (sn). Yerçekimiyle kırılınca hit-stop yok.")]
        public float JarBreakHitStop = 0.05f;

        [Header("Zincir ve sallanma (docs/peri-kavanoz-etkilesim-ses-plani.md A2–A3)")]
        [Tooltip("Zincir başına ip parçası.")]
        [Min(1)] public int RopeSegments = 10;
        [Tooltip("Fizik adımı başına ip kısıt iterasyonu.")]
        [Min(1)] public int RopeIterations = 12;
        [Tooltip("İp ve kavanozun yerçekimi ivmesi (birim/sn²). Sallanmanın hızını belirler.")]
        public float RopeGravity = 30f;
        [Tooltip("Asılı kavanozun hız sönümü (1/sn). Büyük = çabuk durur.")]
        public float JarSwingDamping = 1.2f;
        [Tooltip("Kopmuş / boşta sarkan ipin hız sönümü (1/sn).")]
        public float LooseRopeDamping = 0.8f;
        [Tooltip("Kavanozun asıldığı noktadan en büyük sapması (birim).")]
        public float MaxSwingOffset = 0.5f;
        [Tooltip("Kavanozun sapmaya göre eğilmesi (derece/birim).")]
        public float JarTiltPerUnit = 30f;
        [Tooltip("En büyük eğilme (derece).")]
        public float MaxJarTilt = 18f;
        [Tooltip("İp noktasının yüzeyden uzak durduğu mesafe (birim). FJB3.")]
        public float RopeSurfaceRadius = 0.03f;
        [Tooltip("Yüzeye değen ip noktasının teğet hız kaybı (0..1).")]
        [Range(0f, 1f)] public float RopeSurfaceFriction = 0.3f;

        [Header("Oyuncu itmesi (ölüm kafası kalıbı)")]
        [Tooltip("İçinden geçen oyuncunun kavanozu oyuncudan uzağa ittiği hız (birim/sn).")]
        public float JarPushSpeed = 1.5f;
        [Tooltip("Oyuncu hızının kavanoza geçen payı.")]
        public float JarPushInherit = 0.35f;
        [Tooltip("İtmeden sonra kavanozun en yüksek hızı (birim/sn).")]
        public float JarPushMaxSpeed = 5f;
        [Tooltip("Aynı kavanozun iki itmesi arasında en az süre (sn).")]
        public float JarPushInterval = 0.12f;
        [Tooltip("Oyuncu hızının değdiği zincir noktalarına geçen payı.")]
        public float ChainPushInherit = 0.5f;
        [Tooltip("Zincir noktasının oyuncu kutusuna bu kadar yakını değmiş sayılır (birim).")]
        public float ChainTouchRadius = 0.15f;
        [Tooltip("Zincir noktasının itmeden sonraki en yüksek hızı (birim/sn).")]
        public float ChainPushMaxSpeed = 6f;

        // Juice değerleri: FairyJarJuice ve FairyJuice okur. Hepsi yalnızca görsel; kuralları değiştirmez.

        [Header("Juice: kavanozdaki peri")]
        [Tooltip("Perinin kavanoz içinde atıldığı yarıçap (kavanozun yerel birimi).")]
        public float DartRadius = 0.09f;
        [Tooltip("İki atılma arası en az / en çok süre (sn).")]
        public Vector2 DartInterval = new Vector2(0.4f, 1.1f);
        public float DartStiffness = 90f;
        public float DartDamping = 11f;
        [Tooltip("Kavanoz hareket edince perinin geride kalma payı (0 = kavanoza yapışık).")]
        [Range(0f, 1f)] public float DartInertia = 0.7f;
        [Tooltip("Perinin kavanoz ortasından en büyük sapması; aşınca cama çarpar.")]
        public float DartMaxOffset = 0.14f;

        [Header("Juice: temas ve düşüş")]
        [Tooltip("İçinden geçince cama verilen ezilme hızı (1/sn).")]
        public float TouchSquashKick = 2.6f;
        [Tooltip("Peri cama çarpınca verilen ezilme hızı (1/sn).")]
        public float BumpSquashKick = 0.35f;
        public float SquashStiffness = 420f;
        public float SquashDamping = 14f;
        public int TouchGlints = 3;
        [Tooltip("Düşerken hız başına dikey uzama.")]
        public float FallStretchPerSpeed = 0.006f;
        public float MaxFallStretch = 0.1f;

        [Header("Juice: kırılma")]
        [Tooltip("Dash kırılmasında çatlak karesinin süresi (sn); parçalar bundan sonra saçılır.")]
        public float CrackHold = 0.07f;
        [Tooltip("Dash yönünde ek kamera itmesi.")]
        public float BreakCameraImpulse = 0.35f;
        public int BigShards = 6;
        public int SmallShards = 14;
        public Vector2 BigShardSize = new Vector2(0.3f, 0.45f);
        public Vector2 SmallShardSize = new Vector2(0.13f, 0.2f);
        public Vector2 ShardSpeed = new Vector2(4f, 10f);
        public Vector2 ShardLife = new Vector2(0.8f, 1.4f);
        [Tooltip("Dash yönündeki saçılma konisinin yarı açısı (derece).")]
        public float DashConeHalfAngle = 30f;
        [Tooltip("Yüzeye çarpınca yüzeyden dışarı yelpazenin yarı açısı (derece).")]
        public float ImpactConeHalfAngle = 75f;
        public int BreakGlints = 8;
        public int ImpactDust = 8;

        [Header("Juice: hak yenilendi")]
        public int RefillMotes = 6;
        public float RefillMoteTime = 0.18f;
        public float RefillMoteStagger = 0.025f;
        [Tooltip("Ellerin büyüme miktarı (0.7 = 1.7 kat).")]
        public float HandPunch = 0.7f;
        [Tooltip("Gövdenin kısa parlama süresi (sn).")]
        public float BodyFlashTime = 0.08f;

        [Header("Juice: serbest peri")]
        [Tooltip("Yörünge yarıçapının nefes alma oranı (yalnızca görsel).")]
        public float OrbitBreath = 0.08f;
        public float NoticeRadius = 3f;
        public float HopHeight = 0.2f;
        public float FlightSparkInterval = 0.06f;
        [Tooltip("Dash ile kırılınca uçup giden perinin uzaması.")]
        public float EscapeStretch = 1.35f;
        [Tooltip("Toplanınca hayalet perinin ulaştığı boy.")]
        public float CollectPopScale = 1.6f;
        public float CollectPopTime = 0.14f;
        [Tooltip("Yeniden doğmadan bu kadar önce yıldızlar toplanır (sn).")]
        public float RespawnGatherTime = 0.5f;
        public float RespawnPopTime = 0.2f;

        [Header("Juice: efekt malzemeleri (boşsa efekt çizilmez)")]
        [Tooltip("Parça ve efekt boylarının çarpanı; kavanozun ve perinin görsel boyuyla birlikte ayarlanır.")]
        public float FxSizeScale = 1.45f;
        public Material FxStar;
        public Material FxDot;
        public Material FxRing;

        [Header("Kanat pulları (perinin izi)")]
        [Tooltip("FairyFx nokta şekli, mürekkebi 0,14. Boşsa pul çizilmez.")]
        public Material FxFlake;
        [Tooltip("Pulun boyut çarpanı; 0 = kapalı.")]
        public float FlakeSize = 1f;
        [Tooltip("Pulun ömür çarpanı.")]
        public float FlakeLifeScale = 1f;
    }
}
