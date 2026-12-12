using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Assisted modun hedef seçimi (saf mantık, docs/otomatik-nisan-plani.md §1): en yakın node, gidiş yönündekine
    /// küçük bir avantaj, seçili hedefte histerezis. Aday listesini (menzil, görüş) <see cref="NodeDetector"/> kurar.
    /// </summary>
    public static class AutoNodeTargeting
    {
        /// <summary>Küçük puan daha iyi: uzaklık, gidiş yönündeki node'da <paramref name="velocityBias"/> oranında kısalır.</summary>
        public static float Score(Vector2 origin, Vector2 velocity, Vector2 node, float velocityBias)
        {
            Vector2 toNode = node - origin;
            float ahead = Mathf.Max(0f, Vector2.Dot(velocity.normalized, toNode.normalized));
            return toNode.magnitude * (1f - velocityBias * ahead);
        }

        /// <summary>
        /// Seçilen adayın indeksi, aday yoksa −1. <paramref name="exclude"/> noktasına <paramref name="excludeRadius"/>
        /// içindeki adaylar sayılmaz. <paramref name="current"/> hâlâ adaysa, yeni aday ancak puanı onunkinin
        /// <paramref name="switchRatio"/> katının altındaysa onun yerine geçer.
        /// </summary>
        public static int Pick(Vector2 origin, Vector2 velocity, Vector2[] candidates, int count, int current,
            Vector2? exclude, float excludeRadius, float velocityBias, float switchRatio)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            float currentScore = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                if (exclude.HasValue && Vector2.Distance(candidates[i], exclude.Value) < excludeRadius) continue;

                float score = Score(origin, velocity, candidates[i], velocityBias);
                if (i == current) currentScore = score;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            if (currentScore < float.MaxValue && bestScore >= currentScore * switchRatio) return current;
            return best;
        }
    }
}
