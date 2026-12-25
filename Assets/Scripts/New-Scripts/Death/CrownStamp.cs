using New_Scripts.Pause;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Checkpoint ilk etkinlestiginde zemine basilan tac muhru (D4, efekt studyosu "Tac muhru"). Yalniz gorsel:
    /// altinda zemin yoksa basmaz. Oturduktan sonra kendini kapatir, muhur yerde kalir.
    /// </summary>
    public sealed class CrownStamp : MonoBehaviour
    {
        private const float CastUp = 1.5f;       // checkpoint kutusunun yarisi
        private const float CastLength = 5f;
        private const float Size = 1.15f;
        private const float Lift = 0.12f;
        private const float Drop = 1.1f;
        public const float SettleTime = 0.4f;

        private const string SpritePath = "VFX/CrownStamp"; // studyodan cikarilan cizim; pivot tacin tabani

        // Sprite taze sariyla cikarildi; oturunca tintle koyulasir.
        private static readonly Color Dried = new Color(0.89f, 0.93f, 1f);
        private static readonly RaycastHit2D[] Hits = new RaycastHit2D[8];

        private SpriteRenderer _crown;
        private PlayerController _player;
        private float _age;

        /// <summary>Zemin bulunursa muhru checkpoint'in cocugu olarak basar; bulunmazsa null.</summary>
        public static CrownStamp Place(Transform checkpoint)
        {
            if (!Application.isPlaying) return null;
            if (!TryFindFloor(checkpoint.position, out Vector2 floor, out Renderer ground)) return null;
            var sprite = Resources.Load<Sprite>(SpritePath);
            if (sprite == null) return null;

            var go = new GameObject("CrownStamp");
            go.transform.position = floor;
            go.transform.SetParent(checkpoint, true);
            var stamp = go.AddComponent<CrownStamp>();
            var crown = new GameObject("Crown");
            crown.transform.SetParent(go.transform, false);
            stamp._crown = crown.AddComponent<SpriteRenderer>();
            stamp._crown.sprite = sprite;
            stamp._crown.enabled = false; // ilk kare Draw'da
            stamp._crown.sortingLayerName = ground != null ? ground.sortingLayerName : "Platform";
            stamp._crown.sortingOrder = ground != null ? ground.sortingOrder + 3 : 3;
            stamp._player = FindFirstObjectByType<PlayerController>();
            return stamp;
        }

        private static bool TryFindFloor(Vector2 center, out Vector2 floor, out Renderer ground)
        {
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = LayerMask.GetMask("Ground") };
            int count = Physics2D.Raycast(center + Vector2.up * CastUp, Vector2.down, filter, Hits, CastLength);
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].distance <= 0.01f) continue; // zeminin icinden baslayan isin
                floor = Hits[i].point;
                Hits[i].collider.TryGetComponent(out ground);
                return true;
            }
            floor = default;
            ground = null;
            return false;
        }

        private void LateUpdate()
        {
            if (HitStopEvents.IsActive || PauseManager.BlocksGameplay) return;
            // Oda gecisi surerken bekle: muhur kamera yerlesince dussun.
            if (_player != null && (_player.IsPaused || _player.CurrentState is PlayerTransitionState)) return;

            _age += Time.deltaTime;
            Draw(_age);
            if (_age >= SettleTime) enabled = false;
        }

        /// <summary>Studyonun dusus egrisi: olcek (en, boy), zeminden yukseklik ve saydamlik.</summary>
        public static void Pose(float age, out Vector2 scale, out float height, out float alpha)
        {
            float u = Mathf.Clamp01(age / 0.12f);
            float z = Size * Mathf.Lerp(1.9f, 1f, u * u);
            float w = (age - 0.12f) / 0.2f;
            float squash = w > 0f && w < 1f ? Mathf.Sin(w * Mathf.PI) * 0.2f : 0f;
            scale = new Vector2(z * (1f + squash), z * (1f - squash));
            height = Lift + Drop * (1f - u * u);
            alpha = 0.3f + 0.7f * u;
        }

        private void Draw(float age)
        {
            Pose(age, out Vector2 scale, out float height, out float alpha);
            Color tint = age > 0.35f ? Dried : Color.white;
            tint.a = alpha;
            _crown.enabled = true;
            _crown.color = tint;
            _crown.transform.localPosition = new Vector3(0f, height, 0f);
            _crown.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }
    }
}
