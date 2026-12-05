using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Saat node'unun kanca menzilini gösteren tik-tak dalgası (yalnızca görsel; collider ve menzil değişmez).
    /// Sarkacın her tikinde havuzdaki bir quad node merkezinden yayılıp menzilde söner. Menzil <see cref="NodeDetector"/>'dan
    /// okunur, böylece menzil değişirse dalga da değişir. Hit-stop'ta donar; oda uyuyunca dalgalar silinir.
    /// </summary>
    public class ClockRangePulse : MonoBehaviour
    {
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        private static readonly int EdgeWidthMulId = Shader.PropertyToID("_EdgeWidthMul");
        private static readonly int InkWidthId = Shader.PropertyToID("_InkWidth");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
        private static readonly int InkColorId = Shader.PropertyToID("_InkColor");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");

        // Quad'ın menzil dışında bıraktığı pay (dünya): halkanın dış yarısı ve konturu kırpılmasın.
        private const float QuadPad = 1f;

        [SerializeField] private ClockPulseSettingsSO settings;
        [SerializeField] private ClockPendulum pendulum;
        [Tooltip("Dalganın merkezi: saatin kanca node'u.")]
        [SerializeField] private Transform node;
        [Tooltip("Dalga havuzu (en az 3 quad); çalışma anında yenisi üretilmez.")]
        [SerializeField] private Renderer[] waves;

        private float[] _ages;
        private MaterialPropertyBlock _block;
        private float _range;

        /// <summary>O an görünen dalga sayısı.</summary>
        public int ActiveWaves { get; private set; }

        /// <summary>Dalganın durduğu yarıçap: oyuncunun kanca menzili (dünya birimi).</summary>
        public float Range => _range;

        /// <summary>Menzili okunan oyuncu; sahnede yoksa null.</summary>
        public Transform Player { get; private set; }

        private void Awake()
        {
            _ages = new float[waves.Length];
            _block = new MaterialPropertyBlock();
            _range = settings.fallbackRange;
            Clear();
        }

        private void Start()
        {
            NodeDetector detector = FindFirstObjectByType<NodeDetector>();
            if (detector != null)
            {
                _range = detector.DetectionRadius;
                Player = detector.transform;
            }
            else Debug.LogWarning($"{name}: NodeDetector yok, dalga yedek menzili kullanıyor ({_range}).", this);
        }

        private void OnEnable() => pendulum.Ticked += OnTicked;

        private void OnDisable()
        {
            pendulum.Ticked -= OnTicked;
            Clear();
        }

        private void OnTicked(int direction) => Emit();

        /// <summary>Node merkezinden yeni bir dalga başlatır.</summary>
        public void Emit()
        {
            if (waves.Length == 0) return;
            int slot = ClockPulseMath.PickSlot(_ages);
            _ages[slot] = 0f;

            Transform quad = waves[slot].transform;
            quad.position = node.position;
            float size = 2f * (_range + QuadPad);
            quad.localScale = new Vector3(size, size, 1f);
            Draw(slot);
        }

        private void LateUpdate()
        {
            if (HitStopEvents.IsActive) return;

            int active = 0;
            for (int i = 0; i < waves.Length; i++)
            {
                if (_ages[i] < 0f) continue;
                _ages[i] += Time.deltaTime;
                if (Draw(i)) active++;
            }

            ActiveWaves = active;
        }

        private bool Draw(int slot)
        {
            Renderer target = waves[slot];
            if (!ClockPulseMath.Evaluate(_ages[slot], settings.spreadDuration, settings.edgeHold, out float progress, out float fade))
            {
                _ages[slot] = -1f;
                target.enabled = false;
                return false;
            }

            target.GetPropertyBlock(_block); // RoomClippedRenderer'ın değeri korunur
            _block.SetFloat(ProgressId, progress);
            _block.SetFloat(FadeId, fade);
            _block.SetFloat(RadiusId, _range);
            _block.SetFloat(WidthId, settings.width);
            _block.SetFloat(EdgeWidthMulId, settings.edgeWidthMultiplier);
            _block.SetFloat(InkWidthId, settings.inkWidth);
            _block.SetColor(ColorId, settings.color);
            _block.SetColor(GlowColorId, settings.edgeColor);
            _block.SetColor(InkColorId, settings.inkColor);
            bool flashing = ClockPulseMath.IsEdgeFlash(_ages[slot], settings.spreadDuration, settings.edgeFlashDuration);
            _block.SetFloat(FlashId, flashing ? settings.edgeFlashMix : 0f);
            target.SetPropertyBlock(_block);
            target.enabled = true;
            return true;
        }

        private void Clear()
        {
            for (int i = 0; i < waves.Length; i++)
            {
                _ages[i] = -1f;
                waves[i].enabled = false;
            }

            ActiveWaves = 0;
        }
    }
}
