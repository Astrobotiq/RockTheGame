using New_Scripts.Animation;
using UnityEngine;

namespace New_Scripts.Multiplayer.Trap
{
    /// <summary>
    /// Dash tuzağı büyürken çizgi boyunca açılan kâğıt yırtığı (Efekt Stüdyosu "tuzak"). Tuzağın çocuğudur (onunla
    /// birlikte uyur ve yok olur; dikey ölçeği <see cref="DashTrap"/> geri alır). Yerine oturunca iş yapmaz.
    /// </summary>
    public sealed class TrapTear : MonoBehaviour
    {
        // Süre, büyüme süresine oranla: açılır (0..1), sonra %40'a kapanır (1..1,5).
        private const float Settled = 1.5f;
        private const float Segment = 0.25f;

        private FxMesh _mesh;
        private Vector2[] _loop;
        private int _segments;
        private float _length, _grow, _size, _q;

        public static TrapTear Create(Transform trap, float length, float growSeconds, float size, bool grow)
        {
            var mesh = FxMesh.Create("[MP Dash Trap Tear]", trap, "Platform", 0);
            var tear = mesh.gameObject.AddComponent<TrapTear>();
            tear._mesh = mesh;
            tear._length = length;
            tear._grow = growSeconds;
            tear._size = size;
            tear._segments = Mathf.Clamp(Mathf.RoundToInt(length / Segment), 8, 64);
            tear._loop = new Vector2[2 * (tear._segments + 1)];
            if (grow && growSeconds > 0f) tear.Draw();
            else tear.Settle();
            return tear;
        }

        /// <summary>Büyüme beklenmeden bitmiş hâle geçer.</summary>
        public void Settle()
        {
            _q = Settled;
            Draw();
            enabled = false;
        }

        private void Update()
        {
            _q += Time.deltaTime / _grow;
            if (_q >= Settled) Settle();
            else Draw();
        }

        private void Draw()
        {
            int last = _loop.Length - 1;
            for (int i = 0; i <= _segments; i++)
            {
                float x = _length * ((float)i / _segments - 0.5f);
                float h = HazardFxMath.TearHeight(i, _segments, _q, _size);
                _loop[i] = new Vector2(x, h);
                _loop[last - i] = new Vector2(x, -(0.25f + 0.3f * HazardFxMath.Rnd(i + 40)) / 0.55f * h * 0.8f);
            }

            _mesh.Clear();
            _mesh.RoundOutline(_loop, _loop.Length, 0.3f, InkWire.Ink);
            _mesh.RoundOutline(_loop, _loop.Length, 0.18f, InkWire.Paper);
            for (int i = 0; i < _segments; i++)
                _mesh.Quad(_loop[i], _loop[i + 1], _loop[last - i - 1], _loop[last - i], InkWire.Ink);
            _mesh.Apply();
        }
    }
}
