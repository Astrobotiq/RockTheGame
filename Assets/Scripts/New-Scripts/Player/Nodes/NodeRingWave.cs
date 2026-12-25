using New_Scripts.Pause;
using New_Scripts.Player.IFramePauseable;
using UnityEngine;

namespace New_Scripts.Player.Nodes
{
    /// <summary>
    /// Tutunulunca node'un halkalarından dışa, bırakılınca içe bir su dalgası geçirir (yalnızca görsel,
    /// docs/dunya-efekt-plani.md). Prefab'da durmaz: <see cref="NodeHaloLink"/> node'un collider objesine ekler.
    /// Dalga yokken bileşen kapalıdır.
    /// </summary>
    public class NodeRingWave : MonoBehaviour, IGrabReactive
    {
        private const int MaxWaves = 3;

        private static readonly int WavingId = Shader.PropertyToID("_Waving");
        private static readonly int RadiiId = Shader.PropertyToID("_WaveRadii");
        private static readonly int RingCountId = Shader.PropertyToID("_RingCount");
        private static readonly int SizeId = Shader.PropertyToID("_WaveSize");
        private static readonly int HardId = Shader.PropertyToID("_WaveHard");
        private static readonly int SpreadId = Shader.PropertyToID("_WaveSpread");
        private static readonly int OutTimeId = Shader.PropertyToID("_WaveOutTime");
        private static readonly int InTimeId = Shader.PropertyToID("_WaveInTime");

        private readonly float[] _ages = new float[MaxWaves];
        private readonly int[] _directions = new int[MaxWaves]; // 0 = boş yuva
        private readonly float[] _radii = new float[NodeRingWaveMath.Rings];
        private Renderer _ring;
        private MaterialPropertyBlock _block;
        private int _heldArms;

        /// <summary>
        /// Halkanın node'una dalga ekler. Node'da kendi tepkisi olan (saat, çiçek) ya da materyali dalga bilmeyen
        /// (tam tur halkası) halkalar atlanır.
        /// </summary>
        public static void Attach(Renderer ring)
        {
            Material material = ring.sharedMaterial;
            if (material == null || !material.HasProperty(SizeId)) return;
            if (!Mathf.Approximately(material.GetFloat(RingCountId), NodeRingWaveMath.Rings)) return;

            Transform parent = ring.transform.parent;
            Collider2D node = parent != null ? parent.GetComponentInParent<Collider2D>() : null;
            if (node == null || node.GetComponentInParent<IGrabReactive>() != null) return;

            NodeRingWave wave = node.gameObject.AddComponent<NodeRingWave>();
            wave._ring = ring;
            wave.enabled = false;
        }

        public void OnGrabbed(ActiveArm arm, Vector2 worldPoint)
        {
            _heldArms |= 1 << (int)arm;
            Push(1);
        }

        public void OnReleased(ActiveArm arm)
        {
            _heldArms &= ~(1 << (int)arm);
            if (_heldArms == 0) Push(-1); // öbür kol hâlâ tutuyorsa node bırakılmış sayılmaz
        }

        private void Push(int direction)
        {
            if (_ring == null || !gameObject.activeInHierarchy) return;

            int slot = 0;
            for (int i = 0; i < MaxWaves; i++)
            {
                if (_directions[i] == 0) { slot = i; break; }
                if (_ages[i] > _ages[slot]) slot = i; // hepsi doluysa en eskisi
            }

            _ages[slot] = 0f;
            _directions[slot] = direction;
            enabled = true;
        }

        private void LateUpdate()
        {
            if (HitStopEvents.IsActive || PauseManager.BlocksGameplay) return;

            Material material = _ring.sharedMaterial;
            float size = material.GetFloat(SizeId);
            float hard = material.GetFloat(HardId);
            float spread = material.GetFloat(SpreadId);
            float outTime = Mathf.Max(material.GetFloat(OutTimeId), 0.01f);
            float inTime = Mathf.Max(material.GetFloat(InTimeId), 0.01f);

            bool alive = false;
            for (int i = 0; i < MaxWaves; i++)
            {
                if (_directions[i] == 0) continue;
                _ages[i] += Time.deltaTime;
                if (_ages[i] >= (_directions[i] > 0 ? outTime : inTime)) _directions[i] = 0;
                else alive = true;
            }

            float previous = 0f;
            for (int ring = 0; ring < NodeRingWaveMath.Rings; ring++)
            {
                float sum = 0f;
                for (int i = 0; i < MaxWaves; i++)
                {
                    if (_directions[i] == 0) continue;
                    float q = _ages[i] / (_directions[i] > 0 ? outTime : inTime);
                    sum += NodeRingWaveMath.Offset(ring + 1, q, _directions[i], size, spread, hard);
                }
                previous = _radii[ring] = NodeRingWaveMath.Boundary(ring, sum, previous);
            }

            Write(alive);
            if (!alive) enabled = false;
        }

        private void OnDisable()
        {
            // Dalga sürerken oda uyursa halka bozuk kalmasın. Dalga bitince kendini kapattığında yazacak bir şey yoktur.
            bool waving = false;
            for (int i = 0; i < MaxWaves; i++)
            {
                waving |= _directions[i] != 0;
                _directions[i] = 0;
            }
            if (waving && _ring != null) Write(false);
        }

        private void Write(bool waving)
        {
            _block ??= new MaterialPropertyBlock();
            _ring.GetPropertyBlock(_block); // NodeHaloLink ve RoomClippedRenderer'ın değerleri korunur
            _block.SetFloat(WavingId, waving ? 1f : 0f);
            _block.SetFloatArray(RadiiId, _radii);
            _ring.SetPropertyBlock(_block);
        }
    }
}
