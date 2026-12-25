using New_Scripts.Player.Visual;
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>Bir hayaletin materyalleri (mürekkep; ekran rolünde tel kafes). Her hayaletin kendininkiler olur (taç <c>_Blend</c>'i rakibin hakkını izler).</summary>
    internal sealed class GhostInkMaterials : IDisposable
    {
        private readonly GhostRole _role;
        private readonly Color _inkColor;
        private readonly uint _renderingLayer;
        private readonly List<Material> _owned = new List<Material>();
        private readonly Dictionary<Texture, Material> _effects = new Dictionary<Texture, Material>();
        private Material _effect;

        public GhostVisualSettingsSO Settings { get; }
        /// <summary>Gövde: mürekkep + sarı taç.</summary>
        public Material Body { get; }
        /// <summary>Gözler hariç her şey (kollar, eller, göz bebeği, kırpma).</summary>
        public Material Ink { get; }
        /// <summary>Göz beyazı.</summary>
        public Material Paper { get; }
        /// <summary>Kol çizgileri; ekran rolü dışında <see cref="Ink"/>.</summary>
        public Material Arm { get; }
        /// <summary>Eller; ekran rolü dışında <see cref="Ink"/>.</summary>
        public Material Hand { get; }
        /// <summary>Ekran rolü: tel materyaller, ekranın rendering layer'ı.</summary>
        public bool IsScreen { get; }
        /// <summary>Hayaletin kendi materyallerinin hepsi.</summary>
        public IReadOnlyList<Material> All => _owned;

        public GhostInkMaterials(GhostVisualSettingsSO settings, GhostRole role)
        {
            Settings = settings;
            _role = role;
            _inkColor = settings.Ink(role);
            _renderingLayer = settings.RenderingLayer(role);
            IsScreen = role == GhostRole.Screen;
            if (IsScreen)
            {
                Body = Own(settings.CreateWireBodyMaterial());
                Arm = Own(settings.CreateWireMaterial(GhostWireMode.Arm, settings.wire));
                Hand = Own(settings.CreateWireMaterial(GhostWireMode.Hand, settings.wire));
                Paper = Own(settings.CreateWireMaterial(GhostWireMode.Solid, settings.wire));
                Ink = Own(settings.CreateWireMaterial(GhostWireMode.Solid, settings.wireFill));
                return;
            }
            Body = Own(settings.CreateBodyMaterial(role));
            Ink = Own(settings.CreateMaterial(_inkColor));
            Paper = Own(settings.CreateMaterial(settings.paper));
            Arm = Hand = Ink;
        }

        /// <summary>Tek renk iz (kaynaksız) ya da toz materyali: dokusu kaynaktan, rengi ve görünürlüğü ayardan.</summary>
        public Material Effect(Material source = null)
        {
            Texture texture = source != null && source.HasProperty("_MainTex") ? source.mainTexture : null;
            if (texture == null) return _effect != null ? _effect : _effect = Own(Settings.CreateEffectMaterial(_role));
            if (!_effects.TryGetValue(texture, out var material))
                _effects[texture] = material = Own(Settings.CreateEffectMaterial(_role, texture));
            return material;
        }

        /// <summary>
        /// Renderer'ı rolün rendering layer'ına katar: birleşik silüet (kâğıt kenar; yarı saydam efektler ve balon
        /// katılmaz) ya da hayalet ekranı.
        /// </summary>
        public void Outline(Renderer renderer)
        {
            renderer.renderingLayerMask |= _renderingLayer;
            OutlineMaskFix.Apply(renderer);
        }

        private Material Own(Material material)
        {
            _owned.Add(material);
            return material;
        }

        public void Dispose()
        {
            foreach (var material in _owned)
            {
                if (material == null) continue;
                if (Application.isPlaying) Object.Destroy(material);
                else Object.DestroyImmediate(material);
            }
            _owned.Clear();
            _effects.Clear();
        }
    }
}
