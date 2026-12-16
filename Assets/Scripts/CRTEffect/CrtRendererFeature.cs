using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CRTEffect
{
    /// <summary>
    /// Render Graph uyumlu CRT Pass'ini render döngüsüne enjekte eden Renderer Feature sınıfıdır.
    /// Inspector'dan Injection Point seçilebilir.
    /// </summary>
    public class CrtRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private Material crtMaterial;

        [Tooltip("CRT efektinin render pipeline'a hangi noktada enjekte edileceğini belirler.")]
        [SerializeField] private RenderPassEvent injectionPoint = RenderPassEvent.AfterRenderingPostProcessing;

        private CrtRenderPass crtRenderPass;

        // Pass her karede _CrtTime ve Volume değerlerini materyale yazar; asset'e yazılırsa git'te sürekli
        // "değişmiş dosya" çıkar. Bu yüzden pass asset'in çalışma anı kopyasıyla çalışır.
        private Material _runtimeMaterial;

        protected override void Dispose(bool disposing) => DestroyRuntimeMaterial();

        private void DestroyRuntimeMaterial()
        {
            if (_runtimeMaterial == null) return;
            if (Application.isPlaying) Destroy(_runtimeMaterial); else DestroyImmediate(_runtimeMaterial);
            _runtimeMaterial = null;
        }

        public override void Create()
        {
            DestroyRuntimeMaterial();
            if (crtMaterial != null)
                _runtimeMaterial = new Material(crtMaterial) { hideFlags = HideFlags.HideAndDontSave };
            crtRenderPass = new CrtRenderPass(_runtimeMaterial)
            {
                renderPassEvent = injectionPoint
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (_runtimeMaterial != null)
            {
                crtRenderPass.renderPassEvent = injectionPoint;
                renderer.EnqueuePass(crtRenderPass);
            }
        }
    }
}