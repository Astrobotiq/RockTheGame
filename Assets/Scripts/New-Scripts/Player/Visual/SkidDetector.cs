namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Dönüş kayması (BA5): yerde hızlı koşarken stick ters yöne basılınca, dönüş başına bir kez. Yalnız görünüm.
    /// Yeni yönde koşu hızına varınca ya da klip bitince biter.
    /// </summary>
    public struct SkidDetector
    {
        /// <summary>Kaymanın başlaması için eski yöndeki hızın MaxRun'a oranı.</summary>
        public const float MinSpeedRatio = 0.5f;
        /// <summary>
        /// Yeni yöndeki hız MaxRun'ın bu oranına varınca koşuya dönülür. 0 = hız işaret değiştirir değiştirmez
        /// (RunAccel ile yaklaşık 0,09 sn: 5 karenin yalnız 2'si görünür).
        /// </summary>
        public const float DoneSpeedRatio = 0.99f;
        /// <summary>Klibin süresi (5 kare, 20 fps). Bir sonraki kayma da en erken bu kadar sonra.</summary>
        public const float Seconds = 0.25f;

        private int _direction;
        private float _elapsed;
        private float _cooldown;

        public bool Active => _direction != 0;

        /// <param name="canSkid">Yerde, çömelik değil, başka bir hareket yok.</param>
        /// <param name="stickDirection">Stick'in yatay yönü: -1, 0, +1.</param>
        /// <param name="velocityX">Zemine göre yatay hız (platform taşıması hariç).</param>
        public bool Step(bool canSkid, int stickDirection, float velocityX, float maxRun, float deltaTime)
        {
            _cooldown -= deltaTime;
            if (Active)
            {
                _elapsed += deltaTime;
                if (!canSkid || stickDirection != _direction || _elapsed >= Seconds
                    || velocityX * _direction > 0f && velocityX * _direction >= maxRun * DoneSpeedRatio)
                    _direction = 0;
            }
            else if (canSkid && _cooldown <= 0f && stickDirection != 0 && velocityX * stickDirection <= -maxRun * MinSpeedRatio)
            {
                _direction = stickDirection;
                _elapsed = 0f;
                _cooldown = Seconds;
            }
            return Active;
        }
    }
}
