using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Uzayan kolların görsel ayarları. His kullanıcının kararıdır, gamepad ile denenip ayarlanır.
    /// </summary>
    [CreateAssetMenu(fileName = "ArmVisualSettings", menuName = "Player/Arm Visual Settings")]
    public class ArmVisualSettingsSO : ScriptableObject
    {
        [field: SerializeField] public float IdleReach { get; private set; } = 1f;
        /// <summary>Nişan yokken kolun gövdeden yana açılma payı; kollar gövdenin içinde bacak gibi durmasın.</summary>
        [field: SerializeField] public float IdleSpread { get; private set; } = 0.7f;
        /// <summary>Yerdeyken elin zeminden yüksekliği (el yerde sürünür).</summary>
        [field: SerializeField] public float GroundHandHeight { get; private set; } = 0.2f;
        /// <summary>Yerde koşarken elin hızın tersine geride kalma katsayısı (dünya birimi / hız).</summary>
        [field: SerializeField] public float GroundTrail { get; private set; } = 0.18f;
        /// <summary>Nişan yokken elin omuzdan en fazla ne kadar aşağı sarkacağı.</summary>
        [field: SerializeField] public float IdleDrop { get; private set; } = 0.3f;
        [field: Tooltip("Assisted modda boştaki elin hedefe doğru çekilme oranı (0 = kol ipucu yok, 1 = tam hedefe).")]
        [field: SerializeField, Range(0f, 1f)] public float AutoAimHintAmount { get; private set; } = 0.3f;
        [Header("Duvar")]
        /// <summary>Duvarda elin gövde merkezinden duvara doğru yatay uzaklığı.</summary>
        [field: SerializeField] public float WallHandX { get; private set; } = 0.6f;
        /// <summary>Tırmanırken elin gövdeye göre en alçak ve en yüksek noktası.</summary>
        [field: SerializeField] public float WallHandLow { get; private set; } = -0.4f;
        [field: SerializeField] public float WallHandHigh { get; private set; } = 1.1f;
        /// <summary>Duvarda kayarken (tırmanmıyorken) elin gövdeye göre yüksekliği.</summary>
        [field: SerializeField] public float WallSlideHandY { get; private set; } = 0.5f;
        [Header("Animasyon pozu")]
        [field: SerializeField] public ArmClipPosesSO ClipPoses { get; private set; }
        /// <summary>El bulunduğu yerden kare pozuna bu sürede gider, sonra kareye kilitlenir.</summary>
        [field: SerializeField] public float ClipBlendSeconds { get; private set; } = 0.08f;
        [Header("Genel")]
        [field: SerializeField] public float IdleBow { get; private set; } = 0.25f;
        [field: SerializeField] public float HandStiffness { get; private set; } = 220f;
        [field: SerializeField] public float HandDamping { get; private set; } = 12f;
        [field: SerializeField] public float BowStiffness { get; private set; } = 90f;
        [field: SerializeField] public float BowDamping { get; private set; } = 6f;
        [field: SerializeField] public float DroopTrail { get; private set; } = 0.04f;
        [field: SerializeField] public float ExtendDuration { get; private set; } = 0.1f;
        [field: SerializeField] public float ShoulderWidth { get; private set; } = 0.2f;
        [field: SerializeField] public float HandWidth { get; private set; } = 0.34f;
        [field: SerializeField] public int Resolution { get; private set; } = 20;
        [field: SerializeField] public Color ArmColor { get; private set; } = new Color32(0xFF, 0x67, 0x36, 0xFF);
        [field: SerializeField] public Color OutlineColor { get; private set; } = new Color32(0x2B, 0x14, 0x10, 0xFF);
        /// <summary>Dış çizginin kolun toplam genişliğine eklediği pay (dünya birimi, 2 piksel ≈ 0.083).</summary>
        [field: SerializeField] public float OutlineExtra { get; private set; } = 0.083f;

        [Header("Gerilim (tutunan kol)")]
        /// <summary>İpteki yük g'nin bu katına varınca kol dümdüz.</summary>
        [field: SerializeField] public float TensionReference { get; private set; } = 2.5f;
        [field: SerializeField] public float SagPerLength { get; private set; } = 0.13f;
        [field: SerializeField] public float SagMax { get; private set; } = 0.95f;
        [field: SerializeField] public float SagStiffness { get; private set; } = 180f;
        [field: SerializeField] public float SagDamping { get; private set; } = 9f;

        [Header("Sürüklenme yayı")]
        [field: SerializeField] public float BowPerSpeed { get; private set; } = 0.05f;
        [field: SerializeField] public float BowMax { get; private set; } = 0.6f;
        /// <summary>Bundan uzun kolda yay boyla ters orantılı küçülür.</summary>
        [field: SerializeField] public float BowRefLength { get; private set; } = 4f;
        [field: SerializeField] public float DragBowStiffness { get; private set; } = 120f;
        [field: SerializeField] public float DragBowDamping { get; private set; } = 9f;

        [Header("Gevşek kol (çift kanca)")]
        [field: SerializeField] public float SlackSag { get; private set; } = 0.55f;
        [field: SerializeField] public float SlackLoosePerLength { get; private set; } = 0.05f;
        /// <summary>Gevşek kol sarkmasının sert tavanı.</summary>
        [field: SerializeField] public float SlackSagMax { get; private set; } = 1.8f;
        /// <summary>Gevşeklik bunu aşıp <see cref="SnapFireSlack"/> altına inince "gerildi" sayılır.</summary>
        [field: SerializeField] public float SnapArmSlack { get; private set; } = 0.15f;
        [field: SerializeField] public float SnapFireSlack { get; private set; } = 0.02f;

        [Header("Olaylar")]
        [field: SerializeField] public float GrabWhipAmplitude { get; private set; } = 0.38f;
        [field: SerializeField] public float ReleaseWhipAmplitude { get; private set; } = 0.3f;
        [field: SerializeField] public float SnapWhipAmplitude { get; private set; } = 0.26f;
        [field: SerializeField] public float WhipDecay { get; private set; } = 0.13f;
        /// <summary>Dalga tepesinin kolu boydan boya geçme süresi.</summary>
        [field: SerializeField] public float WhipTravel { get; private set; } = 0.22f;
        [field: SerializeField] public float WaveLife { get; private set; } = 0.35f;
        [field: SerializeField] public float WhipCycles { get; private set; } = 3f;
        [field: SerializeField] public float WhipWidth { get; private set; } = 0.22f;
        [field: SerializeField] public float BulgeAmount { get; private set; } = 0.24f;
        [field: SerializeField] public float BulgeTravel { get; private set; } = 0.16f;
        [field: SerializeField] public float BulgeLength { get; private set; } = 0.09f;
        /// <summary>Ters dönen spiral çevrilince omuzdan ele giden kamçının genliği.</summary>
        [field: SerializeField] public float ReverseWhipAmplitude { get; private set; } = 0.3f;
        /// <summary>Tam tur node tetiklenince elden omuza akan yumrunun genişliğe eklediği pay.</summary>
        [field: SerializeField] public float RotationRewardBulge { get; private set; } = 0.24f;

        [Header("Halftone yük")]
        /// <summary>Oyuncu kolunun ana çizgi materyali (Custom/ArmHalftone); süpürme izi de bunu kullanır.</summary>
        [field: SerializeField] public Material LineMaterial { get; private set; }
        [field: SerializeField] public Color DotColor { get; private set; } = new Color32(0xC8, 0x40, 0x1A, 0xFF);
        /// <summary>Nokta aralığı (dünya birimi). CRT'de okunması için en az 0.25 (≈ 3.75 piksel).</summary>
        [field: SerializeField] public float DotSpacing { get; private set; } = 0.28f;
        [field: SerializeField] public float DotMaxRadius { get; private set; } = 0.11f;
        /// <summary>Nokta boyu = clamp01(yük × bu − omza uzaklık × DotShoulderFalloff + DotBase).</summary>
        [field: SerializeField] public float DotTensionGain { get; private set; } = 1.5f;
        [field: SerializeField] public float DotShoulderFalloff { get; private set; } = 1.1f;
        [field: SerializeField] public float DotBase { get; private set; } = 0.15f;

        [Header("Süpürme izi")]
        /// <summary>İzin kapsadığı süre (sn).</summary>
        [field: SerializeField] public float SmearDuration { get; private set; } = 0.16f;
        [field: SerializeField] public float SmearAlpha { get; private set; } = 0.32f;
        /// <summary>Anchor çevresindeki açısal hız (rad/sn): altında iz yok, SmearFullAngularSpeed'de tam.</summary>
        [field: SerializeField] public float SmearMinAngularSpeed { get; private set; } = 0.9f;
        [field: SerializeField] public float SmearFullAngularSpeed { get; private set; } = 2.1f;

        [Header("El")]
        [field: SerializeField] public Sprite OpenHand { get; private set; }
        /// <summary>Açık elin avuç içi: el yukarı bakarken gösterilir (OpenHand elin dışıdır).</summary>
        [field: SerializeField] public Sprite OpenHandPalm { get; private set; }
        [field: SerializeField] public Sprite ClosedHand { get; private set; }
        /// <summary>Duvara tutunan el: parmaklar yandan duvara kıvrılır (tırmanırken tutma anı).</summary>
        [field: SerializeField] public Sprite WallGripHand { get; private set; }
        /// <summary>Tutunma anında elin büyüyüp yerine oturması (yay itişi).</summary>
        [field: SerializeField] public float GrabPunch { get; private set; } = 7f;
        [field: SerializeField] public float PunchStiffness { get; private set; } = 300f;
        [field: SerializeField] public float PunchDamping { get; private set; } = 14f;
    }
}
