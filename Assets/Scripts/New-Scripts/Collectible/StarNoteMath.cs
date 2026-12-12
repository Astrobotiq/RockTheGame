using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>Parça toplama notasının perdesi: toplanma sırasına göre majör pentatonik tırmanır.</summary>
    public static class StarNoteMath
    {
        private static readonly int[] Semitones = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21 };

        public static float Pitch(int pieceIndex) =>
            Mathf.Pow(2f, Semitones[Mathf.Clamp(pieceIndex, 0, Semitones.Length - 1)] / 12f);
    }
}
