using New_Scripts.Player.Visual;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CRTEffect
{
    /// <summary>
    /// Oyuncunun birleşik siluetinin çevresine "çıkartma" konturu çizer (docs/systems/player-outline.md).
    /// Renderer asset'inde ikinci kez, hayaletlerin kâğıt kenarı için de durur (kendi layer'ı, sırası ve gölgesiyle).
    /// Maske sprite'lardan önce üretilir; halkaları sorting layer "Player"ın en üstünde duran bir renderer çizer,
    /// böylece sonraki katmanlar (VFX, UI: iris, HUD, pause) konturu örter.
    /// CrtFilterVolume'u okuduğu için CRT ile aynı assembly'de (Assembly-CSharp) durur.
    /// </summary>
    public class PlayerOutlineFeature : ScriptableRendererFeature
    {
        [System.Serializable]
        public class Settings
        {
            [Tooltip("Bu rendering layer'daki renderer'lar silueti oluşturur.")]
            public RenderingLayerMask renderingLayer;

            [Tooltip("İçteki halka")]
            public Color paperColor = new Color32(0xff, 0xf8, 0xe6, 0xff);

            [Tooltip("Dıştaki halka")]
            public Color inkColor = new Color32(0x1d, 0x1a, 0x24, 0xff);

            [Tooltip("CRT pikseli")]
            [Range(0, 2)] public int paperWidth = 1;

            [Tooltip("CRT pikseli")]
            [Range(0, 2)] public int inkWidth = 1;

            [Tooltip("Halkanın sorting layer \"Player\" içindeki sırası. Oyuncu: en üst. Hayalet: hayalet renderer'larının üstü, oyuncunun altı.")]
            public int sortingOrder = short.MaxValue;

            [Tooltip("Gölgenin kayması, CRT pikseli (x sağa, y yukarı)")]
            public Vector2Int shadowOffset;

            [Tooltip("Alfa 0 = gölge yok")]
            public Color shadowColor = Color.clear;

            [Tooltip("Yalnız sahnede hayalet varken çalışır (GhostOutlineCasters)")]
            public bool onlyWithGhosts;
        }

        [SerializeField] private Settings settings = new Settings();

        // Shader.Find build'de bulamayabilir; referans asset'te tutulur.
        [SerializeField] private Shader maskShader;
        [SerializeField] private Shader compositeShader;

        private PlayerOutlinePass _pass;
        private PlayerOutlineRing _ring;

        private bool Ready => isActive && maskShader != null && compositeShader != null
                              && settings.renderingLayer != 0 && settings.paperWidth + settings.inkWidth > 0
                              && (!settings.onlyWithGhosts || GhostOutlineCasters.Any);

        public override void Create()
        {
            Release();
            // BeforeRenderingTransparents: 2D Renderer bunu sprite çiziminden önce kaydeder.
            _pass = new PlayerOutlinePass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType != CameraType.Game || !Ready || _ring == null) return;

            _pass.Setup(settings, maskShader, _ring.Material);
            renderer.EnqueuePass(_pass);
        }

        // Culling'den önce: halka yalnız maskesi üretilen kameralarda görünür (Scene view ve önizlemede değil).
        private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            bool show = camera.cameraType == CameraType.Game && Ready;
            if (show) _ring ??= new PlayerOutlineRing(compositeShader);
            _ring?.Prepare(settings, show);
        }

        protected override void Dispose(bool disposing) => Release();

        private void Release()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            _ring?.Dispose();
            _ring = null;
            _pass?.Dispose();
            _pass = null;
        }
    }
}
