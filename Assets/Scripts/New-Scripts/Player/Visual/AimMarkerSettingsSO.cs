using TMPro;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Assisted hedef işaretinin ("Damga") boy, renk ve hareket değerleri. Uzunluklar dünya birimi; değerler
    /// mockup'tan (1080p, ortho 12'de 45 px = 1 birim) başlangıç tahmini, gamepad ile ayarlanır.
    /// </summary>
    [CreateAssetMenu(fileName = "AimMarkerSettings", menuName = "Player/Aim Marker Settings")]
    public class AimMarkerSettingsSO : ScriptableObject
    {
        [field: Header("Çizim")]
        [field: SerializeField] public Material RingMaterial { get; private set; }
        [field: SerializeField] public TMP_FontAsset Font { get; private set; }
        [field: SerializeField] public string SortingLayer { get; private set; } = "VFX";
        [field: SerializeField] public int SortingOrder { get; private set; } = 20;
        [field: SerializeField] public Color RingColor { get; private set; } = new Color32(0x23, 0x43, 0xC8, 0xFF);
        [field: SerializeField] public Color InkColor { get; private set; } = new Color32(0x14, 0x0C, 0x1C, 0xFF);
        [field: SerializeField] public Color PaperColor { get; private set; } = new Color32(0xF1, 0xE6, 0xC7, 0xFF);
        [field: SerializeField] public Color SlingColor { get; private set; } = new Color32(0xFC, 0xAE, 0x04, 0xFF);

        [field: Header("Halka")]
        [field: SerializeField] public float Radius { get; private set; } = 1.9f;
        [field: SerializeField] public float DashWidth { get; private set; } = 0.14f;
        [field: SerializeField] public float OutlineWidth { get; private set; } = 0.05f;
        [field: SerializeField] public int DashCount { get; private set; } = 16;
        [field: SerializeField, Range(0f, 1f)] public float DashDuty { get; private set; } = 0.65f;
        [field: Tooltip("Dönüş hızı (rad/sn).")]
        [field: SerializeField] public float SpinSpeed { get; private set; } = 0.6f;

        [field: Header("Etiketler (LT / RT)")]
        [field: SerializeField] public Vector2 TagSize { get; private set; } = new Vector2(0.95f, 0.6f);
        [field: Tooltip("Etiket merkezinin halka merkezinden kayması: yarıçapa eklenen (x, y).")]
        [field: SerializeField] public Vector2 TagOffset { get; private set; } = new Vector2(0.65f, 0.4f);
        [field: SerializeField] public float TagFontSize { get; private set; } = 4.2f;
        [field: SerializeField] public float TagShadow { get; private set; } = 0.08f;
        [field: SerializeField] public float StemWidth { get; private set; } = 0.07f;
        [field: SerializeField, Range(0f, 1f)] public float DimAlpha { get; private set; } = 0.35f;

        [field: Header("Hareket")]
        [field: SerializeField] public float LockScale { get; private set; } = 1.4f;
        [field: SerializeField] public float SpringStiffness { get; private set; } = 340f;
        [field: SerializeField] public float SpringDamping { get; private set; } = 22f;
        [field: Tooltip("Yeni node'a kayarken ölçeğe verilen içe itme.")]
        [field: SerializeField] public float RetargetKick { get; private set; } = 2.2f;
        [field: SerializeField] public float FadeInTime { get; private set; } = 0.08f;
        [field: SerializeField] public float FadeOutTime { get; private set; } = 0.12f;
        [field: SerializeField] public float BreathAmount { get; private set; } = 0.03f;
        [field: SerializeField] public float BreathPeriod { get; private set; } = 1.2f;

        [field: Header("İkinci hedef ve tutunma")]
        [field: SerializeField] public float SecondScale { get; private set; } = 0.78f;
        [field: SerializeField, Range(0f, 1f)] public float SecondAlpha { get; private set; } = 0.85f;
        [field: Tooltip("Tutununca halkanın sıkışıp kaybolduğu ölçek.")]
        [field: SerializeField] public float CollapseScale { get; private set; } = 0.55f;
    }
}
