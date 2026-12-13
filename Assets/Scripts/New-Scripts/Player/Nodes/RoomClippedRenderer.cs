using New_Scripts.LevelChange;
using UnityEngine;

namespace New_Scripts.Player.Nodes
{
    /// <summary>
    /// Node halkasını kendi odasının dünya dikdörtgen(ler)inde kırpar: shader'a _RoomClipRect, ek alanlı odada
    /// _RoomClipRects dizisini yazar (yalnızca görsel).
    /// Node odanın içinde hareket etse de oda değişmez, bu yüzden her karede yazmaz.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class RoomClippedRenderer : MonoBehaviour
    {
        private static readonly int RoomClipRectId = Shader.PropertyToID("_RoomClipRect");
        private static readonly int RoomClipRectsId = Shader.PropertyToID("_RoomClipRects");
        private static readonly int RoomClipRectCountId = Shader.PropertyToID("_RoomClipRectCount");

        // RoomClip.cginc'teki dizi boyu; alanlar + dikiş köprüleri buna sığmalı.
        private const int MaxRects = 8;
        private const float BridgeHalf = 1f;
        private static readonly Vector4 NoClipRect = new Vector4(-100000f, -100000f, 100000f, 100000f);

        [Tooltip("Kapalıysa halka odanın dışına (komşu odaya) taşar.")]
        [SerializeField] private bool clipToRoom = true;

        private readonly Vector4[] _rects = new Vector4[MaxRects];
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
                Write(NoClipRect, 0);
                return;
            }

            Room room = GetComponentInParent<Room>();
            var areas = room != null ? room.Shape.Areas : null;

            if (areas == null || areas.Count == 0 || areas[0].width <= 0f || areas[0].height <= 0f)
            {
                if (!_warned) Debug.LogWarning($"{name}: oda sınırı bulunamadı, halka kırpılmayacak.", this);
                _warned = true;
                return;
            }

            if (areas.Count == 1)
            {
                Write(Pack(areas[0]), 0);
                return;
            }

            var rects = RoomGraph.ClipRects(areas, BridgeHalf);
            if (rects.Count > MaxRects && !_warned)
            {
                Debug.LogWarning($"{name}: oda {rects.Count} kırpma dikdörtgeni istiyor, ilk {MaxRects} tanesi kullanılıyor.", this);
                _warned = true;
            }

            int count = Mathf.Min(rects.Count, MaxRects);
            for (int i = 0; i < MaxRects; i++) _rects[i] = i < count ? Pack(rects[i]) : Vector4.zero;
            Write(Pack(areas[0]), count);
        }

        private static Vector4 Pack(Rect r) => new Vector4(r.xMin, r.yMin, r.xMax, r.yMax);

        private void Write(Vector4 rect, int count)
        {
            Renderer target = GetComponent<Renderer>();
            _block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(_block); // SpiralNode gibi diğer yazarların değerleri korunur
            _block.SetVector(RoomClipRectId, rect);
            _block.SetFloat(RoomClipRectCountId, count);
            if (count > 0) _block.SetVectorArray(RoomClipRectsId, _rects); // hep sabit boy
            target.SetPropertyBlock(_block);
        }
    }
}
