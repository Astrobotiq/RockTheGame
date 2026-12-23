using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Hayalet için sapanı pozdan bulur (mesajda ve kayıtta sapan alanı yok). Gerilme: iki anchor aynı node'da, salınım yok
    /// ve sapan hakkı harcanmış. Uçuş: anchor yok, hız sapan hızında. Serbest kalma: uçuş süresini doldurup bitti.
    /// </summary>
    public struct SlingPoseDetector
    {
        private const float SpeedTolerance = 0.05f;
        /// <summary>Bu orandan kısa süren uçuş bir yüzeye çarpıp kesilmiştir.</summary>
        private const float CompletedRatio = 0.8f;

        public bool Gathering { get; private set; }
        public bool Launching { get; private set; }
        /// <summary>Yalnız uçuşun dolup bittiği adımda true.</summary>
        public bool Released { get; private set; }
        /// <summary>Süren fazda geçen süre (sn).</summary>
        public float Elapsed { get; private set; }

        public void Step(Vector2? leftAnchor, Vector2? rightAnchor, Vector2 speed, bool busy, bool slingshotSpent,
            PlayerStatsSO stats, float deltaTime)
        {
            float magnitude = speed.magnitude;
            bool gathering = !busy && slingshotSpent && leftAnchor is { } left && rightAnchor is { } right
                             && Vector2.Distance(left, right) < stats.NodeCoincidenceThreshold;
            bool launching = !busy && !leftAnchor.HasValue && !rightAnchor.HasValue
                             && Mathf.Abs(magnitude - stats.SlingDashSpeed) <= stats.SlingDashSpeed * SpeedTolerance;

            Released = Launching && !launching && !busy && Elapsed >= stats.SlingDashDuration * CompletedRatio
                       && magnitude > stats.SlingEndSpeed * 0.5f;
            Elapsed = (gathering && Gathering) || (launching && Launching) ? Elapsed + deltaTime : 0f;
            Gathering = gathering;
            Launching = launching;
        }
    }
}
