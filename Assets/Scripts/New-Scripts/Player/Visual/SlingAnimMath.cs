using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Sapanın görünümü (BA4): gerilme ve uçuş karesi fazın ilerlemesinden, gövde eğimi fırlatış yönünden.
    /// Oyuncu ve hayalet aynı hesabı kullanır.
    /// </summary>
    public static class SlingAnimMath
    {
        /// <summary>Klipteki kare sayıları (BardaClipBuilder.SubClips ile aynı olmalı).</summary>
        public const int GatherFrames = 3, FlightFrames = 4;

        /// <summary>Fırlatış yönünün yatay payı bunun altındaysa (tam dik) bakış yönü korunur.</summary>
        public const float FacingDeadZone = 0.1f;

        /// <summary>
        /// Gerilme klibinin zamanı (0..1). Kareler ilk çeyreğe, ikinci çeyreğe ve son yarıya yayılır:
        /// süre kısa olduğu için son gerilme pozu uzun kalır.
        /// </summary>
        public static float GatherTime(float progress) => FrameTime((int)(progress * 4f), GatherFrames);

        /// <summary>Uçuş klibinin zamanı (0..1): kareler süreye eşit yayılır.</summary>
        public static float FlightTime(float progress) => FrameTime((int)(progress * FlightFrames), FlightFrames);

        private static float FrameTime(int frame, int count) => (Mathf.Clamp(frame, 0, count - 1) + 0.5f) / count;

        /// <summary>
        /// Burnun yataydan kalkışı (derece, + = dünyada yukarı), ±<paramref name="maxDegrees"/> içinde. Sağ ve sol aynı
        /// değeri verir; dönüşün işareti <see cref="Angle"/>'da bakış yönünden gelir.
        /// </summary>
        public static float Elevation(float directionX, float directionY, float maxDegrees) =>
            Mathf.Clamp(Mathf.Atan2(directionY, Mathf.Abs(directionX)) * Mathf.Rad2Deg, -maxDegrees, maxDegrees);

        /// <summary>
        /// Gövdenin z açısı. Üstteki görsel kök ters yerçekiminde 180° dönse de 2B'de açılar toplandığı için
        /// yalnız dünyadaki bakış yönü gerekir.
        /// </summary>
        public static float Angle(float elevation, bool facesWorldLeft) => facesWorldLeft ? -elevation : elevation;

        /// <summary>Serbest kalınca eğim sıfıra döner; en büyük açıdan <paramref name="seconds"/> sürer.</summary>
        public static float Return(float elevation, float maxDegrees, float seconds, float deltaTime) =>
            seconds > 0f ? Mathf.MoveTowards(elevation, 0f, maxDegrees / seconds * deltaTime) : 0f;

        /// <summary>
        /// Kolun omzu eğik gövdede kalsın (yalnız çizim): gövdeyle aynı merkez etrafında döner ve eğim arttıkça gövde
        /// eksenine çekilir. Açı 0 iken omuz aynen kalır.
        /// </summary>
        public readonly struct ShoulderLean
        {
            private readonly Vector2 _pivot;
            private readonly float _angle;
            private readonly float _pull;

            /// <param name="pivot">Dönme merkezi, gövde konumuna göre, dünya eksenlerinde.</param>
            public ShoulderLean(Vector2 pivot, float angle, float maxDegrees, float pullAtMax)
            {
                _pivot = pivot;
                _angle = angle;
                _pull = maxDegrees > 0f ? pullAtMax * Mathf.Clamp01(Mathf.Abs(angle) / maxDegrees) : 0f;
            }

            /// <param name="offset">Omuzun gövde konumuna göre yeri.</param>
            public Vector2 Apply(Vector2 offset) =>
                _angle == 0f ? offset : RotateAround(new Vector2(offset.x * (1f - _pull), offset.y), _pivot, _angle);
        }

        /// <summary><paramref name="position"/>'daki objeyi <paramref name="pivot"/> çevresinde döndürünce konumu.</summary>
        public static Vector2 RotateAround(Vector2 position, Vector2 pivot, float degrees) =>
            pivot + (Vector2)(Quaternion.Euler(0f, 0f, degrees) * (position - pivot));
    }
}
