using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Assisted modda hedef işareti (docs/otomatik-nisan-plani.md §4a). Boşta iken hedefte büyük "Damga"; bir kol
    /// bağlanınca o sıkışıp kaybolur ve öbür kolun hedefinde küçüğü açılır. Hedefi <see cref="PlayerController.AutoTarget"/>
    /// belirler: işaretlenen node ile tutunulan node aynıdır.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class AssistedAimMarker : MonoBehaviour
    {
        [SerializeField] private AimMarkerSettingsSO settings;

        private PlayerController _player;
        private Transform _root;
        private AimMarkerView _first;
        private AimMarkerView _second;
        private Mesh _quad;
        private Sprite _pixel;
        private AimMarkerRules.Sides _firstSides;
        private AimMarkerRules.Sides _secondSides;

        /// <summary>Ekranda görünen ana / ikinci işaretin yeri; görünmüyorsa null (testler için).</summary>
        public Vector2? PrimaryPosition => _first is { Visible: true } ? _first.Position : null;
        public Vector2? SecondaryPosition => _second is { Visible: true } ? _second.Position : null;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            if (settings == null || settings.RingMaterial == null || settings.Font == null)
            {
                Debug.LogError("[AssistedAimMarker] ayar, halka malzemesi ya da font atanmamış.", this);
                enabled = false;
                return;
            }

            // Dünya uzayında durur: oyuncunun dönüşü ve ölçeği işarete geçmesin.
            _root = new GameObject("AssistedAimMarker").transform;
            _root.SetParent(transform.parent, false);
            _quad = BuildQuad();
            _pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            _first = new AimMarkerView(settings, _root, "Primary", _quad, _pixel);
            _second = new AimMarkerView(settings, _root, "Secondary", _quad, _pixel);
        }

        private void OnDisable()
        {
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_root != null) _root.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (_root != null) Destroy(_root.gameObject);
            if (_quad != null) Destroy(_quad);
            if (_pixel != null) Destroy(_pixel);
        }

        private void LateUpdate()
        {
            if (_first == null) return;

            Transform target = _player.CurrentState is PlayerTransitionState ? null : _player.AutoTargetNode;
            Vector2? left = _player.LeftAnchor;
            Vector2? right = _player.RightAnchor;
            bool attached = left.HasValue || right.HasValue;

            AimMarkerRules.Sides sides = default;
            if (target != null && _player.AutoTarget.HasValue)
            {
                Vector2? held = left ?? right;
                bool isHeld = held.HasValue && Vector2.Distance(held.Value, _player.AutoTarget.Value)
                    < _player.Stats.NodeCoincidenceThreshold;
                sides = AimMarkerRules.Evaluate(left.HasValue, right.HasValue, _player.IsInNormalGround,
                    PlayerController.IsAimOverride(_player.Input.RightStick), isHeld, _player.CanSlingshot);
                // Atılabilecek kol yoksa (ör. sağ stick eğik, sol bağlı) ikinci işaret gösterilmez.
                if (attached && !sides.Any) target = null;
            }
            else
            {
                target = null;
            }

            if (target == null)
            {
                _first.Hide();
                _second.Hide();
            }
            else if (attached)
            {
                _first.Collapse();
                _second.Show(target);
                _secondSides = sides;
            }
            else
            {
                _second.Hide();
                _first.Show(target);
                _firstSides = sides;
            }

            // Tutorial zamanı yavaşlatsa da işaret aynı hızda oynar.
            float dt = Time.unscaledDeltaTime;
            float time = Time.unscaledTime;
            _first.Tick(dt, time, _firstSides, 1f, 1f);
            _second.Tick(dt, time, _secondSides, settings.SecondScale, settings.SecondAlpha);
        }

        private static Mesh BuildQuad()
        {
            var mesh = new Mesh { name = "AimMarkerQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            return mesh;
        }
    }
}
