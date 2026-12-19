using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace CRTEffect
{
    /// <summary>
    /// Hayalet ekranını ayrı bir dokuya bir kez daha çizer, sonra sahneyle karşılaştırıp "önü boş" maskesi çıkarır
    /// (docs/systems/ghost-screen.md).
    /// </summary>
    public class GhostScreenPass : ScriptableRenderPass
    {
        /// <summary>"GhostScreen" rendering layer'ı (indeks 3).</summary>
        public const uint RenderingLayer = 1u << 3;

        private static readonly int ColorId = Shader.PropertyToID("_GhostScreenColor");

        private static readonly ShaderTagId[] ShaderTags =
        {
            new ShaderTagId("Universal2D"),
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("SRPDefaultUnlit")
        };

        private Material _maskMaterial;

        public void Setup(Material maskMaterial) => _maskMaterial = maskMaterial;

        private class ScreenPassData
        {
            public RendererListHandle renderers;
        }

        private class MaskPassData
        {
            public Material material;
            public TextureHandle scene;
            public TextureHandle screen;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            var ghost = frameData.GetOrCreate<GhostScreenFrameData>();

            int cameraWidth = cameraData.cameraTargetDescriptor.width;
            int cameraHeight = cameraData.cameraTargetDescriptor.height;

            // Boyut seçimi CRT ile aynı: 1 maske pikseli = 1 CRT pikseli.
            var stack = cameraData.camera.GetUniversalAdditionalCameraData().volumeStack ?? VolumeManager.instance.stack;
            var volume = stack.GetComponent<CrtFilterVolume>();
            Vector2 resolution = volume != null ? volume.pixelResolution.value : Vector2.zero;
            if (resolution.x < 1f || resolution.y < 1f)
                resolution = new Vector2(cameraWidth, cameraHeight);

            ghost.Color = renderGraph.CreateTexture(new TextureDesc(cameraWidth, cameraHeight)
            {
                name = "_GhostScreenColor",
                colorFormat = GraphicsFormat.R8G8B8A8_UNorm,
                filterMode = FilterMode.Bilinear,
                clearBuffer = true,
                clearColor = UnityEngine.Color.clear
            });

            ghost.Mask = renderGraph.CreateTexture(new TextureDesc(Mathf.RoundToInt(resolution.x), Mathf.RoundToInt(resolution.y))
            {
                name = "_GhostScreenMask",
                colorFormat = GraphicsFormat.R8_UNorm,
                filterMode = FilterMode.Point
            });

            using (var builder = renderGraph.AddRasterRenderPass<ScreenPassData>("Ghost Screen Color", out var passData))
            {
                var desc = new RendererListDesc(ShaderTags, renderingData.cullResults, cameraData.camera)
                {
                    renderQueueRange = RenderQueueRange.all,
                    sortingCriteria = SortingCriteria.CommonTransparent,
                    renderingLayerMask = RenderingLayer
                };
                passData.renderers = renderGraph.CreateRendererList(desc);

                builder.UseRendererList(passData.renderers);
                builder.SetRenderAttachment(ghost.Color, 0);
                builder.SetRenderFunc<ScreenPassData>((data, context) => context.cmd.DrawRendererList(data.renderers));
            }

            using (var builder = renderGraph.AddRasterRenderPass<MaskPassData>("Ghost Screen Mask", out var passData))
            {
                passData.material = _maskMaterial;
                passData.scene = resourceData.activeColorTexture;
                passData.screen = ghost.Color;

                builder.UseTexture(passData.scene, AccessFlags.Read);
                builder.UseTexture(passData.screen, AccessFlags.Read);
                builder.SetRenderAttachment(ghost.Mask, 0);
                builder.SetRenderFunc<MaskPassData>((data, context) =>
                {
                    data.material.SetTexture(ColorId, (Texture)data.screen);
                    Blitter.BlitTexture(context.cmd, data.scene, new Vector4(1, 1, 0, 0), data.material, 0);
                });
            }
        }
    }
}
