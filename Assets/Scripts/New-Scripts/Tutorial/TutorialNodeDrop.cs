using System;
using New_Scripts.Collectible;
using New_Scripts.UI.Theme;
using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Tutorial düğümünün (oda 10 N3) başta gizli durup ekranın üstünden inmesi. Düğüm sahnede durduğu yerde "dinlenme konumu"dur:
    /// <see cref="Hide"/> onu görünmez ve kancalanamaz yapar, <see cref="Drop"/> dinlenme konumunun <c>NodeDropHeight</c> üstünden
    /// <see cref="UiSpring"/> ile (unscaled: zaman durmuşken de çalışır) indirir, hafifçe aşıp oturur. İnerken collider kapalıdır;
    /// oturunca açılır, halka efekti ve kısa titreşim çıkar, <see cref="Settled"/> olayı gelir.
    /// </summary>
    public class TutorialNodeDrop : MonoBehaviour
    {
        // ζ ≈ 0.7: ~%5 aşım, "düşer, hafif aşar, oturur".
        private const float DampingRatio = 0.7f;

        [SerializeField] private SlingshotTutorialSettingsSO settings;
        [Tooltip("Halka efektinin malzemesi ve boyu (peri efekti ile aynı).")]
        [SerializeField] private FairySettingsSO fxSettings;
        [Tooltip("Oturma titreşimi (nodeLand). Boşsa titreşim yok.")]
        [SerializeField] private FairyVibrationSettingsSO vibrationSettings;

        private Collider2D _collider;
        private Renderer[] _renderers;
        private Vector3 _restPosition;
        private UiSpring _spring;
        private bool _dropping;
        private bool _landed;
        private float _elapsed;

        public bool IsSettled { get; private set; }
        public bool IsHidden { get; private set; }
        /// <summary>Oturduğu yer (sahnedeki konumu).</summary>
        public Vector3 RestPosition => _restPosition;

        /// <summary>Yerine oturdu (collider açık).</summary>
        public event Action Settled;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _restPosition = transform.position;
        }

        /// <summary>Dinlenme konumunda gizler; kancalanamaz.</summary>
        public void Hide()
        {
            _dropping = false;
            _landed = false;
            IsSettled = false;
            IsHidden = true;
            transform.position = _restPosition;
            SetVisible(false);
            if (_collider != null) _collider.enabled = false;
        }

        /// <summary>Dinlenme konumunun üstünden indirmeye başlar.</summary>
        public void Drop()
        {
            if (_dropping || IsSettled) return;
            float height = settings != null ? settings.NodeDropHeight : 16f;
            float duration = settings != null ? settings.NodeDropDuration : 0.7f;
            // Yerleşme süresi ≈ 4 / (ζ ω).
            float omega = 4f / (DampingRatio * Mathf.Max(0.05f, duration));
            _spring = new UiSpring(omega * omega, 2f * DampingRatio * omega) { Value = height, Target = 0f };
            _elapsed = 0f;
            _landed = false;
            _dropping = true;
            IsHidden = false;
            if (_collider != null) _collider.enabled = false;
            ApplyOffset();
            SetVisible(true);
        }

        /// <summary>Gizlemeden göstererek hemen oturmuş yapar (çok oyunculu: oda herkes için aynı).</summary>
        public void ShowSettled()
        {
            _dropping = false;
            IsHidden = false;
            IsSettled = true;
            transform.position = _restPosition;
            SetVisible(true);
            if (_collider != null) _collider.enabled = true;
        }

        private void Update()
        {
            if (!_dropping) return;

            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            _spring.Step(dt);
            ApplyOffset();

            // İlk temas: dinlenme konumunu geçtiği an.
            if (!_landed && _spring.Value <= 0f)
            {
                _landed = true;
                OnLand();
            }

            float duration = settings != null ? settings.NodeDropDuration : 0.7f;
            bool atRest = _landed && Mathf.Abs(_spring.Value) < 0.03f && Mathf.Abs(_spring.Velocity) < 0.3f;
            if (atRest || _elapsed > duration * 2f) Settle();
        }

        private void ApplyOffset()
        {
            transform.position = _restPosition + Vector3.up * _spring.Value;
        }

        private void OnLand()
        {
            if (fxSettings != null && fxSettings.FxRing != null)
                FairyFx.Instance.Ring(fxSettings.FxRing, _restPosition, 0.3f, 2.4f, FairyColors.Cream, unscaled: true);
            if (vibrationSettings != null) FairyVibrationSettingsSO.Play(vibrationSettings.nodeLand);
        }

        private void Settle()
        {
            _dropping = false;
            IsSettled = true;
            transform.position = _restPosition;
            if (_collider != null) _collider.enabled = true;
            Settled?.Invoke();
        }

        private void SetVisible(bool visible)
        {
            foreach (Renderer r in _renderers)
                if (r != null) r.enabled = visible;
        }
    }
}
