using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Tutorial'ların <c>Time.timeScale</c>/<c>fixedDeltaTime</c> yazımı ve geri yüklemesi (oda 5 swing, oda 6 kavanoz).
    /// Yalnızca kendisi değiştirdiyse geri yükler: pause'un 0'ını ezmez. Taban fizik adımı oluşturulduğu anda okunur.
    /// </summary>
    public sealed class TutorialTimeScale
    {
        private readonly float _baseFixedDeltaTime;

        public TutorialTimeScale()
        {
            _baseFixedDeltaTime = Time.fixedDeltaTime;
        }

        public bool IsControlling { get; private set; }

        public float BaseFixedDeltaTime => _baseFixedDeltaTime;

        public void Apply(float scale)
        {
            IsControlling = true;
            Time.timeScale = scale;
            // Yavaşken fizik adımı da küçülsün ki hareket kesik görünmesin. 0'da FixedUpdate zaten çalışmaz.
            if (scale > 0f) Time.fixedDeltaTime = _baseFixedDeltaTime * scale;
        }

        public void Restore()
        {
            if (!IsControlling) return;
            IsControlling = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _baseFixedDeltaTime;
        }
    }
}
