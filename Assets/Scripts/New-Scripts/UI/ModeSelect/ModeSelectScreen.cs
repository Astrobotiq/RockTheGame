using System;
using System.Text.RegularExpressions;
using New_Scripts.Player;
using New_Scripts.UI.Shapes;
using New_Scripts.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace New_Scripts.UI.ModeSelect
{
    /// <summary>
    /// Mod seçim ekranı, "Kumanda" düzeni (docs/mod-ekrani-kumanda-plani.md): ana menünün üstüne açılır. Solda iki
    /// eşit soru (aim, swing), sağda seçimi gösteren canlı sahne ve kumanda. Yukarı/aşağı soruyu, sol/sağ cevabı
    /// değiştirir; A iki seçimi birden kaydedip devam eder, B geri döner. X diskin kontrolünü oyuncuya verir
    /// (<see cref="ModeTrySim"/>); denemede B seçeneklere döner. Odak aim'de, cevaplar kayıtlı değerlerde
    /// başlar. Arayüz açılışta kodla kurulur (sahne kaydı yok); hareket <see cref="UiSpring"/> ile, unscaled zaman.
    /// </summary>
    public sealed class ModeSelectScreen : MonoBehaviour
    {
        private const float CanvasWidth = 1920f;
        private const float CanvasHeight = 1080f;
        private const int TitleDepth = 10;
        private static readonly Vector2 OptionSize = new Vector2(276f, 104f);

        private ModeSelectSettingsSO _settings;
        private UiThemeSO _theme;
        private Action _onConfirm;
        private Action _onBack;
        private CanvasGroup _group;
        private readonly Question[] _questions = new Question[2];
        private ModeDemoStage _stage;
        private ModeDemoPad _pad;
        private RectTransform _title, _stageRoot, _padRoot, _beam, _cursor, _cursorRing;
        private RectTransform _hint, _hintBorder, _hintFace;
        private TextMeshProUGUI _hintText;
        private readonly TextMeshProUGUI[] _description = new TextMeshProUGUI[2];
        private UiSpring _titleEnter, _stageEnter, _padEnter, _cursorEnter, _cursorY, _pose;
        private InputAction _stick, _dpad, _submit, _back, _try, _rightStick, _leftTrigger, _rightTrigger;
        private const float TriggerThreshold = 0.1f; // oyundaki InputHandler ile aynı
        private ModeTrySim _trySim;
        private UiSpring _tryBlend;
        private bool _trying;
        private bool _waitNeutral;
        private readonly int[] _values = new int[2];
        private int _focus;
        private float _age;
        private float _demoTime;
        private float _confirmAge = -1f;
        private bool _jumpedToRightArm;
        private bool _closed;

        public NodeAimMode Selected => (NodeAimMode)_values[0];
        public SwingStickMode SelectedSwingStick => (SwingStickMode)_values[1];
        public bool IsRowFocused => _focus == 1;

        public bool IsTrying => _trying;

        /// <summary>Canlı sahne: ekranın gösterdiği ayarları ve son resmi okumak için.</summary>
        public ModeDemoStage Stage => _stage;

        /// <summary>Giriş bitmeden ve onaydan sonra girdi alınmaz.</summary>
        public bool IsLocked => _closed || _confirmAge >= 0f || _age < _settings.EntranceLock;

        public static ModeSelectScreen Open(Action onConfirm, Action onBack)
        {
            var go = new GameObject("ModeSelectScreen", typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            var screen = go.AddComponent<ModeSelectScreen>();
            screen._onConfirm = onConfirm;
            screen._onBack = onBack;
            screen.Build();
            return screen;
        }

        public void Select(NodeAimMode mode) => SetValue(0, (int)mode);

        public void SelectSwingStick(SwingStickMode mode) => SetValue(1, (int)mode);

        /// <summary>Odağı swing sorusuna indirir ya da aim sorusuna döndürür.</summary>
        public void FocusRow(bool row)
        {
            int focus = row ? 1 : 0;
            if (IsLocked || focus == _focus) return;
            _focus = focus;
            // İki swing cevabının farkı yalnız sağ kolda görünür: ilk geçişte sahne oraya atlar.
            if (row && !_jumpedToRightArm)
            {
                _jumpedToRightArm = true;
                if (_stage.Frame.Holding != ActiveArm.Right) _demoTime = ModeDemoSim.SwingTime + ModeDemoSim.FlightTime;
            }

            ApplySelection();
        }

        /// <summary>Diskin kontrolünü oyuncuya verir: sağ kolla asılı başlar.</summary>
        public void Try()
        {
            if (IsLocked || _trying || _settings.Stats == null) return;
            _trying = true;
            if (_trySim == null) _trySim = new ModeTrySim(_settings.Stats);
            _trySim.Reset();
            _tryBlend.Target = 1f;
            SetHint(_settings.TryHint);
            Describe(Selected == NodeAimMode.Classic
                ? _settings.TryNormalDescription
                : _settings.TryAssistedDescription);
        }

        private void LeaveTry()
        {
            _trying = false;
            // Sallamakta olan stick ortaya dönmeden cevabı değiştirmesin.
            _waitNeutral = true;
            _tryBlend.Target = 0f;
            SetHint(_settings.Hint);
            ApplySelection();
        }

        /// <summary>Sol stick + D-pad: baskın eksen; yukarı/aşağı soru, sol/sağ cevap. Denemede stick sallar, seçmez.</summary>
        public void Navigate(Vector2 move)
        {
            if (_trying) return;
            if (_waitNeutral)
            {
                if (move.sqrMagnitude < 0.04f) _waitNeutral = false;
                return;
            }

            if (Mathf.Abs(move.y) > Mathf.Abs(move.x))
            {
                if (Mathf.Abs(move.y) > 0.5f) FocusRow(move.y < 0f);
            }
            else if (Mathf.Abs(move.x) > 0.5f)
            {
                SetValue(_focus, move.x > 0f ? 1 : 0);
            }
        }

        /// <summary>İki seçimi kaydeder; seçilen levhalar çakılır, ekran girdiği yönlerden çıkar ve devam edilir.</summary>
        public void Confirm()
        {
            if (IsLocked) return;
            GameplaySettingsSO.Instance.NodeAimMode = Selected;
            GameplaySettingsSO.Instance.SwingStickMode = SelectedSwingStick;
            GameplaySettingsSO.Instance.MarkModeChosen();
            _confirmAge = 0f;
            for (int i = 0; i < _questions.Length; i++) _questions[i].Press(_values[i], _settings.ShadowKick);
        }

        public void Back()
        {
            if (IsLocked) return;
            if (_trying)
            {
                LeaveTry();
                return;
            }

            _closed = true;
            _onBack?.Invoke();
            Destroy(gameObject);
        }

        private void SetValue(int question, int value)
        {
            if (IsLocked || _values[question] == value) return;
            _values[question] = value;
            _questions[question].Kick(value, _settings.ShadowKick);
            ApplySelection();
        }

        private void OnEnable()
        {
            // Lobi ve pause gibi: yalnızca gamepad, kendi eylemleri.
            _stick = new InputAction("ModeSelectStick", InputActionType.Value, "<Gamepad>/leftStick");
            _dpad = new InputAction("ModeSelectDpad", InputActionType.Value, "<Gamepad>/dpad");
            _submit = new InputAction("ModeSelectSubmit", InputActionType.Button, "<Gamepad>/buttonSouth");
            _back = new InputAction("ModeSelectBack", InputActionType.Button, "<Gamepad>/buttonEast");
            _try = new InputAction("ModeSelectTry", InputActionType.Button, "<Gamepad>/buttonWest");
            _rightStick = new InputAction("ModeSelectRightStick", InputActionType.Value, "<Gamepad>/rightStick");
            _leftTrigger = new InputAction("ModeSelectLeftTrigger", InputActionType.Value, "<Gamepad>/leftTrigger");
            _rightTrigger = new InputAction("ModeSelectRightTrigger", InputActionType.Value, "<Gamepad>/rightTrigger");
            _try.Enable();
            _rightStick.Enable();
            _leftTrigger.Enable();
            _rightTrigger.Enable();
            _stick.Enable();
            _dpad.Enable();
            _submit.Enable();
            _back.Enable();
        }

        private void OnDisable()
        {
            _stick.Dispose();
            _dpad.Dispose();
            _submit.Dispose();
            _back.Dispose();
            _try.Dispose();
            _rightStick.Dispose();
            _leftTrigger.Dispose();
            _rightTrigger.Dispose();
        }

        private void Update()
        {
            if (_settings == null || _closed) return;

            Navigate(_stick.ReadValue<Vector2>() + _dpad.ReadValue<Vector2>());
            if (_submit.WasPressedThisFrame()) Confirm();
            else if (_back.WasPressedThisFrame()) Back();
            else if (_try.WasPressedThisFrame()) Try();

            if (!_closed) Tick(Time.unscaledDeltaTime);
        }

        private void Tick(float dt)
        {
            _age += dt;
            _demoTime += dt;
            if (_confirmAge >= 0f) _confirmAge += dt;
            // Onaydan sonra 0 → 1, hızlanarak: parçalar girdikleri yöne geri çıkar.
            float exit = _confirmAge < 0f
                ? 0f
                : Mathf.Clamp01((_confirmAge - _settings.ConfirmHold) / Mathf.Max(0.01f, _settings.ExitTime));
            exit *= exit;

            float title = Enter(_titleEnter, 0f, dt);
            _title.anchoredPosition = _settings.TitlePosition + Vector2.left * (900f * (title + exit));
            _tryBlend.Step(dt);
            float trying = _tryBlend.Value;
            for (int i = 0; i < _questions.Length; i++)
                _questions[i].Tick(dt, _age >= 0.1f + i * 0.08f, _settings.TryRetreat * trying + 900f * exit);

            _stageRoot.anchoredPosition = _settings.StagePosition + Vector2.right * (1100f * (Enter(_stageEnter, 0.05f, dt) + exit));
            _padRoot.anchoredPosition = _settings.PadPosition + Vector2.down * (500f * (Enter(_padEnter, 0.16f, dt) + exit));
            float grow = 1f + _settings.TryGrow * trying;
            _stageRoot.localScale = Vector3.one * grow;
            _padRoot.localScale = Vector3.one * (_settings.PadScale * grow);
            // Denemede gezinme yok: imleç çekilir.
            _cursor.localScale = Vector3.one * Mathf.Clamp01(1f - trying);
            _stage.TryBlend = trying;

            ModeDemoFrame frame = _trying
                ? _trySim.Advance(dt, Time.fixedDeltaTime, Selected, SelectedSwingStick, _stick.ReadValue<Vector2>(),
                    _rightStick.ReadValue<Vector2>(), _leftTrigger.ReadValue<float>() > TriggerThreshold,
                    _rightTrigger.ReadValue<float>() > TriggerThreshold)
                : ModeDemoSim.Evaluate(_demoTime, Selected, SelectedSwingStick);
            _stage.Show(frame, _demoTime);
            _pad.Show(frame);

            _pose.Step(dt);
            _beam.localRotation = Quaternion.Euler(0f, 0f, -(0.03f - _pose.Value * 0.012f) * Mathf.Rad2Deg);

            _cursorY.Step(dt);
            _cursor.anchoredPosition = new Vector2(_settings.CursorX - 200f * (Enter(_cursorEnter, 0.3f, dt) + exit),
                _cursorY.Value + 8f);
            _cursorRing.localRotation = Quaternion.Euler(0f, 0f, -2f * Mathf.Rad2Deg * _age);

            if (_confirmAge < 0f) return;
            for (int i = 0; i < _description.Length; i++)
                _description[i].rectTransform.anchoredPosition = _settings.DescriptionPosition +
                    new Vector2(-900f * exit, -38f * i);
            _hint.anchoredPosition = _settings.HintPosition + Vector2.up * (200f * exit);
            // Son yarıda duvar da söner.
            _group.alpha = 1f - Mathf.Clamp01(exit * 2f - 1f);
            if (exit < 1f) return;

            _closed = true;
            _onConfirm?.Invoke();
        }

        /// <summary>Girişte 1 (ekran dışı) → 0 (yerinde); <paramref name="delay"/> sn sonra yola çıkar.</summary>
        private float Enter(UiSpring spring, float delay, float dt)
        {
            if (_age >= delay) spring.Target = 0f;
            spring.Step(dt);
            return spring.Value;
        }

        private void ApplySelection()
        {
            for (int i = 0; i < _questions.Length; i++) _questions[i].Set(_values[i], _focus == i);
            _cursorY.Target = _focus == 0 ? _settings.AimRowY : _settings.SwingRowY;
            // Kirişin açısı her odak + cevapta sabit: aynı seçim hep aynı poz.
            _pose.Target = _focus * 2 + _values[_focus];
            _stage.Configure(Selected, SelectedSwingStick);
            _pad.Configure(Selected, SelectedSwingStick);
            Describe(_focus == 0
                ? _values[0] == 0 ? _settings.NormalDescription : _settings.AssistedDescription
                : _values[1] == 0 ? _settings.EachArmDescription : _settings.LeftStickDescription);
        }

        private void Describe(string text)
        {
            // Cümle ya da virgülden böl: en çok iki satır.
            string[] lines = Regex.Split(text, "(?<=[.,]) ");
            _description[0].text = lines[0];
            _description[1].text = lines.Length > 1 ? string.Join(" ", lines, 1, lines.Length - 1) : string.Empty;
        }

        private void SetHint(string text)
        {
            _hintText.text = text;
            var size = new Vector2(Mathf.Round(_hintText.GetPreferredValues(text).x) + 40f, 56f);
            _hint.sizeDelta = _hintFace.sizeDelta = size;
            _hintBorder.sizeDelta = size + Vector2.one * 12f;
            _hint.anchoredPosition = _settings.HintPosition;
        }

        // ---- Kurulum ----

        private void Build()
        {
            _settings = ModeSelectSettingsSO.Load();
            _theme = UiThemeSO.Load();
            // Hiç seçmemiş oyuncuya öneri seçili gelir; ayarın varsayılanı değişmez, B hiçbir şey kaydetmez.
            var saved = GameplaySettingsSO.Instance;
            bool chosen = saved.HasChosenMode;
            _values[0] = (int)(chosen ? saved.NodeAimMode : NodeAimMode.Auto);
            _values[1] = (int)(chosen ? saved.SwingStickMode : SwingStickMode.LeftStick);

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            // Ana menü gibi tam ekran kompozisyon: ScaleWithScreenSize (bkz. MainMenuBuilder).
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(CanvasWidth, CanvasHeight);
            scaler.matchWidthOrHeight = 0.5f;
            _group = gameObject.AddComponent<CanvasGroup>();
            var root = (RectTransform)transform;

            var wall = ModeUi.Rect("Wall", root, Vector2.zero, Vector2.zero);
            wall.anchorMin = Vector2.zero;
            wall.anchorMax = Vector2.one;
            wall.gameObject.AddComponent<Image>().color = _theme.ConcreteWall;
            wall.gameObject.AddComponent<UiConcreteSurface>();

            // Sürekli hareket eden sahne ve kumanda ayrı alt canvas'ta: ekranın geri kalanı yeniden kurulmaz.
            _stage = ModeDemoStage.Create(root, _settings, _theme);
            _stageRoot = (RectTransform)_stage.transform;
            _stage.gameObject.AddComponent<Canvas>();

            _beam = ModeUi.Box(root, "Beam", _theme.Ink, new Vector2(24f, 1260f)).rectTransform;
            _beam.pivot = new Vector2(0.5f, 1200f / 1260f);
            _beam.anchoredPosition = new Vector2(_settings.BeamX, CanvasHeight * 0.5f);

            _pad = ModeDemoPad.Create(root, _settings, _theme);
            _padRoot = (RectTransform)_pad.transform;
            _pad.gameObject.AddComponent<Canvas>();

            BuildTitle(root);
            _questions[0] = BuildQuestion(root, _settings.AimLabel, _settings.AimRowY,
                new[] { _settings.NormalName, _settings.AssistedName });
            _questions[1] = BuildQuestion(root, _settings.SwingLabel, _settings.SwingRowY,
                new[] { _settings.EachArmName, _settings.LeftStickName });

            _cursor = ModeUi.Rect("Cursor", root, Vector2.zero, Vector2.zero);
            _cursorRing = ModeUi.Rect("Ring", _cursor, Vector2.zero, Vector2.zero);
            ModeUi.Disc(_cursorRing, "Arc", 29.5f, _theme.Ink, default, 16.5f / 29.5f).FillAmount = 5f / (2f * Mathf.PI);

            for (int i = 0; i < _description.Length; i++)
                _description[i] = Text(root, "Description", _theme.MonoBoldFont, 25f, _theme.Ink,
                    TextAlignmentOptions.BaselineLeft, _settings.DescriptionPosition + Vector2.down * (38f * i));

            BuildHint(root);

            _titleEnter = EntranceSpring();
            _stageEnter = EntranceSpring();
            _padEnter = EntranceSpring();
            _cursorEnter = EntranceSpring();
            _cursorY = Spring();
            _pose = Spring();
            _tryBlend = Spring();
            ApplySelection();
            _cursorY.Value = _cursorY.Target;
            _pose.Value = _pose.Target;
            foreach (var question in _questions) question.Snap();
            SetHint(_settings.Hint);
            Tick(0f);
        }

        private void BuildTitle(RectTransform root)
        {
            _title = ModeUi.Rect("Title", root, Vector2.zero, Vector2.zero);
            _title.localRotation = Quaternion.Euler(0f, 0f, 3f);
            string[] lines = _settings.Title.Split('\n');
            for (int line = 0; line < lines.Length; line++)
            {
                var baseline = new Vector2(0f, -86f * line);
                for (int depth = TitleDepth; depth >= 0; depth--)
                    Text(_title, depth == 0 ? "Face" : "Depth", _theme.TitleFont, 86f, depth == 0 ? _theme.Red : _theme.Ink,
                        TextAlignmentOptions.BaselineLeft, baseline + new Vector2(depth, -depth)).text = lines[line];
            }
        }

        private Question BuildQuestion(RectTransform root, string label, float rowY, string[] options)
        {
            var rect = ModeUi.Rect(label, root, Vector2.zero, Vector2.zero);
            var name = Text(rect, "Name", _theme.TitleFont, 40f, _theme.Ink, TextAlignmentOptions.BaselineLeft,
                new Vector2(_settings.FirstOptionX - OptionSize.x * 0.5f, rowY + 74f));
            name.text = label;

            var built = new Option[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                var option = ModeUi.Rect(options[i], rect,
                    new Vector2(_settings.FirstOptionX + i * _settings.OptionSpacing, rowY), OptionSize);
                // Eğik levha: iki seçenek birbirinin aynası.
                const float skew = 9f, low = 0.7f * skew;
                float a = OptionSize.x * 0.5f, b = OptionSize.y * 0.5f;
                Vector2[] points = i == 1
                    ? new[] { new Vector2(-a + skew, b), new Vector2(a, b - low), new Vector2(a - skew, -b), new Vector2(-a, -b + low) }
                    : new[] { new Vector2(-a, b - low), new Vector2(a - skew, b), new Vector2(a, -b + low), new Vector2(-a + skew, -b) };
                var border = new Vector2[points.Length];
                for (int p = 0; p < points.Length; p++)
                    border[p] = points[p] + new Vector2(Mathf.Sign(points[p].x), Mathf.Sign(points[p].y)) * 3f;

                var shadow = Slab(option, "Shadow", border, _theme.Ink);
                Slab(option, "Border", border, _theme.Ink);
                var face = Slab(option, "Face", points, _theme.ConcreteSlab);
                var text = Text(option, "Label", _theme.TitleFont, 46f, _theme.Ink, TextAlignmentOptions.Baseline,
                    new Vector2(0f, -15f));
                text.text = options[i];
                // İkinci cevaplar (assisted, left stick) yeni oyuncuya öneri.
                if (i == 1) BuildNewPlayerTag(option);
                built[i] = new Option(_settings, _theme, option, shadow.rectTransform, face, text, i == 1 ? -1f : 1f);
            }

            return new Question(_settings, rect, name, built);
        }

        /// <summary>Levhanın köşesindeki "new here?". Kâğıt ve ink: sarı "seçili" demek.</summary>
        private void BuildNewPlayerTag(RectTransform option)
        {
            var tag = ModeUi.Rect("NewPlayerTag", option, _settings.TagOffset, Vector2.zero);
            tag.localRotation = Quaternion.Euler(0f, 0f, _settings.TagTilt);
            var label = ModeUi.Label(tag, "Label", _theme.MonoBoldFont, 22f, _theme.Ink, TextAlignmentOptions.Center,
                new Vector2(200f, 34f));
            label.text = _settings.NewPlayerTag;
            var size = new Vector2(Mathf.Round(label.GetPreferredValues(label.text).x) + 20f, 34f);
            ModeUi.Box(tag, "Shadow", _theme.Ink, size + Vector2.one * 6f, new Vector2(4f, -4f));
            ModeUi.Box(tag, "Border", _theme.Ink, size + Vector2.one * 6f);
            ModeUi.Box(tag, "Face", _theme.Paper, size);
            label.transform.SetAsLastSibling();
        }

        private void BuildHint(RectTransform root)
        {
            _hint = ModeUi.Rect("Hint", root, Vector2.zero, new Vector2(330f, 56f));
            _hint.pivot = new Vector2(1f, 0.5f);
            var content = ModeUi.Rect("Content", _hint, Vector2.zero, Vector2.zero);
            _hintBorder = ModeUi.Box(content, "Border", _theme.Ink, _hint.sizeDelta).rectTransform;
            _hintFace = ModeUi.Box(content, "Face", _theme.ConcreteSlab, _hint.sizeDelta).rectTransform;
            _hintText = ModeUi.Label(content, "Label", _theme.MonoBoldFont, 24f, _theme.Ink, TextAlignmentOptions.Center,
                new Vector2(600f, 56f));
        }

        private UiSpring Spring() => new UiSpring(_settings.SpringStiffness, _settings.SpringDamping);

        private UiSpring EntranceSpring() =>
            new UiSpring(_settings.EntranceStiffness, _settings.EntranceDamping) { Value = 1f, Target = 1f };

        /// <summary>Taban çizgisi <paramref name="position"/>'da duran yazı; sola yaslıysa sol ucu da orada.</summary>
        private static TextMeshProUGUI Text(Transform parent, string name, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions alignment, Vector2 position)
        {
            var label = ModeUi.Label(parent, name, font, size, color, alignment, new Vector2(10f, size), position);
            if (alignment == TextAlignmentOptions.BaselineLeft) label.rectTransform.pivot = new Vector2(0f, 0.5f);
            label.rectTransform.anchoredPosition = position;
            return label;
        }

        private static UiPolygon Slab(Transform parent, string name, Vector2[] points, Color color)
        {
            var polygon = ModeUi.Rect(name, parent, Vector2.zero, OptionSize).gameObject.AddComponent<UiPolygon>();
            polygon.SetPoints(points);
            polygon.color = color;
            polygon.raycastTarget = false;
            return polygon;
        }

        /// <summary>Bir soru: adı ve iki cevabı. Girişte soldan gelir, odaktayken sağa kayar.</summary>
        private sealed class Question
        {
            private readonly ModeSelectSettingsSO _settings;
            private readonly RectTransform _root;
            private readonly TextMeshProUGUI _label;
            private readonly Option[] _options;
            private readonly UiSpring _focus, _enter;

            public Question(ModeSelectSettingsSO settings, RectTransform root, TextMeshProUGUI label, Option[] options)
            {
                _settings = settings;
                _root = root;
                _label = label;
                _options = options;
                _focus = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _enter = new UiSpring(settings.EntranceStiffness, settings.EntranceDamping) { Value = 1f, Target = 1f };
            }

            public void Set(int value, bool focused)
            {
                _focus.Target = focused ? 1f : 0f;
                _label.fontSize = focused ? 46f : 40f;
                for (int i = 0; i < _options.Length; i++) _options[i].Set(i == value, focused);
            }

            public void Kick(int value, float velocity) => _options[value].Kick(velocity);

            public void Press(int value, float velocity) => _options[value].Press(velocity);

            public void Snap()
            {
                _focus.Value = _focus.Target;
                foreach (var option in _options) option.Snap();
            }

            public void Tick(float dt, bool entered, float retreat)
            {
                if (entered) _enter.Target = 0f;
                _enter.Step(dt);
                _focus.Step(dt);
                _root.anchoredPosition = new Vector2(_focus.Value * _settings.FocusShift - 900f * _enter.Value - retreat, 0f);
                foreach (var option in _options) option.Tick(dt, _focus.Value);
            }
        }

        /// <summary>
        /// Bir cevap levhası. Sarı = odaktaki sorunun seçili cevabı, ink = öbür sorunun seçili cevabı, beton = seçili
        /// değil (saydamlık yok). Seçilince büyür ve eğilir, değişince gölgesi teper.
        /// </summary>
        private sealed class Option
        {
            private readonly ModeSelectSettingsSO _settings;
            private readonly UiThemeSO _theme;
            private readonly RectTransform _root, _shadow;
            private readonly Graphic _face;
            private readonly TextMeshProUGUI _text;
            private readonly float _tilt;
            private readonly UiSpring _selected, _kick, _pop;
            private bool _isSelected;

            public Option(ModeSelectSettingsSO settings, UiThemeSO theme, RectTransform root, RectTransform shadow,
                Graphic face, TextMeshProUGUI text, float tilt)
            {
                _settings = settings;
                _theme = theme;
                _root = root;
                _shadow = shadow;
                _face = face;
                _text = text;
                _tilt = tilt;
                _selected = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _kick = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _pop = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
            }

            public void Set(bool selected, bool focused)
            {
                _isSelected = selected;
                _selected.Target = selected ? 1f : 0f;
                _face.color = !selected ? _theme.ConcreteSlab : focused ? _theme.Yellow : _theme.Ink;
                _text.color = selected && !focused ? _theme.Paper : _theme.Ink;
            }

            public void Kick(float velocity) => _kick.Kick(velocity);

            /// <summary>Onay: levha büyüyüp oturur, gölgesi çakılır.</summary>
            public void Press(float velocity)
            {
                _kick.Kick(velocity);
                _pop.Kick(3f);
            }

            public void Snap() => _selected.Value = _selected.Target;

            public void Tick(float dt, float focus)
            {
                _selected.Step(dt);
                _kick.Step(dt);
                _pop.Step(dt);
                float q = _selected.Value;
                _root.localScale = Vector3.one *
                                   Mathf.LerpUnclamped(_settings.UnselectedScale, _settings.SelectedScale, q) *
                                   (1f + _pop.Value);
                _root.localRotation = Quaternion.Euler(0f, 0f, _tilt * 0.018f * Mathf.Rad2Deg * q);
                float offset = _isSelected
                    ? Mathf.LerpUnclamped(_settings.SelectedShadowOffset, _settings.FocusShadowOffset, focus) + _kick.Value
                    : _settings.ShadowOffset;
                _shadow.anchoredPosition = new Vector2(offset, -offset);
            }
        }
    }
}
