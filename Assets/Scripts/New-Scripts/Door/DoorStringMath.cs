using UnityEngine;

namespace New_Scripts.Door
{
    /// <summary>
    /// Renkli telin bir penası vardır, kağıt telin yoktur.
    /// Keyed: penalı renkli teller. Fixed: hiç kopmayan kağıt teller. Rotation: tek kalın kağıt tel.
    /// </summary>
    public enum DoorStringKind
    {
        Keyed,
        Fixed,
        Rotation
    }

    /// <summary>Kapı tellerinin saf matematiği: düzen, titreme, kopma eğrisi.</summary>
    public static class DoorStringMath
    {
        public const int MaxStrings = 3;

        private const float CurlLength = 0.55f;
        private const float CurlSide = 0.28f;
        private const float ControlSide = 0.05f;
        private const float Overshoot = 1.9f;

        public static DoorStringKind KindFor(int keyCount, bool startsOpen)
        {
            if (keyCount > 0) return DoorStringKind.Keyed;
            return startsOpen ? DoorStringKind.Fixed : DoorStringKind.Rotation;
        }

        public static int CountFor(DoorStringKind kind, int keyCount)
        {
            switch (kind)
            {
                case DoorStringKind.Keyed: return Mathf.Min(keyCount, MaxStrings);
                case DoorStringKind.Fixed: return MaxStrings;
                default: return 1;
            }
        }

        /// <summary>Telin gövde merkezine göre yatay yeri (gövde 1 birim geniş).</summary>
        public static float OffsetX(int index, int count)
        {
            if (count <= 1) return 0f;
            float half = count == 2 ? 0.2f : 0.3f;
            return Mathf.Lerp(-half, half, index / (count - 1f));
        }

        /// <summary>Sönümlü sinüs; <paramref name="age"/> negatifse tel durgun.</summary>
        public static float Twang(float age, float amplitude, float frequencyHz, float decay)
        {
            if (age < 0f) return 0f;
            return amplitude * Mathf.Sin(2f * Mathf.PI * frequencyHz * age) * Mathf.Exp(-decay * age);
        }

        /// <summary>
        /// Kopan telin yarısı, ankrajdan (köprü) telin ortasına doğru. progress 0: düz ve tam boy;
        /// 1: ankraja çekilmiş, ucu yana kıvrık.
        /// </summary>
        public static void CutHalf(Vector3[] points, Vector2 anchor, float direction, float halfLength, float progress)
        {
            float k = OutBack(Mathf.Clamp01(progress));
            float length = Mathf.LerpUnclamped(halfLength, Mathf.Min(CurlLength, halfLength), k);
            float straight = Mathf.Clamp01(progress);
            var control = anchor + new Vector2(ControlSide * straight, direction * length * 0.6f);
            var end = anchor + new Vector2(CurlSide * k, direction * length);

            for (int i = 0; i < points.Length; i++)
            {
                float u = i / (points.Length - 1f);
                float v = 1f - u;
                points[i] = v * v * anchor + 2f * v * u * control + u * u * end;
            }
        }

        private static float OutBack(float t)
        {
            float u = t - 1f;
            return 1f + (Overshoot + 1f) * u * u * u + Overshoot * u * u;
        }
    }
}
