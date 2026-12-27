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
        private Vector2 _pose = Vector2.one;
        // Donma bitince uygulanacak ölçek (dash'li pad: temasta ezilme, fırlatmada uzama).
        private Vector2? _release;

        public PlayerSquashSettingsSO Settings => settings;

        private void Awake() => _player = GetComponentInParent<PlayerController>();

        /// <summary>Ölçeği bir kerede ayarlar; sonra kendiliğinden 1'e döner.</summary>
        public void Squash(Vector2 scale)
        {
            _release = null;
            _scale = scale;
            Apply();
        }

        /// <summary>Hemen <paramref name="contact"/> ölçeği; donma (hit-stop) bitince <paramref name="release"/>.</summary>
        public void Squash(Vector2 contact, Vector2 release)
        {
            Squash(contact);
            _release = release;
        }

        /// <summary>Kalıcı taban ölçek (çömelik duruş); esneme bunun üstüne çarpılır.</summary>
        public void SetPose(Vector2 pose)
        {
            _pose = pose;
            Apply();
        }

        public void ResetScale() => Squash(Vector2.one);

        private void LateUpdate()
        {
            // Hit-stop'ta donar (Celeste Freeze gibi).
            if (_player != null && _player.IsPaused) return;
            if (_release is { } release)
            {
                Squash(release);
                return;
            }
            _scale = SquashMath.Step(_scale, settings.ReturnRate, Time.deltaTime);
            Apply();
        }

        private void Apply() => transform.localScale = new Vector3(_pose.x * _scale.x, _pose.y * _scale.y, 1f);
    }
}
