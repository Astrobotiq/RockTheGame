using New_Scripts.Animation;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Geri uçan yıldız parçasının folyo izi: parçanın eğrisinin geçmişi boyunca üç renk şerit ve mürekkep altlık.
    /// Varınca izler hedefe doğru kısalır. <see cref="AirborneCoinShardManager"/> sürer.
    /// </summary>
    public sealed class FoilTrail
    {
        private static readonly Color[] Colors =
        {
            new Color32(0xFF, 0xC7, 0xF2, 0xFF),
            new Color32(0xFF, 0xE2, 0x8A, 0xFF),
            new Color32(0xBF, 0xEF, 0xFF, 0xFF)
        };

        private const string Layer = "Default"; // parçanın (0) altında

        private readonly InkWire[] _lanes = new InkWire[3];
        private readonly Vector3[] _points = new Vector3[CollectFxMath.FoilSamples];
        private Vector3 _from, _control, _to;
        private float _flight, _age, _size, _life;

        public bool IsActive { get; private set; }

        public FoilTrail(Transform parent, Material material)
        {
            // Mürekkepler altta, renkler üstte: üç altlık birleşip tek bir kontur olur.
            for (int i = 0; i < _lanes.Length; i++) _lanes[i] = new InkWire(parent, material, Layer, -2, -1);
        }

        /// <summary>Parçanın uçtuğu ikinci derece Bezier; ilerleme OutQuad (yöneticinin tween'iyle aynı).</summary>
        public void Begin(Vector3 from, Vector3 control, Vector3 to, float flight, float size, float life)
        {
            _from = from;
            _control = control;
            _to = to;
            _flight = flight;
            _size = size;
            _life = life;
            _age = 0f;
            IsActive = flight > 0f && size > 0f && life > 0f;
        }

        public void Tick(float deltaTime)
        {
            if (!IsActive) return;
            _age += deltaTime;
            float remain = CollectFxMath.FoilRemain(_age, _flight, _life);
            if (remain <= 0f)
            {
                Clear();
                return;
            }

            for (int lane = 0; lane < _lanes.Length; lane++)
            {
                int count = 0;
                for (int i = 0; i < CollectFxMath.FoilSamples; i++)
                {
                    float time = CollectFxMath.FoilTime(_age, _flight, i, _life);
                    if (time < 0f) break;
                    Vector3 point = At(time / _flight);
                    point.y += (lane - 1) * 0.3f * _size;
                    _points[count++] = point;
                }

                count = Mathf.Min(count, Mathf.Max(2, Mathf.CeilToInt(count * remain)));
                _lanes[lane].Draw(_points, count, Colors[lane], 0.3f * _size * remain + 0.02f, 0.42f * _size * remain + 0.06f);
            }
        }

        public void Clear()
        {
            IsActive = false;
            foreach (InkWire lane in _lanes) lane.Hide();
        }

        private Vector3 At(float u)
        {
            float t = 1f - (1f - u) * (1f - u);
            return Vector3.Lerp(Vector3.Lerp(_from, _control, t), Vector3.Lerp(_control, _to, t), t);
        }
    }
}
