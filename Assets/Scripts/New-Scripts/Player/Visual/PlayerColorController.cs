using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Karakterin parca bazli (vucut ve kollar) yetenek kullanimlarina bagli renk gecislerini DOTween ile unscaled time uzerinden yoneten gorsel kontrolcu.
    /// </summary>
    public class PlayerColorController : MonoBehaviour
    {
        [Header("Renderers")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer[] armRenderers;

        [Header("Colors")]
        [SerializeField] private List<Color> defaultArmColor = new();
        [SerializeField] private List<Color> slingshotExhaustedColor = new(); 
        [SerializeField] private float transitionDuration = 0.15f;

        [Header("Palette Swap (3-Color Crown)")]
        [SerializeField] private Color crownTargetColor1 = new Color(1f, 0.92f, 0.016f); // Default yellow 1
        [SerializeField] private Color crownReplaceColor1 = new Color(0.5f, 0.5f, 0.5f); // Replacement 1
        [SerializeField] private float tolerance1 = 0.05f;

        [SerializeField] private Color crownTargetColor2 = new Color(1f, 0.8f, 0.0f); // Default yellow 2
        [SerializeField] private Color crownReplaceColor2 = new Color(0.4f, 0.4f, 0.4f); // Replacement 2
        [SerializeField] private float tolerance2 = 0.05f;

        [SerializeField] private Color crownTargetColor3 = new Color(0.9f, 0.7f, 0.0f); // Default yellow 3
        [SerializeField] private Color crownReplaceColor3 = new Color(0.3f, 0.3f, 0.3f); // Replacement 3
        [SerializeField] private float tolerance3 = 0.05f;

        [Header("Dash hakkı dönüşü (KH4; Celeste saçı 0.12 sn beyaz)")]
        [SerializeField] private Color refillFlashColor = Color.white;
        [SerializeField, Range(0f, 1f)] private float refillFlashAmount = 0.8f;
        [SerializeField] private float refillFlashSeconds = 0.12f;

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        private MaterialPropertyBlock _flashBlock; // alan başlatıcısında değil, ilk kullanımda: yerel nesne yapıcıda kurulamaz
        private Tween bodyTween;
        private Tween[] armTweens;
        private Material bodyMaterial;

        /// <summary>Taç "dash hakkı yok" rengine dönük (son çağrı <see cref="SetDashExhausted"/>); hayalete gönderilir.</summary>
        public bool DashExhaustedShown { get; private set; }
        /// <summary>Eller "sapan hakkı yok" rengine dönük; hayalete gönderilir.</summary>
        public bool SlingshotExhaustedShown { get; private set; }
        /// <summary>Renk geçişi süresi (saniye).</summary>
        public float TransitionDuration => transitionDuration;

        /// <summary>Bu el renderer'ının normal ve "sapan hakkı yok" rengi (hayalet aynısını kendi elinde kullanır).</summary>
        public bool TryGetArmColors(SpriteRenderer renderer, out Color normal, out Color exhausted)
        {
            normal = exhausted = Color.white;
            if (armRenderers == null) return false;
            int i = System.Array.IndexOf(armRenderers, renderer);
            if (i < 0 || i >= defaultArmColor.Count || i >= slingshotExhaustedColor.Count) return false;
            normal = defaultArmColor[i];
            exhausted = slingshotExhaustedColor[i];
            return true;
        }

        private void Awake()
        {
            armTweens = new Tween[armRenderers.Length];
            if (bodyRenderer != null)
            {
                bodyMaterial = bodyRenderer.material;
            }
        }

        private void Start()
        {
            if (bodyMaterial != null)
            {
                bodyMaterial.SetColor("_TargetColor1", crownTargetColor1);
                bodyMaterial.SetColor("_ReplaceColor1", crownReplaceColor1);
                bodyMaterial.SetFloat("_Tolerance1", tolerance1);

                bodyMaterial.SetColor("_TargetColor2", crownTargetColor2);
                bodyMaterial.SetColor("_ReplaceColor2", crownReplaceColor2);
                bodyMaterial.SetFloat("_Tolerance2", tolerance2);

                bodyMaterial.SetColor("_TargetColor3", crownTargetColor3);
                bodyMaterial.SetColor("_ReplaceColor3", crownReplaceColor3);
                bodyMaterial.SetFloat("_Tolerance3", tolerance3);

                bodyMaterial.SetFloat("_Blend", 0f);
            }
        }

        /// <summary>
        /// Gövde silüetini <paramref name="color"/> yönünde <paramref name="amount"/> (0-1) oranında boyar (stamina uyarısı).
        /// Dash'in <c>_Blend</c> değerine dokunmaz; ikisi birlikte çalışır. Değer materyale değil bu renderer'a özel blokta
        /// tutulur: çok oyunculu hayalet ve dash artç görüntüleri <c>sharedMaterial</c>'ı kopyalıyor, flash onlara sızmasın.
        /// </summary>
        public void SetFlash(float amount, Color color)
        {
            if (bodyRenderer == null) return;
            _flashBlock ??= new MaterialPropertyBlock();
            bodyRenderer.GetPropertyBlock(_flashBlock);
            _flashBlock.SetColor(FlashColorId, color);
            _flashBlock.SetFloat(FlashAmountId, amount);
            bodyRenderer.SetPropertyBlock(_flashBlock);
        }

        private Tween _flashTween;

        /// <summary>Gövdeyi kısaca <paramref name="color"/> rengine boyar (peri hakkı onayı); süre dolunca söner.</summary>
        public void FlashOnce(Color color, float amount, float seconds)
        {
            _flashTween?.Kill();
            SetFlash(amount, color);
            _flashTween = DOVirtual.DelayedCall(seconds, () => SetFlash(0f, color), false).SetLink(gameObject);
        }

        public void FlashRefill() => FlashOnce(refillFlashColor, refillFlashAmount, refillFlashSeconds);

        public void SetDashExhausted()
        {
            DashExhaustedShown = true;
            bodyTween?.Kill();
            
            if (bodyMaterial != null)
            {
                bodyTween = bodyMaterial.DOFloat(1f, "_Blend", transitionDuration).SetUpdate(true);
            }
        }

        public void SetSlingshotExhausted()
        {
            SlingshotExhaustedShown = true;
            for (int i = 0; i < armRenderers.Length; i++)
            {
                armTweens[i]?.Kill();
                armTweens[i] = armRenderers[i].DOColor(slingshotExhaustedColor[i], transitionDuration).SetUpdate(true);
            }
        }

        public void ResetAllColors()
        {
            ResetBodyColor();
            ResetArmColors();
        }
        
        public void ResetArmColors()
        {
            SlingshotExhaustedShown = false;
            for (int i = 0; i < armRenderers.Length; i++)
            {
                armTweens[i]?.Kill();
                armTweens[i] = armRenderers[i].DOColor(defaultArmColor[i], transitionDuration).SetUpdate(true);
            }
        }
        
        public void ResetBodyColor()
        {
            DashExhaustedShown = false;
            bodyTween?.Kill();
            
            if (bodyMaterial != null)
            {
                bodyTween = bodyMaterial.DOFloat(0f, "_Blend", transitionDuration).SetUpdate(true);
            }
        }
    }
}