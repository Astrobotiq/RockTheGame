using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Platform
{
    /// <summary>
    /// Tek yönlü platformun "şekerci tentesi" görselini (<c>Sprites/OneWayAwning</c>) sürer. Collider'dan aşağı taşan
    /// Visual alt objesine konur. Oyuncu platforma değmeye başlayınca (alttan geçiş ya da iniş) shader'a vuruş verir;
    /// yerçekimi dönünce Visual'ı aynalayıp basılan yüzeyi oyuncunun indiği kenarda tutar. Yalnızca görsel:
    /// collider ve oyuncu koduna dokunmaz.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class OneWayAwning : MonoBehaviour
    {
        private static readonly int HitXId = Shader.PropertyToID("_HitX");
        private static readonly int HitAgeId = Shader.PropertyToID("_HitAge");
        private static readonly int HitStrengthId = Shader.PropertyToID("_HitStrength");

        [Tooltip("Boşsa üst objedeki BoxCollider2D.")]
        [SerializeField] private BoxCollider2D platform;
        [Tooltip("Temas sayılan ek pay. Duran oyuncu yüzeyden 0.07 birime kadar yukarıda kalabilir (skin + groundedDistance).")]
        [SerializeField] private float contactMargin = 0.1f;
        [Tooltip("Alttan (yüzeye ters taraftan) geçiş vuruşu.")]
        [SerializeField] private float passStrength = 1f;
        [Tooltip("Üstüne iniş vuruşu.")]
        [SerializeField] private float landStrength = 0.6f;

        /// <summary>Başlayan temas sayısı (testler için).</summary>
        public int HitCount { get; private set; }
        public float HitStrength { get; private set; }
        /// <summary>Son vuruştan beri geçen süre; vuruş yoksa sonsuz.</summary>
        public float HitAge { get; private set; } = float.PositiveInfinity;

        private SpriteRenderer _renderer;
        private MaterialPropertyBlock _block;
        private PlayerController _player;
        private float _nextPlayerSearch;
        private Vector3 _restPosition;
        private Vector3 _restScale;
        private float _hitX;
        private bool _wasTouching;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _block = new MaterialPropertyBlock();
            if (platform == null) platform = GetComponentInParent<BoxCollider2D>();
            _restPosition = transform.localPosition;
            _restScale = transform.localScale;
        }

        // Oda uyuyunca ya da obje kapanınca yarım kalan vuruş donuk kalmasın.
        private void OnDisable()
        {
            HitAge = float.PositiveInfinity;
            _wasTouching = false;
        }

        private void FixedUpdate()
        {
            if (platform == null || !FindPlayer()) return;

            Bounds area = platform.bounds;
            area.Expand(contactMargin * 2f);
            Bounds body = _player.PlayerCollider.bounds;
            // 2B karşılaştırma: z'ler farklı olabilir, Bounds.Intersects z'ye de bakar.
            bool touching = body.min.x <= area.max.x && body.max.x >= area.min.x
                            && body.min.y <= area.max.y && body.max.y >= area.min.y;

            if (touching && !_wasTouching)
            {
                HitCount++;
                HitStrength = _player.Velocity.y * _player.GravitySign > 0f ? passStrength : landStrength;
                HitAge = 0f;
                _hitX = Mathf.Clamp(body.center.x, platform.bounds.min.x, platform.bounds.max.x) - platform.bounds.center.x;
            }

            _wasTouching = touching;
        }

        private void LateUpdate()
        {
            HitAge += Time.deltaTime; // pause'da durur

            if (FindPlayer())
            {
                float sign = _player.GravitySign;
                transform.localPosition = new Vector3(_restPosition.x, _restPosition.y * sign, _restPosition.z);
                transform.localScale = new Vector3(_restScale.x, _restScale.y * sign, _restScale.z);
            }

            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(HitXId, _hitX);
            _block.SetFloat(HitAgeId, Mathf.Min(HitAge, 100f));
            _block.SetFloat(HitStrengthId, HitStrength);
            _renderer.SetPropertyBlock(_block);
        }

        private bool FindPlayer()
        {
            if (_player == null && Time.unscaledTime >= _nextPlayerSearch)
            {
                _player = FindFirstObjectByType<PlayerController>();
                _nextPlayerSearch = Time.unscaledTime + 0.5f;
            }

            return _player != null && _player.PlayerCollider != null;
        }
    }
}
