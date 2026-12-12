using System;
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
    /// Mod seçim ekranı, "iki levha" (docs/otomatik-nisan-plani.md §4b): ana menünün üstüne açılır, sol/sağ seçer, A
    /// kaydedip devam eder, B geri döner. İmleç kayıtlı modda başlar. Arayüz açılışta kodla kurulur (sahne kaydı yok);
    /// hareket <see cref="UiSpring"/> ile, unscaled zaman. Levhalardaki küçük gösterim klip gelene kadar yer tutucu (ON13).
    /// </summary>
    public sealed class ModeSelectScreen : MonoBehaviour
    {
        private const float CanvasWidth = 1920f;
        private const float CanvasHeight = 1080f;
        private const float CardY = -118f;
        private static readonly Vector2 CardSize = new Vector2(730f, 570f);
        private static readonly Color Cobalt = new Color32(0x23, 0x43, 0xC8, 0xFF);
        private static readonly Color PlayerPink = new Color32(0xFF, 0x51, 0xDE, 0xFF);

        private ModeSelectSettingsSO _settings;
        private UiThemeSO _theme;
        private Action _onConfirm;
        private Action _onBack;
        private CanvasGroup _group;
        private readonly Card[] _cards = new Card[2];
        private RectTransform _title;
        private RectTransform _cursor;
        private RectTransform _cursorRing;
        private RectTransform _stamp;
        private CanvasGroup _stampGroup;
        private TextMeshProUGUI _stampText;
        private TextMeshProUGUI _description;
        private UiSpring _titleX, _cursorX, _stampScale;
        private InputAction _stick, _dpad, _submit, _back;
        private int _selected;
        private float _age;
        private float _confirmAge = -1f;
        private float _ringAngle;
        private float _spin;
        private bool _closed;

        public NodeAimMode Selected => (NodeAimMode)_selected;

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

        /// <summary>Seçimi kaydeder; damga ve kısa kapanıştan sonra devam edilir.</summary>
        public void Confirm()
        {
            if (IsLocked) return;
            GameplaySettingsSO.Instance.NodeAimMode = Selected;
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

        private void Update()
        {
            if (_settings == null || _closed) return;

            float x = _stick.ReadValue<Vector2>().x + _dpad.ReadValue<Vector2>().x;
            if (x < -0.5f) Select(NodeAimMode.Classic);
            else if (x > 0.5f) Select(NodeAimMode.Auto);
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
                _cards[i].Tick(dt, _age, _age >= 0.08f + i * _settings.EntranceStagger);

            _cursorX.Step(dt);
            _spin = Mathf.MoveTowards(_spin, 0f, 1600f * dt);
            _ringAngle += (110f + _spin) * dt;
            _cursor.anchoredPosition = new Vector2(_cursorX.Value, _cards[_selected].Root.anchoredPosition.y - 214f);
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

            var demo = BuildDemo(rect, right);

            var name = Label(rect, "Name", _theme.TitleFont, 72f, _theme.Ink, TextAlignmentOptions.Left,
                new Vector2(500f, 90f));
            name.text = right ? _settings.AssistedName : _settings.NormalName;
            name.rectTransform.anchoredPosition = new Vector2(-CardSize.x * 0.5f + 310f, -CardSize.y * 0.5f + 80f);

            return new Card(_settings, _theme, rect, group, shadow.rectTransform, face, demo, homeX, right);
        }

        /// <summary>Yer tutucu gösterim: node, oyuncu ve modun işareti (stick + nişangâh ya da kesikli halka).</summary>
        private Demo BuildDemo(RectTransform card, bool assisted)
        {
            var size = new Vector2(CardSize.x * 0.84f, CardSize.y * 0.58f);
            var holder = Rect("Demo", card, new Vector2(0f, CardSize.y * 0.12f), size);
            Box(holder, "Border", _theme.Ink, size + Vector2.one * 10f);
            Box(holder, "Face", _theme.Paper, size);

            var nodePosition = new Vector2(120f, 30f);
            var node = Rect("Node", holder, nodePosition, Vector2.one * 100f);
            Arc(node, _theme.Ink, 0f);
            Arc(Rect("Sky", node, Vector2.zero, Vector2.one * 80f), _theme.Blue, 0f);
            Arc(Rect("Core", node, Vector2.zero, Vector2.one * 36f), _theme.Yellow, 0f);

            var player = Rect("Player", holder, new Vector2(-140f, -60f), Vector2.one * 74f);
            Arc(player, _theme.Ink, 0f);
            Arc(Rect("Body", player, Vector2.zero, Vector2.one * 62f), PlayerPink, 0f);
            foreach (float x in new[] { -11f, 11f })
            {
                var eye = Rect("Eye", player, new Vector2(x, 8f), Vector2.one * 20f);
                Arc(eye, Color.white, 0f);
                Arc(Rect("Pupil", eye, new Vector2(3f, 2f), Vector2.one * 10f), _theme.Ink, 0f);
            }

            var mark = Rect("Mark", holder, nodePosition, Vector2.one * 160f);
            RectTransform knob = null;
            if (assisted)
            {
                for (int i = 0; i < 10; i++)
                {
                    var dash = Arc(Rect("Dash" + i, mark, Vector2.zero, mark.sizeDelta), Cobalt, 0.84f);
                    dash.StartDegrees = i * 36f;
                    dash.FillAmount = 0.065f;
                }

                foreach (float side in new[] { -1f, 1f })
                {
                    var tag = Rect("Tag", holder, nodePosition + new Vector2(side * 112f, 88f), new Vector2(62f, 42f));
                    Box(tag, "Face", _theme.Ink, tag.sizeDelta);
                    Label(tag, "Label", _theme.TitleFont, 26f, _theme.Paper, TextAlignmentOptions.Center, tag.sizeDelta)
                        .text = side < 0f ? "LT" : "RT";
                }
            }
            else
            {
                Arc(Rect("Ring", mark, Vector2.zero, Vector2.one * 132f), _theme.Ink, 0.9f);
                for (int i = 0; i < 4; i++)
                {
                    var spoke = Rect("Spoke" + i, mark, Vector2.zero, Vector2.zero);
                    spoke.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                    Box(spoke, "Line", _theme.Ink, new Vector2(34f, 8f)).rectTransform.anchoredPosition =
                        new Vector2(72f, 0f);
                }

                var stick = Rect("Stick", holder, new Vector2(-220f, 90f), Vector2.one * 90f);
                Arc(stick, _theme.Ink, 0f);
                Arc(Rect("Base", stick, Vector2.zero, Vector2.one * 76f), _theme.ConcreteSlab, 0f);
                knob = Rect("Knob", stick, Vector2.zero, Vector2.one * 46f);
                Arc(knob, Cobalt, 0f);
            }

            return new Demo(player, mark, knob, nodePosition);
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
            private readonly Demo _demo;
            private readonly float _direction;
            private readonly UiSpring _lift, _scale, _tilt, _shadowOffset, _enter;
            private float _alpha = 1f;

            public Card(ModeSelectSettingsSO settings, UiThemeSO theme, RectTransform root, CanvasGroup group,
                RectTransform shadow, UiPolygon face, Demo demo, float homeX, bool right)
            {
                _settings = settings;
                _theme = theme;
                Root = root;
                HomeX = homeX;
                _group = group;
                _shadow = shadow;
                _face = face;
                _demo = demo;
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

            public void Tick(float dt, float age, bool entered)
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
                _demo.Tick(age);
            }
        }

        /// <summary>Gösterimin boşta hareketi.</summary>
        private sealed class Demo
        {
            private readonly RectTransform _player, _mark, _knob;
            private readonly Vector2 _node, _playerHome;

            public Demo(RectTransform player, RectTransform mark, RectTransform knob, Vector2 node)
            {
                _player = player;
                _mark = mark;
                _knob = knob;
                _node = node;
                _playerHome = player.anchoredPosition;
            }

            public void Tick(float time)
            {
                Vector2 player = _playerHome + new Vector2(30f * Mathf.Sin(time * 0.9f), 14f * Mathf.Sin(time * 1.8f));
                _player.anchoredPosition = player;
                if (_knob == null)
                {
                    _mark.localRotation = Quaternion.Euler(0f, 0f, -time * 35f);
                    _mark.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(time * 5.2f));
                    return;
                }

                // Nişangâh stick ile node'un üstüne gelip hafifçe gezinir.
                float wobble = Mathf.Sin(time * 1.6f);
                _mark.anchoredPosition = _node + new Vector2(14f * wobble, -10f * wobble);
                _knob.anchoredPosition = (_node - player).normalized * (18f + 2f * wobble);
            }
        }
    }
}
