using New_Scripts.LevelChange;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Güneşin seviyeye değen ışığı: güneşte sıcak bir nokta ışığı ve hafif bir genel ton. Yalnız oyuncu
    /// güneşin odasındayken açılır; kapalıyken sahnede ışık kalmaz, diğer odalar eskisi gibi çizilir.
    /// </summary>
    [RequireComponent(typeof(ClockworkMachine), typeof(RoomSunTimer))]
    public class RoomSunLight : MonoBehaviour
    {
        [SerializeField] private Light2D sunLight;
        [Tooltip("Global ışık. Güneş yokken beyaz ve 1 olduğu için görüntüyü değiştirmez.")]
        [SerializeField] private Light2D ambientLight;
        [Tooltip("Genel tonun gökyüzüne ne kadar uyduğu: 0 hiç kararmaz, 1 gökyüzü kadar kararır")]
        [SerializeField, Range(0f, 1f)] private float dimAmount = 0.3f;
        [SerializeField, Min(0f)] private float sunIntensity = 0.45f;
        [Tooltip("Güneş ışığının erimi, maket pikseli (prefab ölçeğiyle büyür)")]
        [SerializeField, Min(1f)] private float sunRadiusPx = 720f;
        [Tooltip("Odaya girip çıkarken açılma/kapanma süresi")]
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.5f;

        // Sahnede aynı anda tek global ışık olabilir; iki güneşli oda komşuysa sonradan girilen alır.
        private static RoomSunLight _owner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _owner = null;

        private ClockworkMachine _machine;
        private RoomSunTimer _timer;
        private float _weight;

        private void Awake()
        {
            _machine = GetComponent<ClockworkMachine>();
            _timer = GetComponent<RoomSunTimer>();
        }

        private void OnEnable() => TurnOff();

        private void OnDisable() => TurnOff();

        // Makine güneşi Update'te yerine koyar.
        private void LateUpdate()
        {
            if (sunLight == null || ambientLight == null) return;

            Room room = _timer.Room;
            bool wanted = room != null && room.IsCurrent;
            if (wanted && _owner != this)
            {
                // Güneşli odadan güneşli odaya geçerken ışık sönüp yeniden yanmasın: ağırlık devralınır.
                if (_owner != null)
                {
                    _weight = _owner._weight;
                    _owner.TurnOff();
                }
                _owner = this;
            }

            _weight = Mathf.MoveTowards(_weight, wanted ? 1f : 0f, Time.deltaTime / fadeSeconds);
            if (_weight <= 0f)
            {
                TurnOff();
                return;
            }

            ambientLight.color = Color.Lerp(Color.white, _machine.SkyTint, dimAmount * _weight);
            // Ufkun altına indikçe söner.
            sunLight.intensity = sunIntensity * _weight * Mathf.Clamp01(1f + _machine.SunHeight * 3f);
            sunLight.pointLightOuterRadius = sunRadiusPx * ClockworkMath.UnitsPerPixel * Mathf.Abs(transform.lossyScale.x);
            sunLight.pointLightInnerRadius = sunLight.pointLightOuterRadius * 0.1f;
            ambientLight.enabled = true;
            sunLight.enabled = true;
        }

        private void TurnOff()
        {
            _weight = 0f;
            if (sunLight != null) sunLight.enabled = false;
            if (ambientLight != null) ambientLight.enabled = false;
            if (_owner == this) _owner = null;
        }
    }
}
