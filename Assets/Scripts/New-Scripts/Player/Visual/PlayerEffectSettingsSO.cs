using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Oyuncunun tek vuruşluk efektleri (Efekt Stüdyosu prefab'ları) ve ne zaman çıkacaklarının ayarı. Boş bırakılan efekt çıkmaz.
    /// Başlangıç değerleri stüdyodaki hareketlerden; gamepad ile ayarlanır.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerEffectSettings", menuName = "Player/Effect Settings")]
    public class PlayerEffectSettingsSO : ScriptableObject
    {
        [field: Header("Yer")]
        [field: SerializeField] public ParticleSystem Run { get; private set; }
        [field: SerializeField] public ParticleSystem Jump { get; private set; }
        [field: SerializeField] public ParticleSystem SoftLand { get; private set; }
        [field: SerializeField] public ParticleSystem HardLand { get; private set; }
        [field: SerializeField] public ParticleSystem Skid { get; private set; }

        [field: Header("Dash ve duvar")]
        [field: SerializeField] public ParticleSystem Dash { get; private set; }
        [field: SerializeField] public ParticleSystem Wallbounce { get; private set; }
        [field: SerializeField] public ParticleSystem WallJump { get; private set; }

        [field: Header("Kanca ve sapan")]
        [field: SerializeField] public ParticleSystem GrappleRelease { get; private set; }
        [field: SerializeField] public ParticleSystem SlingshotLaunch { get; private set; }
        [field: SerializeField] public ParticleSystem SlingshotSlam { get; private set; }

        [field: Header("Diğer")]
        [field: SerializeField] public ParticleSystem Respawn { get; private set; }

        [field: Header("Zamanlama")]
        [field: Tooltip("Bu hızla (b/sn) ya da daha hızlı inişte sert iniş çıkar. Normal düşüş MaxFall (22.9) ile, hızlı düşüş (stick aşağı) FastMaxFall (34.3) ile sınırlı.")]
        [field: SerializeField] public float HardLandSpeed { get; private set; } = 28f;
        [field: Tooltip("Koşarken iki toz arası (sn).")]
        [field: SerializeField] public float RunInterval { get; private set; } = 0.33f;
        [field: Tooltip("Dönüş kaymasında iki toz arası (sn).")]
        [field: SerializeField] public float SkidInterval { get; private set; } = 0.085f;
        [field: Tooltip("Görünen gövdenin ortası, ayaktan yükseklik (b). Dash, sapan, bırakma ve doğma buradan çıkar.")]
        [field: SerializeField] public float BodyCenterHeight { get; private set; } = 0.95f;

        [field: Header("İzler")]
        [field: Tooltip("Köşe rengiyle çizen, dokusuz malzeme. Boşsa kâğıt izler çıkmaz, dash ve sallanma eski iziyle kalır.")]
        [field: SerializeField] public Material TrailMaterial { get; private set; }
        [field: Tooltip("Gövde kopyalarının malzemesi (PaperSilhouette). Boşsa kopya çıkmaz.")]
        [field: SerializeField] public Material TrailCopyMaterial { get; private set; }
        [field: SerializeField] public PaperTrailStyle DashTrail { get; private set; } = new PaperTrailStyle();
        [field: SerializeField] public PaperTrailStyle SwingTrail { get; private set; } = new PaperTrailStyle
        {
            Seconds = 0.272f, HalfWidth = 0.575f, Spread = 0.8f, ToothLength = 1.125f, ToothDepth = 0.386f,
            Outer = new Color32(0x28, 0x9A, 0xA4, 0xFF), Middle = new Color32(0xFC, 0x1E, 0x00, 0xFF), CopyInterval = 0.2f
        };
        [field: SerializeField] public PaperTrailStyle FastFallTrail { get; private set; } = new PaperTrailStyle
        {
            Seconds = 0.33f, HalfWidth = 0.4275f, Spread = 1f, ToothLength = 0.7f, ToothDepth = 0.08f
        };
        [field: SerializeField] public PaperTrailStyle LaunchPadTrail { get; private set; } = new PaperTrailStyle
        {
            Seconds = 0.16f, HalfWidth = 0.4875f, Spread = 1.1f, ToothLength = 1.975f, ToothDepth = 0.233f, CopyInterval = 0.3f, CopyLimit = 2
        };
        [field: Tooltip("Dash'li launch pad yükselişi: daha uzun ve geniş, 4 gövde kopyası.")]
        [field: SerializeField] public PaperTrailStyle LaunchPadDashTrail { get; private set; } = new PaperTrailStyle
        {
            Seconds = 0.24f, HalfWidth = 0.6f, Spread = 1.2f, ToothLength = 1.975f, ToothDepth = 0.284f, CopyInterval = 0.1f, CopyLimit = 4
        };
        [field: SerializeField] public PaperTrailStyle SlingshotTrail { get; private set; } = new PaperTrailStyle
        {
            Shape = TrailShape.Ribbon, Seconds = 0.459f, HalfWidth = 1.26f, Spread = 1f, ToothLength = 3.3f, PaperEdge = 0.05f,
            Strands = 3, StrandWidth = 0.3f,
            Outer = new Color32(0x28, 0x9A, 0xA4, 0xFF), Middle = new Color32(0xFC, 0x1E, 0x00, 0xFF)
        };
        [field: SerializeField] public PaperTrailStyle HyperTrail { get; private set; } = new PaperTrailStyle
        {
            Shape = TrailShape.Brush, Seconds = 0.285f, HalfWidth = 0.57f, Spread = 0.95f, Strands = 11, Dryness = 0.09f, Seed = 52,
            Middle = new Color32(0x97, 0x33, 0x8A, 0xFF), Core = new Color32(0xFF, 0xF8, 0xE6, 0xFF), CopyInterval = 0.165f, CopyLimit = 2
        };
    }
}
