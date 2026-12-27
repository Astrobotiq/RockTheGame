using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>Gövde esnemesi ölçekleri (en, boy). Başlangıç değerleri Celeste'inkiler; his ayarı buradan.</summary>
    [CreateAssetMenu(fileName = "PlayerSquashSettings", menuName = "Player/Squash Settings")]
    public class PlayerSquashSettingsSO : ScriptableObject
    {
        [Tooltip("Ölçeğin 1'e dönüş hızı (1/sn). Celeste 1.75: 0.6 → 1 ≈ 0.23 sn.")]
        public float ReturnRate = 1.75f;

        [Header("Havaya giriş")]
        [Tooltip("Zıplama, super/hyper, duvar ve tırmanma zıplaması, wallbounce.")]
        public Vector2 Jump = new Vector2(0.6f, 1.4f);
        [Tooltip("Seri zıplamada Jump yerine: çömelme ve uzama sprite'ta çizili, tam esneme gövdeyi iplik gibi yapıyor.")]
        public Vector2 SeriesJump = new Vector2(0.85f, 1.15f);
        [Tooltip("Climb hop. 1, 1 = esneme yok (Celeste).")]
        public Vector2 ClimbHop = Vector2.one;
        [Tooltip("Dikey launch pad (Celeste güçlü yay).")]
        public Vector2 LaunchPadVertical = new Vector2(0.5f, 1.5f);
        [Tooltip("Yana fırlatan launch pad (Celeste yandan yay).")]
        public Vector2 LaunchPadSide = new Vector2(1.5f, 0.5f);
        [Tooltip("Dash'li launch pad'de temas ve donma sırasında; donma bitince yukarıdaki pad ölçeği.")]
        public Vector2 DashLaunchContact = new Vector2(1.4f, 0.6f);

        [Header("Çömelme (KH6)")]
        [Tooltip("Çömelme ve kalkış anlık esnemesi. Sprite bunları çizdiği için 1, 1 (yoksa iki kez ezilir).")]
        public Vector2 DuckEnter = Vector2.one;
        public Vector2 DuckExit = Vector2.one;
        [Tooltip("Çömelik kaldıkça gövdenin taban ölçeği; esneme bunun üstüne çarpılır. Çömelik poz sprite'ta çizili olduğu için 1, 1.")]
        public Vector2 DuckPose = Vector2.one;

        [Header("Kanca bırakışı (salınım, spiral, sapan; Celeste'te yok)")]
        public Vector2 ReleaseUp = new Vector2(0.6f, 1.4f);
        public Vector2 ReleaseSide = new Vector2(1.4f, 0.6f);
        [Tooltip("Bu hızın (b/sn) altındaki bırakışta esneme yok. Başlangıç: MaxRun.")]
        public float ReleaseMinSpeed = CelesteReference.ToUnits(CelesteReference.MaxRun, CelesteReference.DefaultScale);

        [Header("Sapan eğilmesi (BA4)")]
        [Tooltip("Uçuşta gövdenin yataydan en çok dönüşü (derece).")]
        public float SlingLeanMaxDegrees = 35f;
        [Tooltip("Serbest kalınca en büyük açıdan dikleşme süresi (sn).")]
        public float SlingLeanReturnSeconds = 0.1f;
        [Tooltip("Dönme merkezi: gövdenin ortası, görsel kökün yerelinde.")]
        public Vector2 SlingLeanPivot = new Vector2(-0.03f, 0.47f);
        [Tooltip("En büyük eğimde kol omuzlarının gövde eksenine çekilme payı (0 = yalnız döner).")]
        [Range(0f, 1f)] public float SlingLeanShoulderPull = 0.5f;

        [Header("Düşüş ve iniş")]
        [Tooltip("FastMaxFall hızında inişin ölçeği; yavaş inişte 1'e yaklaşır.")]
        public Vector2 Land = new Vector2(1.6f, 0.4f);
        [Tooltip("Hızlı düşüşte FastMaxFall'daki ölçek.")]
        public Vector2 FastFall = new Vector2(0.5f, 1.5f);

        /// <summary>Havaya girişin ölçeği; o girişte esneme yoksa false. <paramref name="velocity"/> dünya uzayında.</summary>
        public bool TryGetEntryScale(AirEntryKind kind, Vector2 velocity, int gravitySign, out Vector2 scale)
        {
            float up = velocity.y * gravitySign;
            bool sideways = Mathf.Abs(velocity.x) >= Mathf.Abs(up);
            scale = Vector2.one;

            switch (kind)
            {
                case AirEntryKind.Jump:
                case AirEntryKind.WallJump:
                case AirEntryKind.ClimbJump:
                case AirEntryKind.Hyper:
                case AirEntryKind.Wallbounce:
                    scale = Jump;
                    break;
                case AirEntryKind.ClimbHop:
                    scale = ClimbHop;
                    break;
                case AirEntryKind.LaunchPad:
                    scale = sideways ? LaunchPadSide : LaunchPadVertical;
                    break;
                case AirEntryKind.SwingRelease:
                case AirEntryKind.SpiralRelease:
                case AirEntryKind.SlingshotLaunch:
                    if (velocity.magnitude < ReleaseMinSpeed) return false;
                    if (sideways) scale = ReleaseSide;
                    else if (up > 0f) scale = ReleaseUp;
                    break;
            }

            return scale != Vector2.one;
        }
    }
}
