using System.Collections.Generic;
using New_Scripts.Collectible;
using New_Scripts.LevelChange;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using UnityEngine;

namespace New_Scripts.Door
{
    /// <summary>
    /// Telli kapı görseli: gövde, iki köprü, teller ve kapıya uçan pena. Renkli telin bir penası vardır,
    /// kağıt telin yoktur. Durum olaylardan değil <see cref="Collectible.Collectible.IsCollected"/> ve
    /// <see cref="RoomDoor.IsOpen"/> değerlerinden okunur. Ölçeği 1 olan Door kökünün altında durur ve
    /// collider'ı taşıyan <see cref="DoorJuicyVisual.GraphicTarget"/>'ı izler.
    /// Görsel parçalar <see cref="RootName"/> altında kurulur; düzenleme modunda da aynı görsel çizilir ama
    /// kaydedilmez (sahne kirlenmez, oda başına override oluşmaz). Kayıtlı obje hiç oynatılmaz.
    /// </summary>
    [ExecuteAlways]
    public class DoorStringsVisual : MonoBehaviour
    {
        private const int Points = 12;
        private const int OnTopSortingBoost = 3; // oda 8 ve 9'un kapıları aynı yerde durabiliyor
        private const float PickSwayDegrees = 12f;
        private const float PickSwaySpeed = 3f;
        private const string RootName = "_Strings";

        [SerializeField] private RoomDoor door;
        [SerializeField] private DoorJuicyVisual motion;
        [SerializeField] private DoorVisualSettingsSO settings;
        [SerializeField] private Sprite bodySprite;
        [SerializeField] private Sprite bridgeSprite;
        [SerializeField] private Material stringMaterial;

        private class StringSlot
        {
            public Collectible.Collectible Key; // penasız telde null
            public Color Color;
            public float X;
            public LineRenderer Top;
            public LineRenderer Bottom;
            public bool Cut;
            public float CutAge;
            public float TwangAge = -1f;
        }

        private class Flight
        {
            public Collectible.Collectible Key;
            public SpriteRenderer Renderer;
            public Vector3 From;
            public float Age;
            public int Chords; // çalınan akor sayısı
        }

        private readonly List<StringSlot> _slots = new();
        private readonly List<Flight> _flights = new();
        private readonly List<Collectible.Collectible> _keys = new();
        private readonly List<SpriteRenderer> _picks = new(); // _keys ile aynı sırada
        private readonly List<SpriteRenderer> _pickPreviews = new(); // yalnız düzenleme modu
        private readonly Vector3[] _buffer = new Vector3[Points];

        private DoorHitFx _hitFx;
        private DoorStringKind _kind;
        private Transform _root;
        private string _signature;
        private SpriteRenderer _body;
        private SpriteRenderer _topBridge;
        private SpriteRenderer _bottomBridge;
        private float _height = -1f;

        public int StringCount => _slots.Count;

        public bool IsCut(int index) => _slots[index].Cut;

        public Color ColorOf(Collectible.Collectible key)
        {
            foreach (var slot in _slots)
                if (slot.Key == key) return slot.Color;
            return Color.white;
        }

        private void Awake()
        {
            if (!Application.isPlaying) return;

            CollectKeys();
            Build();
            TintPicks();
            _hitFx = new DoorHitFx(transform, stringMaterial, settings);

            foreach (var key in _keys) key.OnCollected += HandleKeyCollected;
        }

        private void OnDestroy()
        {
            foreach (var key in _keys)
                if (key != null) key.OnCollected -= HandleKeyCollected;
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;

            motion.OnImpact += HandleImpact;

            // Oda uyanınca ya da ilk açılışta: animasyonsuz, titreşimsiz.
            ClearFlights();
            foreach (var slot in _slots)
            {
                slot.Cut = ShouldBeCut(slot);
                slot.CutAge = settings.snapSeconds;
                slot.TwangAge = -1f;
            }

            Refresh(0f);
        }

        private void OnDisable()
        {
            if (!Application.isPlaying) return;

            motion.OnImpact -= HandleImpact;
            ClearFlights();
            _hitFx?.Clear();
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
            {
                RefreshPreview();
                return;
            }

            float deltaTime = HitStopEvents.IsActive ? 0f : Time.deltaTime;
            Refresh(deltaTime);
            _hitFx?.Tick(deltaTime);
            SwayPicks();
        }

