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
        /// <summary>Bu orandan kısa süren uçuş bir yüzeye çarpıp kesilmiştir. Örnekler (20–30 Hz) uçuşun iki ucundan
        /// birer aralık yiyebilir; çarpma ayrıca hızın düşmesinden anlaşılır.</summary>
        private const float CompletedRatio = 0.6f;
        /// <summary>Gerilme ile uçuş arasındaki boşluk (hit-stop + hızın ara değeri): gerilme pozu sürer.</summary>
        private const float MaxGapSeconds = 0.12f;

        private float _gap;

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
            if (gathering || launching || busy || !Gathering) _gap = 0f;
            else
            {
                _gap += deltaTime;
                gathering = _gap < MaxGapSeconds;
            }

            Released = Launching && !launching && !busy && Elapsed >= stats.SlingDashDuration * CompletedRatio
                       && magnitude > stats.SlingEndSpeed * 0.5f;
            Elapsed = (gathering && Gathering) || (launching && Launching) ? Elapsed + deltaTime : 0f;
            Gathering = gathering;
            Launching = launching;
        }
    }
}
