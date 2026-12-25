using System.Collections.Generic;
using New_Scripts.Animation;
using New_Scripts.Pause;
using New_Scripts.Player.IFramePauseable;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace New_Scripts.Platform
{
    /// <summary>
    /// Takas bloğunun pullu kumaş görünümü (Efekt Stüdyosu "takas"): iki çerçevenin yerine birer quad, hücre durumu
    /// hücre başına bir pikselden okunur (RockTheGame/SwapScales). Collider Tilemap'te kalır; burası yalnız görünüm.
    /// Çevrilen pul yokken iş yapmaz.
    /// </summary>
    public sealed class SwapScalesView : MonoBehaviour
    {
        public const string MaterialPath = "VFX/M_SwapScales";
        private const float NoChange = -100f;

        private static readonly int StateId = Shader.PropertyToID("_State");
        private static readonly int GridId = Shader.PropertyToID("_Grid");
        private static readonly int FrameId = Shader.PropertyToID("_Frame");
        private static readonly int ColorAId = Shader.PropertyToID("_ColorA");
        private static readonly int ColorBId = Shader.PropertyToID("_ColorB");
        private static readonly int NowId = Shader.PropertyToID("_Now");

        private readonly MeshRenderer[] _quads = new MeshRenderer[2];
        private Texture2D _state;
        private Color[] _pixels;
        private Mesh _mesh;
        private MaterialPropertyBlock _block;
        private float _flipTime, _clock, _until;
        private int _cols;
        private int _cellsPerScale;

        /// <returns>Materyal yoksa null: Tilemap görünümü olduğu gibi kalır.</returns>
        public static SwapScalesView Create(Transform parent, Tilemap frameA, Tilemap frameB, int cols, int rows,
            float cellSize, Color colorA, Color colorB)
        {
            var material = Resources.Load<Material>(MaterialPath);
            if (material == null) return null;

            var view = parent.gameObject.AddComponent<SwapScalesView>();
            view._cols = cols;
            view._flipTime = material.GetFloat("_FlipTime");
            view._cellsPerScale = Mathf.Max(1, Mathf.RoundToInt(material.GetFloat("_Pitch") / cellSize));
            view._state = new Texture2D(cols, rows, TextureFormat.RGBAFloat, false, true)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            view._pixels = new Color[cols * rows];
            for (int i = 0; i < view._pixels.Length; i++) view._pixels[i] = new Color(0f, 0f, NoChange, 0f);
            view._block = new MaterialPropertyBlock();
            view._mesh = QuadMesh(cols * cellSize, rows * cellSize);

            var frames = new[] { frameA, frameB };
            for (int i = 0; i < 2; i++)
            {
                if (frames[i].TryGetComponent(out TilemapRenderer tiles)) tiles.enabled = false;
                var go = new GameObject("Scales");
                go.transform.SetParent(frames[i].transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = view._mesh;
                var quad = go.AddComponent<MeshRenderer>();
                quad.sharedMaterial = material;
                quad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                quad.receiveShadows = false;
                view._block.Clear();
                view._block.SetTexture(StateId, view._state);
                view._block.SetVector(GridId, new Vector4(cols, rows, cellSize, 0f));
                view._block.SetFloat(FrameId, i);
                view._block.SetColor(ColorAId, colorA);
                view._block.SetColor(ColorBId, colorB);
                quad.SetPropertyBlock(view._block);
                view._quads[i] = quad;
            }

            view.enabled = false;
            return view;
        }

        /// <param name="animate">false: pullar çevrilmeden yerine oturur (açılış, ölüm sıfırlaması).</param>
        public void Apply(SwapBlockGrid grid, IReadOnlyCollection<Vector2Int> changed, bool animate)
        {
            // Gecikme, bu anda cerceve degistiren hucrelerin orta pul satirindan olculur.
            int minRow = int.MaxValue, maxRow = int.MinValue;
            if (animate)
                foreach (var cell in changed)
                {
                    float to = grid.SideOf(cell) == SwapBlockSide.A ? 0f : 1f;
                    if (_pixels[cell.y * _cols + cell.x].r == to) continue;
                    int row = cell.y / _cellsPerScale;
                    minRow = Mathf.Min(minRow, row);
                    maxRow = Mathf.Max(maxRow, row);
                }

            float longest = 0f;
            foreach (var cell in changed)
            {
                int i = cell.y * _cols + cell.x;
                float side = grid.SideOf(cell) == SwapBlockSide.A ? 0f : 1f;
                // Yalnız çerçeve değiştiren hücre çevrilir; bekleyen hücrenin katılaşması çevirme değildir.
                bool flips = animate && _pixels[i].r != side;
                float since = !animate ? NoChange : flips ? _clock : _pixels[i].b;
                float delay = !animate ? 0f
                    : flips ? HazardFxMath.ScaleDelay(cell.y / _cellsPerScale, minRow, maxRow, _flipTime)
                    : _pixels[i].a;
                longest = Mathf.Max(longest, delay);
                _pixels[i] = new Color(side, grid.IsPending(cell) ? 1f : 0f, since, delay);
            }

            _state.SetPixels(_pixels);
            _state.Apply(false);
            if (!animate) return;
            _until = _clock + longest + _flipTime * 2.2f;
            enabled = true;
        }

        private void LateUpdate()
        {
            if (!HitStopEvents.IsActive && !PauseManager.BlocksGameplay) _clock += Time.deltaTime;
            foreach (var quad in _quads)
            {
                quad.GetPropertyBlock(_block);
                _block.SetFloat(NowId, _clock);
                quad.SetPropertyBlock(_block);
            }

            if (_clock >= _until) enabled = false;
        }

        private static Mesh QuadMesh(float width, float height)
        {
            var mesh = new Mesh { name = "SwapScales", hideFlags = HideFlags.DontSave };
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f), new Vector3(width, 0f), new Vector3(width, height), new Vector3(0f, height)
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            return mesh;
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                Destroy(_state);
                Destroy(_mesh);
            }
            else
            {
                DestroyImmediate(_state);
                DestroyImmediate(_mesh);
            }
        }
    }
}