        /// <summary>
        /// Düzenleme modunda kapının başlangıç görünümünü çizer: bütün teller sağlam. Oyunda bir şey yapmaz.
        /// </summary>
        public void RefreshPreview()
        {
            if (Application.isPlaying || door == null || motion == null || settings == null) return;

            CollectKeys();
            if (_root == null || Signature() != _signature) Build();

            var target = motion.GraphicTarget;
            _root.position = target.position;
            Layout(Mathf.Abs(target.lossyScale.y));
            foreach (var slot in _slots) Draw(slot);
            DrawPickPreviews();
        }

        /// <summary>
        /// Scene'de penalar da telinin rengiyle görünsün. Kayıtlı renderer'a renk yazılmaz (sahne override'ı olurdu);
        /// üstüne kaydedilmeyen, tıklanamayan renkli bir kopya çizilir.
        /// </summary>
        private void DrawPickPreviews()
        {
            while (_pickPreviews.Count < _keys.Count)
            {
                var created = CreateSprite("PickPreview", null, 0);
#if UNITY_EDITOR
                // Tıklama kopyaya değil, altındaki penaya gitsin.
                UnityEditor.SceneVisibilityManager.instance.DisablePicking(created.gameObject, true);
#endif
                _pickPreviews.Add(created);
            }

            for (int i = 0; i < _keys.Count; i++)
            {
                var source = _keys[i].GetComponentInChildren<SpriteRenderer>(true);
                var copy = _pickPreviews[i];
                copy.enabled = source != null && source.enabled && source.gameObject.activeInHierarchy;
                if (!copy.enabled) continue;

                copy.sprite = source.sprite;
                copy.sharedMaterial = source.sharedMaterial;
                copy.color = ColorOf(_keys[i]);
                copy.sortingLayerID = source.sortingLayerID;
                copy.sortingOrder = source.sortingOrder + 1;
                copy.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                copy.transform.localScale = source.transform.lossyScale;
            }
        }

        /// <summary>Önizlemenin yeniden kurulmasını gerektiren her şey.</summary>
        private string Signature()
        {
            var kind = DoorStringMath.KindFor(_keys.Count, door.StartsOpen);
            string signature = $"{_keys.Count}/{kind}/{DoorStringMath.CountFor(kind, _keys.Count)}/{settings.stringWidth}/" +
                               $"{settings.rotationStringWidth}/{ColorUtility.ToHtmlStringRGBA(settings.paperColor)}";
            for (int i = 0; i < DoorStringMath.MaxStrings; i++)
                signature += ColorUtility.ToHtmlStringRGBA(settings.ColorFor(i));
            return signature;
        }

        /// <summary>Dünyadaki pena, koparacağı telin rengini taşır.</summary>
        private void TintPicks()
        {
            foreach (var key in _keys)
            {
                var pick = key.GetComponentInChildren<SpriteRenderer>(true);
                if (pick != null) pick.color = ColorOf(key);
                _picks.Add(pick);
            }
        }

        private void SwayPicks()
        {
            for (int i = 0; i < _picks.Count; i++)
            {
                if (_picks[i] == null || _keys[i].IsCollected) continue;
                float angle = Mathf.Sin(Time.time * PickSwaySpeed + i * 2f) * PickSwayDegrees;
                _picks[i].transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        /// <summary>Anahtarlar bu kapıya bağlı yöneticilerden: önce açanlar, sonra toggle, sonra kapatanlar.</summary>
        private void CollectKeys()
        {
            _keys.Clear();
            var room = GetComponentInParent<Room>(true);
            if (room == null) return;

            var managers = new List<RoomKeyManager>();
            foreach (var manager in room.GetComponentsInChildren<RoomKeyManager>(true))
                if (manager.Door == door) managers.Add(manager);

            foreach (var action in new[] { KeyActionType.Open, KeyActionType.Toggle, KeyActionType.Close })
            foreach (var manager in managers)
            {
                if (manager.ActionType != action) continue;
                foreach (var key in manager.Keys)
                    if (key != null) _keys.Add(key);
            }
        }

        private void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name == RootName) DestroyImmediate(child.gameObject);
            }

            _slots.Clear();
            _pickPreviews.Clear();
            _height = -1f;
            _signature = Signature();
            _root = CreateChild(RootName, transform).transform;

