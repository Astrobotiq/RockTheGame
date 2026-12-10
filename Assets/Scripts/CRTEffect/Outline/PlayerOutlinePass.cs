using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace CRTEffect
{
    /// <summary>
    /// Oyuncu renderer'larını, sprite çiziminden önce, CRT çözünürlüğünde tek kanallı maskeye çizer ve
    /// _PlayerOutlineMask olarak yayınlar; halkayı sahnedeki PlayerOutlineRing çizer.
    /// Maske CRT ızgarasında olduğu için 1 maske pikseli = 1 CRT pikseli; kontur titremez.
    /// </summary>
    public class PlayerOutlinePass : ScriptableRenderPass
    {
        private static readonly int MaskId = Shader.PropertyToID("_PlayerOutlineMask");
        private static readonly int MaskSizeId = Shader.PropertyToID("_PlayerOutlineMaskSize");

        private static readonly ShaderTagId[] ShaderTags =
        {
            new ShaderTagId("Universal2D"),
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("SRPDefaultUnlit")
        };

        private PlayerOutlineFeature.Settings _settings;
        private Shader _maskShader;

        // Kalıcı doku: 2D çizim geçişi global dokuları graph'a bildirmediği için geçici doku erken geri verilirdi.
        private RTHandle _mask;

        public void Setup(PlayerOutlineFeature.Settings settings, Shader maskShader)
        {
            _settings = settings;
            _maskShader = maskShader;
        }

        public void Dispose()
        {
            _mask?.Release();
            _mask = null;
        }

        private class PassData
        {
            public RendererListHandle renderers;
            public Vector4 size;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();

            var volume = VolumeManager.instance.stack.GetComponent<CrtFilterVolume>();
            Vector2 resolution = volume != null ? volume.pixelResolution.value : Vector2.zero;
            if (resolution.x < 1f || resolution.y < 1f)
                resolution = new Vector2(cameraData.cameraTargetDescriptor.width, cameraData.cameraTargetDescriptor.height);

            int width = Mathf.RoundToInt(resolution.x);
            int height = Mathf.RoundToInt(resolution.y);

            var descriptor = new RenderTextureDescriptor(width, height, GraphicsFormat.R8_UNorm, GraphicsFormat.None);
            RenderingUtils.ReAllocateHandleIfNeeded(ref _mask, descriptor, FilterMode.Point, name: "_PlayerOutlineMask");

            TextureHandle mask = renderGraph.ImportTexture(_mask,
                new ImportResourceParams { clearOnFirstUse = true, clearColor = Color.clear });

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Player Outline Mask", out var passData))
            {
                var desc = new RendererListDesc(ShaderTags, renderingData.cullResults, cameraData.camera)
                {
                    renderQueueRange = RenderQueueRange.all,
                    sortingCriteria = SortingCriteria.None,
                    renderingLayerMask = _settings.renderingLayer,
                    // overrideMaterial değil: her renderer'ın kendi dokusu (_MainTex) korunmalı.
                    overrideShader = _maskShader,
                    overrideShaderPassIndex = 0
                };
                passData.renderers = renderGraph.CreateRendererList(desc);
                passData.size = new Vector4(width, height, 0f, 0f);

                builder.UseRendererList(passData.renderers);
                builder.SetRenderAttachment(mask, 0);
                builder.SetGlobalTextureAfterPass(mask, MaskId);
                builder.AllowGlobalStateModification(true);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc<PassData>((data, context) =>
                {
                    context.cmd.SetGlobalVector(MaskSizeId, data.size);
                    context.cmd.DrawRendererList(data.renderers);
                });
            }
        }
    }
}
