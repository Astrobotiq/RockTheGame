using System.Collections.Generic;
using New_Scripts.Animation;
using New_Scripts.Death;
using UnityEngine;

namespace New_Scripts.Multiplayer.Trap
{
    /// <summary>
    /// Alıcının dünyasındaki tek bir tuzak: çizgi şeklinde diken yolu. Büyürken öldürmez; öldürünce kırılıp yok olur.
    /// IResettable değildir: ölüm, ceza ve oda sıfırlamaları ona dokunmaz. Büyüme ve kırılma dikenlerin dikey ölçeğiyle.
    /// </summary>
    public sealed class DashTrap : MonoBehaviour
    {
        // Büyümenin başındaki ölçek: sıfır ölçek collider ve mesh'te sorun çıkarır.
        private const float SeedScale = 0.05f;
        // Kırılırken önce bu kadar şişer, sonra söner.
        private const float BreakSwell = 1.35f;
        private const float BreakSwellFraction = 0.3f;

        private static readonly int LightId = Shader.PropertyToID("_Light");
        private static readonly int MidId = Shader.PropertyToID("_Mid");
        private static readonly int DarkId = Shader.PropertyToID("_Dark");

        /// <summary>Çok kısa dash çizgisinin en az boyu (birim): dikenler ve incelmeleri okunabilsin.</summary>
        public const float MinVisibleLength = 1f;

        private float _growSeconds;
        private float _breakSeconds;
        private float _age;
        private TrapTear _tear;
        private MeshRenderer _spikes;

        public int Id { get; private set; }
        public bool IsGrowing { get; private set; }
        /// <summary>Bir kez öldürdü; artık öldürmez, kırılma efekti bitince yok olur.</summary>
        public bool IsSpent { get; private set; }

        public static DashTrap Spawn(DashTrapSettingsSO settings, int id, Vector2 start, Vector2 end, Transform parent,
            Color color, bool grow)
        {
            var path = Instantiate(settings.prefab);
            path.name = $"[MP Dash Trap {id}]";
            path.shape = SpikePathShape.Line;
            path.visibleRanges = new List<Vector2>();
            path.spikeHeight = settings.spikeHeight;

            // Öldürme bandı her uca kadar gider, kısaltma yok (SZ4): kısa dash yine de öldürür. Alt sınır yalnız dikenler
            // (taperLength en çok 0.25 × boy) okunabilsin diye: çok kısa çizgi ortasından iki yana MinVisibleLength
            // boyuna uzatılır.
            DashTrapMath.Place(start, end, MinVisibleLength, out Vector2 center, out float angle, out float length);
            path.lineLength = length;
            path.taperLength = Mathf.Min(path.taperLength, length * 0.25f);
            path.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, angle));
            path.Rebuild();
            Paint(path.GetComponent<MeshRenderer>(), color);
            if (parent != null) path.transform.SetParent(parent, true);

            var trap = path.gameObject.AddComponent<DashTrap>();
            trap.Id = id;
            trap._spikes = path.GetComponent<MeshRenderer>();
            trap._growSeconds = settings.growSeconds;
            trap._breakSeconds = settings.breakSeconds;
            trap._tear = TrapTear.Create(path.transform, length, settings.growSeconds, HazardFxSettingsSO.Load().tearSize, grow);
            if (grow && settings.growSeconds > 0f)
            {
                trap.IsGrowing = true;
                trap.SetKilling(false);
                trap.SetHeight(SeedScale);
                trap._spikes.enabled = false; // dikenler yukselene kadar yalniz yirtik
            }

            return trap;
        }

        // SpikePath özellik bloğunu okuyup üstüne yazar, bu renkler sonraki Rebuild'lerde de kalır.
        private static void Paint(MeshRenderer meshRenderer, Color color)
        {
            var block = new MaterialPropertyBlock();
            meshRenderer.GetPropertyBlock(block);
            block.SetColor(LightId, Color.Lerp(color, Color.white, 0.55f));
            block.SetColor(MidId, color);
            block.SetColor(DarkId, Color.Lerp(color, Color.black, 0.5f));
            meshRenderer.SetPropertyBlock(block);
        }

        public void Spend()
        {
            if (IsSpent) return;
            IsSpent = true;
            _spikes.enabled = true;
            IsGrowing = false;
            _age = 0f;
            SetKilling(false);
            if (_breakSeconds <= 0f) Destroy(gameObject);
        }

        private void Update()
        {
            if (!IsGrowing && !IsSpent) return;
            _age += Time.deltaTime;

            if (IsSpent)
            {
                float t = Mathf.Clamp01(_age / _breakSeconds);
                float height = t < BreakSwellFraction
                    ? Mathf.Lerp(1f, BreakSwell, t / BreakSwellFraction)
                    : Mathf.Lerp(BreakSwell, 0f, (t - BreakSwellFraction) / (1f - BreakSwellFraction));
                SetHeight(height);
                if (_tear != null) _tear.transform.localScale = Vector3.one; // kırılırken tuzakla birlikte söner
                if (t >= 1f) Destroy(gameObject);
                return;
            }

            float grown = Mathf.Clamp01(_age / _growSeconds);
            float rise = HazardFxMath.TrapSpikeRise(grown);
            SetHeight(Mathf.Lerp(SeedScale, 1f, rise));
            _spikes.enabled = rise > 0f;
            if (grown >= 1f) FinishGrowing();
        }

        // Oda uyursa büyüme beklemez: oyuncu döndüğünde tuzak tam boydadır. Harcanmış tuzak geri gelmez.
        private void OnDisable()
        {
            if (IsSpent) Destroy(gameObject);
        }

        private void OnEnable()
        {
            // SpikePath.OnEnable collider'ları yeniden açar; uyanan tuzak tam boy ve öldürücüdür.
            if (!IsGrowing) return;
            FinishGrowing();
            if (_tear != null) _tear.Settle();
        }

        private void FinishGrowing()
        {
            IsGrowing = false;
            _spikes.enabled = true;
            SetHeight(1f);
            SetKilling(true);
        }

        private void SetHeight(float scale)
        {
            transform.localScale = new Vector3(1f, scale, 1f);
            // Yırtık tuzağın çocuğu: büyürken dikey ölçekten etkilenmesin.
            if (_tear != null && !IsSpent) _tear.transform.localScale = new Vector3(1f, 1f / Mathf.Max(scale, SeedScale), 1f);
        }

        private void SetKilling(bool killing)
        {
            foreach (var zone in GetComponents<PolygonCollider2D>()) zone.enabled = killing;
        }
    }
}