            _kind = DoorStringMath.KindFor(_keys.Count, door.StartsOpen);
            // Oyunda anahtarsız kapı üstte. Scene'de tersine: orada açık başlayan kapı da kapalı yerinde durur ve
            // anahtarlı kapının renkli tellerini örterdi.
            bool onTop = Application.isPlaying ? _kind != DoorStringKind.Keyed : _kind == DoorStringKind.Keyed;
            int boost = onTop ? OnTopSortingBoost : 0;

            _body = CreateSprite("Body", bodySprite, boost);
            _body.drawMode = SpriteDrawMode.Tiled;
            _topBridge = CreateSprite("TopBridge", bridgeSprite, boost + 2);
            _bottomBridge = CreateSprite("BottomBridge", bridgeSprite, boost + 2);

            int count = DoorStringMath.CountFor(_kind, _keys.Count);
            float width = _kind == DoorStringKind.Rotation ? settings.rotationStringWidth : settings.stringWidth;
            for (int i = 0; i < count; i++)
            {
                var slot = new StringSlot
                {
                    Key = _kind == DoorStringKind.Keyed ? _keys[i] : null,
                    Color = _kind == DoorStringKind.Keyed ? settings.ColorFor(i) : settings.paperColor,
                    X = DoorStringMath.OffsetX(i, count)
                };
                slot.Top = CreateLine($"String{i}Top", slot.Color, width, boost + 1);
                slot.Bottom = CreateLine($"String{i}Bottom", slot.Color, width, boost + 1);
                _slots.Add(slot);
            }
        }

        private static GameObject CreateChild(string name, Transform parent)
        {
            var child = new GameObject(name);
            if (!Application.isPlaying) child.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            child.transform.SetParent(parent, false);
            return child;
        }

        private SpriteRenderer CreateSprite(string name, Sprite sprite, int order)
        {
            var child = CreateChild(name, _root);
            var spriteRenderer = child.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sharedMaterial = stringMaterial;
            spriteRenderer.sortingOrder = order;
            return spriteRenderer;
        }

        private LineRenderer CreateLine(string name, Color color, float width, int order)
        {
            var child = CreateChild(name, _root);
            var line = child.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = Points;
            line.widthMultiplier = width;
            line.sharedMaterial = stringMaterial;
            line.startColor = line.endColor = color;
            line.sortingOrder = order;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private bool ShouldBeCut(StringSlot slot)
        {
            switch (_kind)
            {
                case DoorStringKind.Keyed: return slot.Key.IsCollected && FindFlight(slot.Key) == null;
                case DoorStringKind.Rotation: return door.IsOpen;
                default: return false;
            }
        }

        private Flight FindFlight(Collectible.Collectible key)
        {
            foreach (var flight in _flights)
                if (flight.Key == key) return flight;
            return null;
        }

        private void HandleKeyCollected(Collectible.Collectible key)
        {
            if (!isActiveAndEnabled) return;

            var source = key.GetComponentInChildren<SpriteRenderer>(true);
            if (source == null) return;

            var copy = new GameObject("FlyingPick").AddComponent<SpriteRenderer>();
            copy.transform.SetParent(transform, false);
            copy.transform.position = source.transform.position;
            copy.transform.localScale = source.transform.lossyScale;
            copy.sprite = source.sprite;
            copy.color = source.color;
            copy.sharedMaterial = source.sharedMaterial;
            copy.sortingLayerName = "VFX";
            _flights.Add(new Flight { Key = key, Renderer = copy, From = source.transform.position });
        }

        private void HandleImpact()
        {
            foreach (var slot in _slots)
                if (!slot.Cut) slot.TwangAge = 0f;

            motion.ImpactEdge(out Vector2 point, out Vector2 up);
            if (settings.strikeSize > 0f) _hitFx?.PlayStrike(point, up);

            Rumble(settings.slamRumble);
        }

        private void Snap(StringSlot snapped)
        {
            snapped.Cut = true;
            snapped.CutAge = 0f;
            foreach (var slot in _slots)
                if (slot != snapped && !slot.Cut) slot.TwangAge = 0f;

            Rumble(settings.snapRumble);
        }

        private static void Rumble(RumbleProfile profile)
        {
            if (HapticManager.Instance != null) HapticManager.Instance.Vibrate(profile);
        }

        private void Refresh(float deltaTime)
        {
            var target = motion.GraphicTarget;
            _root.position = target.position;
            Layout(Mathf.Abs(target.lossyScale.y));

            UpdateFlights(deltaTime);

            foreach (var slot in _slots)
            {
                bool shouldBeCut = ShouldBeCut(slot);
                if (shouldBeCut && !slot.Cut) Snap(slot);
                else if (!shouldBeCut) slot.Cut = false;

                if (slot.Cut) slot.CutAge += deltaTime;
                if (slot.TwangAge >= 0f) slot.TwangAge += deltaTime;
                Draw(slot);
            }
        }

        private void UpdateFlights(float deltaTime)
        {
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var flight = _flights[i];
                // Ölüm ya da ceza sıfırlaması penayı geri verdi: kopya kaybolur.
                bool returned = !flight.Key.IsCollected;
                flight.Age += deltaTime;
                float t = settings.pickFlightSeconds > 0f ? flight.Age / settings.pickFlightSeconds : 1f;

                if (returned || t >= 1f)
                {
                    Release(flight.Renderer);
                    _flights.RemoveAt(i);
                    continue;
                }

                float k = t * t;
                Vector3 to = _root.position + Vector3.right * SlotX(flight.Key);
                Vector3 position = Vector3.Lerp(flight.From, to, k);
                position.y += Mathf.Sin(Mathf.PI * k) * settings.pickFlightArc;
                Vector3 moved = position - flight.Renderer.transform.position;
                flight.Renderer.transform.position = position;
                flight.Renderer.transform.rotation =
                    Quaternion.Euler(0f, 0f, DoorHitMath.Rock(flight.Age, settings.chordSize) * Mathf.Rad2Deg);
                PlayChords(flight, position, moved);
            }
        }

