using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Odanın güneş saati (saf mantık). Yalnız oda şu anki odayken ve kontrol oyuncudayken ilerler;
    /// oda terk edilince doğuşa döner.
    /// </summary>
    public sealed class SunClock
    {
        public float Elapsed { get; private set; }

        /// <summary>0 = doğuş, 1 = batış.</summary>
        public float Progress(float duration) => Mathf.Clamp01(Elapsed / duration);

        public void Reset() => Elapsed = 0f;

        /// <summary>Güneşin battığı karede bir kez true döner.</summary>
        public bool Tick(bool roomIsCurrent, bool playerHasControl, float deltaTime, float duration)
        {
            if (!roomIsCurrent)
            {
                Reset();
                return false;
            }

            if (!playerHasControl || Elapsed >= duration) return false;

            Elapsed = Mathf.Min(duration, Elapsed + deltaTime);
            return Elapsed >= duration;
        }
    }
}
