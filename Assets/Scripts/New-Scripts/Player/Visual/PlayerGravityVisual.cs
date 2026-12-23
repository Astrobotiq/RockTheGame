using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Görsel kök (gövde, gözler, toz efektleri): yerçekimi dönünce Z'de 0↔180° takla atar. Fizik anında döner,
    /// Rigidbody'li obje döndürülmez. 180° X'i de aynaladığı için bakış yönü PlayerAnimationController'da telafi edilir.
    /// </summary>
    // Animator ve göz kodundan önce güncellenir; taklanın bittiği karede ikisi de aynı IsFlipping'i görür.
    [DefaultExecutionOrder(-50)]
    public class PlayerGravityVisual : MonoBehaviour
    {
        private PlayerController _player;
        private float _angle;
        private float _target;
        private int _direction = 1;
        private float _facingX = 1f;
        // Görselin gösterdiği yön işareti (_target'ın işareti) ve gerçek yönün son değişimden beri sabit kaldığı süre.
        private int _shownSign = 1;
        private float _stableTime;

        /// <summary>Takla sürüyor: arkadan görünüm sprite'ı gösterilir, gözler gizlenir.</summary>
        public bool IsFlipping => _angle != _target;

        /// <summary>Görselin gösterdiği yerçekimi işareti; sabitlik süresi dolana dek oyuncununkinden farklı olabilir.</summary>
        public int ShownSign => _shownSign;

        private void Awake()
        {
            _player = GetComponentInParent<PlayerController>();
            _player.GravityChanged += OnGravityChanged;
        }

        private void OnDestroy()
        {
            if (_player != null) _player.GravityChanged -= OnGravityChanged;
        }

        // Yeniden doğuşta (obje yeniden açılınca) yarım takla kalmaz.
        private void OnEnable()
        {
            _shownSign = _player.GravitySign;
            _stableTime = 0f;
            _target = _angle = TargetAngle(_shownSign);
            Apply();
        }

        private void Update()
        {
            // Yeni yön yeterince sabit kalmadan takla başlamaz: sınırda 2 adımda bir dönen yön taklaya çevrilmez.
            int sign = _player.GravitySign;
            if (sign != _shownSign)
            {
                _stableTime += Time.deltaTime;
                if (GravityFlipVisualMath.ShouldStartFlip(sign, _shownSign, _stableTime,
                        _player.Stats.GravityFlipSettleTime))
                    StartFlip(sign);
            }

            if (_angle == _target) return;
            _angle = GravityFlipVisualMath.Step(_angle, _target, _direction, Time.deltaTime,
                _player.Stats.GravityFlipVisualDuration);
            Apply();
        }

        // Bakış yönü olaydan önceki kareden okunur: olay anında flipX telafisi henüz uygulanmamış olabilir.
        private void LateUpdate() => _facingX = _player.FacingDirection.x;

        // Fizik anında döner; görsel yalnızca sayacı sıfırlar, takla Update'te sabitlik süresi dolunca başlar.
        private void OnGravityChanged(int sign) => _stableTime = 0f;

        private void StartFlip(int sign)
        {
            _shownSign = sign;
            bool atRest = _angle == _target;
            float velocityX = _player.Velocity.x;
            float move = Mathf.Abs(velocityX) > 0.1f ? velocityX : _facingX;

            _direction = GravityFlipVisualMath.ChooseDirection(atRest, move < 0f ? -1 : 1, _direction);
            _target = TargetAngle(sign);
        }

        private static float TargetAngle(int sign) => sign < 0 ? 180f : 0f;

        private void Apply() => transform.localRotation = Quaternion.Euler(0f, 0f, _angle);
    }
}