        private void PlayChords(Flight flight, Vector2 position, Vector2 moved)
        {
            while (flight.Chords < DoorHitMath.ChordTimes.Length && flight.Age >= DoorHitMath.ChordTimes[flight.Chords])
            {
                flight.Chords++;
                if (settings.chordSize > 0f) _hitFx?.PlayChord(position, moved, flight.Renderer.color);
            }
        }

        private float SlotX(Collectible.Collectible key)
        {
            foreach (var slot in _slots)
                if (slot.Key == key) return slot.X;
            return 0f;
        }

        private void ClearFlights()
        {
            foreach (var flight in _flights) Release(flight.Renderer);
            _flights.Clear();
        }

        private static void Release(SpriteRenderer spriteRenderer)
        {
            if (spriteRenderer == null) return;
            spriteRenderer.enabled = false;
            Destroy(spriteRenderer.gameObject);
        }

        private void Layout(float height)
        {
            if (Mathf.Approximately(height, _height)) return;
            _height = height;

            _body.size = new Vector2(1f, height);
            float bridgeHalf = bridgeSprite.bounds.extents.y;
            _topBridge.transform.localPosition = new Vector3(0f, height * 0.5f - bridgeHalf, 0f);
            _bottomBridge.transform.localPosition = new Vector3(0f, -height * 0.5f + bridgeHalf, 0f);
        }

        private void Draw(StringSlot slot)
        {
            float top = _height * 0.5f - bridgeSprite.bounds.size.y;
            slot.Bottom.enabled = slot.Cut;

            if (slot.Cut)
            {
                float progress = settings.snapSeconds > 0f ? slot.CutAge / settings.snapSeconds : 1f;
                DoorStringMath.CutHalf(_buffer, new Vector2(slot.X, top), -1f, top, progress);
                slot.Top.SetPositions(_buffer);
                DoorStringMath.CutHalf(_buffer, new Vector2(slot.X, -top), 1f, top, progress);
                slot.Bottom.SetPositions(_buffer);
                return;
            }

            float sway = DoorStringMath.Twang(slot.TwangAge, settings.twangAmplitude,
                settings.twangFrequencyHz, settings.twangDecay);
            for (int i = 0; i < Points; i++)
            {
                float u = i / (Points - 1f);
                _buffer[i] = new Vector3(slot.X + Mathf.Sin(Mathf.PI * u) * sway, Mathf.Lerp(top, -top, u), 0f);
            }

            slot.Top.SetPositions(_buffer);
        }
    }
}
