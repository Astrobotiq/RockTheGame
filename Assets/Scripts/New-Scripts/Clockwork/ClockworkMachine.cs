using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Çarklar ve güneş ışınları Time.time ile döner (oda uyuyup uyanınca olması gereken yerden sürer, pause'da
    /// durur). Güneşin doğuş-batış konumu dışarıdan verilir (<see cref="RoomSunTimer"/>).
    /// </summary>
    [ExecuteAlways]
    public class ClockworkMachine : MonoBehaviour
    {
        [Tooltip("Ana çarkın hızı (derece/saniye)")]
        [SerializeField, Min(0f)] private float gearDegreesPerSecond = 27f;
        [Tooltip("Saat gibi diş diş atlasın")]
        [SerializeField] private bool tickMode;
        [Tooltip("Doğuşta kolun açısı (180 = sol ufuk, diskin yarısı görünür)")]
        [SerializeField] private float sunriseDegrees = 180f;
        [Tooltip("Batışta kolun açısı (-18 = ışınlar da ufkun altında)")]
        [SerializeField] private float sunsetDegrees = -18f;
        [Tooltip("Yalnız Edit Mode: 0 doğuş, 1 batış")]
        [SerializeField, Range(0f, 1f)] private float previewProgress = 0.25f;
        [Header("Gökyüzü")]
        [Tooltip("Parşömen ve makine güneşin yüksekliğine göre renk değiştirir")]
        [SerializeField] private bool skyReacts = true;
        [Tooltip("Parşömenin kendi rengi; diğer tonlar buna oranlanır")]
        [SerializeField] private Color daySky = new Color32(240, 228, 196, 255);
        [SerializeField] private Color duskSky = new Color32(226, 128, 94, 255);
        [SerializeField] private Color nightSky = new Color32(38, 36, 66, 255);
        [SerializeField] private ClockworkSun sun;
        [Tooltip("İlk eleman ana çarktır")]
        [SerializeField] private ClockworkGear[] gears;

        private float _sunProgress;
        private ClockworkQuad[] _quads;

        /// <summary>Güneşin yüksekliği: 1 tepede, 0 ufukta, eksi ufkun altında.</summary>
        public float SunHeight { get; private set; }

        /// <summary>Gökyüzünün gündüze oranı (gündüzde beyaz).</summary>
        public Color SkyTint { get; private set; } = Color.white;

        /// <summary>0 = doğuş, 1 = batış.</summary>
        public void SetSunProgress(float progress) => _sunProgress = Mathf.Clamp01(progress);

        private void OnEnable()
        {
            LayoutGears();
            ApplyCurrent();
        }

        private void Update()
        {
            if (!Application.isPlaying) LayoutGears();
            ApplyCurrent();
        }

        private void ApplyCurrent()
        {
            if (Application.isPlaying) Apply(Time.time, _sunProgress);
            else Apply(0f, previewProgress);
        }

        private void LayoutGears()
        {
            if (gears == null) return;
            foreach (ClockworkGear gear in gears)
                if (gear != null) gear.Layout();
        }

        public void Apply(float seconds, float sunProgress)
        {
            if (gears == null || gears.Length == 0 || gears[0] == null) return;

            float turn = seconds * gearDegreesPerSecond * Mathf.Deg2Rad;
            if (tickMode)
                turn = ClockworkMath.TickStep(turn, 2f * Mathf.PI / gears[0].Teeth);

            // Saat yönü: güneş soldan doğar, sağdan batar.
            foreach (ClockworkGear gear in gears)
                if (gear != null) gear.Turn(-turn);

            float armRadians = Mathf.Lerp(sunriseDegrees, sunsetDegrees, sunProgress) * Mathf.Deg2Rad;
            if (sun != null)
                sun.Apply(armRadians, turn * 0.5f, sun.transform.position.y);

            ApplySky(Mathf.Sin(armRadians));
        }

        private void ApplySky(float sunHeight)
        {
            Color sky = skyReacts ? ClockworkMath.SkyColor(sunHeight, daySky, duskSky, nightSky) : daySky;
            SunHeight = sunHeight;
            SkyTint = new Color(sky.r / daySky.r, sky.g / daySky.g, sky.b / daySky.b, 1f);

            _quads ??= GetComponentsInChildren<ClockworkQuad>(true);
            foreach (ClockworkQuad quad in _quads)
                quad.SetAmbient(SkyTint);
        }
    }
}
