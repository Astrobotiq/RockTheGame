using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Zıplama anını yalnız pozdan bulur (hayalet; ağ mesajında zıplama alanı yok): yerçekimine karşı hız
    /// zıplama hızına sıçradıysa. Yükselirken duvardan duvara zıplamada hız değişmez, yatay yön bir anda döner.
    /// </summary>
    public struct JumpPoseDetector
    {
        private bool _armed;
        private int _moveX;
        private float _speed;
        private Vector2 _position;
        private bool _hasSample;

        /// <param name="upSpeed">Yerçekimine karşı dikey hız.</param>
        /// <param name="blocked">Dash ya da sallanma: yukarı hız zıplamadan gelmez.</param>
        public bool Step(Vector2 position, float speed, float upSpeed, bool blocked, float jumpSpeed)
        {
            if (jumpSpeed <= 0f) return false;

            float dx = position.x - _position.x;
            int moveX = _hasSample && Mathf.Abs(dx) > 0.01f ? (dx > 0f ? 1 : -1) : 0;
            bool kicked = moveX != 0 && _moveX != 0 && moveX != _moveX
                && speed > jumpSpeed * 0.4f && _speed > jumpSpeed * 0.4f;
            _position = position;
            _hasSample = true;
            _speed = speed;
            if (moveX != 0) _moveX = moveX;

            if (blocked)
            {
                _armed = false;
                return false;
            }
            if (upSpeed <= jumpSpeed * 0.35f)
            {
                _armed = true;
                return false;
            }
            // Üst sınır: launch pad gibi daha hızlı fırlatışlar zıplama değil.
            bool atJumpSpeed = upSpeed >= jumpSpeed * 0.75f && upSpeed <= jumpSpeed * 1.2f;
            if (!atJumpSpeed || !(_armed || (kicked && upSpeed >= jumpSpeed * 0.9f))) return false;
            _armed = false;
            return true;
        }
    }
}
