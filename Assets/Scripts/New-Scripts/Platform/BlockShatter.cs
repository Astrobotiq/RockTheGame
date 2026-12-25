using New_Scripts.Animation;
using New_Scripts.Pause;
using New_Scripts.Player.IFramePauseable;
using UnityEngine;

namespace New_Scripts.Platform
{
    /// <summary>
    /// Kırılan bloğun dökülen çerçeveleri (Efekt Stüdyosu "kir"): collider kapanana kadar iç kareler gevşer, sonra dört
    /// çerçeve ayrı ayrı dökülür. Yalnız görünüm; kırılma ve yeniden oluşma zamanı <see cref="BreakableBlockUnit"/>'tedir.
    /// </summary>
    public sealed class BlockShatter : MonoBehaviour
    {
        // Platform_Breakable sprite'ının iç içe dört karesi (dıştan içe).
        private static readonly Color32[] Colors =
        {
            new Color32(0xEA, 0x43, 0x35, 0xFF), new Color32(0xFB, 0xBC, 0x05, 0xFF),
            new Color32(0x34, 0xA8, 0x53, 0xFF), new Color32(0x42, 0x85, 0xF3, 0xFF)
        };
        private static readonly float[] Half = { 0.5f, 0.375f, 0.25f, 0.125f };
        private const float OutlineWidth = 0.055f;

        private readonly Vector2[] _outer = new Vector2[4];
        private readonly Vector2[] _inner = new Vector2[4];
        private BreakableBlockUnit _unit;
        private FxMesh _mesh;
        private float _age, _gone;

        public static BlockShatter Create(BreakableBlockUnit unit, SpriteRenderer like)
        {
            var mesh = FxMesh.Create("BlockShatter", unit.transform, like.sortingLayerName, like.sortingOrder + 3);
            var shatter = mesh.gameObject.AddComponent<BlockShatter>();
            shatter._unit = unit;
            shatter._mesh = mesh;
            mesh.gameObject.SetActive(false);
            return shatter;
        }

        /// <param name="gone">Collider'ın kapanacağı an (sn).</param>
        public void Play(float gone)
        {
            _age = 0f;
            _gone = gone;
            gameObject.SetActive(true);
            Draw();
        }

        public void Stop() => gameObject.SetActive(false);

        private void Update()
        {
            if (HitStopEvents.IsActive || PauseManager.BlocksGameplay) return;
            _age += Time.deltaTime;
            if (_age >= _gone + HazardFxSettingsSO.Load().shatterTime) Stop();
            else Draw();
        }

        // Oda uyursa kırılma iptal olur: hâlâ katı olan blok görünmez kalmasın.
        private void OnDisable()
        {
            if (_unit != null) _unit.RestoreSpriteIfSolid();
        }

        private void Draw()
        {
            var settings = HazardFxSettingsSO.Load();
            _mesh.Clear();
            float x = _unit.transform.localPosition.x;
            float side = Mathf.Abs(x) < 0.01f ? 0.5f : x;
            int seed = _unit.transform.GetSiblingIndex();
            float b = _age - _gone;

            for (int k = 0; k < Half.Length; k++)
            {
                if (b < 0f)
                {
                    Square(_outer, Vector2.zero, 0f, Half[k] * HazardFxMath.LoosenScale(k, _age, _gone, settings.shatterSize));
                    _mesh.Quad(_outer[0], _outer[1], _outer[2], _outer[3], Colors[k]);
                    continue;
                }

                HazardFxMath.FramePose(k, seed, side, b, settings.shatterTime, settings.shatterSize, settings.shatterSpread,
                    out Vector2 offset, out float angle, out float scale);
                if (scale <= 0.01f) continue;
                float inner = k < Half.Length - 1 ? Half[k + 1] * scale : 0f;
                Square(_outer, offset, angle, Half[k] * scale);
                Square(_inner, offset, angle, inner);
                // Once kontur, sonra renk: konturun yarisi rengin altinda kalir (studyo stroke + fill).
                _mesh.Outline(_outer, 4, OutlineWidth, InkWire.Ink);
                if (inner > 0f) _mesh.Outline(_inner, 4, OutlineWidth, InkWire.Ink);

                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    _mesh.Quad(_outer[i], _outer[j], _inner[j], _inner[i], Colors[k]);
                }
            }

            _mesh.Apply();
        }

        private static void Square(Vector2[] corners, Vector2 center, float angle, float half)
        {
            float cos = Mathf.Cos(angle) * half, sin = Mathf.Sin(angle) * half;
            var right = new Vector2(cos, sin);
            var up = new Vector2(-sin, cos);
            corners[0] = center - right - up;
            corners[1] = center + right - up;
            corners[2] = center + right + up;
            corners[3] = center - right + up;
        }
    }
}
