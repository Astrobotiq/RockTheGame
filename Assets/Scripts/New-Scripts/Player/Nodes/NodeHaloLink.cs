using System.Collections.Generic;
using New_Scripts.LevelChange;
using UnityEngine;

namespace New_Scripts.Player.Nodes
{
    /// <summary>
    /// Yan yana node halkalarını birbirine bağlar (yalnızca görsel, docs/dunya-etkilesimi-plani.md Bölüm B).
    /// Her halka kendi komşularını bulur ve shader'a MaterialPropertyBlock ile yazar; yapışkanlık (_K) ve
    /// karışım halka materyalinde. Komşu yokken _Self.z = 0 yazılır ve shader eski görüntüyü çizer.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class NodeHaloLink : MonoBehaviour
    {
        [Tooltip("Boyunda karışan renk (materyalde _TintMix ile). Varsayılan: ramp'in dış halkası.")]
        [SerializeField] private Color tint = new Color32(0xEE, 0x72, 0x84, 0xFF);

        private static readonly int SelfId = Shader.PropertyToID("_Self");
        private static readonly int SelfTintId = Shader.PropertyToID("_SelfTint");
        private static readonly int NbrId = Shader.PropertyToID("_Nbr");
        private static readonly int NbrTintId = Shader.PropertyToID("_NbrTint");
        private static readonly int OuterRadiusId = Shader.PropertyToID("_OuterRadius");
        private static readonly int InnerRadiusId = Shader.PropertyToID("_InnerRadius");
        private static readonly int StickinessId = Shader.PropertyToID("_K");

        // Etkin halkalar. Sayıları az (sahnede onlarca, uyanık odalarda birkaç): her karede taramak ucuz.
        private static readonly List<NodeHaloLink> Active = new List<NodeHaloLink>();
        private static readonly List<NodeHaloLink> Others = new List<NodeHaloLink>();
        private static readonly List<NodeHaloLinkMath.Halo> Candidates = new List<NodeHaloLinkMath.Halo>();
        private static readonly int[] Selected = new int[NodeHaloLinkMath.MaxNeighbours];
        private static int _nextId;

        private SpriteRenderer _renderer;
        private MaterialPropertyBlock _block;
        private int _id;
        private int _room;

        // MPB dizisinin boyu ilk yazımda kilitlenir: her zaman sabit boy (boş yuva z = 0).
        private readonly Vector4[] _neighbours = new Vector4[NodeHaloLinkMath.MaxNeighbours];
        private readonly Vector4[] _neighbourTints = new Vector4[NodeHaloLinkMath.MaxNeighbours];
        private readonly Vector4[] _writtenNeighbours = new Vector4[NodeHaloLinkMath.MaxNeighbours];
        private readonly Vector4[] _writtenNeighbourTints = new Vector4[NodeHaloLinkMath.MaxNeighbours];
        private Vector4 _writtenSelf;
        private bool _written;

        // Tutunma/bırakma dalgası: halkayı taşıyan her node'a, prefab'a dokunmadan.
        private void Start() => NodeRingWave.Attach(_renderer);

        private void OnEnable()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_id == 0) _id = ++_nextId;
            Room room = GetComponentInParent<Room>();
            _room = room != null ? room.GetInstanceID() : 0;
            _written = false;
            Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        private void LateUpdate()
        {
            if (!_renderer.enabled || !TryGetHalo(out NodeHaloLinkMath.Halo self, out float width)) return;

            Others.Clear();
            Candidates.Clear();
            foreach (NodeHaloLink other in Active)
            {
                if (other == this || !other._renderer.enabled) continue;
                if (!other.TryGetHalo(out NodeHaloLinkMath.Halo halo, out _)) continue;
                Others.Add(other);
                Candidates.Add(halo);
            }

            float stickiness = _renderer.sharedMaterial.GetFloat(StickinessId);
            int count = NodeHaloLinkMath.SelectNeighbours(self, Candidates, stickiness, Selected);

            for (int i = 0; i < NodeHaloLinkMath.MaxNeighbours; i++)
            {
                if (i >= count)
                {
                    _neighbours[i] = Vector4.zero;
                    _neighbourTints[i] = Vector4.zero;
                    continue;
                }

                NodeHaloLink other = Others[Selected[i]];
                other.TryGetHalo(out NodeHaloLinkMath.Halo halo, out float otherWidth);
                _neighbours[i] = new Vector4(halo.Centre.x, halo.Centre.y, halo.Radius, halo.Id);
                _neighbourTints[i] = new Vector4(other.tint.r, other.tint.g, other.tint.b, otherWidth);
            }

            Vector4 packedSelf = count > 0
                ? new Vector4(self.Centre.x, self.Centre.y, self.Radius, self.Id)
                : Vector4.zero;
            Write(packedSelf, new Vector4(tint.r, tint.g, tint.b, width));
        }

        /// <summary>Halkanın dünya merkezi, dış yarıçapı ve genişliği. Dönen node'un yarıçapı oynadığı için her karede okunur.</summary>
        private bool TryGetHalo(out NodeHaloLinkMath.Halo halo, out float width)
        {
            halo = default;
            width = 0f;
            Material material = _renderer.sharedMaterial;
            Sprite sprite = _renderer.sprite;
            if (material == null || sprite == null) return false;

            float worldPerUv = sprite.rect.width / sprite.pixelsPerUnit * Mathf.Abs(transform.lossyScale.x);
            float outer = material.GetFloat(OuterRadiusId) * worldPerUv;
            width = outer - material.GetFloat(InnerRadiusId) * worldPerUv;
            halo = new NodeHaloLinkMath.Halo { Id = _id, Room = _room, Centre = transform.position, Radius = outer };
            return outer > 0f;
        }

        private void Write(Vector4 self, Vector4 selfTint)
        {
            if (_written && _writtenSelf == self && Same(_neighbours, _writtenNeighbours)
                && Same(_neighbourTints, _writtenNeighbourTints)) return;

            _written = true;
            _writtenSelf = self;
            _neighbours.CopyTo(_writtenNeighbours, 0);
            _neighbourTints.CopyTo(_writtenNeighbourTints, 0);

            _block ??= new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_block); // RoomClippedRenderer'ın değeri korunur
            _block.SetVector(SelfId, self);
            _block.SetVector(SelfTintId, selfTint);
            _block.SetVectorArray(NbrId, _neighbours);
            _block.SetVectorArray(NbrTintId, _neighbourTints);
            _renderer.SetPropertyBlock(_block);
        }

        private static bool Same(Vector4[] a, Vector4[] b)
        {
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }
    }
}
