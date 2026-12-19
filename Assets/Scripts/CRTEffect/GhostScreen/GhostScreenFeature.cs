using New_Scripts.Player.Visual;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CRTEffect
{
    /// <summary>
    /// Hayalet ekranı CRT'den geçmesin diye gereken iki ek geçişi ekler (docs/systems/ghost-screen.md).
    /// Sahnede açık ekran yokken hiçbir geçiş eklenmez.
    /// </summary>
    public class GhostScreenFeature : ScriptableRendererFeature
    {
        // Shader.Find build'de bulamayabilir; referans asset'te tutulur.
        [SerializeField] private Shader maskShader;

        private GhostScreenPass _pass;
        private Material _maskMaterial;

        public override void Create()
        {
            CoreUtils.Destroy(_maskMaterial);
            _maskMaterial = null;
            _pass = new GhostScreenPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType != CameraType.Game || !GhostScreenCasters.Any || maskShader == null)
                return;

            if (_maskMaterial == null) _maskMaterial = CoreUtils.CreateEngineMaterial(maskShader);
            _pass.Setup(_maskMaterial);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_maskMaterial);
            _maskMaterial = null;
        }
    }
}
