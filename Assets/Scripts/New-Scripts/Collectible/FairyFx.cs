using System;
using System.Collections.Generic;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using New_Scripts.Player.Visual;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Peri ve kavanozun küçük efektleri (yıldız, toz, halka, oyuncuya akan damla). Sahne başına tek, ilk kullanımda kurulur;
    /// sprite'lar havuzdan. Ölçekli zamanla ilerler (tutorial donmasında durur) ve hit-stop'ta donar. Malzeme
    /// <c>RockTheGame/FairyFx</c>; null ise hiçbir şey çizilmez.
    /// </summary>
    public sealed class FairyFx : MonoBehaviour
    {
        /// <summary>Oyuncu kendi katmanında (<c>Player</c>) çizilir; efektler onun üstündeki <c>VFX</c>'te olmalı.</summary>
        public const string SortingLayerName = "VFX";
        private const int SortingOrder = 12; // peri gövdesinin (10) üstünde

        private sealed class Item
        {
            public SpriteRenderer Renderer;
            public bool Active, Ring, Homing, Flake, Unscaled;
            public int Index;
            public Vector2 Position, Velocity, From;
            public Transform Target;
            public Vector2 FallbackTarget;
            public float Delay, Age, Life, Size, Bend;
            public Color Color;
            public Action Arrived;
        }

        private static FairyFx s_instance;
        private static Sprite s_quad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_instance = null;

        private readonly List<Item> _items = new List<Item>(64);

        public static FairyFx Instance
        {
            get
            {
                if (s_instance == null) s_instance = new GameObject("FairyFx").AddComponent<FairyFx>();
                return s_instance;
            }
        }

        /// <summary>Sahnede kurulmuşsa siler (ölüm / sıfırlama).</summary>
        public static void ClearIfAny()
        {
            if (s_instance != null) s_instance.Clear();
        }

        /// <summary>Düz giden, küçülerek sönen parça (yıldız ya da toz).</summary>
        public void Burst(Material material, Vector2 position, Vector2 velocity, float life, float size, Color color, bool unscaled = false)
        {
            Item it = Spawn(material, position, life, size, color);
            if (it == null) return;
            it.Velocity = velocity;
            it.Unscaled = unscaled;
        }

        /// <summary>Genişleyip sönen halka. <paramref name="unscaled"/>: tutorial zamanı durdurmuşken de ilerler.</summary>
        public void Ring(Material material, Vector2 position, float life, float size, Color color, bool unscaled = false)
        {
            Item it = Spawn(material, position, life, size, color);
            if (it == null) return;
            it.Ring = true;
            it.Unscaled = unscaled;
        }

        /// <summary>
        /// Perinin kanat pulu: doğduğu yerden salınarak süzülür, sonunda küçülür. Peri gövdesinin arkasında çizilir.
        /// </summary>
        /// <param name="index">Sırası: tek sağa, çift sola ayrılır.</param>
        /// <param name="size">Boyut çarpanı.</param>
        public void Flake(Material material, Vector2 position, int index, float life, float size, Color color, bool unscaled)
        {
            Item it = Spawn(material, position, life, size, color);
            if (it == null) return;
            it.Flake = true;
            it.Index = index;
            it.Unscaled = unscaled;
            it.From = position;
            it.Renderer.sortingLayerName = "Default";
            it.Renderer.sortingOrder = 7; // ışık perdesi (8) ve gövdenin (10) altında
            PlaceFlake(it, 0f);
        }

        /// <summary><paramref name="from"/>'dan hedefe kavisle akan damla; hedef yoksa <paramref name="fallback"/>.</summary>
        public void Mote(Material material, Vector2 from, Transform target, Vector2 fallback, float delay, float life, float size,
            float bend, Color color, Action arrived = null)
        {
            Item it = Spawn(material, from, life, size, color);
            if (it == null) return;
            it.Homing = true;
            it.From = from;
            it.Target = target;
            it.FallbackTarget = fallback;
            it.Delay = delay;
            it.Bend = bend;
            it.Arrived = arrived;
            it.Renderer.enabled = delay <= 0f;
        }

        /// <summary>
        /// "Hakkın geri geldi" onayı: damlalar <paramref name="from"/>'dan oyuncuya akar, ilki varınca eller büyüyüp döner ve
        /// gövde kısaca parlar. Hakkın kendisi çağıran tarafından zaten verilmiştir (anında).
        /// </summary>
        public void RefillStream(FairySettingsSO s, Vector2 from, PlayerController player)
        {
            if (s == null || s.FxDot == null || player == null) return;
            for (int i = 0; i < s.RefillMotes; i++)
            {
                Action arrived = i == 0 ? () => Confirm(s, player) : (Action)null;
                Mote(s.FxDot, from, player.transform, from, i * s.RefillMoteStagger, s.RefillMoteTime, 0.24f * s.FxSizeScale,
                    UnityEngine.Random.Range(-1.2f, 1.2f), FairyColors.Light, arrived);
            }
        }

        private static void Confirm(FairySettingsSO s, PlayerController player)
        {
            if (player == null) return;
            foreach (ArmVisual arm in FindObjectsByType<ArmVisual>(FindObjectsSortMode.None))
                if (arm.Owner == player) arm.Punch(s.HandPunch);
            PlayerColorController colors = player.ColorController;
            if (colors != null) colors.FlashOnce(Color.white, 0.8f, s.BodyFlashTime);
        }

        public void Clear()
        {
            foreach (Item it in _items)
            {
                it.Active = false;
                it.Arrived = null;
                if (it.Renderer != null) it.Renderer.enabled = false;
            }
        }

        private Item Spawn(Material material, Vector2 position, float life, float size, Color color)
        {
            if (material == null || life <= 0f) return null;
            Item it = null;
            foreach (Item candidate in _items)
                if (!candidate.Active) { it = candidate; break; }

            if (it == null)
            {
                var go = new GameObject("fx");
                go.transform.SetParent(transform, false);
                it = new Item { Renderer = go.AddComponent<SpriteRenderer>() };
                if (s_quad == null)
                    s_quad = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
                it.Renderer.sprite = s_quad;
                _items.Add(it);
            }

            it.Active = true;
            it.Ring = it.Homing = it.Flake = it.Unscaled = false;
            it.Renderer.sortingLayerName = SortingLayerName;
            it.Renderer.sortingOrder = SortingOrder;
            it.Renderer.transform.rotation = Quaternion.identity;
            it.Position = position;
            it.Velocity = Vector2.zero;
            it.Delay = it.Age = 0f;
            it.Life = life;
            it.Size = size;
            it.Color = color;
            it.Target = null;
            it.Arrived = null;
            it.Renderer.sharedMaterial = material;
            it.Renderer.color = color;
            it.Renderer.enabled = true;
            it.Renderer.transform.position = position;
            it.Renderer.transform.localScale = Vector3.one * size;
            return it;
        }

        private void Update()
        {
            bool hitStop = HitStopEvents.IsActive;
            foreach (Item it in _items)
            {
                if (!it.Active) continue;
                if (hitStop && !it.Unscaled) continue;
                float dt = it.Unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                if (it.Delay > 0f)
                {
                    it.Delay -= dt;
                    if (it.Delay > 0f) continue;
                    it.Renderer.enabled = true;
                }

                it.Age += dt;
                float t = Mathf.Clamp01(it.Age / it.Life);
                float size = it.Size;
                Color color = it.Color;

                if (it.Homing)
                {
                    Vector2 to = it.Target != null ? (Vector2)it.Target.position : it.FallbackTarget;
                    Vector2 chord = to - it.From;
                    Vector2 side = chord.sqrMagnitude > 1e-6f ? new Vector2(-chord.y, chord.x).normalized : Vector2.up;
                    it.Position = Vector2.Lerp(it.From, to, t * t) + side * (Mathf.Sin(t * Mathf.PI) * it.Bend);
                }
                else if (it.Ring)
                {
                    size = it.Size * (0.25f + 0.75f * (1f - (1f - t) * (1f - t)));
                    color.a *= 1f - t;
                }
                else
                {
                    it.Position += it.Velocity * dt;
                    size = it.Size * (1f - t * t);
                }

                if (it.Flake) PlaceFlake(it, t);
                else
                {
                    it.Renderer.transform.position = it.Position;
                    it.Renderer.transform.localScale = Vector3.one * size;
                    it.Renderer.color = color;
                }

                if (t < 1f) continue;
                it.Active = false;
                it.Renderer.enabled = false;
                Action arrived = it.Arrived;
                it.Arrived = null;
                arrived?.Invoke();
            }
        }

        private static void PlaceFlake(Item it, float t)
        {
            // Nokta şekli quad'ın 0,36'sını doldurur (M_FairyFlake mürekkebi 0,14).
            const float fill = 0.40f;
            float width = CollectFxMath.FlakeRadius(t, it.Size) / fill;
            it.Renderer.transform.position = it.From + CollectFxMath.FlakeOffset(it.Index, it.Age);
            it.Renderer.transform.rotation =
                Quaternion.Euler(0f, 0f, CollectFxMath.FlakeAngle(it.Index, it.Age) * Mathf.Rad2Deg);
            it.Renderer.transform.localScale = new Vector3(width, width * 0.55f, 1f);
        }
    }

    /// <summary>Peri efektlerinin renkleri (docs/ui-research/palette.md ve FairyBody çekirdeği).</summary>
    public static class FairyColors
    {
        public static readonly Color Ink = new Color32(0x14, 0x0C, 0x1C, 0xFF);
        public static readonly Color Light = new Color32(0xFF, 0xF1, 0x57, 0xFF);
        public static readonly Color Cream = new Color32(0xFF, 0xFB, 0xE0, 0xFF);
        public static readonly Color Yellow = new Color32(0xFC, 0xAE, 0x04, 0xFF);
    }
}
