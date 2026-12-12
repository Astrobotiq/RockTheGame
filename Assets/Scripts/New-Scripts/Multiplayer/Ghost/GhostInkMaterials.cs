using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>Bir hayaletin mürekkep materyalleri. Her hayaletin kendininkiler olur (taç <c>_Blend</c>'i rakibin hakkını izler).</summary>
    internal sealed class GhostInkMaterials : IDisposable
    {
        private readonly Color _inkColor;
        private readonly List<Material> _owned = new List<Material>();
        private readonly Dictionary<Texture, Material> _textured = new Dictionary<Texture, Material>();

        public GhostVisualSettingsSO Settings { get; }
        /// <summary>Gövde: mürekkep + sarı taç.</summary>
        public Material Body { get; }
        /// <summary>Gözler hariç her şey (kollar, eller, göz bebeği, kırpma).</summary>
        public Material Ink { get; }
        /// <summary>Göz beyazı.</summary>
        public Material Paper { get; }

        public GhostInkMaterials(GhostVisualSettingsSO settings, GhostRole role)
        {
            Settings = settings;
            _inkColor = settings.Ink(role);
            Body = Own(settings.CreateBodyMaterial(role));
            Ink = Own(settings.CreateMaterial(_inkColor));
            Paper = Own(settings.CreateMaterial(settings.paper));
        }

        /// <summary>Dokusu materyalde duran çiziciler (iz, parçacık) için: doku korunur, renk mürekkep olur.</summary>
        public Material InkFor(Material source)
        {
            Texture texture = source != null && source.HasProperty("_MainTex") ? source.mainTexture : null;
            if (texture == null) return Ink;
            if (!_textured.TryGetValue(texture, out var material))
            {
                material = Own(Settings.CreateMaterial(_inkColor));
                material.mainTexture = texture;
                _textured[texture] = material;
            }
            return material;
        }

        /// <summary>Renderer'ı birleşik silüete katar (kâğıt kenar). Yarı saydam efektler ve balon katılmaz.</summary>
        public void Outline(Renderer renderer) => renderer.renderingLayerMask |= Settings.outlineRenderingLayer;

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
            _textured.Clear();
        }
    }
}
