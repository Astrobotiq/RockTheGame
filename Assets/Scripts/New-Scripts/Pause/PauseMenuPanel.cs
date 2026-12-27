using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.UI.Shapes;
using New_Scripts.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace New_Scripts.Pause
{
    /// <summary>
    /// Radyal pause menüsü: dört beton dilim (resume, options, quit, retry), sol stick yönü (<see cref="RadialMenuSelection"/>)
    /// ya da D-pad dilimi seçer, LB/RB döndürür, A onaylar, B devam eder. Seçili dilim sarı boyanır, dışarı çıkar, gölgesi çakılır.
    /// Hepsi yaylarla (<see cref="UiSpring"/>) ve unscaled zamanla çalışır (<c>timeScale 0</c> iken de).
    /// <c>PauseManager.PauseChanged</c> açar/kapatır; arayüzü kodla kurar (Overlay canvas). Pause arka planı ayrı iş.
    /// Süre/miktar değerleri başlangıç önerisi: gamepad ile ayarlanır (docs/systems/pause.md).
    /// </summary>
    [AddComponentMenu("RockTheGame/Pause/Pause Menu Panel")]
    public sealed class PauseMenuPanel : MonoBehaviour
    {
        private enum Action { Resume, Options, Quit, Retry }

        private sealed class Slice
        {
            public Action Action;
            public bool Enabled;
            public RectTransform Root;
            public CanvasGroup Group;
            public RectTransform Shadow;
            public UiArc Fill;
            public TMP_Text Label;
            public Vector2 Direction;
            public UiSpring Pop = new UiSpring(260f, 16f);
            public UiSpring Kick = new UiSpring(260f, 14f);
            // ζ ≈ 0,6: ease-out'a yakın, hafif aşımla oturur (skill önerileri: stiffness 300-500).
            public UiSpring Enter = new UiSpring(340f, 22f);
            public float EnterWait;
            public Vector2 ShadowBase;
        }

        public const string MainMenuSceneName = "MainMenu";

        /// <summary>Sanat pikseli (480x270) → canvas birimi (1920x1080).</summary>
        private const float Unit = 4f;

        [Header("Ölçü (sanat pikseli; mockup'tan)")]
        [SerializeField] private float innerRadius = 54f;
        [SerializeField] private float outerRadius = 106f;
        [Tooltip("Seçili dilimin dış yarıçapı (büyür).")]
        [SerializeField] private float selectedOuterRadius = 118f;
        [Tooltip("Seçili dilimin dışarı kayması.")]
        [SerializeField] private float selectedOffset = 6f;
        [Tooltip("Dilimler arası boşluk (derece, her iki yanda toplam).")]
        [SerializeField] private float gapDegrees = 8f;
        [SerializeField] private float labelRadius = 80f;
        [SerializeField] private float labelSize = 17f;

        [Header("Merkez disk (oda numarası)")]
        [Tooltip("Diskin yarıçapı (sanat pikseli; mockup 46, halkanın iç yarıçapı 54).")]
        [SerializeField] private float discRadius = 46f;
        [SerializeField] private float discLabelSize = 11f;
        [Tooltip("\"ROOM\" harf aralığı (TMP em/100).")]
        [SerializeField] private float discLabelSpacing = 8f;
        [SerializeField] private float discNumberSize = 42f;
        [Tooltip("Numaranın harf aralığı (TMP em/100; eksi = sıkı).")]
        [SerializeField] private float discNumberSpacing = -6f;
        [Tooltip("\"ROOM\" etiketinin merkezden yukarı uzaklığı (sanat pikseli).")]
        [SerializeField] private float discLabelOffset = 29f;
        [Tooltip("Numaranın merkezden aşağı uzaklığı (sanat pikseli).")]
        [SerializeField] private float discNumberOffset = 8f;
        [Tooltip("Etiket ve numaranın eğimi (derece; eksi = saat yönünde).")]
        [SerializeField, Range(-20f, 20f)] private float discTilt = -7f;
        [Tooltip("Numaranın çakılırken başladığı ölçek.")]
        [SerializeField, Range(1f, 3f)] private float discStampScale = 1.7f;
        [Tooltip("Seçim değişince diskin hafif tepmesi (yay hızı); 0 = tepmez.")]
        [SerializeField, Range(0f, 3f)] private float discSelectKick = 0.8f;

        [Header("Giriş")]
        [Tooltip("Açılışta onayın kilitli kaldığı süre (sn). Devam etmek (B/Start) hiç kilitlenmez.")]
        [SerializeField, Range(0f, 1f)] private float entranceLock = 0.4f;
        [Tooltip("Dilimler arası giriş gecikmesi (sn). Toplam giriş ~0,5 sn'yi geçmesin.")]
        [SerializeField, Range(0f, 0.1f)] private float enterStagger = 0.05f;
        [Tooltip("Dilimin merkeze doğru başladığı uzaklık (sanat pikseli).")]
        [SerializeField, Range(0f, 40f)] private float enterDistance = 20f;
        [Tooltip("Dilimin giriş başlangıç ölçeği.")]
        [SerializeField, Range(0.4f, 1f)] private float enterScale = 0.7f;
        [Tooltip("Halkanın girişte dönerek oturduğu açı (derece); 0 = dönmez.")]
        [SerializeField, Range(0f, 40f)] private float enterTwist = 14f;
        [Tooltip("Sarı boyanın seçili dilime vurduğu an (sn); gri gelir, sonra boyanır.")]
        [SerializeField, Range(0f, 0.6f)] private float paintDelay = 0.28f;
        [Tooltip("Stick'in dilim değiştirmesi için gereken uzunluk.")]
        [SerializeField, Range(0.2f, 0.9f)] private float stickDeadzone = RadialMenuSelection.DefaultDeadzone;

        private readonly Slice[] _slices =
        {
            new Slice { Action = Action.Resume, Enabled = true },
            // options: ayar ekranı yok; soluk ve seçilemez (ana menüdeki options gibi).
            new Slice { Action = Action.Options, Enabled = false },
            new Slice { Action = Action.Quit, Enabled = true },
            new Slice { Action = Action.Retry, Enabled = true }
        };

        // Yalnızca kapanış: girişten kısa ve aşımsız (~0,15 sn).
        private readonly UiSpring _open = new UiSpring(500f, 40f);
        private readonly UiSpring _twist = new UiSpring(210f, 18f);
        // Disk dilimlerden önce, büyükten aşarak oturur (ölçek 0 → 1); gölgesi oturunca çakılır.
        private readonly UiSpring _discEnter = new UiSpring(340f, 20f);
        private readonly UiSpring _discKick = new UiSpring(260f, 14f);
        private RectTransform _disc, _discShadow;
        private Vector2 _discShadowBase;
        private TMP_Text _discNumber;
        private UiExtrudedText _discExtrusion;
        private RectTransform _discNumberRoot, _discTag;
        private TMP_Text _discLabel;
        // Numara disk oturunca büyükten çakılır (oda kartındaki gibi); etiket yanından kayarak gelir.
        private readonly UiSpring _discStamp = new UiSpring(420f, 22f);
        private readonly UiSpring _discTagSlide = new UiSpring(300f, 20f);
        private Vector2 _discTagBase;
        private bool _discLanded;
        private bool _paintPending;
        private PauseBackdrop _backdrop;
        private bool[] _enabled;
        private UiThemeSO _theme;
        private GameObject _canvasRoot;
        private RectTransform _ring;
        private CanvasGroup _group;
        private InputAction _stick, _dpad, _submit, _back, _previous, _next;
        private int _selected;
        private bool _visible, _closing;
        private float _age;

        public bool IsOpen => _visible && !_closing;

        private void Awake()
        {
            _theme = UiThemeSO.Load();
            _enabled = new bool[_slices.Length];
            for (int i = 0; i < _slices.Length; i++) _enabled[i] = _slices[i].Enabled;
            BuildInputs();
            BuildUi();
            _canvasRoot.SetActive(false);
        }

        private void OnEnable() => PauseManager.PauseChanged += OnPauseChanged;

        private void OnDisable()
        {
            PauseManager.PauseChanged -= OnPauseChanged;
            DisableInputs();
            if (_canvasRoot != null) _canvasRoot.SetActive(false);
            _visible = false;
        }

        private void OnDestroy()
        {
            foreach (var a in new[] { _stick, _dpad, _submit, _back, _previous, _next }) a?.Dispose();
            _backdrop?.Destroy();
        }

        private void OnPauseChanged(bool paused)
        {
            if (paused) Show();
            else if (_visible) Hide();
        }

        private void Show()
        {
            _canvasRoot.SetActive(true);
            _visible = true;
            _closing = false;
            _age = 0f;
            _selected = 0;

            // Çok oyunculu yarışta Retry kapalı: ölüm sayar ve son checkpoint'e atar, yarışta kaçış yolu olur.
            SetEnabled(Action.Retry, !PauseManager.IsPauseBlocked);

            _open.Value = _open.Target = 1f;
            _open.Velocity = 0f;

            // Halka hafifçe dönerek oturur; dilimler sırayla, her biri kendi konum + ölçek + görünürlüğüyle gelir
            // (yalnızca solma yok), merkezde yığılıp beklemez. Seçili dilim önce gri gelir, sonra sarıya boyanır.
            _twist.Value = enterTwist;
            _twist.Target = 0f;
            _twist.Velocity = 0f;
            _paintPending = true;
            _backdrop.Show(0);

            FitDiscTag();
            _discNumber.text = CurrentRoomLabel();
            _discExtrusion.Refresh(); // kopyalar metni yalnızca Refresh'te alır
            _discStamp.Value = _discStamp.Target = 0f;
            _discStamp.Velocity = 0f;
            _discTagSlide.Value = _discTagSlide.Target = 0f;
            _discTagSlide.Velocity = 0f;
            _discEnter.Value = 0f;
            _discEnter.Target = 1f;
            _discEnter.Velocity = 0f;
            _discKick.Value = _discKick.Velocity = 0f;
            _discLanded = false;

            for (int i = 0; i < _slices.Length; i++)
            {
                var s = _slices[i];
                s.Pop.Value = s.Pop.Target = 0f;
                s.Pop.Velocity = 0f;
                s.Kick.Value = s.Kick.Velocity = 0f;
                s.Enter.Value = 1f;
                s.Enter.Velocity = 0f;
                s.EnterWait = i * enterStagger;
                // İlk dilim beklemeden başlar (merkezde yığılı bekleyen dilim olmaz).
                s.Enter.Target = s.EnterWait <= 0f ? 0f : 1f;
            }

            EnableInputs();
            Apply(0f);
        }

        private void SetEnabled(Action action, bool enabled)
        {
            _slices[(int)action].Enabled = enabled;
            _enabled[(int)action] = enabled;
        }

        private void Hide()
        {
            _closing = true;
            _open.Target = 0f;
            DisableInputs();
        }

        private void Update()
        {
            if (!_visible) return;

            float dt = Time.unscaledDeltaTime;
            _age += dt;

            if (!_closing) HandleInput();
            Apply(dt);

            if (_closing && _open.Value < 0.03f)
            {
                _canvasRoot.SetActive(false);
                _visible = false;
            }
        }

        // ---- girdi ----

        private void HandleInput()
        {
            if (_back.WasPressedThisFrame())
            {
                Activate(Action.Resume);
                return;
            }

            int next = _selected;
            next = RadialMenuSelection.Pick(_stick.ReadValue<Vector2>(), next, _enabled, stickDeadzone);
            if (_dpad.WasPressedThisFrame()) next = RadialMenuSelection.Pick(_dpad.ReadValue<Vector2>(), next, _enabled, 0.3f);
            if (_next.WasPressedThisFrame()) next = RadialMenuSelection.Rotate(next, +1, _enabled);
            if (_previous.WasPressedThisFrame()) next = RadialMenuSelection.Rotate(next, -1, _enabled);
            if (next != _selected) Select(next);

            if (_submit.WasPressedThisFrame() && _age >= entranceLock) Activate(_slices[_selected].Action);
        }

        private void Select(int index)
        {
            _selected = index;
            _paintPending = false;
            _backdrop.SetPose(index);
            for (int i = 0; i < _slices.Length; i++) _slices[i].Pop.Target = i == index ? 1f : 0f;
            _slices[index].Kick.Value = 1.2f; // gölge çakılır
            // Seçili dilimin üstüne dönerken hafif bir tepme.
            _slices[index].Pop.Kick(2.5f);
            _discKick.Kick(discSelectKick);
        }

        private void Activate(Action action)
        {
            if (!_slices[(int)action].Enabled) return;

            var pause = PauseManager.Instance;
            if (pause != null) pause.Resume();

            switch (action)
            {
                case Action.Quit:
                    // Çok oyunculuda lobiye döner ve rakibe haber verir; tek oyunculuda ana menü.
                    if (!PauseManager.TryMultiplayerQuit()) SceneManager.LoadScene(MainMenuSceneName);
                    break;
                case Action.Retry:
                    // Mevcut ölüm/respawn akışı: son checkpoint'te doğar, ölüm sayılır.
                    var health = FindFirstObjectByType<PlayerHealth>();
                    if (health != null)
                    {
                        health.NoteCause(PlayerHealth.CauseRetry);
                        health.Kill();
                    }
                    break;
            }
        }

        private void BuildInputs()
        {
            _stick = new InputAction("PauseStick", InputActionType.Value, "<Gamepad>/leftStick");
            _dpad = new InputAction("PauseDpad", InputActionType.Value, "<Gamepad>/dpad");
            _submit = new InputAction("PauseSubmit", InputActionType.Button, "<Gamepad>/buttonSouth");
            _back = new InputAction("PauseBack", InputActionType.Button, "<Gamepad>/buttonEast");
            _previous = new InputAction("PausePrevious", InputActionType.Button, "<Gamepad>/leftShoulder");
            _next = new InputAction("PauseNext", InputActionType.Button, "<Gamepad>/rightShoulder");
        }

        private void EnableInputs()
        {
            _stick.Enable(); _dpad.Enable(); _submit.Enable(); _back.Enable(); _previous.Enable(); _next.Enable();
        }

        private void DisableInputs()
        {
            if (_stick == null) return;
            _stick.Disable(); _dpad.Disable(); _submit.Disable(); _back.Disable(); _previous.Disable(); _next.Disable();
        }

        // ---- hareket ----

        private void Apply(float dt)
        {
            _open.Step(dt);
            _twist.Step(dt);
            _backdrop.Step(dt);
            float open = Mathf.Clamp01(_open.Value);
            // Giriş solmayla değil dilimlerin kendi hareketiyle olur; yalnızca kapanış topluca solar.
            _group.alpha = _closing ? open : 1f;
            _ring.localScale = Vector3.one * (_closing ? Mathf.Lerp(0.92f, 1f, open) : 1f);
            _ring.localRotation = Quaternion.Euler(0f, 0f, _twist.Value);

            // Disk halkayla dönmez (yazı düz okunur); kapanışta halkayla birlikte küçülür.
            _discEnter.Step(dt);
            _discKick.Step(dt);
            if (!_discLanded && _discEnter.Value >= 1f)
            {
                _discLanded = true;
                _discKick.Value = 1.2f; // ilk kez oturunca gölge çakılır
                _discStamp.Target = 1f;
                _discTagSlide.Target = 1f;
            }
            _discStamp.Step(dt);
            _discTagSlide.Step(dt);
            // stamp 0 → 1: numara büyükten (discStampScale) gerçek boyuna çakılır; disk gelirken görünmez.
            float stamp = _discStamp.Value;
            _discNumberRoot.localScale = _discLanded
                ? Vector3.one * Mathf.Max(0f, Mathf.LerpUnclamped(discStampScale, 1f, stamp))
                : Vector3.zero;
            _discTag.anchoredPosition = _discTagBase + new Vector2(-14f * Unit * (1f - _discTagSlide.Value), 0f);
            _discTag.localScale = new Vector3(Mathf.Clamp01(_discTagSlide.Value * 1.5f), 1f, 1f);
            float discScale = Mathf.Max(0f, _discEnter.Value) * (1f + 0.04f * _discKick.Value);
            _disc.localScale = Vector3.one * (discScale * (_closing ? Mathf.Lerp(0.92f, 1f, open) : 1f));
            _discShadow.anchoredPosition = _discShadowBase * (1f + _discKick.Value);

            if (_paintPending && _age >= paintDelay)
            {
                _paintPending = false;
                var painted = _slices[_selected];
                painted.Pop.Target = 1f;
                painted.Kick.Value = 1.2f; // boya vurunca gölge çakılır
                painted.Pop.Kick(2.5f);
            }

            float growth = selectedOuterRadius / outerRadius - 1f;
            for (int i = 0; i < _slices.Length; i++)
            {
                var s = _slices[i];
                if (s.EnterWait > 0f)
                {
                    s.EnterWait -= dt;
                    if (s.EnterWait <= 0f) s.Enter.Target = 0f;
                }

                s.Pop.Step(dt);
                s.Kick.Step(dt);
                s.Enter.Step(dt);

                float pop = s.Pop.Value;
                float enter = s.Enter.Value; // 1 = girişin başı, 0 = oturdu (hafif aşım negatife gider)
                float enterClamped = Mathf.Clamp01(enter);
                // Dilim kendi yönünde içeriden gelir: konum + ölçek + görünürlük birlikte.
                s.Root.anchoredPosition = s.Direction * (selectedOffset * Unit * pop - enterDistance * Unit * enter);
                s.Root.localScale = Vector3.one * ((1f + growth * pop) * (1f - (1f - enterScale) * enter));
                s.Group.alpha = 1f - enterClamped;
                s.Shadow.anchoredPosition = s.ShadowBase * (1f + 0.8f * Mathf.Clamp01(pop) + s.Kick.Value);

                Color fill = !s.Enabled ? Color.Lerp(_theme.Muted, _theme.Ink, 0.35f)
                    : Color.Lerp(_theme.Muted, _theme.Yellow, Mathf.Clamp01(pop));
                if (s.Fill.color != fill) s.Fill.color = fill;

                Color label = !s.Enabled ? new Color(_theme.ConcreteSlab.r, _theme.ConcreteSlab.g, _theme.ConcreteSlab.b, 0.35f)
                    : Color.Lerp(_theme.ConcreteSlab, _theme.Ink, Mathf.Clamp01(pop));
                if (s.Label.color != label) s.Label.color = label;
                s.Label.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Clamp01(pop));
            }
        }

        // ---- arayüz ----

        private void BuildUi()
        {
            _canvasRoot = new GameObject("PauseMenuCanvas", typeof(RectTransform));
            _canvasRoot.transform.SetParent(transform, false);
            var canvas = _canvasRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            // Tam sayı sanat pikseli ölçeği (UR-3): HUD ve diğer ekranlarla aynı kural; ayarları UiPixelScale yapar.
            _canvasRoot.AddComponent<CanvasScaler>();
            _canvasRoot.AddComponent<UiPixelScale>();
            _group = _canvasRoot.AddComponent<CanvasGroup>();
            _group.interactable = false;
            _group.blocksRaycasts = false;

            _backdrop = new PauseBackdrop();
            _backdrop.Build(_canvasRoot.transform, _theme);

            _ring = NewRect("Ring", _canvasRoot.transform);
            _ring.anchorMin = _ring.anchorMax = _ring.pivot = new Vector2(0.5f, 0.5f);
            _ring.anchoredPosition = Vector2.zero;

            float border = _theme.BorderWidthFor(UiScreen.Pause) * Unit;
            float shadow = _theme.ShadowOffsetFor(UiScreen.Pause) * Unit;
            float inner = innerRadius * Unit, outer = outerRadius * Unit;
            float sweep = 90f - gapDegrees;

            for (int i = 0; i < _slices.Length; i++)
            {
                var s = _slices[i];
                s.Direction = RadialMenuSelection.SliceDirection(i, _slices.Length);
                s.Root = NewRect("Slice " + s.Action, _ring);
                Center(s.Root, outer * 2f);
                s.Group = s.Root.gameObject.AddComponent<CanvasGroup>();

                float start = i * 90f - 45f + gapDegrees * 0.5f;
                // Sert gölge ve dış çizgi: aynı şekil, ink; çizgi her yönde `border` kadar geniş.
                float midRadius = (inner + outer) * 0.5f;
                float borderDeg = border / midRadius * Mathf.Rad2Deg;
                s.Shadow = NewArc("Shadow", s.Root, outer + border, inner - border, start - borderDeg, sweep + 2f * borderDeg, _theme.Ink).rectTransform;
                s.ShadowBase = new Vector2(shadow, -shadow);
                NewArc("Outline", s.Root, outer + border, inner - border, start - borderDeg, sweep + 2f * borderDeg, _theme.Ink);
                s.Fill = NewArc("Fill", s.Root, outer, inner, start, sweep, _theme.Muted);

                s.Label = NewLabel(s, i);
            }

            BuildDisc(border, shadow);
        }

        /// <summary>Halkanın ortasında açık beton disk: üstte "ROOM", ortada kırmızı oda numarası (mockup).</summary>
        private void BuildDisc(float border, float shadow)
        {
            _disc = NewRect("Disc", _canvasRoot.transform);
            float radius = discRadius * Unit;
            Center(_disc, (radius + border) * 2f);

            _discShadow = NewArc("Shadow", _disc, radius + border, 0f, 0f, 360f, _theme.Ink).rectTransform;
            _discShadowBase = new Vector2(shadow, -shadow);
            NewArc("Outline", _disc, radius + border, 0f, 0f, 360f, _theme.Ink);
            NewArc("Fill", _disc, radius, 0f, 0f, 360f, _theme.ConcreteSlab);

            BuildDiscTag();
            BuildDiscNumber();
            _disc.localScale = Vector3.zero;
        }

        /// <summary>"ROOM": ink etiket üstünde kâğıt rengi kalın başlık fontu (ince mono küçük boyda okunmuyordu), numarayla aynı eğimde.</summary>
        private void BuildDiscTag()
        {
            _discTag = NewRect("RoomTag", _disc);
            _discTag.anchorMin = _discTag.anchorMax = new Vector2(0.5f, 0.5f);
            _discTag.pivot = new Vector2(0f, 0.5f); // soldan açılır
            _discTag.localRotation = Quaternion.Euler(0f, 0f, discTilt);
            _discTag.gameObject.AddComponent<Image>().color = _theme.Ink;
            _discTag.GetComponent<Image>().raycastTarget = false;

            _discLabel = NewDiscText("RoomLabel", _discTag, _theme.TitleFont,
                discLabelSize, _theme.Paper);
            _discLabel.characterSpacing = discLabelSpacing;
            _discLabel.text = "ROOM";
        }

        /// <summary>
        /// Etiketi yazıya göre boyutlar: yanlarda 3, üst-altta 1,5 sanat pikseli pay; son harften sonraki aralık kırpılır.
        /// Açılışta çağrılır: TMP ölçüsü ancak hiyerarşi etkinken doğru gelir.
        /// </summary>
        private void FitDiscTag()
        {
            float width = _discLabel.GetPreferredValues(_discLabel.text).x;
            float padX = 3f * Unit, padY = 1.5f * Unit;
            float trailing = discLabelSpacing * 0.01f * discLabelSize * Unit;
            _discTag.sizeDelta = new Vector2(width - trailing + padX * 2f, discLabelSize * Unit + padY * 2f);
            // Büyük harfler satır kutusunda aşağıda oturur; görsel ortalama için hafif yukarı.
            _discLabel.rectTransform.anchoredPosition = new Vector2(trailing * 0.5f, 0.75f * Unit);
            // Pivot sol kenarda; etiket eğimle birlikte merkezde dursun.
            float half = _discTag.sizeDelta.x * 0.5f;
            float tilt = discTilt * Mathf.Deg2Rad;
            _discTagBase = new Vector2(-half * Mathf.Cos(tilt), discLabelOffset * Unit - half * Mathf.Sin(tilt));
            _discTag.anchoredPosition = _discTagBase;
        }

        /// <summary>Oda numarası: kırmızı, sıkı, eğik, ink ekstrüzyonlu (oda kartı gibi). Kopyalar kapla ölçeklensin diye kendi kabında.</summary>
        private void BuildDiscNumber()
        {
            _discNumberRoot = NewRect("RoomNumber", _disc);
            Center(_discNumberRoot, 0f);
            _discNumberRoot.anchoredPosition = new Vector2(0f, -discNumberOffset * Unit);
            _discNumberRoot.localRotation = Quaternion.Euler(0f, 0f, discTilt);

            _discNumber = NewDiscText("NumberText", _discNumberRoot, _theme.TitleFont, discNumberSize, _theme.Red);
            _discNumber.characterSpacing = discNumberSpacing;
            _discNumber.text = "00";
            // Ekstrüzyon aşağı-sağa uzar; yazıyı yarısı kadar sol-üste kaydır ki kütle diskte ortalı dursun.
            int depth = _theme.ExtrusionDepthFor(UiScreen.Pause);
            _discNumber.rectTransform.anchoredPosition = -UiExtrudedText.OffsetFor(depth, Unit) * 0.5f;
            _discExtrusion = _discNumber.gameObject.AddComponent<UiExtrudedText>();
            _discExtrusion.Screen = UiScreen.Pause;
        }

        private TMP_Text NewDiscText(string name, Transform parent, TMP_FontAsset font, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size * Unit;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.color = color;
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(discRadius * 2f * Unit, size * 1.4f * Unit);
            return text;
        }

        /// <summary>Oyuncunun bulunduğu odanın numarası (iki hane); numarasız oda ya da oda yoksa "--".</summary>
        private static string CurrentRoomLabel()
        {
            foreach (var room in FindObjectsByType<Room>(FindObjectsSortMode.None))
                if (room.IsCurrent && room.RoomId > 0) return room.RoomId.ToString("00");
            return "--";
        }

        private TMP_Text NewLabel(Slice s, int index)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(s.Root, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (_theme.TitleFont != null) text.font = _theme.TitleFont;
            text.text = s.Action.ToString().ToLowerInvariant();
            text.fontSize = labelSize * Unit;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.color = _theme.ConcreteSlab;

            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(360f, 120f);
            rt.anchoredPosition = s.Direction * (labelRadius * Unit);
            // Yanlardaki yazılar dilimin boyunca okunur (mockup): sağ saat yönünde, sol saatin tersine döner.
            rt.localRotation = Quaternion.Euler(0f, 0f, index == 1 ? -90f : index == 3 ? 90f : 0f);
            return text;
        }

        private static UiArc NewArc(string name, Transform parent, float outer, float inner, float startDegrees, float sweepDegrees, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            var arc = go.AddComponent<UiArc>();
            Center(arc.rectTransform, outer * 2f);
            arc.InnerRadiusRatio = Mathf.Clamp(inner / outer, 0f, 0.99f);
            arc.StartDegrees = startDegrees;
            arc.FillAmount = sweepDegrees / 360f;
            arc.raycastTarget = false;
            arc.color = color;
            return arc;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Center(RectTransform rt, float size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(size, size);
        }
    }
}
