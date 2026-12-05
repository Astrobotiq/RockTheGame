using System;
using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Dekor saatin sarkacı: bulunduğu objeyi yerel Z ekseninde sinüsle sallar. Dönme noktası objenin kendisidir,
    /// yani sprite'ın pivotu asma halkasının ortasında olmalı. Her saate farklı periyot ve faz verilirse
    /// tik-taklar birbirine uymaz; odadaki saatler birlikte "karmaşık" duyulur.
    /// Sarkacı görünmeyen saat (Mantel, Alarm) ritmi için aynı bileşeni boş bir objede <c>amplitude</c> 0 ile taşır.
    /// </summary>
    public class ClockPendulum : MonoBehaviour
    {
        [Tooltip("Ortadan bir uca açı (derece). 0 = yalnızca ritim, görünür sallanma yok.")]
        [SerializeField, Range(0f, 45f)] private float amplitude = 12f;
        [Tooltip("Bir tam gidiş-dönüş süresi (saniye); tik bunun yarısında bir gelir. Gerçek sarkaçta uzun sarkaç yavaştır.")]
        [SerializeField, Min(0.1f)] private float period = 2f;
        [Tooltip("Başlangıç fazı (0-1). Aynı periyottaki saatleri birbirinden ayırır.")]
        [SerializeField, Range(0f, 1f)] private float phase;

        /// <summary>Sarkaç uca vardığında: +1 sağ (tik), -1 sol (tak). Bir karede birden çok uç atlanırsa bir kez, sonuncunun yönüyle.</summary>
        public event Action<int> Ticked;

        private Quaternion _baseRotation;
        private float _lastTime;
        private float _swellAge = -1f;
        private float _swellRise;
        private float _swellDuration;
        private float _swellMultiplier = 1f;

        /// <summary>O an genliğe uygulanan çarpan (<see cref="Swell"/>); sallanma yokken 1.</summary>
        public float SwingScale { get; private set; } = 1f;

        /// <summary>Genliği bir an büyütür ve sönerek normale döndürür; ritim (tik anları) değişmez.</summary>
        public void Swell(float multiplier, float rise, float duration)
        {
            _swellMultiplier = multiplier;
            _swellRise = rise;
            _swellDuration = duration;
            _swellAge = 0f;
        }

        private void Awake() => _baseRotation = transform.localRotation;

        // Oda uyurken biriken uçlar uyanışta tik sayılmaz.
        private void OnEnable()
        {
            _lastTime = Time.time;
            _swellAge = -1f;
            SwingScale = 1f;
        }

        private void Update()
        {
            float time = Time.time;
            if (_swellAge >= 0f)
            {
                _swellAge += Time.deltaTime;
                SwingScale = ClockPulseMath.SwingBoost(_swellAge, _swellRise, _swellDuration, _swellMultiplier);
                if (_swellAge >= _swellDuration) _swellAge = -1f;
            }

            float angle = amplitude * SwingScale * Mathf.Sin(2f * Mathf.PI * (time / period + phase));
            transform.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, angle);

            int ticks = ClockPendulumMath.CountTicks(_lastTime, time, period, phase, out int direction);
            _lastTime = time;
            if (ticks > 0) Ticked?.Invoke(direction);
        }
    }
}
