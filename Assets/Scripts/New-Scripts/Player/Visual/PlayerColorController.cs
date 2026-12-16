using DG.Tweening;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Karakterin yetenek haklarini renkle gosteren kontrolcu (DOTween, unscaled time): dash hakki tacin, slingshot hakki
    /// pelerinin (turuncu) ve kol cizgilerinin rengidir. Eller (eldiven) ve pembe govde degismez.
    /// </summary>
    public class PlayerColorController : MonoBehaviour
    {
        [Header("Renderers")]
        [SerializeField] private SpriteRenderer bodyRenderer;

        [Header("Colors")]
        [Tooltip("Slingshot hakkı bitince kol çizgilerinin rengi (pelerinin orta tonuyla aynı aile).")]
        [SerializeField] private Color armExhaustedColor = new Color32(0x23, 0x7C, 0x9A, 0xFF);
        [SerializeField] private float transitionDuration = 0.15f;

        [Header("Yenilenme parlaması")]
        [Tooltip("Dash ya da slingshot hakkı geri gelince gövde bu oranda beyaza çekilip söner (0 = parlama yok).")]
        [SerializeField, Range(0f, 1f)] private float refillFlashAmount = 0.6f;
        [SerializeField] private float refillFlashSeconds = 0.1f;

        [Header("Palette Swap (3-Color Crown, dash)")]
        [SerializeField] private Color crownTargetColor1 = new Color(1f, 0.92f, 0.016f); // Default yellow 1
        [SerializeField] private Color crownReplaceColor1 = new Color32(0x3A, 0x4F, 0xE0, 0xFF); // koyu çivit, açık ton
        [SerializeField] private float tolerance1 = 0.05f;

        [SerializeField] private Color crownTargetColor2 = new Color(1f, 0.8f, 0.0f); // Default yellow 2
        [SerializeField] private Color crownReplaceColor2 = new Color32(0x2B, 0x3F, 0xD0, 0xFF); // orta ton
        [SerializeField] private float tolerance2 = 0.05f;

        [SerializeField] private Color crownTargetColor3 = new Color(0.9f, 0.7f, 0.0f); // Default yellow 3
        [SerializeField] private Color crownReplaceColor3 = new Color32(0x22, 0x31, 0xA8, 0xFF); // gölge
        [SerializeField] private float tolerance3 = 0.05f;

        [Header("Palette Swap (3-Color Cape, slingshot)")]
        [SerializeField] private Color capeTargetColor1 = new Color32(0xFF, 0x67, 0x36, 0xFF); // turuncu ana ton
        [SerializeField] private Color capeReplaceColor1 = new Color32(0x2B, 0x8D, 0xAE, 0xFF); // petrol mavisi, açık
        [SerializeField] private float capeTolerance1 = 0.05f;

        [SerializeField] private Color capeTargetColor2 = new Color32(0xE2, 0x5B, 0x2F, 0xFF); // turuncu orta gölge
        [SerializeField] private Color capeReplaceColor2 = new Color32(0x23, 0x7C, 0x9A, 0xFF);
        [SerializeField] private float capeTolerance2 = 0.05f;

        [SerializeField] private Color capeTargetColor3 = new Color32(0xCE, 0x53, 0x2B, 0xFF); // turuncu koyu gölge
        [SerializeField] private Color capeReplaceColor3 = new Color32(0x1C, 0x6A, 0x85, 0xFF);
        [SerializeField] private float capeTolerance3 = 0.05f;

        [Header("Dash hakkı dönüşü (KH4; Celeste saçı 0.12 sn beyaz)")]
        [SerializeField] private Color refillFlashColor = Color.white;
        [SerializeField, Range(0f, 1f)] private float refillFlashAmount = 0.8f;
        [SerializeField] private float refillFlashSeconds = 0.12f;

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        private MaterialPropertyBlock _flashBlock; // alan başlatıcısında değil, ilk kullanımda: yerel nesne yapıcıda kurulamaz
        private static readonly int CapeBlendId = Shader.PropertyToID("_CapeBlend");

        private Tween bodyTween;
        private Tween capeTween;
        private Tween armTween;
        private Material bodyMaterial;
        private LineRenderer[] _armLines;
        private Color[] _armNormal;
        private float _armBlend;

        /// <summary>Taç "dash hakkı yok" rengine dönük (son çağrı <see cref="SetDashExhausted"/>); hayalete gönderilir.</summary>
        public bool DashExhaustedShown { get; private set; }
        /// <summary>Eller "sapan hakkı yok" rengine dönük; hayalete gönderilir.</summary>
        public bool SlingshotExhaustedShown { get; private set; }
        /// <summary>Renk geçişi süresi (saniye).</summary>
        public float TransitionDuration => transitionDuration;

        private void Awake()
        {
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

                bodyMaterial.SetColor("_TargetColor4", capeTargetColor1);
                bodyMaterial.SetColor("_ReplaceColor4", capeReplaceColor1);
                bodyMaterial.SetFloat("_Tolerance4", capeTolerance1);

                bodyMaterial.SetColor("_TargetColor5", capeTargetColor2);
                bodyMaterial.SetColor("_ReplaceColor5", capeReplaceColor2);
                bodyMaterial.SetFloat("_Tolerance5", capeTolerance2);

                bodyMaterial.SetColor("_TargetColor6", capeTargetColor3);
                bodyMaterial.SetColor("_ReplaceColor6", capeReplaceColor3);
                bodyMaterial.SetFloat("_Tolerance6", capeTolerance3);

                bodyMaterial.SetFloat(CapeBlendId, 0f);
            }

            // Kol çizgilerinin normal rengi ArmVisual.Init'te (Awake) ayarlanır; Start'ta okunur.
            var arms = GetComponentsInChildren<ArmVisual>(true);
            _armLines = new LineRenderer[arms.Length];
            _armNormal = new Color[arms.Length];
            for (int i = 0; i < arms.Length; i++)
            {
                _armLines[i] = arms[i].Line;
                _armNormal[i] = arms[i].Line.startColor;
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

        /// <summary>Slingshot hakkı bitti: pelerin (turuncu) ve kol çizgileri soğuk petrol mavisine döner. Eller değişmez.</summary>
        public void SetSlingshotExhausted()
        {
            SlingshotExhaustedShown = true;
            capeTween?.Kill();
            if (bodyMaterial != null)
            {
                capeTween = bodyMaterial.DOFloat(1f, CapeBlendId, transitionDuration).SetUpdate(true);
            }
            TweenArms(1f);
        }

        public void ResetAllColors()
        {
            ResetBodyColor();
            ResetArmColors();
        }

        /// <summary>Slingshot hakkı yenilendi: pelerin ve kol çizgileri turuncuya döner.</summary>
        public void ResetArmColors()
        {
            if (SlingshotExhaustedShown) FlashRefill();
            SlingshotExhaustedShown = false;
            capeTween?.Kill();
            if (bodyMaterial != null)
            {
                capeTween = bodyMaterial.DOFloat(0f, CapeBlendId, transitionDuration).SetUpdate(true);
            }
            TweenArms(0f);
        }

        /// <summary>Hak geri geldi: kısa beyaz parlama. Yalnız hak gerçekten bitmişken çağrılır, boşuna yanıp sönmez.</summary>
        private void FlashRefill()
        {
            if (refillFlashAmount > 0f) FlashOnce(Color.white, refillFlashAmount, refillFlashSeconds);
        }

        private void TweenArms(float target)
        {
            armTween?.Kill();
            if (_armLines == null) return;
            armTween = DOTween.To(() => _armBlend, v =>
            {
                _armBlend = v;
                for (int i = 0; i < _armLines.Length; i++)
                {
                    if (_armLines[i] == null) continue;
                    Color c = Color.Lerp(_armNormal[i], armExhaustedColor, v);
                    _armLines[i].startColor = _armLines[i].endColor = c;
                }
            }, target, transitionDuration).SetUpdate(true).SetLink(gameObject);
        }

        public void ResetBodyColor()
        {
            if (DashExhaustedShown) FlashRefill();
            DashExhaustedShown = false;
            bodyTween?.Kill();
            
            if (bodyMaterial != null)
            {
                bodyTween = bodyMaterial.DOFloat(0f, "_Blend", transitionDuration).SetUpdate(true);
            }
        }
    }
}