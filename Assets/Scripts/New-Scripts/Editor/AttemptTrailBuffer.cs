using System;
using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Deneme izinin saf tamponu: süren denemenin noktaları ve son <see cref="MaxAttempts"/> kapanmış deneme (eskiden
    /// yeniye). Serileştirilebilir, çünkü Play'e girişteki domain reload'dan sağ çıkmalı.
    /// </summary>
    [Serializable]
    public class AttemptTrailBuffer
    {
        public const int MaxAttempts = 5;
        public const float MinStep = 0.25f;
        private const float OldestAlpha = 0.3f;

        [Serializable]
        public class Attempt
        {
            public List<Vector2> points = new List<Vector2>();
            public bool died;
            public Vector2 deathPoint;
        }

        [SerializeField] private List<Attempt> attempts = new List<Attempt>();
        [SerializeField] private Attempt current = new Attempt();

        /// <summary>Kapanmış denemeler, en eski başta.</summary>
        public IReadOnlyList<Attempt> Attempts => attempts;

        /// <summary>Süren denemeye nokta ekler; son noktaya <see cref="MinStep"/>'ten yakınsa atlar.</summary>
        public void Add(Vector2 p)
        {
            List<Vector2> points = current.points;
            if (points.Count > 0 && (p - points[points.Count - 1]).sqrMagnitude < MinStep * MinStep) return;
            points.Add(p);
        }

        /// <summary>
        /// Süren denemeyi kapatır; <paramref name="deathPoint"/> ölümle bittiyse dolu. Boş deneme (nokta yok, ya da
        /// ölümsüz tek nokta: çizilecek yol yok) saklanmaz.
        /// </summary>
        public void EndAttempt(Vector2? deathPoint)
        {
            Attempt ended = current;
            current = new Attempt();
            if (ended.points.Count < (deathPoint.HasValue ? 1 : 2)) return;

            ended.died = deathPoint.HasValue;
            ended.deathPoint = deathPoint ?? default;
            attempts.Add(ended);
            if (attempts.Count > MaxAttempts) attempts.RemoveAt(0);
        }

        public void Clear()
        {
            attempts.Clear();
            current = new Attempt();
        }

        /// <summary>Çizim opaklığı: en yeni deneme tam, eskidikçe soluk.</summary>
        public static float Alpha(int index, int count) =>
            count <= 1 ? 1f : Mathf.Lerp(OldestAlpha, 1f, (float)index / (count - 1));
    }
}
