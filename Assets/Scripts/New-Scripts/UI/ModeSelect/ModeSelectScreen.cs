using System;
using New_Scripts.Player;
using New_Scripts.UI.Shapes;
using New_Scripts.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace New_Scripts.UI.ModeSelect
{
    /// <summary>
    /// Mod seçim ekranı, "iki levha" (docs/otomatik-nisan-plani.md §4b): ana menünün üstüne açılır. Sol/sağ odaktakini
    /// değiştirir, aşağı "swing stick" satırına iner, yukarı levhalara döner; A iki seçimi birden kaydedip devam eder,
    /// B geri döner. Odak levhalarda, imleç kayıtlı modda başlar. Arayüz açılışta kodla kurulur (sahne kaydı yok);
    /// hareket <see cref="UiSpring"/> ile, unscaled zaman. Levhalarda oyundan kaydedilmiş döngülü, sessiz klipler (ON13).
    /// </summary>
    public sealed class ModeSelectScreen : MonoBehaviour
    {
        private const float CanvasWidth = 1920f;
        private const float CanvasHeight = 1080f;
        private const float CardY = -118f;
        private static readonly Vector2 CardSize = new Vector2(730f, 570f);

        private ModeSelectSettingsSO _settings;
        private UiThemeSO _theme;
        private Action _onConfirm;
        private Action _onBack;
        private CanvasGroup _group;
        private readonly Card[] _cards = new Card[2];
        private readonly RenderTexture[] _clipTextures = new RenderTexture[2];
        private RectTransform _title;
        private RectTransform _cursor;
        private RectTransform _cursorRing;
        private RectTransform _stamp;
        private CanvasGroup _stampGroup;
        private TextMeshProUGUI _stampText;
        private TextMeshProUGUI _description;
        private UiSpring _titleX, _cursorX, _stampScale, _rowFocus;
        private Row _row;
        private int _swing;
        private bool _rowFocused;
        private InputAction _stick, _dpad, _submit, _back;
        private int _selected;
        private float _age;
        private float _confirmAge = -1f;
        private float _ringAngle;
        private float _spin;
        private bool _closed;

        public NodeAimMode Selected => (NodeAimMode)_selected;
        public SwingStickMode SelectedSwingStick => (SwingStickMode)_swing;
        public bool IsRowFocused => _rowFocused;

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

        public void Select(NodeAimMode mode)
        {
            if (IsLocked || (int)mode == _selected) return;
            int direction = (int)mode > _selected ? 1 : -1;
            _selected = (int)mode;
            ApplySelection();
            _cards[_selected].ShadowKick.Kick(_settings.ShadowKick);
            _spin = direction * 640f;
        }

        /// <summary>Odağı swing stick satırına indirir ya da levhalara döndürür.</summary>
        public void FocusRow(bool row)
        {
            if (IsLocked || row == _rowFocused) return;
            _rowFocused = row;
            _rowFocus.Target = row ? 1f : 0f;
            _spin = row ? 640f : -640f;
            _row.SetFocused(row);
            ApplyDescription();
        }

        public void SelectSwingStick(SwingStickMode mode)
        {
            if (IsLocked || (int)mode == _swing) return;
            int direction = (int)mode > _swing ? 1 : -1;
            _swing = (int)mode;
            _row.Show(_swing, direction);
            ApplyDescription();
        }

        /// <summary>Seçimi kaydeder; damga ve kısa kapanıştan sonra devam edilir.</summary>
        public void Confirm()
        {
            if (IsLocked) return;
            GameplaySettingsSO.Instance.NodeAimMode = Selected;
            GameplaySettingsSO.Instance.SwingStickMode = SelectedSwingStick;
            _confirmAge = 0f;
            _stampText.text = _selected == 0 ? _settings.NormalName : _settings.AssistedName;
            _stampScale.Value = 2.4f;
            _stampScale.Target = 1f;
        }

        public void Back()
        {
            if (IsLocked) return;
            _closed = true;
            _onBack?.Invoke();
            Destroy(gameObject);
        }

        private void OnEnable()
        {
            // Lobi ve pause gibi: yalnızca gamepad, kendi eylemleri.
            _stick = new InputAction("ModeSelectStick", InputActionType.Value, "<Gamepad>/leftStick");
            _dpad = new InputAction("ModeSelectDpad", InputActionType.Value, "<Gamepad>/dpad");
            _submit = new InputAction("ModeSelectSubmit", InputActionType.Button, "<Gamepad>/buttonSouth");
            _back = new InputAction("ModeSelectBack", InputActionType.Button, "<Gamepad>/buttonEast");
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
        }

        private void OnDestroy()
        {
            foreach (var texture in _clipTextures)
            {
                if (texture == null) continue;
                texture.Release();
                Destroy(texture);
            }
        }

        private void Update()
        {
            if (_settings == null || _closed) return;

            Vector2 move = _stick.ReadValue<Vector2>() + _dpad.ReadValue<Vector2>();
            // Baskın eksen: çapraz itilen stick hem satır değiştirip hem seçim yapmasın.
            if (Mathf.Abs(move.y) > Mathf.Abs(move.x))
            {
                if (Mathf.Abs(move.y) > 0.5f) FocusRow(move.y < 0f);
            }
            else if (Mathf.Abs(move.x) > 0.5f)
            {
                if (_rowFocused) SelectSwingStick(move.x > 0f ? SwingStickMode.LeftStick : SwingStickMode.EachArm);
                else Select(move.x > 0f ? NodeAimMode.Auto : NodeAimMode.Classic);
            }
            if (_submit.WasPressedThisFrame()) Confirm();
            else if (_back.WasPressedThisFrame()) Back();

            if (!_closed) Tick(Time.unscaledDeltaTime);
        }

        private void Tick(float dt)
        {
            _age += dt;
            _titleX.Step(dt);
            _title.anchoredPosition = new Vector2(115f + _titleX.Value, -75f);

            for (int i = 0; i < _cards.Length; i++)
                _cards[i].Tick(dt, _age >= 0.08f + i * _settings.EntranceStagger);

            _row.Tick(dt, _age >= 0.08f + _cards.Length * _settings.EntranceStagger);

            _cursorX.Step(dt);
            _rowFocus.Step(dt);
            _spin = Mathf.MoveTowards(_spin, 0f, 1600f * dt);
            _ringAngle += (110f + _spin) * dt;
            _cursor.anchoredPosition = Vector2.LerpUnclamped(
                new Vector2(_cursorX.Value, _cards[_selected].Root.anchoredPosition.y - 214f),
                _row.CursorPosition, _rowFocus.Value);
            _cursorRing.localRotation = Quaternion.Euler(0f, 0f, -_ringAngle);
            _cursor.localScale = Vector3.one * Mathf.Clamp01((_age - _settings.EntranceLock * 0.7f) * 8f);

            if (_confirmAge < 0f) return;
            _confirmAge += dt;
            _stampScale.Step(dt);
            _stamp.localScale = Vector3.one * _stampScale.Value;
            _stampGroup.alpha = Mathf.Clamp01(_confirmAge / 0.08f);
            float fade = Mathf.Clamp01((_confirmAge - _settings.StampHold) / Mathf.Max(0.01f, _settings.ExitFade));
            _group.alpha = 1f - fade;
            if (fade < 1f) return;

            _closed = true;
            _onConfirm?.Invoke();
        }

        private void ApplySelection()
        {
            for (int i = 0; i < _cards.Length; i++) _cards[i].SetSelected(i == _selected);
            _cursorX.Target = _cards[_selected].HomeX + 290f;
            ApplyDescription();
        }

        private void ApplyDescription()
        {
            if (_rowFocused)
                _description.text = _swing == 0 ? _settings.EachArmDescription : _settings.LeftStickDescription;
            else
                _description.text = _selected == 0 ? _settings.NormalDescription : _settings.AssistedDescription;
        }

        // ---- Kurulum ----

        private void Build()
        {
            _settings = ModeSelectSettingsSO.Load();
            _theme = UiThemeSO.Load();
            _selected = (int)GameplaySettingsSO.Instance.NodeAimMode;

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

            var wall = Rect("Wall", root, Vector2.zero, Vector2.zero);
            wall.anchorMin = Vector2.zero;
            wall.anchorMax = Vector2.one;
            wall.gameObject.AddComponent<Image>().color = _theme.ConcreteWall;
            wall.gameObject.AddComponent<UiConcreteSurface>();

            BuildTitle(root);
            BuildHint(root);

            for (int i = 0; i < _cards.Length; i++) _cards[i] = BuildCard(root, i);
            _swing = (int)GameplaySettingsSO.Instance.SwingStickMode;
            _row = BuildRow(root);

            _cursor = Rect("Cursor", root, Vector2.zero, Vector2.zero);
            _cursorRing = Rect("Ring", _cursor, Vector2.zero, Vector2.one * 56f);
            Arc(_cursorRing, _theme.Ink, 0.5f).FillAmount = 0.78f;

            _description = Label(root, "Description", _theme.MonoBoldFont, 30f, _theme.Ink,
                TextAlignmentOptions.BottomLeft, new Vector2(1600f, 80f));
            var description = _description.rectTransform;
            description.anchorMin = description.anchorMax = description.pivot = Vector2.zero;
            description.anchoredPosition = new Vector2(115f, 24f);

            BuildStamp(root);

            _titleX = Spring();
            _titleX.Value = -900f;
            _cursorX = Spring();
            _stampScale = Spring();
            _rowFocus = Spring();
            _row.Show(_swing, 0);
            _row.SetFocused(false);
            _row.SnapToEntrance();
            ApplySelection();
            _cursorX.Value = _cursorX.Target;
            foreach (var card in _cards) card.SnapToEntrance();
            Tick(0f);
        }

        private void BuildTitle(RectTransform root)
        {
            _title = Rect("Title", root, Vector2.zero, new Vector2(900f, 280f));
            _title.anchorMin = _title.anchorMax = _title.pivot = new Vector2(0f, 1f);
            _title.localRotation = Quaternion.Euler(0f, 0f, 4f);

            var shadow = TopLeftLabel(_title, "Shadow", _theme.TitleFont, 82f, _theme.Ink, new Vector2(8f, -8f),
                new Vector2(900f, 200f));
            var face = TopLeftLabel(_title, "Face", _theme.TitleFont, 82f, _theme.Red, Vector2.zero,
                new Vector2(900f, 200f));
            shadow.text = face.text = _settings.Title;
            shadow.lineSpacing = face.lineSpacing = -20f;

            var subtitle = TopLeftLabel(_title, "Subtitle", _theme.MonoBoldFont, 28f, _theme.Ink,
                new Vector2(0f, -218f), new Vector2(900f, 50f));
            subtitle.text = _settings.Subtitle;
        }

        private void BuildHint(RectTransform root)
        {
            var box = Rect("Hint", root, new Vector2(-70f, -60f), new Vector2(330f, 56f));
            box.anchorMin = box.anchorMax = box.pivot = Vector2.one;
            var content = Rect("Content", box, Vector2.zero, box.sizeDelta);
            Box(content, "Border", _theme.Ink, box.sizeDelta + Vector2.one * 10f);
            Box(content, "Face", _theme.ConcreteSlab, box.sizeDelta);
            Label(content, "Label", _theme.MonoBoldFont, 26f, _theme.Ink, TextAlignmentOptions.Center, box.sizeDelta)
                .text = "A select · B back";
        }

        private void BuildStamp(RectTransform root)
        {
            _stamp = Rect("Stamp", root, new Vector2(0f, -90f), new Vector2(520f, 140f));
            _stamp.localRotation = Quaternion.Euler(0f, 0f, 12f);
            _stampGroup = _stamp.gameObject.AddComponent<CanvasGroup>();
            _stampGroup.alpha = 0f;
            Box(_stamp, "Border", _theme.Red, _stamp.sizeDelta);
            Box(_stamp, "Face", _theme.Paper, _stamp.sizeDelta - Vector2.one * 18f);
            _stampText = Label(_stamp, "Label", _theme.TitleFont, 80f, _theme.Red, TextAlignmentOptions.Center,
                _stamp.sizeDelta);
        }

        private Card BuildCard(RectTransform root, int index)
        {
            bool right = index == 1;
            float homeX = right ? 442f : -442f;
            var rect = Rect(right ? "Assisted" : "Normal", root, new Vector2(homeX, CardY), CardSize);
            var group = rect.gameObject.AddComponent<CanvasGroup>();

            // Eğik beton levha: iki levha birbirinin aynası.
            Vector2[] unit = right
                ? new[] { new Vector2(0.04f, 1f), new Vector2(1f, 0.95f), new Vector2(0.96f, 0f), new Vector2(0f, 0.06f) }
                : new[] { new Vector2(0f, 0.95f), new Vector2(0.96f, 1f), new Vector2(1f, 0.06f), new Vector2(0.04f, 0f) };

            var shadow = Slab(rect, "Shadow", unit, CardSize + Vector2.one * 12f, _theme.Ink);
            Slab(rect, "Border", unit, CardSize + Vector2.one * 12f, _theme.Ink);
            var face = Slab(rect, "Face", unit, CardSize, _theme.ConcreteSlab);

            BuildClip(rect, index, right ? _settings.AssistedClip : _settings.NormalClip);

            var name = Label(rect, "Name", _theme.TitleFont, 72f, _theme.Ink, TextAlignmentOptions.Left,
                new Vector2(500f, 90f));
            name.text = right ? _settings.AssistedName : _settings.NormalName;
            name.rectTransform.anchoredPosition = new Vector2(-CardSize.x * 0.5f + 310f, -CardSize.y * 0.5f + 80f);

            return new Card(_settings, _theme, rect, group, shadow.rectTransform, face, homeX, right);
        }

        /// <summary>Levhaların altındaki "swing stick &lt; each arm &gt;" satırı.</summary>
        private Row BuildRow(RectTransform root)
        {
            var size = new Vector2(660f, 58f);
            var rect = Rect("SwingStickRow", root, new Vector2(0f, _settings.RowY), size);
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            Box(rect, "Border", _theme.Ink, size + Vector2.one * 10f);
            var face = Box(rect, "Face", _theme.ConcreteSlab, size);

            var label = Label(rect, "Label", _theme.MonoBoldFont, 28f, _theme.Ink, TextAlignmentOptions.Center,
                new Vector2(260f, 50f));
            label.text = _settings.SwingStickLabel;
            label.rectTransform.anchoredPosition = new Vector2(-170f, 0f);

            var value = Label(rect, "Value", _theme.TitleFont, 40f, _theme.Ink, TextAlignmentOptions.Center,
                new Vector2(240f, 50f));
            var left = Label(rect, "ArrowLeft", _theme.MonoBoldFont, 40f, _theme.Ink, TextAlignmentOptions.Center,
                new Vector2(40f, 50f));
            var right = Label(rect, "ArrowRight", _theme.MonoBoldFont, 40f, _theme.Ink, TextAlignmentOptions.Center,
                new Vector2(40f, 50f));
            left.text = "<noparse><</noparse>";
            right.text = ">";

            return new Row(_settings, _theme, rect, group, face, value, left, right);
        }

        /// <summary>Levhanın klip penceresi: <c>VideoPlayer</c> → <c>RenderTexture</c> → <c>RawImage</c>.</summary>
        private void BuildClip(RectTransform card, int index, VideoClip clip)
        {
            var size = new Vector2(CardSize.x * 0.84f, CardSize.y * 0.58f);
            var holder = Rect("Clip", card, new Vector2(0f, CardSize.y * 0.12f), size);
            Box(holder, "Border", _theme.Ink, size + Vector2.one * 10f);
            var face = Rect("Video", holder, Vector2.zero, size).gameObject.AddComponent<RawImage>();
            face.raycastTarget = false;
            if (clip == null)
            {
                face.color = _theme.Paper;
                return;
            }

            var texture = new RenderTexture((int)clip.width, (int)clip.height, 0);
            _clipTextures[index] = texture;
            face.texture = texture;

            var player = face.gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = texture;
            player.isLooping = true;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            if (Application.isPlaying) player.Play();
        }

        private UiSpring Spring() => new UiSpring(_settings.SpringStiffness, _settings.SpringDamping);

        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Box(Transform parent, string name, Color color, Vector2 size)
        {
            var image = Rect(name, parent, Vector2.zero, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static UiArc Arc(RectTransform rect, Color color, float innerRatio)
        {
            var arc = rect.gameObject.AddComponent<UiArc>();
            arc.InnerRadiusRatio = innerRatio;
            arc.color = color;
            arc.raycastTarget = false;
            return arc;
        }

        private static UiPolygon Slab(Transform parent, string name, Vector2[] unit, Vector2 size, Color color)
        {
            var polygon = Rect(name, parent, Vector2.zero, size).gameObject.AddComponent<UiPolygon>();
            var points = new Vector2[unit.Length];
            for (int i = 0; i < unit.Length; i++) points[i] = Vector2.Scale(unit[i] - Vector2.one * 0.5f, size);
            polygon.SetPoints(points);
            polygon.color = color;
            polygon.raycastTarget = false;
            return polygon;
        }

        private static TextMeshProUGUI Label(Transform parent, string name, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions alignment, Vector2 box)
        {
            var label = Rect(name, parent, Vector2.zero, box).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private static TextMeshProUGUI TopLeftLabel(Transform parent, string name, TMP_FontAsset font, float size,
            Color color, Vector2 position, Vector2 box)
        {
            var label = Label(parent, name, font, size, color, TextAlignmentOptions.TopLeft, box);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            return label;
        }

        /// <summary>Satırın pozu: odaklanınca büyür ve sarıya boyanır; değer yandan girer, seçilen yöndeki ok teper.</summary>
        private sealed class Row
        {
            private const float ValueX = 140f;
            private const float ArrowOffset = 150f;

            private readonly ModeSelectSettingsSO _settings;
            private readonly UiThemeSO _theme;
            private readonly RectTransform _root;
            private readonly CanvasGroup _group;
            private readonly Image _face;
            private readonly TextMeshProUGUI _value, _left, _right;
            private readonly UiSpring _scale, _slide, _kickLeft, _kickRight, _enter;

            public Row(ModeSelectSettingsSO settings, UiThemeSO theme, RectTransform root, CanvasGroup group, Image face,
                TextMeshProUGUI value, TextMeshProUGUI left, TextMeshProUGUI right)
            {
                _settings = settings;
                _theme = theme;
                _root = root;
                _group = group;
                _face = face;
                _value = value;
                _left = left;
                _right = right;
                _scale = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _slide = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _kickLeft = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _kickRight = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _enter = new UiSpring(220f, 22f) { Value = 1f, Target = 1f };
            }

            /// <summary>İmlecin satırdaki yeri: kutunun solu.</summary>
            public Vector2 CursorPosition => _root.anchoredPosition + Vector2.left * (_root.sizeDelta.x * 0.5f + 52f);

            public void SetFocused(bool focused)
            {
                _scale.Target = focused ? _settings.SelectedScale : _settings.UnselectedScale;
                _face.color = focused ? _theme.Yellow : _theme.ConcreteSlab;
            }

            /// <param name="direction">Değişimin yönü; 0 ise hareketsiz yerleşir (açılış).</param>
            public void Show(int value, int direction)
            {
                _value.text = value == 0 ? _settings.EachArmName : _settings.LeftStickName;
                // Uçtaki yönün oku soluk.
                _left.alpha = value == 0 ? 0.25f : 1f;
                _right.alpha = value == 1 ? 0.25f : 1f;
                if (direction == 0) return;
                _slide.Value = direction * _settings.RowValueSlide;
                if (direction < 0) _kickLeft.Kick(-_settings.RowArrowKick);
                else _kickRight.Kick(_settings.RowArrowKick);
            }

            public void SnapToEntrance()
            {
                _scale.Value = _scale.Target;
                _group.alpha = 0f;
                Tick(0f, false);
            }

            public void Tick(float dt, bool entered)
            {
                if (entered) _enter.Target = 0f;
                _enter.Step(dt);
                _scale.Step(dt);
                _slide.Step(dt);
                _kickLeft.Step(dt);
                _kickRight.Step(dt);

                _root.anchoredPosition = new Vector2(0f, _settings.RowY - 250f * _enter.Value);
                _root.localScale = Vector3.one * _scale.Value;
                _value.rectTransform.anchoredPosition = new Vector2(ValueX + _slide.Value, 0f);
                _left.rectTransform.anchoredPosition = new Vector2(ValueX - ArrowOffset + _kickLeft.Value, 0f);
                _right.rectTransform.anchoredPosition = new Vector2(ValueX + ArrowOffset + _kickRight.Value, 0f);
                _group.alpha = entered ? Mathf.MoveTowards(_group.alpha, 1f, dt * 8f) : 0f;
            }
        }

        /// <summary>Bir levhanın pozu: seçilince büyür, öne kayar, sarıya boyanır, gölgesi çakılır.</summary>
        private sealed class Card
        {
            public readonly RectTransform Root;
            public readonly float HomeX;
            public readonly UiSpring ShadowKick;

            private readonly ModeSelectSettingsSO _settings;
            private readonly UiThemeSO _theme;
            private readonly CanvasGroup _group;
            private readonly RectTransform _shadow;
            private readonly UiPolygon _face;
            private readonly float _direction;
            private readonly UiSpring _lift, _scale, _tilt, _shadowOffset, _enter;
            private float _alpha = 1f;

            public Card(ModeSelectSettingsSO settings, UiThemeSO theme, RectTransform root, CanvasGroup group,
                RectTransform shadow, UiPolygon face, float homeX, bool right)
            {
                _settings = settings;
                _theme = theme;
                Root = root;
                HomeX = homeX;
                _group = group;
                _shadow = shadow;
                _face = face;
                _direction = right ? -1f : 1f;
                _lift = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _scale = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _tilt = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _shadowOffset = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                ShadowKick = new UiSpring(settings.SpringStiffness, settings.SpringDamping);
                _enter = new UiSpring(220f, 22f) { Value = 1f, Target = 1f };
            }

            public void SetSelected(bool selected)
            {
                _lift.Target = selected ? _settings.SelectedLift : 0f;
                _scale.Target = selected ? _settings.SelectedScale : _settings.UnselectedScale;
                _tilt.Target = selected ? _settings.SelectedTilt * _direction : 0f;
                _shadowOffset.Target = selected ? _settings.SelectedShadowOffset : _settings.ShadowOffset;
                _alpha = selected ? 1f : _settings.UnselectedAlpha;
                _face.color = selected ? _theme.Yellow : _theme.ConcreteSlab;
            }

            /// <summary>Seçim pozu hazır, levha ekranın altında bekler.</summary>
            public void SnapToEntrance()
            {
                foreach (var spring in new[] { _lift, _scale, _tilt, _shadowOffset }) spring.Value = spring.Target;
                _group.alpha = 0f;
            }

            public void Tick(float dt, bool entered)
            {
                if (entered) _enter.Target = 0f;
                _enter.Step(dt);
                _lift.Step(dt);
                _scale.Step(dt);
                _tilt.Step(dt);
                _shadowOffset.Step(dt);
                ShadowKick.Step(dt);

                Root.anchoredPosition = new Vector2(HomeX, CardY + _lift.Value - 700f * _enter.Value);
                Root.localScale = Vector3.one * _scale.Value;
                Root.localRotation = Quaternion.Euler(0f, 0f, _tilt.Value);
                float offset = _shadowOffset.Value * (1f + ShadowKick.Value);
                _shadow.anchoredPosition = new Vector2(offset, -offset);
                _group.alpha = entered ? Mathf.MoveTowards(_group.alpha, _alpha, dt * 8f) : 0f;
            }
        }
    }
}
