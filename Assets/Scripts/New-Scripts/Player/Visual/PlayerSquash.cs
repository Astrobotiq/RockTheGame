using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Gövde ve gözlerin ortak üst objesi (Visual/Squash, pivotu ayak hizasında). Yalnızca görsel: çarpışma kutusu,
    /// kollar, ipler ve toz esnemez. Ters yerçekiminde üstteki Visual döndüğü için ayrı aynalama yoktur.
    /// </summary>
    public class PlayerSquash : MonoBehaviour
    {
        [SerializeField] private PlayerSquashSettingsSO settings;

        private PlayerController _player;
        private Vector2 _scale = Vector2.one;

        public PlayerSquashSettingsSO Settings => settings;

        private void Awake() => _player = GetComponentInParent<PlayerController>();

        /// <summary>Ölçeği bir kerede ayarlar; sonra kendiliğinden 1'e döner.</summary>
        public void Squash(Vector2 scale)
        {
            _scale = scale;
            Apply();
        }

        public void ResetScale() => Squash(Vector2.one);

        private void LateUpdate()
        {
            // Hit-stop'ta donar (Celeste Freeze gibi).
            if (_player != null && _player.IsPaused) return;
            _scale = SquashMath.Step(_scale, settings.ReturnRate, Time.deltaTime);
            Apply();
        }

        private void Apply() => transform.localScale = new Vector3(_scale.x, _scale.y, 1f);
    }
}
