using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Gravity
{
    /// <summary>
    /// Bölge görseli (G): bölgenin boyutunda bir quad kurar ve materyaldeki <c>RockTheGame/Gravity/Zone</c> shader'ına
    /// yön/çevrilme durumunu verir. Bölgeyle aynı objede durur; UV sol-alt köşeden dünya birimidir.
    /// Shader property'leri (hepsi <see cref="MaterialPropertyBlock"/> ile): <c>_Direction</c> (+1 aşağı, -1 yukarı),
    /// <c>_PrevDirection</c>, <c>_FlipTime</c> (<see cref="Time.time"/> ile aynı saat, shader'da <c>_Time.y</c>),
    /// <c>_ZoneSize</c> (xy, birim), <c>_BoundaryEdges</c> (x sol, y sağ, z alt, w üst; 1 = sınır işareti çiz),
    /// <c>_WaveOrigin</c>/<c>_WaveOriginMode</c>/<c>_WaveDir</c> (dalga merkezi: node ise nokta, değilse sınır kenarından çizgi),
    /// <c>_Clear0.._Clear3</c> (üçgenlerin silindiği daireler: xy bölge UV'sinde, z yarıçap).
    /// </summary>
    [RequireComponent(typeof(GravityZone), typeof(MeshFilter), typeof(MeshRenderer))]
    public class GravityZoneVisual : MonoBehaviour
    {
        private const int MaxClear = 4;

        private static readonly int DirectionId = Shader.PropertyToID("_Direction");
        private static readonly int PrevDirectionId = Shader.PropertyToID("_PrevDirection");
        private static readonly int FlipTimeId = Shader.PropertyToID("_FlipTime");
        private static readonly int ZoneSizeId = Shader.PropertyToID("_ZoneSize");
        private static readonly int BoundaryEdgesId = Shader.PropertyToID("_BoundaryEdges");
        private static readonly int WaveOriginId = Shader.PropertyToID("_WaveOrigin");
        private static readonly int WaveOriginModeId = Shader.PropertyToID("_WaveOriginMode");
        private static readonly int WaveDirId = Shader.PropertyToID("_WaveDir");
        private static readonly int[] ClearIds =
        {
            Shader.PropertyToID("_Clear0"), Shader.PropertyToID("_Clear1"),
            Shader.PropertyToID("_Clear2"), Shader.PropertyToID("_Clear3"),
        };

        [Tooltip("Dalganın çıktığı nokta (node). Boşsa ilk sınır kenarından çizgi dalgası yayılır.")]
        [SerializeField] private Transform waveOrigin;
        [Tooltip("x sol, y sağ, z alt, w üst; 1 = bu kenarda sınır işareti çiz.")]
        [SerializeField] private Vector4 boundaryEdges = new Vector4(1f, 1f, 0f, 0f);
        [Tooltip("Çevresinde üçgenlerin silindiği objeler (en fazla 4; diğer node'lar, gökkuşağı). waveOrigin atanmışsa o otomatik ilk daire olur.")]
        [SerializeField] private Transform[] clearAround;
        [Tooltip("Temiz alan yarıçapı (birim); kenarda 1 birimde üçgenler geri gelir.")]
        [SerializeField] private float clearRadius = 2.4f;
        [SerializeField] private string sortingLayerName = "Background";
        [SerializeField] private int sortingOrder = 10;

        private readonly GravityFlipState _state = new GravityFlipState();
        private GravityZone _zone;
        private BoxCollider2D _box;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private MaterialPropertyBlock _block;
        private Vector2 _min;
        private Vector2 _units;
        private Vector2 _crossPoint;
        private float _crossTime = -1000f;

        private const float CrossEdgeReach = 2f;
        private const float CrossMinSpeed = 2f;
        private const float CrossFlipQuiet = 0.6f;
        private static readonly int CrossPointId = Shader.PropertyToID("_CrossPoint");
        private static readonly int CrossTimeId = Shader.PropertyToID("_CrossTime");

        private void Awake()
        {
            _zone = GetComponent<GravityZone>();
            _box = GetComponent<BoxCollider2D>();
            _renderer = GetComponent<MeshRenderer>();
            _renderer.sortingLayerName = sortingLayerName;
            _renderer.sortingOrder = sortingOrder;
            _block = new MaterialPropertyBlock();
            BuildQuad();
        }

        private void OnEnable()
        {
            _state.Changed += Apply;
            _state.Bind(_zone);
            Apply();
        }

        private void OnDisable()
        {
            _state.Changed -= Apply;
            _state.Unbind();
        }

        private void OnTriggerEnter2D(Collider2D other) => Cross(other);

        private void OnTriggerExit2D(Collider2D other) => Cross(other);

        /// <summary>Oyuncu isaretli bir sinir kenarindan hareket halinde gectiyse ucgen dalgasini baslatir (yalniz gorsel).</summary>
        private void Cross(Collider2D other)
        {
            if (!other.TryGetComponent(out PlayerController player)) return;
            if (player.Velocity.sqrMagnitude < CrossMinSpeed * CrossMinSpeed) return;
            if (GravityFlipState.Now - _state.FlipTime < CrossFlipQuiet) return;
            Vector2 uv = WorldToZoneUv(other.bounds.center);
            if (!NearMarkedEdge(uv, _units, boundaryEdges, CrossEdgeReach)) return;
            _crossPoint = uv;
            _crossTime = GravityFlipState.Now;
            Apply();
        }

        public static bool NearMarkedEdge(Vector2 uv, Vector2 size, Vector4 edges, float reach) =>
            edges.x > 0f && Mathf.Abs(uv.x) <= reach || edges.y > 0f && Mathf.Abs(size.x - uv.x) <= reach ||
            edges.z > 0f && Mathf.Abs(uv.y) <= reach || edges.w > 0f && Mathf.Abs(size.y - uv.y) <= reach;

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        private void Apply()
        {
            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(DirectionId, _state.Direction);
            _block.SetFloat(PrevDirectionId, _state.PrevDirection);
            _block.SetFloat(FlipTimeId, _state.FlipTime);
            _block.SetVector(ZoneSizeId, new Vector4(_units.x, _units.y, 0f, 0f));
            _block.SetVector(BoundaryEdgesId, boundaryEdges);
            // Cevrilme dalgasi gecis dalgasini ezer: ikisi ust uste binmez.
            if (_state.FlipTime > _crossTime) _crossTime = -1000f;
            _block.SetVector(CrossPointId, _crossPoint);
            _block.SetFloat(CrossTimeId, _crossTime);
            ApplyWave();
            ApplyClear();
            _renderer.SetPropertyBlock(_block);
        }

        private Vector2 WorldToZoneUv(Vector3 world)
        {
            Vector3 local = transform.InverseTransformPoint(world);
            return Vector2.Scale((Vector2)local - _min, transform.lossyScale);
        }

        /// <summary>
        /// Bölgeyi son çeviren node'dan, yoksa atanmış <see cref="waveOrigin"/>'den nokta dalgası; o da yoksa işaretli ilk
        /// sınır kenarından çizgi dalgası; hiçbiri yoksa bölge merkezinden nokta dalgası.
        /// </summary>
        private void ApplyWave()
        {
            Vector2 origin;
            Vector2 dir = Vector2.right;
            float mode = 1f;
            Transform source = _zone.LastFlipSource != null ? _zone.LastFlipSource : waveOrigin;
            if (source != null) { origin = WorldToZoneUv(source.position); mode = 0f; }
            else if (boundaryEdges.x > 0f) origin = new Vector2(0f, _units.y * 0.5f);
            else if (boundaryEdges.y > 0f) { origin = new Vector2(_units.x, _units.y * 0.5f); dir = Vector2.left; }
            else if (boundaryEdges.z > 0f) { origin = new Vector2(_units.x * 0.5f, 0f); dir = Vector2.up; }
            else if (boundaryEdges.w > 0f) { origin = new Vector2(_units.x * 0.5f, _units.y); dir = Vector2.down; }
            else { origin = _units * 0.5f; mode = 0f; }

            _block.SetVector(WaveOriginId, new Vector4(origin.x, origin.y, 0f, 0f));
            _block.SetFloat(WaveOriginModeId, mode);
            _block.SetVector(WaveDirId, new Vector4(dir.x, dir.y, 0f, 0f));
        }

        private void ApplyClear()
        {
            int n = 0;
            if (waveOrigin != null && n < MaxClear) SetClear(n++, waveOrigin);
            if (clearAround != null)
                for (int i = 0; i < clearAround.Length && n < MaxClear; i++)
                    if (clearAround[i] != null && clearAround[i] != waveOrigin) SetClear(n++, clearAround[i]);
            for (; n < MaxClear; n++) _block.SetVector(ClearIds[n], Vector4.zero);
        }

        private void SetClear(int index, Transform target)
        {
            Vector2 uv = WorldToZoneUv(target.position);
            _block.SetVector(ClearIds[index], new Vector4(uv.x, uv.y, clearRadius, 0f));
        }

        /// <summary>Köşeler yerel uzayda; UV sol-alt köşeden dünya birimi (boyuttan bağımsız desen).</summary>
        private void BuildQuad()
        {
            _min = _box.offset - _box.size * 0.5f;
            Vector2 max = _box.offset + _box.size * 0.5f;
            _units = Vector2.Scale(_box.size, transform.lossyScale);

            _mesh = new Mesh { name = "GravityZoneVisual", hideFlags = HideFlags.HideAndDontSave };
            _mesh.vertices = new Vector3[] { _min, new Vector2(max.x, _min.y), new Vector2(_min.x, max.y), max };
            _mesh.uv = new[] { Vector2.zero, new Vector2(_units.x, 0f), new Vector2(0f, _units.y), _units };
            _mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }
    }
}
