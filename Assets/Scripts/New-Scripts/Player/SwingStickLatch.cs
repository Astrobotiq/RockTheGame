using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Sallanırken stick'in teğet boyunca hangi yöne iteceği, basıldığı anki yerçekimine kilitlenir. Böylece
    /// yerçekimi sınırındaki node'da stick bırakılmadıkça dönüş yönü değişmez. Bırakınca ya da öbür tarafa
    /// basınca o anki yerçekimi yeniden okunur.
    /// </summary>
    public struct SwingStickLatch
    {
        private int _heldSide;
        private int _gravitySign;

        public int Read(float stickX, int gravitySign, float releaseThreshold)
        {
            int side = Mathf.Abs(stickX) > releaseThreshold ? (int)Mathf.Sign(stickX) : 0;
            if (side == 0 || side != _heldSide) _gravitySign = gravitySign;
            _heldSide = side;
            return _gravitySign;
        }
    }
}
