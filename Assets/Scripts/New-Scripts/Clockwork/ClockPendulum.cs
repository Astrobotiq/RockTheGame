using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Dekor saatin sarkacı: bulunduğu objeyi yerel Z ekseninde sinüsle sallar. Dönme noktası objenin kendisidir,
    /// yani sprite'ın pivotu asma halkasının ortasında olmalı. Her saate farklı periyot ve faz verilirse
    /// tik-taklar birbirine uymaz; odadaki saatler birlikte "karmaşık" duyulur.
    /// </summary>
    public class ClockPendulum : MonoBehaviour
    {
        [Tooltip("Ortadan bir uca açı (derece).")]
        [SerializeField, Range(0f, 45f)] private float amplitude = 12f;
        [Tooltip("Bir tam gidiş-dönüş süresi (saniye). Gerçek sarkaçta uzun sarkaç yavaştır.")]
        [SerializeField, Min(0.1f)] private float period = 2f;
        [Tooltip("Başlangıç fazı (0-1). Aynı periyottaki saatleri birbirinden ayırır.")]
        [SerializeField, Range(0f, 1f)] private float phase;

        private Quaternion _baseRotation;

        private void Awake() => _baseRotation = transform.localRotation;

        private void Update()
        {
            float angle = amplitude * Mathf.Sin(2f * Mathf.PI * (Time.time / period + phase));
            transform.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
