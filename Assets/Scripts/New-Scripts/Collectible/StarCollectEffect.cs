using New_Scripts.Audio;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using New_Scripts.UI.Theme;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Yıldız ya da yıldız parçası toplanınca: parıltılar, titreşim; bütün yıldızda ayrıca görselin kopyası kısaca büyüyüp
    /// kaybolur (holo dalgasıyla) ve HUD sayacına küçük bir iz uçar. Sayaç <see cref="CoinEffect"/>'indir.
    /// </summary>
    public sealed class StarCollectEffect : CollectibleEffect
    {
        private const float HudIconArtPixels = 14f; // HudCounterPanel ikon merkezi, sol-üstten

        [SerializeField] private StarStickerSettingsSO settings;
        [SerializeField] private StarVibrationSettingsSO vibration;
        [Tooltip("Görselin sahibi (Collectible.visualObject).")]
        [SerializeField] private StickerShine shine;
        [SerializeField] private bool isPiece;
        [SerializeField] private AudioCuePlayEventChannelSO sfxPlayChannel;
        [Tooltip("Bütün yıldızın toplama sesi. 2D çalınır (Collectible'ın cue'su 3D çaldığı için boş). Parça notasını yönetici çalar.")]
        [SerializeField] private AudioCueSO starCue;

        private StickerShine _ghost;
        private Transform _hudAnchor;
        private float _popTime = -1f;
        private Vector3 _ghostScale;

        public override void Apply(PlayerController player)
        {
            if (settings == null) return;
            Vector2 position = shine != null ? shine.transform.position : transform.position;
            Sparks(position, isPiece ? settings.pieceSparkCount : settings.sparkCount);
            if (vibration != null) FairyVibrationSettingsSO.Play(isPiece ? vibration.pieceCollect : vibration.starCollect);
            if (isPiece) return;
            if (sfxPlayChannel != null && starCue != null) sfxPlayChannel.RaisePlayEvent(starCue);
            Pop();
            MotesToHud(position);
        }

        private void Sparks(Vector2 position, int count)
        {
            Color[] colors = settings.sparkColors;
            if (colors == null || colors.Length == 0) return;
            float start = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float angle = start + i * Mathf.PI * 2f / count;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                FairyFx.Instance.Burst(settings.fxSpark, position + direction * 0.2f,
                    direction * (settings.sparkSpeed * Random.Range(0.6f, 1f)), settings.sparkLife,
                    settings.sparkSize * (isPiece ? 0.7f : 1f), colors[i % colors.Length]);
            }
        }

        private void MotesToHud(Vector2 from)
        {
            Camera cam = Camera.main;
            if (cam == null || settings.sparkColors == null || settings.sparkColors.Length == 0) return;
            float art = UiPixelScale.ArtScaleFor(Screen.width, Screen.height);
            var viewport = new Vector3(HudIconArtPixels * art / Screen.width, 1f - HudIconArtPixels * art / Screen.height,
                -cam.transform.position.z);

            // Kameraya bağlı çapa: damlalar uçarken kamera kaysa da sayaca gider.
            if (_hudAnchor == null) _hudAnchor = new GameObject("StarHudAnchor").transform;
            _hudAnchor.SetParent(cam.transform, false);
            _hudAnchor.position = cam.ViewportToWorldPoint(viewport);

            for (int i = 0; i < settings.hudMotes; i++)
                FairyFx.Instance.Mote(settings.fxDot, from, _hudAnchor, _hudAnchor.position, i * settings.hudMoteStagger,
                    settings.hudMoteTime, 0.3f, Random.Range(-1f, 1f), settings.sparkColors[i % settings.sparkColors.Length]);
        }

        private void Pop()
        {
            if (shine == null) return;
            if (_ghost == null)
            {
                GameObject copy = Instantiate(shine.gameObject, shine.transform.position, shine.transform.rotation);
                copy.name = name + " (pop)";
                _ghost = copy.GetComponent<StickerShine>();
                _ghostScale = shine.transform.lossyScale;
            }

            _ghost.gameObject.SetActive(false); // OnEnable sıfırlasın
            _ghost.gameObject.SetActive(true);
            _ghost.IsFrozen = true;
            // OnEnable ilk konuma döndürür: yeri ve boyu ondan sonra ver (yıldız taşınmış olabilir).
            _ghost.transform.position = shine.transform.position;
            _ghost.transform.localScale = _ghostScale;
            _ghost.PlayBurst(settings.popDuration);
            _popTime = 0f;
        }

        private void Update()
        {
            if (_popTime < 0f || _ghost == null || HitStopEvents.IsActive) return;
            _popTime += Time.deltaTime;
            float t = _popTime / Mathf.Max(0.01f, settings.popDuration);
            if (t >= 1f)
            {
                _popTime = -1f;
                _ghost.gameObject.SetActive(false);
                return;
            }

            // İlk yarıda büyür, ikinci yarıda sıfıra iner.
            float scale = t < 0.5f ? Mathf.Lerp(1f, settings.popScale, t * 2f) : Mathf.Lerp(settings.popScale, 0f, t * 2f - 1f);
            _ghost.transform.localScale = _ghostScale * scale;
        }

        // Oda uyursa Update durur: büyüyen kopya ekranda asılı kalmasın.
        private void OnDisable()
        {
            _popTime = -1f;
            if (_ghost != null) _ghost.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
            if (_hudAnchor != null) Destroy(_hudAnchor.gameObject);
        }
    }
}
