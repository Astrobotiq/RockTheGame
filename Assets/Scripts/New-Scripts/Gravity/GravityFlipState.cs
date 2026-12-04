using UnityEngine;

namespace New_Scripts.Gravity
{
    /// <summary>
    /// Bölge ve node görsellerinin ortak yön/çevrilme durumu: bir <see cref="GravityZone"/>'u dinler, shader'ın beklediği
    /// <c>_Direction</c>, <c>_PrevDirection</c> ve <c>_FlipTime</c> değerlerini tutar. Çevrilme animasyonu yalnızca node
    /// çevirince (<see cref="GravityZone.Flipped"/>) başlar; ölüm sıfırlaması (yalnız <see cref="GravityZone.DirectionChanged"/>)
    /// doğrudan yeni hâle geçer.
    /// </summary>
    internal sealed class GravityFlipState
    {
        /// <summary>Çevrilme hiç olmadı: shader'da <c>_Time.y - _FlipTime</c> çok büyük olur, animasyon bitmiş sayılır.</summary>
        public const float NoFlip = -1000f;

        private GravityZone _zone;
        private float _oldDirection = 1f;

        public float Direction { get; private set; } = 1f;
        public float PrevDirection { get; private set; } = 1f;
        public float FlipTime { get; private set; } = NoFlip;

        /// <summary>Üç değerden biri değişti; görsel property'lerini yeniden yazmalı.</summary>
        public event System.Action Changed;

        /// <summary>
        /// Shader'daki <c>_Time.y</c> ile aynı saat. <c>_Time.y</c> sahne yüklemede sıfırlanmaz (bkz. docs/systems/hazards.md),
        /// bu yüzden <c>Time.timeSinceLevelLoad</c> değil <c>Time.time</c>.
        /// </summary>
        public static float Now => Time.time;

        public void Bind(GravityZone zone)
        {
            Unbind();
            _zone = zone;
            if (_zone == null) return;

            // Oda uyanınca bölgenin o anki yönüyle, animasyonsuz başlar.
            Direction = PrevDirection = _oldDirection = _zone.Current.ToSign();
            FlipTime = NoFlip;
            _zone.DirectionChanged += OnDirectionChanged;
            _zone.Flipped += OnFlipped;
        }

        public void Unbind()
        {
            if (_zone == null) return;
            _zone.DirectionChanged -= OnDirectionChanged;
            _zone.Flipped -= OnFlipped;
            _zone = null;
        }

        // DirectionChanged her zaman Flipped'ten önce, aynı çağrıda gelir: önce sıfırlama gibi uygula, Flipped gelirse animasyon ekle.
        private void OnDirectionChanged(GravityZone zone)
        {
            _oldDirection = Direction;
            Direction = PrevDirection = zone.Current.ToSign();
            FlipTime = NoFlip;
            Changed?.Invoke();
        }

        private void OnFlipped(GravityZone zone)
        {
            PrevDirection = _oldDirection;
            FlipTime = Now;
            Changed?.Invoke();
        }
    }
}
