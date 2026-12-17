using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>Kayıt hayaleti işaretinin (kronometre diski) saf hesapları: piksel adımlı bob, pop girişi, konum.</summary>
    public static class GhostMarkerMath
    {
        /// <summary>Pop girişi: ölçek basamakları (gosterge-isaret.html'deki eğri), süre boyunca eşit aralıklı.</summary>
        private static readonly float[] PopSteps = { 0f, 0.5f, 1.35f, 1.15f, 1f };

        /// <summary>1 piksellik bob: her <paramref name="stepSeconds"/>'de 0 ↔ 1 piksel (yay/ease değil, adım).</summary>
        public static int BobPixels(float time, float stepSeconds)
        {
            if (stepSeconds <= 0f) return 0;
            return Mathf.FloorToInt(time / stepSeconds) & 1;
        }

        /// <summary>Görününce kısa pop: 0 → 0.5 → 1.35 → 1.15 → 1. Süre bitince 1.</summary>
        public static float PopScale(float elapsed, float seconds)
        {
            if (seconds <= 0f || elapsed >= seconds) return 1f;
            int index = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, elapsed) / seconds * PopSteps.Length), 0, PopSteps.Length - 1);
            return PopSteps[index];
        }

        /// <summary>
        /// İşaretin pivotunun (disk gövdesinin hayalete bakan kenarı) dünya konumu. Normalde baş tepesinin üstünde,
        /// ters yerçekiminde (baş aşağıda) başın altında durur; bob başa göre dışarı doğrudur. Glif hiç dönmez,
        /// bu yüzden ters durumda sprite'ın gövdesi pivotun altına uzanır (<paramref name="glyphHeight"/>).
        /// </summary>
        public static Vector2 Position(float centerX, float headEdgeY, bool gravityFlipped, float gap, float bob, float glyphHeight)
        {
            float outward = gap + bob;
            float y = gravityFlipped ? headEdgeY - outward - glyphHeight : headEdgeY + outward;
            return new Vector2(centerX, y);
        }
    }
}
