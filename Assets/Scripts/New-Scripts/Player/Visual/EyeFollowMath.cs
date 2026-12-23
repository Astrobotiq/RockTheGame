using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>Gözlerin gövde klibindeki EyePosition noktasını izlemesi; oyuncu ve hayalet ortak kullanır.</summary>
    public static class EyeFollowMath
    {
        /// <param name="defaultPosition">Sağa bakarken varsayılan yerel konum.</param>
        /// <param name="anchorOffset">EyePosition'ın varsayılanından kayması, sağa bakan sprite'a göre.</param>
        public static Vector3 LocalPosition(Vector3 defaultPosition, Vector2 anchorOffset, bool flipped)
        {
            var position = defaultPosition;
            position.x += anchorOffset.x;
            position.y += anchorOffset.y;
            if (flipped) position.x = -position.x;
            return position;
        }

        /// <summary>Klibin bakış eğrisi (x, y; birim), göz bebeğinin sınırı içinde.</summary>
        public static Vector2 PupilPose(Vector3 pose, float max) => Vector2.ClampMagnitude(pose, max);

        /// <summary>
        /// Göz kapağı (0 açık, 1 kapalı) için kırpma karesi; 0 = katman kapalı. Şeridin ortasındaki kare tam kapalıdır.
        /// </summary>
        public static int LidFrame(float lid, int frameCount) => Mathf.RoundToInt(Mathf.Clamp01(lid) * (frameCount / 2));
    }
}
