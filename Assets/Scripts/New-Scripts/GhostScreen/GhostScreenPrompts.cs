using System.Collections.Generic;
using New_Scripts.Player;
using New_Scripts.UI.Theme;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace New_Scripts.GhostScreens
{
    /// <summary>
    /// Ekrandaki tuş sırası (docs/systems/ghost-screen.md): ikonlar sönük durur, hayalet o tuşa basınca yanar ve yayla
    /// büyüyüp oturur. <see cref="GhostScreen"/> sürer. Satır sahne kökündedir, ilk oynatma karesinde kurulur ve ekran
    /// kapanınca yok edilir. Nişan modu değişince hemen yeniden kurulur.
    /// </summary>
    [ExecuteAlways]
    public sealed class GhostScreenPrompts : MonoBehaviour
    {
        public const string RowObjectName = "[Screen Prompts]";
        private const uint RenderingLayer = 1u << 3; // "GhostScreen"
        private const int SortingOrder = 900;

        // Ölçüler mockup'tan (45 px = 1 birim).
        private const float IconSize = 1.24f;
        private const float IconStep = 1.2f;       // sonraki ikona
        private const float AimOffset = 1.02f;     // stick'ten yön okuna
        private const float AimLift = 0.18f;
        private const float AimStep = 0.98f;       // yön okunun eklediği yer
        private const float SeparatorOffset = -0.04f;
        private const float SeparatorStep = 1.16f;
        private const float SlashOffset = -0.1f;
        private const float SlashStep = 1.0f;
        private const float SlashLength = 0.95f;
        private const float SlashWidth = 0.09f;
        private const float SlashAngle = -18.4f;
        private const float SlashAlpha = 0.6f;
        private const float GroupGap = 0.35f;
        private const float HoldWidth = 1.1f;
        private const float HoldHeight = 0.13f;
        private const float HoldDrop = 0.88f;      // ikon merkezinden çizginin üstüne
        private const float HoldAlpha = 0.35f;

        private const float DimAlpha = 0.32f;
        private const float ArrowAlpha = 0.45f;
        // His ayarı: docs/systems/ui-motion.md başlangıç yayı; itiş en fazla ~%30 büyütür.
        private const float Stiffness = 320f;
        private const float Damping = 20f;
        private const float Kick = 12f;

        private const string AtlasPath = "Assets/Sprites/UI-Icons/FullGamepadInputs_Tileset.png";

        [SerializeField] private Sprite jumpIcon;
        [SerializeField] private Sprite dashIcon;
        [SerializeField] private Sprite leftStickIcon;
        [SerializeField] private Sprite rightStickIcon;
        [SerializeField] private Sprite leftTriggerIcon;
        [SerializeField] private Sprite rightTriggerIcon;
        [SerializeField] private Sprite leftBumperIcon;
        [SerializeField] private Sprite rightBumperIcon;
        [SerializeField] private Color arrowColor = new Color32(0x62, 0xff, 0x9a, 0xff);
        [SerializeField] private Color litAimColor = new Color32(0xff, 0xdf, 0x3a, 0xff);

        private sealed class Item
        {
            public SpriteRenderer Icon;
            public SpriteRenderer Aim;
            public SpriteRenderer Line;
            public float LitTime;
            public float EndTime;
            public Vector3 Center; // atlas sprite'larının pivotu altta: büyürken merkez sabit kalsın
            public float Scale;
            public bool Lit;
            public readonly UiSpring Spring = new UiSpring(Stiffness, Damping);
        }

        // Işıksız, hedef alfayı 1'de tutan (One OneMinusSrcAlpha) yerleşik sprite shader'ı. İkon ve okun materyali ayrı:
        // ortak olunca toplu çizim dokuları karıştırıyor (ikonlar beyaz kare ya da görünmez çıkıyor).
        private static Material _iconMaterial;
        private static Material _arrowMaterial;
        private static Material _barMaterial;
        private static Sprite _arrow;
        private static Sprite _bar;

        private readonly List<Item> _items = new List<Item>();
        private List<GhostPrompt> _row = new List<GhostPrompt>();
        private readonly List<SpriteRenderer> _icons = new List<SpriteRenderer>();
        private GhostDemoSO _demo;
        private Vector3[] _origins = { Vector3.zero };
        private GameplaySettingsSO _settings;
        private GameObject _root;
        private float _time;

        /// <summary>Şu anki sıra; kurulmadıysa boş.</summary>
        public IReadOnlyList<GhostPrompt> Row => _row;
        /// <summary><see cref="Row"/> ile aynı sırada ikon renderer'ları.</summary>
        public IReadOnlyList<SpriteRenderer> Icons => _icons;

#if UNITY_EDITOR
        private void Reset()
        {
            var sprites = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(AtlasPath);
            Sprite Find(int index) => System.Array.Find(sprites, s => s.name == "FullGamepadInputs_Tileset_" + index) as Sprite;
            // Tutorial animasyonlarının (UI.controller) atlasından, mockup gibi dolu biçimler.
            jumpIcon = Find(20);
            dashIcon = Find(32);
            leftStickIcon = Find(99);
            rightStickIcon = Find(100);
            leftTriggerIcon = Find(427);
            rightTriggerIcon = Find(429);
            leftBumperIcon = Find(435);
            rightBumperIcon = Find(437);
        }
#endif

        private void OnEnable()
        {
            if (_demo != null) Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            DestroyRow();
        }

        /// <summary>
        /// Sırayı gösterime hazırlar; satırlar ilk <see cref="Step"/>'te kurulur. <paramref name="origins"/> her satırın
        /// ilk ikonunun dünya merkezi; birden çoksa sıra dash'te bölünür.
        /// </summary>
        public void Show(GhostDemoSO demo, params Vector3[] origins)
        {
            DestroyRow();
            _demo = demo;
            _origins = origins.Length > 0 ? origins : new[] { Vector3.zero };
            _time = 0f;
            if (enabled) Subscribe();
        }

        /// <summary>Satırı kaldırır ve ayar aboneliğini bırakır.</summary>
        public void Hide()
        {
            _demo = null;
            Unsubscribe();
            DestroyRow();
        }

        /// <summary>Yeni tekrar: hepsi söner, yaylar sıfırlanır.</summary>
        public void Restart()
        {
            _time = 0f;
            foreach (var item in _items)
            {
                item.Lit = false;
                item.Spring.Value = item.Spring.Velocity = 0f;
                Paint(item);
            }
        }

        /// <param name="time">Kırpılmış kayıt zamanı; kayıt bitince de ilerler.</param>
        public void Step(float time, float deltaTime)
        {
            if (!isActiveAndEnabled || _demo == null) return;
            if (_root == null) Build();
            _time = time;

            foreach (var item in _items)
            {
                bool lit = IsLit(item);
                if (lit && !item.Lit) item.Spring.Kick(Kick);
                item.Lit = lit;
                item.Spring.Step(deltaTime);
                Paint(item);
            }
        }

        // İz sönene kadar yanık kalır, beklemede söner; basılı tutma gösteriliyorsa bırakılınca söner.
        private bool IsLit(Item item) => _time >= item.LitTime && _time < _demo.Length + _demo.poseFade
                                         && !(item.EndTime > 0f && _time >= item.EndTime);

        private void Paint(Item item)
        {
            item.Icon.color = new Color(1f, 1f, 1f, item.Lit ? 1f : DimAlpha);
            float scale = item.Scale * (1f + item.Spring.Value);
            item.Icon.transform.localScale = new Vector3(scale, scale, 1f);
            if (item.Icon.sprite != null)
            {
                Vector3 pivotToCenter = item.Icon.sprite.bounds.center * scale;
                item.Icon.transform.position = item.Center - pivotToCenter;
            }
            if (item.Line != null)
            {
                Color line = item.Lit ? litAimColor : arrowColor;
                line.a = item.Lit ? 1f : HoldAlpha;
                item.Line.color = line;
            }
            if (item.Aim == null) return;
            Color color = item.Lit ? litAimColor : arrowColor;
            color.a = item.Lit ? 1f : ArrowAlpha;
            item.Aim.color = color;
        }

        private void Subscribe()
        {
            Unsubscribe();
            _settings = GameplaySettingsSO.Instance;
            _settings.Changed += OnSettingsChanged;
        }

        private void Unsubscribe()
        {
            if (_settings != null) _settings.Changed -= OnSettingsChanged;
            _settings = null;
        }

        private void OnSettingsChanged()
        {
            if (_root == null) return;
            DestroyRow();
            Build();
            foreach (var item in _items)
            {
                item.Lit = IsLit(item); // yanık olan yeniden sıçramaz
                Paint(item);
            }
        }

        private void Build()
        {
            _root = new GameObject(RowObjectName) { hideFlags = GhostScreen.TemporaryFlags };
            SceneManager.MoveGameObjectToScene(_root, gameObject.scene);

            var trimmed = new List<GhostCue>();
            float length = _demo.Length;
            if (length > 0f)
            {
                foreach (var cue in _demo.cues)
                {
                    GhostCue moved = cue;
                    moved.Time = cue.Time - _demo.trimStart;
                    if (cue.EndTime > 0f) moved.EndTime = cue.EndTime - _demo.trimStart;
                    if (moved.Time > -1e-3f && moved.Time <= length + 1e-3f) trimmed.Add(moved);
                }
            }
            _row = GhostPromptRules.Build(trimmed, GameplaySettingsSO.Instance.NodeAimMode, _demo.climbButton);

            var rows = GhostPromptRules.SplitRows(_row, _origins.Length);
            for (int i = 0; i < rows.Count; i++) BuildRow(rows[i], _origins[i]);
        }

        private void BuildRow(List<GhostPrompt> row, Vector3 origin)
        {
            float x = 0f;
            foreach (var prompt in row)
            {
                Sprite sprite = IconOf(prompt.Icon);
                var item = new Item
                {
                    Icon = Add(prompt.Icon.ToString(), sprite, origin + new Vector3(x, 0f), ref _iconMaterial),
                    Center = origin + new Vector3(x, 0f),
                    LitTime = prompt.LitTime,
                    EndTime = _demo.showHolds ? prompt.EndTime : 0f,
                    Scale = sprite != null ? IconSize / sprite.bounds.size.y : 1f
                };
                if (prompt.AimDegrees is float degrees)
                {
                    var at = new Vector3(x + AimOffset, Mathf.Sin(degrees * Mathf.Deg2Rad) * AimLift);
                    item.Aim = Add("Aim", Arrow(), origin + at, ref _arrowMaterial);
                    item.Aim.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
                    x += AimStep;
                }
                if (_demo.showHolds && prompt.Hold)
                {
                    Vector3 at = item.Center + new Vector3(0f, -HoldDrop - HoldHeight * 0.5f);
                    item.Line = Add("Hold", Bar(), at, ref _barMaterial);
                    item.Line.transform.localScale = new Vector3(HoldWidth, HoldHeight, 1f);
                }
                x += IconStep;
                if (prompt.GapAfter) x += GroupGap;
                if (prompt.SlashAfter)
                {
                    SpriteRenderer slash = Add("Slash", Bar(), origin + new Vector3(x + SlashOffset, 0f), ref _barMaterial);
                    slash.transform.localRotation = Quaternion.Euler(0f, 0f, SlashAngle);
                    slash.transform.localScale = new Vector3(SlashWidth, SlashLength, 1f);
                    Color color = arrowColor;
                    color.a = SlashAlpha;
                    slash.color = color;
                    x += SlashStep;
                }
                if (prompt.ArrowAfter)
                {
                    Color color = arrowColor;
                    color.a = ArrowAlpha;
                    Add("Next", Arrow(), origin + new Vector3(x + SeparatorOffset, 0f), ref _arrowMaterial).color = color;
                    x += SeparatorStep;
                }
                _items.Add(item);
                _icons.Add(item.Icon);
                Paint(item);
            }
        }

        private SpriteRenderer Add(string name, Sprite sprite, Vector3 position, ref Material material)
        {
            var go = new GameObject(name) { hideFlags = GhostScreen.TemporaryFlags };
            go.transform.SetParent(_root.transform, false);
            go.transform.position = position;
            var part = go.AddComponent<SpriteRenderer>();
            part.sprite = sprite;
            if (material == null)
                material = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
            part.sharedMaterial = material;
            part.sortingLayerName = "Background";
            part.sortingOrder = SortingOrder;
            part.renderingLayerMask |= RenderingLayer;
            return part;
        }

        private Sprite IconOf(UIAnimations icon)
        {
            switch (icon)
            {
                case UIAnimations.A_Button: return jumpIcon;
                case UIAnimations.X_Button: return dashIcon;
                case UIAnimations.LS_All: return leftStickIcon;
                case UIAnimations.RS_All: return rightStickIcon;
                case UIAnimations.LT_Button: return leftTriggerIcon;
                case UIAnimations.RT_Button: return rightTriggerIcon;
                case UIAnimations.LB_Button: return leftBumperIcon;
                case UIAnimations.RB_Button: return rightBumperIcon;
                default: return null;
            }
        }

        // 1 x 1 birimlik beyaz kare: çizgi ve "/" ölçekle biçimlenir.
        private static Sprite Bar()
        {
            if (_bar != null) return _bar;
            const int size = 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            _bar = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size, 0,
                SpriteMeshType.FullRect);
            _bar.hideFlags = HideFlags.HideAndDontSave;
            return _bar;
        }

        // Mockup'taki arrow(): 22 x 22 px, sağa bakar, dönme merkezi soldan 9 px. Gövde x 0–10, uç x 10–22.
        private static Sprite Arrow()
        {
            if (_arrow != null) return _arrow;
            const int scale = 4;
            const int size = 22 * scale;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) / scale;
                float fromMiddle = Mathf.Abs((y + 0.5f) / scale - 11f);
                bool inside = px < 10f ? fromMiddle < 4f : fromMiddle < (22f - px) * 11f / 12f;
                pixels[y * size + x] = new Color32(255, 255, 255, inside ? (byte)255 : (byte)0);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            _arrow = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(9f / 22f, 0.5f), 45f * scale, 0,
                SpriteMeshType.FullRect);
            _arrow.hideFlags = HideFlags.HideAndDontSave;
            return _arrow;
        }

        private void DestroyRow()
        {
            _items.Clear();
            _icons.Clear();
            _row = new List<GhostPrompt>();
            if (_root == null) return;
            if (Application.isPlaying) Destroy(_root);
            else DestroyImmediate(_root);
            _root = null;
        }
    }
}
