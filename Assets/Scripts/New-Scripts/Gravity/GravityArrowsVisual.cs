using UnityEngine;

namespace New_Scripts.Gravity
{
    /// <summary>
    /// Yer tutucu bölge görseli: bölgenin boyutunda bir quad, shader yerçekimi yönünde kayan oklar çizer
    /// (mavi aşağı, kırmızı yukarı). Bölgeyle aynı objede durur; son görünüş ayrı bir #art işidir.
    /// </summary>
    [RequireComponent(typeof(GravityZone), typeof(MeshFilter), typeof(MeshRenderer))]
    public class GravityArrowsVisual : MonoBehaviour
    {
        private static readonly int DirectionId = Shader.PropertyToID("_Direction");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private Color downColor = new Color(0.2f, 0.5f, 1f, 0.35f);
        [SerializeField] private Color upColor = new Color(1f, 0.25f, 0.2f, 0.35f);
        [SerializeField] private string sortingLayerName = "Background";
        [SerializeField] private int sortingOrder = 10;

        private GravityZone _zone;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _zone = GetComponent<GravityZone>();
            _renderer = GetComponent<MeshRenderer>();
            _renderer.sortingLayerName = sortingLayerName;
            _renderer.sortingOrder = sortingOrder;
            _block = new MaterialPropertyBlock();
            BuildQuad(GetComponent<BoxCollider2D>());
        }

        // Oda uyanınca bölgenin o anki yönüyle başlar.
        private void OnEnable()
        {
            _zone.DirectionChanged += Apply;
            Apply(_zone);
        }

        private void OnDisable() => _zone.DirectionChanged -= Apply;

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        private void Apply(GravityZone zone)
        {
            bool up = zone.Current == GravityDirection.Up;
            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(DirectionId, zone.Current.ToSign());
            _block.SetColor(ColorId, up ? upColor : downColor);
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>Köşeler yerel uzayda; UV sol-alt köşeden dünya birimi (ok boyutu bölge boyutundan bağımsız).</summary>
        private void BuildQuad(BoxCollider2D box)
        {
            Vector2 min = box.offset - box.size * 0.5f;
            Vector2 max = box.offset + box.size * 0.5f;
            Vector2 units = Vector2.Scale(box.size, transform.lossyScale);

            _mesh = new Mesh { name = "GravityArrows", hideFlags = HideFlags.HideAndDontSave };
            _mesh.vertices = new Vector3[] { min, new Vector2(max.x, min.y), new Vector2(min.x, max.y), max };
            _mesh.uv = new[] { Vector2.zero, new Vector2(units.x, 0f), new Vector2(0f, units.y), units };
            _mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }
    }
}
