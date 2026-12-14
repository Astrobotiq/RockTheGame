using New_Scripts.Player;
using New_Scripts.UI.Theme;
using TMPro;
using UnityEngine;

namespace New_Scripts.LevelDesign
{
    /// <summary>
    /// Ekranın köşesindeki küçük "Vites n" yazısı (SV2): vites 4 değilken görünür, girişte yayla belirir, 4'te gizlenir.
    /// Kendi overlay canvas'ını kurar (sahneye elle HUD eklenmez); <see cref="SwingGearLever"/> ilk değişimde <see cref="Ensure"/> çağırır.
    /// </summary>
    public sealed class SwingGearCornerLabel : MonoBehaviour
    {
        private static SwingGearCornerLabel _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        private TMP_Text _text;
        private RectTransform _rect;
        private readonly UiSpring _show = new UiSpring(220f, 18f);

        public static void Ensure()
        {
            if (_instance != null) return;
            var go = new GameObject("SwingGearCornerLabel");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            _instance = go.AddComponent<SwingGearCornerLabel>();
            _instance.Build();
        }

        private void Build()
        {
            var theme = UiThemeSO.Load();
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(transform, false);
            _rect = (RectTransform)textGo.transform;
            _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(1f, 0f);
            _rect.anchoredPosition = new Vector2(-40f, 36f);
            _rect.sizeDelta = new Vector2(300f, 60f);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            if (theme.MonoBoldFont != null) tmp.font = theme.MonoBoldFont;
            tmp.fontSize = 34f;
            tmp.alignment = TextAlignmentOptions.BottomRight;
            tmp.color = theme.Yellow;
            tmp.raycastTarget = false;
            _text = tmp;
            Apply(SwingGear.Level, snap: true);
        }

        private void OnEnable() => SwingGear.Changed += OnChanged;
        private void OnDisable() => SwingGear.Changed -= OnChanged;
        private void OnDestroy() { if (_instance == this) _instance = null; }

        private void OnChanged(int level) => Apply(level, snap: false);

        private void Apply(int level, bool snap)
        {
            bool visible = level != SwingGear.DefaultLevel;
            _text.text = $"Vites {level}";
            _show.Target = visible ? 1f : 0f;
            if (snap) { _show.Value = _show.Target; _show.Velocity = 0f; }
            else if (visible) _show.Kick(6f);
        }

        private void Update()
        {
            _show.Step(Time.unscaledDeltaTime);
            float s = Mathf.Max(0f, _show.Value);
            _rect.localScale = new Vector3(s, s, 1f);
            _text.enabled = s > 0.01f;
        }
    }
}
