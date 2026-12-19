using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace CRTEffect
{
    /// <summary>
    /// GhostScreenPass'in bu karede ürettiği dokular; CrtRenderPass okur. Global doku değil: 2D çizim geçişi
    /// global dokuları graph'a bildirmediği için geçici doku erken geri verilirdi.
    /// </summary>
    public class GhostScreenFrameData : ContextItem
    {
        /// <summary>Ekran nesneleri tek başına, kamera boyutunda.</summary>
        public TextureHandle Color;

        /// <summary>CRT çözünürlüğünde; 1 = ekranın önü boş.</summary>
        public TextureHandle Mask;

        public override void Reset()
        {
            Color = TextureHandle.nullHandle;
            Mask = TextureHandle.nullHandle;
        }
    }
}
