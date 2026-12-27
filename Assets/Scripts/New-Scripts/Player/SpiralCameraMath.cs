using System;
using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Spiral kamerası için saf hesap: dönüş dairesini (çapa + ip uzunluğu) kadraja sığdıran ortho boyu,
    /// oda sınırına göre üst sınır ve daire sığmadığında odak kayması. Sahneye ya da kameraya bağımlı değil.
    /// Ayrıntı: docs/spiral-kamera-plani.md.
    /// </summary>
    public static class SpiralCameraMath
    {
        private const float DefaultAspect = 16f / 9f;
        private const float ConfinerLockMargin = 0.5f;

        /// <summary>
        /// Dairenin (yarıçap + pay) çapı ekranın kısa kenarının en fazla <paramref name="screenFill"/> kadarını
        /// kaplasın diye gereken ortho boyu (yarı yükseklik). Geçersiz en-boy oranı 16:9'a, screenFill (0,1]'e kenetlenir.
        /// </summary>
        public static float FitCircleOrtho(float radius, float aspect, float screenFill, float margin)
        {
            aspect = ValidAspect(aspect);
            screenFill = Mathf.Clamp(screenFill, 0.01f, 1f);
            return (Mathf.Max(radius, 0f) + Mathf.Max(margin, 0f)) / screenFill / Mathf.Min(1f, aspect);
        }

        /// <summary>
        /// Görüş alanı sınır dikdörtgeninden taşmayacak en büyük ortho boyu: min(h/2, w/2/aspect) − kilit payı.
        /// Boy sınıra eşit olursa Cinemachine confiner kamerayı iki eksende de oda ortasına kilitler.
        /// </summary>
        public static float MaxOrthoInBounds(Rect bounds, float aspect)
        {
            aspect = ValidAspect(aspect);
            return Mathf.Min(Mathf.Abs(bounds.height) * 0.5f, Mathf.Abs(bounds.width) * 0.5f / aspect) - ConfinerLockMargin;
        }

        /// <summary>
        /// Hedef ortho: en az taban × minZoomFactor, daire gerekiyorsa sığdırma boyu; oda üst sınırını aşmaz,
        /// tabanın altına inmez (küçük odada yakınlaşma yok).
        /// </summary>
        public static float TargetOrtho(float baseOrtho, float minZoomFactor, float fitOrtho, float maxOrtho)
        {
            float wanted = Mathf.Max(baseOrtho * minZoomFactor, fitOrtho);
            return Mathf.Max(baseOrtho, Mathf.Min(wanted, maxOrtho));
        }

        /// <summary>
        /// Kamera odağı: daire (yarıçap + pay) görüşün kısa yarı kenarına sığıyorsa çapa; sığmıyorsa oyuncu tam
        /// pay içinde kalacak kadar oyuncuya doğru kayar.
        /// </summary>
        public static Vector2 Focus(Vector2 anchor, Vector2 player, float radius, float ortho, float aspect, float margin)
        {
            aspect = ValidAspect(aspect);
            float excess = (radius + margin) - Mathf.Min(ortho, ortho * aspect);
            if (excess <= 0f || radius <= 0.0001f) return anchor;
            return Vector2.Lerp(anchor, player, Mathf.Clamp01(excess / radius));
        }

        /// <summary>
        /// Görüş dikdörtgeninin dört köşesi <paramref name="inside"/> ise boyu aynen döndürür; değilse
        /// [minOrtho, ortho] aralığında ikili aramayla köşeleri içeride kalan en büyük boyu (bulunamazsa minOrtho).
        /// Dikdörtgen olmayan (L gibi) odalarda zoom'un dışarı taşmaması için.
        /// </summary>
        public static float ShrinkToFit(Vector2 center, float ortho, float minOrtho, float aspect,
            Func<Vector2, bool> inside, int iterations)
        {
            if (inside == null || ortho <= minOrtho) return ortho;
            aspect = ValidAspect(aspect);
            if (CornersInside(center, ortho, aspect, inside)) return ortho;

            float lo = minOrtho, hi = ortho;
            bool found = false;
            for (int i = 0; i < iterations; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (CornersInside(center, mid, aspect, inside))
                {
                    lo = mid;
                    found = true;
                }
                else
                {
                    hi = mid;
                }
            }

            return found ? lo : minOrtho;
        }

        private static bool CornersInside(Vector2 center, float ortho, float aspect, Func<Vector2, bool> inside)
        {
            float hw = ortho * aspect;
            return inside(center + new Vector2(-hw, -ortho)) && inside(center + new Vector2(hw, -ortho))
                && inside(center + new Vector2(-hw, ortho)) && inside(center + new Vector2(hw, ortho));
        }

        private static float ValidAspect(float aspect) =>
            aspect <= 0f || float.IsNaN(aspect) ? DefaultAspect : aspect;
    }
}
