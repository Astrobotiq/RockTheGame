using UnityEngine;

namespace New_Scripts.Clockwork
{
    public enum ClockworkShape
    {
        Gear,
        SunDisc,
        SunFlames,
        SunSpikes,
        Beam,
        Body,
        Parchment
    }

    /// <summary>RockTheGame/Clockwork shader'ıyla çizilen tek parça. Quad'ı boyuna göre ölçekler.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ClockworkQuad : MonoBehaviour
    {
        private static readonly int ShapeId = Shader.PropertyToID("_Shape");
        private static readonly int SizeId = Shader.PropertyToID("_Size");
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int TeethId = Shader.PropertyToID("_Teeth");
        private static readonly int SpokesId = Shader.PropertyToID("_Spokes");
        private static readonly int ClipYId = Shader.PropertyToID("_ClipY");
        private static readonly int AmbientId = Shader.PropertyToID("_Ambient");

        [SerializeField] private ClockworkShape shape;
        [Tooltip("Maket pikseli; 720 px = bir ekran yüksekliği. Çarklarda diş sayısından hesaplanır.")]
        [SerializeField] private Vector2 sizePx = new Vector2(200f, 200f);
        [SerializeField] private Color fill = Color.white;

        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private int _teeth = 24;
        private int _spokes;
        private float _clipY = -100000f;
        private Color _ambient = Color.white;

        private void OnEnable() => Apply();

        private void OnValidate() => Apply();

        public void SetGear(int teeth, int spokes)
        {
            _teeth = teeth;
            _spokes = spokes;
            float tipPx = ClockworkMath.PitchRadiusPx(teeth) + ClockworkMath.ModulePx;
            sizePx = Vector2.one * (2f * (tipPx + 20f)); // gölge ve pergel izlerine pay
            Apply();
        }

        /// <summary>Bu dünya yüksekliğinin altı çizilmez (güneş ufkun altında batar).</summary>
        public void SetHorizon(float worldY)
        {
            if (Mathf.Approximately(worldY, _clipY)) return;
            _clipY = worldY;
            Apply();
        }

        /// <summary>Gökyüzü tonuyla çarpar. Güneşin kendisi hep canlı kalır.</summary>
        public void SetAmbient(Color ambient)
        {
            if (shape is ClockworkShape.SunDisc or ClockworkShape.SunFlames or ClockworkShape.SunSpikes) return;
            if (ambient == _ambient) return;
            _ambient = ambient;
            Apply();
        }

        public void Apply()
        {
            if (_renderer == null) _renderer = GetComponent<MeshRenderer>();
            _block ??= new MaterialPropertyBlock();

            Vector2 size = sizePx * ClockworkMath.UnitsPerPixel;
            transform.localScale = new Vector3(size.x, size.y, 1f);

            _block.SetFloat(ShapeId, (float)shape);
            _block.SetVector(SizeId, sizePx);
            _block.SetColor(FillId, fill);
            _block.SetFloat(TeethId, _teeth);
            _block.SetFloat(SpokesId, _spokes);
            _block.SetFloat(ClipYId, _clipY);
            _block.SetColor(AmbientId, _ambient);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
