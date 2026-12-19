using New_Scripts.Player;
using New_Scripts.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace New_Scripts.UI.ModeSelect
{
    /// <summary>
    /// Mod ekranındaki kumanda çizimi (docs/mod-ekrani-kumanda-plani.md): oynayan stick'ler, tetikler ve stick
    /// etiketleri. Ekranı bilmez; iki ayarı (<see cref="Configure"/>) ve her karenin resmini (<see cref="Show"/>) alır.
    /// Ölçüler mockup'ın kumanda birimi; boyu RectTransform'un ölçeği verir. Her karede yalnız transform ve renk oynar.
    /// </summary>
    public sealed class ModeDemoPad : MonoBehaviour
    {
        private const float StickTravel = 24f;
        private const float ArcDegrees = 68.75f; // 1,2 radyan
        private const float TriggerPress = 10f;

        private ModeSelectSettingsSO _settings;
        private UiThemeSO _theme;
        private Stick _left, _right;
        private Trigger _leftTrigger, _rightTrigger;

        public static ModeDemoPad Create(Transform parent, ModeSelectSettingsSO settings, UiThemeSO theme)
        {
            var rect = ModeUi.Rect("Pad", parent, Vector2.zero, new Vector2(800f, 440f));
            var pad = rect.gameObject.AddComponent<ModeDemoPad>();
            pad.Build(settings, theme);
            return pad;
        }

        public void Configure(NodeAimMode aim, SwingStickMode swing)
        {
            _left.SetTags(ModeDemoSim.Tags(aim, swing, ActiveArm.Left));
            _right.SetTags(ModeDemoSim.Tags(aim, swing, ActiveArm.Right));
        }

        public void Show(in ModeDemoFrame frame)
        {
            _left.Show(frame.LeftStick, frame.LeftRole, frame.LeftAlsoAims);
            _right.Show(frame.RightStick, frame.RightRole, frame.RightAlsoAims);
            _leftTrigger.Show(frame.LeftTrigger);
            _rightTrigger.Show(frame.RightTrigger);
        }

        private void Build(ModeSelectSettingsSO settings, UiThemeSO theme)
        {
            _settings = settings;
            _theme = theme;
            var root = (RectTransform)transform;

            // Tetikler gövdenin arkasında.
            _leftTrigger = BuildTrigger(root, "LT", -190f);
            _rightTrigger = BuildTrigger(root, "RT", 190f);

            var size = new Vector2(768f, 384f);
            var center = new Vector2(0f, -48f);
            ModeUi.Sprite(root, "Shadow", settings.PadBodyBorder, theme.Ink, size, center + new Vector2(12f, -12f));
            ModeUi.Sprite(root, "Border", settings.PadBodyBorder, theme.Ink, size, center);
            ModeUi.Sprite(root, "Body", settings.PadBody, theme.Paper, size, center);

            var dpad = new Vector2(-80f, -57f);
            ModeUi.Box(root, "DpadV", theme.ConcreteMid, new Vector2(22f, 74f), dpad);
            ModeUi.Box(root, "DpadH", theme.ConcreteMid, new Vector2(74f, 22f), dpad);
            var buttons = new Vector2(215f, 35f);
            foreach (var offset in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
                ModeUi.Disc(root, "Button", 14f, theme.ConcreteMid, buttons + offset * 34f);

            // Solda iki etiket yan yana gelince D-pad'e binmesin diye çift biraz sola durur.
            _left = BuildStick(root, "LeftStick", new Vector2(-215f, 35f), new Vector2(-215f, -82f), -12f);
            _right = BuildStick(root, "RightStick", new Vector2(90f, -55f), new Vector2(90f, -172f), 0f);
        }

        private Trigger BuildTrigger(RectTransform root, string label, float x)
        {
            var rect = ModeUi.Rect(label, root, new Vector2(x, 158f), new Vector2(160f, 90f));
            var size = new Vector2(160f, 90f);
            var center = new Vector2(0f, -5f);
            ModeUi.Sprite(rect, "Shadow", _settings.PadTriggerBorder, _theme.Ink, size, center + new Vector2(6f, -6f));
            ModeUi.Sprite(rect, "Border", _settings.PadTriggerBorder, _theme.Ink, size, center);
            Image face = ModeUi.Sprite(rect, "Face", _settings.PadTrigger, _theme.ConcreteSlab, size, center);
            ModeUi.Label(rect, "Label", _theme.TitleFont, 32f, _theme.Ink, TextAlignmentOptions.Center,
                new Vector2(120f, 40f), new Vector2(0f, 6f)).text = label;
            return new Trigger(rect, face, _theme);
        }

        private Stick BuildStick(RectTransform root, string name, Vector2 position, Vector2 tagPosition,
            float pairShift)
        {
            var rect = ModeUi.Rect(name, root, position, Vector2.one * 170f);
            ModeUi.Disc(rect, "Well", 68f, _theme.Ink);
            ModeUi.Disc(rect, "Floor", 58f, _theme.ConcreteSlab);

            // Yönü gösteren yay: 12 yönü başlangıçlı UiArc, ortası +x'e gelecek biçimde; döndürülür.
            var arc = ModeUi.Disc(rect, "Arc", 85f, _theme.Ink, default, 75f / 85f);
            arc.StartDegrees = 90f - ArcDegrees * 0.5f;
            arc.FillAmount = ArcDegrees / 360f;

            var knob = ModeUi.Rect("Knob", rect, Vector2.zero, Vector2.one * 83f);
            ModeUi.Disc(knob, "Border", 41.5f, _theme.Ink);
            var cap = ModeUi.Disc(knob, "Cap", 34.5f, _theme.ConcreteMid);
            ModeUi.Disc(knob, "Shine", 16f, new Color(1f, 1f, 1f, 0.28f));

            var tags = new[] { BuildTag(root, name + "TagA"), BuildTag(root, name + "TagB") };
            return new Stick(_settings, _theme, knob, cap, arc, tags, tagPosition, pairShift);
        }

        private Tag BuildTag(RectTransform root, string name)
        {
            var rect = ModeUi.Rect(name, root, Vector2.zero, new Vector2(100f, 42f));
            Image shadow = ModeUi.Box(rect, "Shadow", _theme.Ink, rect.sizeDelta, new Vector2(5f, -5f));
            Image border = ModeUi.Box(rect, "Border", _theme.Ink, rect.sizeDelta + Vector2.one * 4f);
            Image face = ModeUi.Box(rect, "Face", _theme.ConcreteMid, rect.sizeDelta - Vector2.one * 4f);
            var label = ModeUi.Label(rect, "Label", _theme.MonoBoldFont, 24f, _theme.Ink, TextAlignmentOptions.Center,
                rect.sizeDelta);
            return new Tag(rect, shadow.rectTransform, border.rectTransform, face, label);
        }

        private readonly struct Tag
        {
            private readonly RectTransform _rect, _shadow, _border;
            private readonly Image _face;
            private readonly TextMeshProUGUI _label;

            public Tag(RectTransform rect, RectTransform shadow, RectTransform border, Image face, TextMeshProUGUI label)
            {
                _rect = rect;
                _shadow = shadow;
                _border = border;
                _face = face;
                _label = label;
            }

            public void Hide() => _rect.gameObject.SetActive(false);

            public void Show(string text, Color fill, Color ink, Vector2 position)
            {
                _rect.gameObject.SetActive(true);
                _rect.anchoredPosition = position;
                _label.text = text;
                _label.color = ink;
                _face.color = fill;
                var size = new Vector2(Mathf.Round(_label.GetPreferredValues(text).x) + 28f, 42f);
                _rect.sizeDelta = _shadow.sizeDelta = _label.rectTransform.sizeDelta = size;
                _border.sizeDelta = size + Vector2.one * 4f;
                _face.rectTransform.sizeDelta = size - Vector2.one * 4f;
            }
        }

        private sealed class Stick
        {
            private readonly ModeSelectSettingsSO _settings;
            private readonly UiThemeSO _theme;
            private readonly RectTransform _knob;
            private readonly Graphic _cap, _arc;
            private readonly Tag[] _tags;
            private readonly Vector2 _tagPosition;
            private readonly float _pairShift;

            public Stick(ModeSelectSettingsSO settings, UiThemeSO theme, RectTransform knob, Graphic cap, Graphic arc,
                Tag[] tags, Vector2 tagPosition, float pairShift)
            {
                _pairShift = pairShift;
                _settings = settings;
                _theme = theme;
                _knob = knob;
                _cap = cap;
                _arc = arc;
                _tags = tags;
                _tagPosition = tagPosition;
            }

            public void Show(Vector2 value, ModeStickRole role, bool alsoAims)
            {
                value = Vector2.ClampMagnitude(value, 1f);
                _knob.anchoredPosition = value * StickTravel;
                Color color = role == ModeStickRole.Swing ? _settings.SwingColor
                    : role == ModeStickRole.Aim ? _theme.Red
                    : _theme.ConcreteMid;
                // Renk yalnız değişince yazılır: mesh boşuna yeniden üretilmesin.
                if (_cap.color != color) _cap.color = color;
                Color arcColor = alsoAims ? _theme.Red : color;
                if (_arc.color != arcColor) _arc.color = arcColor;
                bool arc = role != ModeStickRole.Idle && value.magnitude > 0.25f;
                if (_arc.enabled != arc) _arc.enabled = arc;
                if (arc)
                    _arc.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(value.y, value.x) * Mathf.Rad2Deg);
            }

            public void SetTags(ModeStickTags tags)
            {
                bool swing = (tags & ModeStickTags.Swing) != 0;
                bool aim = (tags & ModeStickTags.Aim) != 0;
                Vector2 shift = swing && aim ? new Vector2(58f, 0f) : Vector2.zero;
                Vector2 center = _tagPosition + (swing && aim ? new Vector2(_pairShift, 0f) : Vector2.zero);
                _tags[1].Hide();
                if (swing) _tags[0].Show(_settings.SwingTag, _settings.SwingColor, _theme.Paper, center - shift);
                if (aim) _tags[swing ? 1 : 0].Show(_settings.AimTag, _theme.Red, _theme.Ink, center + shift);
                if (!swing && !aim) _tags[0].Show(_settings.FreeTag, _theme.ConcreteMid, _theme.Ink, _tagPosition);
            }
        }

        private sealed class Trigger
        {
            private readonly RectTransform _rect;
            private readonly Image _face;
            private readonly UiThemeSO _theme;
            private readonly Vector2 _home;

            public Trigger(RectTransform rect, Image face, UiThemeSO theme)
            {
                _rect = rect;
                _face = face;
                _theme = theme;
                _home = rect.anchoredPosition;
            }

            public void Show(bool pressed)
            {
                _rect.anchoredPosition = _home + (pressed ? Vector2.down * TriggerPress : Vector2.zero);
                Color color = pressed ? _theme.Yellow : _theme.ConcreteSlab;
                if (_face.color != color) _face.color = color;
            }
        }
    }
}
