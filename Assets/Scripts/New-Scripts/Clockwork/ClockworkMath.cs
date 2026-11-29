using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Çarklı güneş makinesinin saf hesapları. Ölçüler maket pikseli cinsindendir
    /// (docs/ui-research/carkli-gunes.html, 720 px = bir ekran yüksekliği).
    /// </summary>
    public static class ClockworkMath
    {
        /// <summary>
        /// Güneşin yüksekliğine (kol açısının sinüsü) göre gökyüzü: yüksekte gündüz, ufukta alacakaranlık,
        /// ufkun altında gece. Eşikler maketteki gibi.
        /// </summary>
        public static Color SkyColor(float sunHeight, Color day, Color dusk, Color night) =>
            sunHeight < 0f
                ? Color.Lerp(dusk, night, -sunHeight * 2.5f)
                : Color.Lerp(dusk, day, sunHeight * 2f);

        public const float UnitsPerPixel = 12.8f / 720f;
        public const float ModulePx = 13f;

        public static float PitchRadiusPx(int teeth) => ModulePx * teeth * 0.5f;

        /// <summary>Dişli bağlı çarkın merkezi, süren çarkın merkezine göre.</summary>
        public static Vector2 MeshedOffsetPx(int driverTeeth, int teeth, float directionDegrees)
        {
            float radians = directionDegrees * Mathf.Deg2Rad;
            float distance = PitchRadiusPx(driverTeeth) + PitchRadiusPx(teeth);
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * distance;
        }

        /// <summary>
        /// Dişli bağlı çarkın açısı (radyan): ters yöne, diş sayısı oranında döner ve temas noktasında
        /// süren çarkın dişine kendi boşluğunu denk getirir. 0 açıda çarkın bir dişi +x yönündedir.
        /// </summary>
        public static float MeshedAngle(float driverAngle, int driverTeeth, int teeth, float directionRadians)
        {
            return directionRadians + Mathf.PI + Mathf.PI / teeth
                   + (directionRadians - driverAngle) * driverTeeth / teeth;
        }

        /// <summary>Açıyı adım adım atlatır: adımın sonuna doğru hafif taşarak bir sonrakine geçer.</summary>
        public static float TickStep(float angle, float step)
        {
            const float overshoot = 1.9f;
            float n = angle / step;
            float i = Mathf.Floor(n);
            float u = Mathf.Clamp01((n - i - 0.7f) / 0.3f) - 1f;
            return (i + 1f + (overshoot + 1f) * u * u * u + overshoot * u * u) * step;
        }
    }
}
