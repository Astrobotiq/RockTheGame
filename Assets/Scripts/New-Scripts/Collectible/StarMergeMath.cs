using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>Yıldız parçalarının birleşme uçuşu için saf hesaplar.</summary>
    public static class StarMergeMath
    {
        /// <summary>Silüet görünürlüğü: uçuşun son <paramref name="fadePortion"/> oranına kadar 1, varışta 0.</summary>
        public static float GhostFade(float progress, float fadePortion) =>
            Mathf.Clamp01((1f - progress) / Mathf.Max(0.01f, fadePortion));
    }
}
