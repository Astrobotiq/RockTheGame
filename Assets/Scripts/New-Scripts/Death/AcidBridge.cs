using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Havuz yüzeyi ile tehlike kabuğu arasındaki piksel asit köprüsünün görseli (collider yok).
    /// Havuzun child'ı olarak AcidReaction bir kez oluşturur. Renkler havuz materyalinden, piksel ızgarası
    /// havuzunkiyle aynı. Havuzun ve kabuğun arkasında çizilir: iki ucu da onların altında kaybolur.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AcidBridge : MonoBehaviour
    {
        private static readonly int EndsId = Shader.PropertyToID("_BridgeEnds");
        private static readonly int ShapeId = Shader.PropertyToID("_BridgeShape");
        private static readonly int GridOriginId = Shader.PropertyToID("_GridOrigin");
        private static readonly int AcidColorId = Shader.PropertyToID("_AcidColor");
        private static readonly int FoamColorId = Shader.PropertyToID("_FoamColor");

        // Yüzey dalgası köprünün altını açmasın diye quad havuzun içine bu kadar iner (birim).
        private const float BelowSurface = 0.25f;

        private SpriteRenderer _renderer;
        private MaterialPropertyBlock _block;

        public void Hide()
        {
            if (_renderer != null) _renderer.enabled = false;
        }

        public void Show(SpriteRenderer pool, Vector2 gridOrigin, float pixelsPerUnit, Vector2 bottom, Vector2 top,
            float bottomWidth, float neckWidth, float topWidth)
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            _renderer.sprite = pool.sprite;
            _renderer.sortingLayerID = pool.sortingLayerID;
            _renderer.sortingOrder = pool.sortingOrder - 1;

            float widest = Mathf.Max(bottomWidth, Mathf.Max(neckWidth, topWidth));
            float margin = 2f / pixelsPerUnit;
            Vector2 min = new Vector2(Mathf.Min(bottom.x, top.x) - widest * 0.5f - margin, bottom.y - BelowSurface);
            Vector2 max = new Vector2(Mathf.Max(bottom.x, top.x) + widest * 0.5f + margin,
                Mathf.Max(top.y, bottom.y) + margin);

            Vector3 parent = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            Vector3 sprite = pool.sprite.bounds.size;
            transform.position = new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, pool.transform.position.z);
            transform.rotation = Quaternion.identity;
            transform.localScale = new Vector3((max.x - min.x) / (sprite.x * Mathf.Abs(parent.x)),
                (max.y - min.y) / (sprite.y * Mathf.Abs(parent.y)), 1f);

            _block ??= new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(EndsId, new Vector4(bottom.x, bottom.y, top.x, top.y));
            _block.SetVector(ShapeId, new Vector4(bottomWidth * 0.5f, neckWidth * 0.5f, topWidth * 0.5f, pixelsPerUnit));
            _block.SetVector(GridOriginId, gridOrigin);
            Material material = pool.sharedMaterial;
            _block.SetColor(AcidColorId, material.GetColor(AcidColorId));
            _block.SetColor(FoamColorId, material.GetColor(FoamColorId));
            _renderer.SetPropertyBlock(_block);
            _renderer.enabled = true;
        }
    }
}
