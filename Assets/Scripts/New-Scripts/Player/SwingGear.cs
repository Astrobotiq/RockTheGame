using System;

namespace New_Scripts.Player
{
    /// <summary>
    /// Sallanma vitesi (docs/sallanma-vitesi-plani.md SV1): yalnızca sarkacın ritmini değiştiren oturum boyu ayar.
    /// Seviye 1–4, her seviyenin ölçeği <c>k</c> (<see cref="PlayerStatsSO.SwingGearScales"/>). Statik ve saf:
    /// oyun açılışında varsayılan seviyede (4) başlar, oyuncu vites kolundan değiştirir.
    /// </summary>
    public static class SwingGear
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 4;
        public const int DefaultLevel = 4;

        private static readonly float[] DefaultScales = { 0.25f, 0.5f, 0.75f, 1f };

        private static float[] _scales = DefaultScales;
        private static int _defaultLevel = DefaultLevel;
        private static int _level = DefaultLevel;

        /// <summary>Seviye değişince (yeni seviye ile) tetiklenir. Yalnızca gerçekten değişince.</summary>
        public static event Action<int> Changed;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _scales = DefaultScales;
            _defaultLevel = DefaultLevel;
            _level = DefaultLevel;
            Changed = null;
        }

        public static int Level => _level;

        /// <summary>Şu anki seviyenin ölçeği k (1 = dünya yerçekimi).</summary>
        public static float Scale => ScaleOf(_level);

        public static float ScaleOf(int level) => _scales[Clamp(level) - 1];

        /// <summary>Stats'tan tabloyu ve varsayılanı alır, seviyeyi varsayılana döndürür (oyun/oyuncu açılışı).</summary>
        public static void Configure(float[] scales, int defaultLevel)
        {
            _scales = scales != null && scales.Length == MaxLevel ? scales : DefaultScales;
            _defaultLevel = Clamp(defaultLevel);
            Reset();
        }

        /// <summary>+1 / −1: bir vites; sınırda durur. Seviye değiştiyse true.</summary>
        public static bool Shift(int direction)
        {
            int next = Clamp(_level + Math.Sign(direction));
            if (next == _level) return false;
            _level = next;
            Changed?.Invoke(_level);
            return true;
        }

        /// <summary>Varsayılan seviyeye döner (testler TearDown'da çağırır).</summary>
        public static void Reset()
        {
            if (_level == _defaultLevel) return;
            _level = _defaultLevel;
            Changed?.Invoke(_level);
        }

        private static int Clamp(int level) => level < MinLevel ? MinLevel : level > MaxLevel ? MaxLevel : level;
    }
}
