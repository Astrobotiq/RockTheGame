using UnityEngine;

namespace New_Scripts.Clockwork
{
    public enum ClockworkLink
    {
        Meshed,
        SameShaft
    }

    /// <summary>
    /// Bir çark. Yalnızca diş sayısını ve neye bağlı olduğunu bilir; konumu ve açısı süren çarktan hesaplanır.
    /// Süren çarkla aynı parent altında durmalıdır. Süreni olmayan çark makinenin ana çarkıdır.
    /// </summary>
    [RequireComponent(typeof(ClockworkQuad))]
    public class ClockworkGear : MonoBehaviour
    {
        private const int MaxChain = 16; // yanlışlıkla döngü kurulursa durur

        [SerializeField, Min(6)] private int teeth = 24;
        [Tooltip("0 = dolu çark")]
        [SerializeField, Min(0)] private int spokes = 6;
        [SerializeField] private ClockworkGear driver;
        [SerializeField] private ClockworkLink link;
        [Tooltip("Süren çarkın hangi yönünde duracağı (derece, 0 = sağ, 90 = yukarı)")]
        [SerializeField] private float directionDegrees;

        public int Teeth => teeth;

        public void Layout(int depth = 0)
        {
            GetComponent<ClockworkQuad>().SetGear(teeth, spokes);

            if (driver == null || depth >= MaxChain) return;
            driver.Layout(depth + 1);

            Vector3 position = driver.transform.localPosition;
            if (link == ClockworkLink.Meshed)
                position += (Vector3)(ClockworkMath.MeshedOffsetPx(driver.teeth, teeth, directionDegrees)
                                      * ClockworkMath.UnitsPerPixel);
            transform.localPosition = position;
        }

        public void Turn(float driveRadians) =>
            transform.localRotation = Quaternion.Euler(0f, 0f, AngleFor(driveRadians) * Mathf.Rad2Deg);

        private float AngleFor(float driveRadians, int depth = 0)
        {
            if (driver == null || depth >= MaxChain) return driveRadians;

            float driverAngle = driver.AngleFor(driveRadians, depth + 1);
            return link == ClockworkLink.SameShaft
                ? driverAngle
                : ClockworkMath.MeshedAngle(driverAngle, driver.teeth, teeth, directionDegrees * Mathf.Deg2Rad);
        }
    }
}
