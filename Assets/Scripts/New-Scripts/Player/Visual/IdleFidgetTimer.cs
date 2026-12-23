using System;

namespace New_Scripts.Player.Visual
{
    /// <summary>Bekleme hareketi; sayısı Animator'daki <c>IdleFidget</c> parametresidir.</summary>
    public enum IdleFidget
    {
        None,
        LookAround,
        Crown,
        Yawn
    }

    /// <summary>
    /// Uzun süre girdi yokken hangi bekleme hareketinin ne zaman oynayacağı (BA7). Saf hesap: süre ve rastgelelik
    /// dışarıdan gelir. İlki <see cref="FirstDelay"/> sonra, sonrakiler bir öncekinin bitiminden
    /// <see cref="MinGap"/>..<see cref="MaxGap"/> sonra. Aynısı art arda gelmez; esneme seyrek ve ilk sırada gelmez.
    /// </summary>
    public sealed class IdleFidgetTimer
    {
        public float FirstDelay = 6f;
        public float MinGap = 5f;
        public float MaxGap = 9f;
        /// <summary>Seçimde esnemenin ağırlığı (öteki ikisi 1).</summary>
        public float YawnWeight = 0.4f;

        private readonly float[] _durations = new float[4];
        private IdleFidget _last;
        private bool _playedSinceReset;
        private float _wait;
        private float _gap;

        public IdleFidget Current { get; private set; }
        /// <summary>Oynayan hareketin başından beri geçen süre (sn).</summary>
        public float Elapsed { get; private set; }
        public float Duration => _durations[(int)Current];

        public void SetDuration(IdleFidget fidget, float seconds) => _durations[(int)fidget] = seconds;

        public void Reset()
        {
            Current = IdleFidget.None;
            Elapsed = 0f;
            _wait = 0f;
            _playedSinceReset = false;
        }

        /// <param name="blocked">Girdi var ya da karakter beklemede değil: hareket kesilir, sayaç sıfırlanır.</param>
        /// <param name="random">0..1 arası sayı verir.</param>
        public IdleFidget Step(bool blocked, float deltaTime, Func<float> random)
        {
            if (blocked)
            {
                Reset();
                return Current;
            }

            if (Current != IdleFidget.None)
            {
                Elapsed += deltaTime;
                if (Elapsed < Duration) return Current;
                Current = IdleFidget.None;
                Elapsed = 0f;
                _wait = 0f;
                _gap = MinGap + (MaxGap - MinGap) * random();
                return Current;
            }

            _wait += deltaTime;
            if (_wait < (_playedSinceReset ? _gap : FirstDelay)) return Current;
            Current = _last = Pick(random());
            _playedSinceReset = true;
            return Current;
        }

        private float Weight(IdleFidget fidget)
        {
            if (fidget == _last) return 0f;
            if (fidget != IdleFidget.Yawn) return 1f;
            return _playedSinceReset ? YawnWeight : 0f;
        }

        private IdleFidget Pick(float random)
        {
            float total = 0f;
            for (var f = IdleFidget.LookAround; f <= IdleFidget.Yawn; f++) total += Weight(f);
            float left = random * total;
            var picked = IdleFidget.None;
            for (var f = IdleFidget.LookAround; f <= IdleFidget.Yawn; f++)
            {
                float weight = Weight(f);
                if (weight <= 0f) continue;
                picked = f;
                left -= weight;
                if (left < 0f) break;
            }
            return picked;
        }
    }
}
