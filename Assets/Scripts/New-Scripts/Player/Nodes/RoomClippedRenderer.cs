using New_Scripts.LevelChange;
using UnityEngine;

namespace New_Scripts.Player.Nodes
{
    /// <summary>
    /// Node halkasını kendi odasının dünya dikdörtgeninde kırpar: shader'a _RoomClipRect yazar (yalnızca görsel).
    /// Node odanın içinde hareket etse de oda değişmez, bu yüzden her karede yazmaz.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class RoomClippedRenderer : MonoBehaviour
    {
        private static readonly int RoomClipRectId = Shader.PropertyToID("_RoomClipRect");
        private static readonly Vector4 NoClipRect = new Vector4(-100000f, -100000f, 100000f, 100000f);

        [Tooltip("Kapalıysa halka odanın dışına (komşu odaya) taşar.")]
        [SerializeField] private bool clipToRoom = true;

        private MaterialPropertyBlock _block;
        private bool _started;
        private bool _warned;

        // İlk açılışta oda collider'ı henüz hazır olmayabilir; ilk yazım Start'ta, sonraki uyanışlarda OnEnable'da.
        private void OnEnable()
        {
            if (_started) Apply();
        }

        private void Start()
        {
            _started = true;
            Apply();
        }

        private void Apply()
        {
            if (!clipToRoom)
            {
                Write(NoClipRect);
                return;
            }

            Room room = GetComponentInParent<Room>();
            Collider2D roomBounds = room != null ? room.RoomBounds : null;
            Bounds bounds = roomBounds != null ? roomBounds.bounds : default;

            if (bounds.size.x <= 0f || bounds.size.y <= 0f)
            {
                if (!_warned) Debug.LogWarning($"{name}: oda sınırı bulunamadı, halka kırpılmayacak.", this);
                _warned = true;
                return;
            }

            Write(new Vector4(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y));
        }

        private void Write(Vector4 rect)
        {
            Renderer target = GetComponent<Renderer>();
            _block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(_block); // SpiralNode gibi diğer yazarların değerleri korunur
            _block.SetVector(RoomClipRectId, rect);
            target.SetPropertyBlock(_block);
        }
    }
}
