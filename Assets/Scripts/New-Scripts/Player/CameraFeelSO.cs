using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// <see cref="CameraRig"/> ayar değerleri (birim ve saniye). Başlangıç değerleri tarayıcı modelinde bulundu,
    /// gamepad'le denenmedi. Ayrıntı: docs/kamera-yenileme-plani.md "Tasarım".
    /// </summary>
    [CreateAssetMenu(fileName = "CameraFeel", menuName = "Player/Camera Feel")]
    public class CameraFeelSO : ScriptableObject
    {
        [Header("Yay (kritik sönümlü)")]
        [Min(0.01f)] public float Tx = 0.4f;
        [Min(0.01f)] public float Ty = 0.28f;

        [Header("Serbest takip")]
        [Tooltip("Hızın süzülme süresi.")]
        [Min(0.01f)] public float VelocityFilterT = 0.5f;
        [Tooltip("Öne bakış = süzülmüş hız × bu.")]
        public float LeadPerSpeed = 0.24f;
        [Tooltip("Öne bakışın eksen başına üst sınırı.")]
        public float LeadCap = 2f;
        [Tooltip("Hedefin etrafındaki serbest pencere (yarı en, yarı boy).")]
        public Vector2 FreeWindow = new Vector2(1.6f, 2.4f);

        [Header("Düşüş")]
        [Tooltip("Bu hızdan hızlı düşerken ek bakış başlar.")]
        public float FallSpeed = 6f;
        public float FallLead = 0.6f;
        public float FallCap = 9f;
        [Min(0.01f)] public float FallT = 0.24f;

        [Header("Node çerçevesi")]
        [Tooltip("Odak node'dan oyuncuya bu oranda kayar (x, y).")]
        public Vector2 NodePlayerBias = new Vector2(0.2f, 0.25f);
        [Tooltip("Odak node'un altına ip boyunun bu kadarı iner.")]
        public float RopeDrop = 0.55f;
        [Min(0.01f)] public float NodeInT = 0.12f;
        [Min(0.01f)] public float NodeOutT = 0.45f;

        [Header("Sapan")]
        [Tooltip("Varış noktasının fırlatış yönünde ötesine bakış (x, y).")]
        public Vector2 AimLead = new Vector2(4f, 2f);
        [Min(0.01f)] public float AimT = 0.34f;

        [Header("Çekim bölgesi")]
        [Min(0.01f)] public float PullT = 0.45f;

        [Header("Sakin mod")]
        [Tooltip("Oyuncu bu pencerede gezerken kamera durur (yarı en, yarı boy).")]
        public Vector2 CalmWindow = new Vector2(6f, 3.5f);

        [Header("Güvenli alan (yarı görüşün oranı)")]
        [Range(0.1f, 1f)] public float SafeLimit = 0.68f;
        [Range(0.1f, 1f)] public float SafeLimitAim = 0.85f;
    }
}
