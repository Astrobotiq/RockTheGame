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
    }
}
