using New_Scripts.Player;
using New_Scripts.UI.Shapes;
using New_Scripts.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace New_Scripts.UI.ModeSelect
{
    /// <summary>
    /// Mod ekranındaki diskin içi (docs/mod-ekrani-kumanda-plani.md): node'lar, oyunun gerçek karakter ve eldiven
    /// sprite'ları, kollar, nişangâh ya da otomatik hedef halkası. Ekranı bilmez; iki ayarı (<see cref="Configure"/>)
    /// ve her karenin resmini (<see cref="Show"/>) alır. Her karede yalnız transform oynar, kol ölçekle uzar.
    /// </summary>
    public sealed class ModeDemoStage : MonoBehaviour
    {
        private const float DiscRadius = 324f;
        private const float ContentScale = 0.73f;
        private const float ShoulderX = 17f;
        private const float ShoulderDrop = 8f;
        private const float FreeArmLength = 62f;
        private const float BodySize = 64f * 3.3f;
        private const float BodyRise = 13f;
        private const float GloveSize = 26f * 2.6f;
        /// <summary>Oyunda 1 birim = 64/24 birimlik sprite; sahnede 1 birim kaç canvas birimi.</summary>
        private const float UnitsPerWorld = BodySize * 24f / 64f;
        private const float DashLength = 14f;
        private const float DashStep = 28f;
        private const int DashCount = 24;
        /// <summary>Boşa atışta kolun en uzun hali.</summary>
        private const float MissReach = 200f;
        /// <summary>Üst node'un deneme dışında beklediği yer (diskin dışı).</summary>
        private static readonly Vector2 TopHidden = new Vector2(0f, 620f);

        private ModeSelectSettingsSO _settings;
        private UiThemeSO _theme;
        private RectTransform _breath;
        private readonly RectTransform[] _nodes = new RectTransform[3];
        private RectTransform _crosshair, _autoRing, _tag, _body;
        private TextMeshProUGUI _tagText;
        private readonly Image[] _dashes = new Image[DashCount];
        private readonly Arm[] _arms = new Arm[2];
        private Image _bodyImage;
        private readonly UiSpring[] _armAngles = new UiSpring[2];
        private readonly bool[] _armTurning = new bool[2];
        private float _lastTime;
        private readonly RectTransform[] _pupils = new RectTransform[2];
        private readonly Vector2[] _pupilHome = new Vector2[2];

        public NodeAimMode Aim { get; private set; }
        public SwingStickMode Swing { get; private set; }
        public ModeDemoFrame Frame { get; private set; }

        /// <summary>0 = döngülü sahne (iki node), 1 = deneme (üç node, üstteki yukarıdan iner).</summary>
        public float TryBlend { get; set; }

        public static ModeDemoStage Create(Transform parent, ModeSelectSettingsSO settings, UiThemeSO theme)
        {
            var rect = ModeUi.Rect("Stage", parent, Vector2.zero, Vector2.one * 808f);
            var stage = rect.gameObject.AddComponent<ModeDemoStage>();
            stage.Build(settings, theme);
            return stage;
        }

        public void Configure(NodeAimMode aim, SwingStickMode swing)
        {
            Aim = aim;
            Swing = swing;
        }

        /// <param name="time">Halkanın dönüşü, göbeğin nefesi ve sprite kareleri için sürekli akan zaman.</param>
        public void Show(in ModeDemoFrame frame, float time)
        {
            Frame = frame;
            _breath.localScale = Vector3.one * (1f + Mathf.Sin(time * 1.6f) * 6f / 354f);

            float blend = TryBlend;
            _nodes[0].anchoredPosition = Vector2.LerpUnclamped(ModeDemoSim.LeftNode, ModeTrySim.Nodes[0], blend);
            _nodes[1].anchoredPosition = Vector2.LerpUnclamped(ModeDemoSim.RightNode, ModeTrySim.Nodes[1], blend);
            _nodes[2].anchoredPosition = Vector2.LerpUnclamped(TopHidden, ModeTrySim.Nodes[2], blend);

            // Denemede karakter tuttuğu node'la birlikte kayar. Döngülü sahnenin node'ları hiçbiriyle eşleşmez.
            Vector2 shift = Vector2.zero;
            for (int i = 0; i < _nodes.Length; i++)
                if (frame.Node == ModeTrySim.Nodes[i])
                    shift = _nodes[i].anchoredPosition - ModeTrySim.Nodes[i];
            Vector2 position = frame.Position + shift;
            ShowAim(frame, position, time);
            float dt = Mathf.Clamp(time - _lastTime, 0f, 0.05f);
            _lastTime = time;

            for (int i = 0; i < _arms.Length; i++)
            {
                ActiveArm arm = i == 0 ? ActiveArm.Left : ActiveArm.Right;
                Vector2 shoulder = position + new Vector2(i == 0 ? -ShoulderX : ShoulderX, -ShoulderDrop);
                bool holding = frame.Holding == arm;
                Vector2 end;
                if (holding)
                {
                    // Kol bırakınca eski açısından değil, o anki yerinden başlar.
                    _armTurning[i] = false;
                    end = frame.Node + shift;
                }
                else
                {
                    // Boştaki kol yana sarkar, gidişin gerisinde kalır; atacak kol hedefe uzanır.
                    float angle = -((i == 0 ? Mathf.PI - 0.9f : 0.9f) - frame.Drift * 0.35f);
                    float length = FreeArmLength;
                    if (frame.Caster == arm && frame.HasTarget)
                        angle = Mathf.Atan2(frame.Target.y - position.y, frame.Target.x - position.x);
                    if (frame.Caster == arm && frame.Miss > 0f)
                    {
                        angle = Mathf.Atan2(frame.MissDirection.y, frame.MissDirection.x);
                        length = Mathf.Lerp(FreeArmLength, MissReach, Mathf.Sin(frame.Miss * Mathf.PI));
                    }

                    angle = TurnFreeArm(i, angle, frame.IsTry && !(frame.Caster == arm && frame.Miss > 0f), dt);
                    end = shoulder + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * length;
                }

                _arms[i].Show(shoulder, end, holding ? _settings.GloveClosed : _settings.GloveOpen);
            }

            _body.anchoredPosition = position + Vector2.up * BodyRise;
            _body.localRotation = Quaternion.Euler(0f, 0f, frame.Lean * 0.35f * Mathf.Rad2Deg);
            var frames = _settings.BodyFrames;
            if (frames != null && frames.Length > 0)
            {
                Sprite sprite = frames[(int)(time * 6f) % frames.Length];
                if (_bodyImage.sprite != sprite) _bodyImage.sprite = sprite;
            }

            for (int i = 0; i < _pupils.Length; i++)
                _pupils[i].anchoredPosition = _pupilHome[i] + Vector2.right * (frame.Drift * 4f);
        }

        /// <summary>
        /// Denemede boştaki kol yeni açıya kısa yoldan, yayla döner. Döngülü sahnede, ıska anında ve ilk karede
        /// doğrudan yerine geçer. Açılar radyan.
        /// </summary>
        private float TurnFreeArm(int index, float angle, bool smooth, float dt)
        {
            UiSpring spring = _armAngles[index];
            float degrees = angle * Mathf.Rad2Deg;
            if (!smooth || !_armTurning[index])
            {
                spring.Value = spring.Target = degrees;
                spring.Velocity = 0f;
                _armTurning[index] = smooth;
                return angle;
            }

            spring.Target = spring.Value + Mathf.DeltaAngle(spring.Value, degrees);
            spring.Step(dt);
            return spring.Value * Mathf.Deg2Rad;
        }

        private void ShowAim(in ModeDemoFrame frame, Vector2 position, float time)
        {
            bool auto = frame.HasTarget && Aim == NodeAimMode.Auto;
            bool classic = frame.HasTarget && Aim == NodeAimMode.Classic;
            SetActive(_crosshair, classic);
            SetActive(_autoRing, auto);
            SetActive(_tag, auto);
            _crosshair.anchoredPosition = frame.Target;
            _autoRing.anchoredPosition = frame.Target;
            _autoRing.localRotation = Quaternion.Euler(0f, 0f, -1.2f * Mathf.Rad2Deg * time);

            if (auto)
            {
                bool right = frame.Caster == ActiveArm.Right;
                // Etiket node'un dış yanında durur; ortadaki node'da atacak kolun yanında.
                bool outer = frame.Target.x != 0f ? frame.Target.x > 0f : right;
                _tag.anchoredPosition = frame.Target + new Vector2(outer ? 120f : -120f, 84f);
                _tagText.text = right ? "RT" : "LT";
            }

            Vector2 line = frame.Target - position;
            float length = line.magnitude;
            Vector2 direction = length > 0.01f ? line / length : Vector2.up;
            var rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            for (int i = 0; i < _dashes.Length; i++)
            {
                bool shown = classic && i * DashStep < length;
                if (_dashes[i].enabled != shown) _dashes[i].enabled = shown;
                if (!shown) continue;
                RectTransform rect = _dashes[i].rectTransform;
                rect.anchoredPosition = position + direction * (i * DashStep);
                rect.localRotation = rotation;
                rect.localScale = new Vector3(Mathf.Min(1f, (length - i * DashStep) / DashLength), 1f, 1f);
            }
        }

        private static void SetActive(Component component, bool active)
        {
            if (component.gameObject.activeSelf != active) component.gameObject.SetActive(active);
        }

        private void Build(ModeSelectSettingsSO settings, UiThemeSO theme)
        {
            _settings = settings;
            _theme = theme;
            var root = (RectTransform)transform;
            for (int i = 0; i < _armAngles.Length; i++)
                _armAngles[i] = new UiSpring(settings.FreeArmStiffness, settings.FreeArmDamping);

            // Menüdeki hedefin dış halkaları sahnenin çerçevesi olur.
            ModeUi.Disc(root, "Shadow", 404f, theme.Ink, new Vector2(14f, -14f));
            ModeUi.Disc(root, "BlueBorder", 404f, theme.Ink);
            ModeUi.Disc(root, "Blue", 396f, theme.Blue);
            _breath = ModeUi.Rect("Breath", root, Vector2.zero, Vector2.zero);
            ModeUi.Disc(_breath, "SkyBorder", 358f, theme.Ink);
            ModeUi.Disc(_breath, "Sky", 350f, theme.Sky);

            var window = ModeUi.Disc(root, "Window", DiscRadius, theme.Paper);
            window.gameObject.AddComponent<Mask>();
            var content = ModeUi.Rect("Content", window.transform, new Vector2(0f, 14f), Vector2.zero);
            content.localScale = Vector3.one * ContentScale;

            BuildBits(content);
            _nodes[0] = BuildNode(content, "NodeLeft");
            _nodes[1] = BuildNode(content, "NodeRight");
            _nodes[2] = BuildNode(content, "NodeTop");
            BuildAimMarks(content);
            _arms[0] = BuildArm(content, "ArmLeft", true);
            _arms[1] = BuildArm(content, "ArmRight", false);
            BuildBody(content);

            // Maskenin tırtıklı kenarını örten ink çerçeve.
            ModeUi.Disc(root, "Frame", DiscRadius + 4f, theme.Ink, default, (DiscRadius - 4f) / (DiscRadius + 4f));
        }

        private static void BuildBits(RectTransform content)
        {
            var peach = (Color)new Color32(0xE9, 0xB6, 0xA5, 255);
            var mint = (Color)new Color32(0xA9, 0xD4, 0xC3, 255);
            var sand = (Color)new Color32(0xF0, 0xD7, 0x7F, 255);
            void Bit(float x, float y, float size, Color color) => ModeUi.Box(content, "Bit", color,
                Vector2.one * size, new Vector2(x + size * 0.5f, -y - size * 0.5f));
            Bit(-380f, 60f, 46f, peach);
            Bit(-330f, 220f, 28f, mint);
            Bit(20f, -250f, 36f, sand);
            Bit(360f, 150f, 50f, sand);
            Bit(130f, 235f, 26f, peach);
            Bit(-120f, -230f, 24f, mint);
            Bit(400f, -260f, 30f, peach);
        }

        private RectTransform BuildNode(RectTransform content, string name)
        {
            var node = ModeUi.Rect(name, content, Vector2.zero, Vector2.zero);
            ModeUi.Disc(node, "Border", 74.5f, _theme.Ink);
            var colors = _settings.NodeColors;
            for (int i = 0; i < colors.Length; i++)
                ModeUi.Disc(node, "Ring", i == 0 ? 69.5f : 72f * (1f - i * 0.135f), colors[i]);
            return node;
        }

        private void BuildAimMarks(RectTransform content)
        {
            for (int i = 0; i < _dashes.Length; i++)
            {
                _dashes[i] = ModeUi.Box(content, "Dash", _theme.Red, new Vector2(DashLength, 8f));
                _dashes[i].rectTransform.pivot = new Vector2(0f, 0.5f);
                _dashes[i].enabled = false;
            }

            _crosshair = ModeUi.Rect("Crosshair", content, Vector2.zero, Vector2.zero);
            ModeUi.Disc(_crosshair, "Circle", 39f, _theme.Ink, default, 29f / 39f);
            foreach (var direction in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
            {
                var size = direction.x != 0f ? new Vector2(36f, 10f) : new Vector2(10f, 36f);
                ModeUi.Box(_crosshair, "Tick", _theme.Ink, size, direction * 38f);
            }

            // Kesikli halka: 14 sabit yay, ebeveyni döner.
            _autoRing = ModeUi.Rect("AutoRing", content, Vector2.zero, Vector2.zero);
            AddDashedRing(_autoRing, 18f, _theme.Ink);
            AddDashedRing(_autoRing, 10f, _settings.SwingColor);

            _tag = ModeUi.Rect("Tag", content, Vector2.zero, new Vector2(56f, 42f));
            ModeUi.Box(_tag, "Face", _theme.Ink, _tag.sizeDelta);
            _tagText = ModeUi.Label(_tag, "Label", _theme.MonoBoldFont, 24f, _theme.Paper, TextAlignmentOptions.Center,
                _tag.sizeDelta);
        }

        private static void AddDashedRing(RectTransform parent, float width, Color color)
        {
            const float radius = 92f;
            const int count = 14;
            float outer = radius + width * 0.5f;
            for (int i = 0; i < count; i++)
            {
                UiArc arc = ModeUi.Disc(parent, "Arc", outer, color, default, (radius - width * 0.5f) / outer);
                arc.StartDegrees = i * 360f / count;
                arc.FillAmount = 26f / (2f * Mathf.PI * radius);
            }
        }

        private Arm BuildArm(RectTransform content, string name, bool left)
        {
            var root = ModeUi.Rect(name, content, Vector2.zero, Vector2.zero);
            var ink = BuildLimb(root, "Ink", 24f, _theme.Ink);
            var paint = BuildLimb(root, "Paint", 15f, _settings.ArmColor);
            var glove = ModeUi.Sprite(root, "Glove", _settings.GloveOpen, Color.white, Vector2.one * GloveSize);
            if (_settings.GloveOpen != null)
            {
                // Oyundaki gibi: eldivenin pivotu kol ucunda.
                Sprite sprite = _settings.GloveOpen;
                glove.rectTransform.pivot = new Vector2(sprite.pivot.x / sprite.rect.width,
                    sprite.pivot.y / sprite.rect.height);
            }

            return new Arm(ink, paint, glove, left);
        }

        private static Limb BuildLimb(RectTransform parent, string name, float width, Color color)
        {
            var line = ModeUi.Box(parent, name, color, new Vector2(100f, width));
            line.rectTransform.pivot = new Vector2(0f, 0.5f);
            var start = ModeUi.Disc(parent, name + "Start", width * 0.5f, color);
            var end = ModeUi.Disc(parent, name + "End", width * 0.5f, color);
            return new Limb(line.rectTransform, start.rectTransform, end.rectTransform);
        }

        private void BuildBody(RectTransform content)
        {
            _body = ModeUi.Rect("Body", content, Vector2.zero, Vector2.zero);
            Sprite first = _settings.BodyFrames != null && _settings.BodyFrames.Length > 0
                ? _settings.BodyFrames[0]
                : null;
            _bodyImage = ModeUi.Sprite(_body, "Sprite", first, Color.white, Vector2.one * BodySize);

            // Gözler oyuncu prefab'ındaki yerlerinde ve boylarında (16 px, 32 PPU).
            float eye = 0.5f * UnitsPerWorld;
            var homes = new[] { new Vector2(0.03f, -0.08f) * UnitsPerWorld, new Vector2(0.42f, -0.08f) * UnitsPerWorld };
            var backScale = new[] { 1.1f, 1f };
            var pupilScale = new[] { 1.21f, 1.1f };
            for (int i = 0; i < homes.Length; i++)
                ModeUi.Sprite(_body, "EyeBack", _settings.EyeBack, Color.white, Vector2.one * (eye * backScale[i]),
                    homes[i]);
            for (int i = 0; i < homes.Length; i++)
            {
                _pupilHome[i] = homes[i];
                _pupils[i] = ModeUi.Sprite(_body, "Eye", _settings.Eye, Color.white,
                    Vector2.one * (eye * pupilScale[i]), homes[i]).rectTransform;
            }
        }

        private readonly struct Limb
        {
            private readonly RectTransform _line, _start, _end;

            public Limb(RectTransform line, RectTransform start, RectTransform end)
            {
                _line = line;
                _start = start;
                _end = end;
            }

            public void Show(Vector2 from, Vector2 to, Quaternion rotation)
            {
                _line.anchoredPosition = from;
                _line.localRotation = rotation;
                _line.localScale = new Vector3((to - from).magnitude / 100f, 1f, 1f);
                _start.anchoredPosition = from;
                _end.anchoredPosition = to;
            }
        }

        private readonly struct Arm
        {
            private readonly Limb _ink, _paint;
            private readonly Image _glove;
            private readonly bool _left;

            public Arm(Limb ink, Limb paint, Image glove, bool left)
            {
                _ink = ink;
                _paint = paint;
                _glove = glove;
                _left = left;
            }

            public void Show(Vector2 shoulder, Vector2 end, Sprite glove)
            {
                Vector2 direction = end - shoulder;
                var rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                _ink.Show(shoulder, end, rotation);
                _paint.Show(shoulder, end, rotation);
                if (_glove.sprite != glove) _glove.sprite = glove;
                RectTransform rect = _glove.rectTransform;
                rect.anchoredPosition = end;
                rect.localRotation = rotation;
                // ArmVisual'daki aynalama: başparmak hep gövdeye bakar.
                rect.localScale = new Vector3(1f, _left ^ !(direction.y > 0f) ? -1f : 1f, 1f);
            }
        }
    }
}
