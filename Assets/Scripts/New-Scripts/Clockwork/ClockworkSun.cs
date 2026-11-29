using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>Ana çarkın milindeki kol ve ucundaki güneş. İki ışın katmanı ters yönlere döner.</summary>
    public class ClockworkSun : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float armLengthPx = 410f;
        [SerializeField] private Transform arm;
        [SerializeField] private Transform head;
        [SerializeField] private Transform backRays;
        [SerializeField] private Transform frontRays;

        private ClockworkQuad[] _quads;

        public void Apply(float armRadians, float rayRadians, float horizonWorldY)
        {
            _quads ??= GetComponentsInChildren<ClockworkQuad>(true);
            foreach (ClockworkQuad quad in _quads)
                quad.SetHorizon(horizonWorldY);

            float length = armLengthPx * ClockworkMath.UnitsPerPixel;
            var direction = new Vector3(Mathf.Cos(armRadians), Mathf.Sin(armRadians), 0f);

            arm.localPosition = direction * (length * 0.5f);
            arm.localRotation = Quaternion.Euler(0f, 0f, armRadians * Mathf.Rad2Deg);
            head.localPosition = direction * length;
            backRays.localRotation = Quaternion.Euler(0f, 0f, -rayRadians * Mathf.Rad2Deg);
            frontRays.localRotation = Quaternion.Euler(0f, 0f, rayRadians * Mathf.Rad2Deg);
        }
    }
}
