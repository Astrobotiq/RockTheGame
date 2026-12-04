using New_Scripts.Player.Nodes.Rotation;
using UnityEngine;

namespace New_Scripts.Gravity
{
    /// <summary>
    /// Node görseli (G): node'un görsel çocuğunda durur, merkezde bir quad kurar (UV = node merkezinden dünya birimi,
    /// -quadSize/2..+quadSize/2). Shader (<c>RockTheGame/Gravity/Node</c>) property'leri (<see cref="MaterialPropertyBlock"/>):
    /// <c>_Progress</c> (0..1, <see cref="FullRotationNode.Progress"/>, her karede), <c>_NotchBase</c> / <c>_TurnSign</c>
    /// (<see cref="FullRotationNode.StartAngle"/> / <see cref="FullRotationNode.IsClockwise"/>, her karede; shader'ın y-aşağı
    /// uzayına çevrilmiş: açı -StartAngle, saat yönü +1), <c>_Direction</c> / <c>_PrevDirection</c> / <c>_FlipTime</c>
    /// (atanmış bölgeden, <see cref="GravityZoneVisual"/> ile aynı anlam), <c>_HealTime</c> (çevrilme turu tamamlayarak
    /// geldiyse o an; delikler 0.22 sn açık kalıp kapanır).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class GravityNodeVisual : MonoBehaviour
    {
        // Çevrilme anında ilerleme bunun üstündeyse çevrilmeyi bu node'un turu başlatmıştır (delikler kapanana dek açık kalır).
        private const float CompletedProgress = 0.9f;

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int DirectionId = Shader.PropertyToID("_Direction");
        private static readonly int PrevDirectionId = Shader.PropertyToID("_PrevDirection");
        private static readonly int FlipTimeId = Shader.PropertyToID("_FlipTime");
        private static readonly int NotchBaseId = Shader.PropertyToID("_NotchBase");
        private static readonly int TurnSignId = Shader.PropertyToID("_TurnSign");
        private static readonly int HealTimeId = Shader.PropertyToID("_HealTime");

        [Tooltip("Boşsa üst objelerden aranır.")]
        [SerializeField] private FullRotationNode node;
        [Tooltip("Node'un çevirdiği bölge (GravityFlipRotationEffect.zone ile aynı).")]
        [SerializeField] private GravityZone zone;
        [Tooltip("Quad kenar uzunluğu (birim).")]
        [SerializeField] private float quadSize = 6f;
        [SerializeField] private string sortingLayerName = "Default";
        [SerializeField] private int sortingOrder = 5;

        private readonly GravityFlipState _state = new GravityFlipState();
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private MaterialPropertyBlock _block;
        private float _lastFlipTime = GravityFlipState.NoFlip;
        private float _healTime = GravityFlipState.NoFlip;

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _renderer.sortingLayerName = sortingLayerName;
            _renderer.sortingOrder = sortingOrder;
            _block = new MaterialPropertyBlock();
            if (node == null) node = GetComponentInParent<FullRotationNode>();
            BuildQuad();
        }

        private void OnEnable()
        {
            _state.Changed += ApplyState;
            _state.Bind(zone);
            _lastFlipTime = _state.FlipTime;
            _healTime = GravityFlipState.NoFlip;
            ApplyState();
        }

        private void OnDisable()
        {
            _state.Changed -= ApplyState;
            _state.Unbind();
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        private void LateUpdate()
        {
            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(ProgressId, node != null ? node.Progress : 0f);
            // Unity (y yukarı) -> shader (y aşağı): açının işareti ve dönüş yönü ters.
            _block.SetFloat(NotchBaseId, node != null ? -node.StartAngle : 0f);
            _block.SetFloat(TurnSignId, node == null || node.IsClockwise ? 1f : -1f);
            _renderer.SetPropertyBlock(_block);
        }

        private void ApplyState()
        {
            // Yeni bir çevrilme geldiyse: tur tamamlanarak mı geldi (delikler açık kalmalı) yoksa başka yerden mi.
            if (_state.FlipTime != _lastFlipTime)
            {
                _lastFlipTime = _state.FlipTime;
                bool byThisNode = node != null && node.Progress >= CompletedProgress;
                _healTime = byThisNode && _state.FlipTime > GravityFlipState.NoFlip ? _state.FlipTime : GravityFlipState.NoFlip;
            }

            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(DirectionId, _state.Direction);
            _block.SetFloat(PrevDirectionId, _state.PrevDirection);
            _block.SetFloat(FlipTimeId, _state.FlipTime);
            _block.SetFloat(HealTimeId, _healTime);
            _renderer.SetPropertyBlock(_block);
        }

        private void BuildQuad()
        {
            float h = quadSize * 0.5f;
            Vector3 s = transform.lossyScale;
            float ux = h * s.x, uy = h * s.y;

            _mesh = new Mesh { name = "GravityNodeVisual", hideFlags = HideFlags.HideAndDontSave };
            _mesh.vertices = new[] { new Vector3(-h, -h), new Vector3(h, -h), new Vector3(-h, h), new Vector3(h, h) };
            _mesh.uv = new[] { new Vector2(-ux, -uy), new Vector2(ux, -uy), new Vector2(-ux, uy), new Vector2(ux, uy) };
            _mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }
    }
}
