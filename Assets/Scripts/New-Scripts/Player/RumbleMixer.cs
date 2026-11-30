using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Üst üste binen tek seferlik titreşimleri birleştirir (saf, EditMode testli; docs/peri-kavanoz-etkilesim-ses-plani.md C0).
    /// Her motorda o an çalan profillerin <b>en büyüğü</b> kazanır: zayıf bir titreşim (ör. çiçek tıkı) güçlü olanı (dash, ölüm)
    /// kesmez, güçlü olan zayıfı bastırır. Sürekli titreşim taban olarak aynı birleştirmeye girer.
    /// </summary>
    public sealed class RumbleMixer
    {
        private struct Active
        {
            public RumbleProfile Profile;
            public float Elapsed;
        }

        private readonly List<Active> _active = new List<Active>();

        public int ActiveCount => _active.Count;

        public void Add(RumbleProfile profile)
        {
            if (profile.duration <= 0f) return;
            _active.Add(new Active { Profile = profile, Elapsed = 0f });
        }

        public void Clear() => _active.Clear();

        /// <summary>
        /// Şu anki motor hızlarını hesaplar, sonra zamanı <paramref name="dt"/> ilerletir ve biten profilleri atar.
        /// <paramref name="floorLeft"/>/<paramref name="floorRight"/>: sürekli titreşim (yoksa 0).
        /// </summary>
        public void Sample(float dt, float floorLeft, float floorRight, out float left, out float right)
        {
            left = Mathf.Clamp01(floorLeft);
            right = Mathf.Clamp01(floorRight);
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Active a = _active[i];
                float t = a.Elapsed / a.Profile.duration;
                left = Mathf.Max(left, Evaluate(a.Profile.leftMotorCurve, t));
                right = Mathf.Max(right, Evaluate(a.Profile.rightMotorCurve, t));
                a.Elapsed += Mathf.Max(0f, dt);
                if (a.Elapsed >= a.Profile.duration) _active.RemoveAt(i);
                else _active[i] = a;
            }
        }

        private static float Evaluate(AnimationCurve curve, float t)
        {
            return curve != null && curve.length > 0 ? Mathf.Clamp01(curve.Evaluate(t)) : 0f;
        }
    }
}
