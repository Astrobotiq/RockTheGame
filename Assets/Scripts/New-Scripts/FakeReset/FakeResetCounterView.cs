using New_Scripts.UI.Theme;
using TMPro;
using UnityEngine;

namespace New_Scripts.FakeReset
{
    /// <summary>
    /// Sayaç odasının arka planındaki kocaman rakam (dünya uzayında TextMeshPro). Sayı değişince rakam yayla
    /// büyüyüp yerleşir ve kısa süre kâğıt rengine parlar (docs/systems/ui-motion.md: statik değil). Yay unscaled
    /// zamanda çalışır, ölümün hit-stop'u vuruşu yutmaz. Başlangıç değerleri öneri: gamepad ile ayarlanır.
    /// </summary>
    [AddComponentMenu("RockTheGame/Fake Reset/Fake Reset Counter View")]
    [RequireComponent(typeof(TextMeshPro))]
    public class FakeResetCounterView : MonoBehaviour
    {
        [SerializeField] private FakeResetStateSO state;
        [Header("Vuruş")]
        [Tooltip("Sayı değişince yaya verilen hız (ölçek/sn).")]
        [SerializeField] private float punchVelocity = 14f;
        [SerializeField] private float springStiffness = 220f;
        [SerializeField] private float springDamping = 9f;
        [Tooltip("Parlama rengi geri kobalta dönerken geçen süre (sn).")]
        [SerializeField] private float flashSeconds = 0.45f;
        [Header("Renk")]
        [SerializeField] private Color baseColor = new Color(0x23 / 255f, 0x43 / 255f, 0xc8 / 255f, 1f);
        [SerializeField] private Color flashColor = new Color(0.96f, 0.94f, 0.88f, 1f);

        private TextMeshPro _text;
        private UiSpring _spring;
        private string _shown;
        private float _flash;
        private Vector3 _baseScale;

        private void Awake()
        {
            _text = GetComponent<TextMeshPro>();
            _baseScale = transform.localScale;
            _spring = new UiSpring(springStiffness, springDamping);
        }

        private void OnEnable()
        {
            if (state != null) state.OnChanged += Refresh;
            Refresh();
            _flash = 0f;
            _spring.Velocity = 0f;
        }

        private void OnDisable()
        {
            if (state != null) state.OnChanged -= Refresh;
        }

        private void Refresh()
        {
            if (state == null || _text == null) return;
            string next = FakeResetCounterText.Format(state.Remaining, state.Phase);
            bool changed = _shown != null && next != _shown;
            _shown = next;
            _text.text = next;
            if (!changed) return;

            _spring.Kick(punchVelocity);
            _flash = 1f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _spring.Step(dt);
            _flash = Mathf.Max(0f, _flash - dt / Mathf.Max(0.01f, flashSeconds));
            transform.localScale = _baseScale * (1f + _spring.Value);
            if (_text != null) _text.color = Color.Lerp(baseColor, flashColor, _flash);
        }
    }
}
