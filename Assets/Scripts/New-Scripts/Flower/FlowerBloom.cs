using System;
using System.Collections.Generic;
using New_Scripts.UI.Theme;
using UnityEngine;

namespace New_Scripts.Flower
{
    /// <summary>
    /// Shader ile çizilen cel-shaded çiçek (kameraya bakan, top-down). Her yaprak ayrı bir plane
    /// (<see cref="FlowerPetalMesh"/> ızgarası) ve <c>Flower/Petal</c> shader'ı; ortası <c>Flower/Center</c>, açılışta
    /// dışa yayılan halka <c>Flower/Halo</c>. Çiçeğin ekseni yerel +Y; görünümün <c>viewTilt</c> değeri 90 iken tam ekrana bakar.
    ///
    /// Tek sürücü <see cref="Open"/>: 0 kapalı (yumruk / rulo), 1 tam açık, &gt; 1 overshoot (yapraklar biraz fazla yatar,
    /// çiçek hafif büyür ve ters yönde döner), &lt; 0 anticipation (çiçek hafifçe büzülür). Oyunda <see cref="OpenBloom"/> /
    /// <see cref="CloseBloom"/> / <see cref="SetWarn"/> / <see cref="SetHint"/> açılış değerini yaylarla sürer
    /// (<see cref="FlowerCycle"/> bunları zamanlayıcıyla çağırır); sürücü yoksa <c>open</c> slider'ı doğrudan uygulanır.
    /// </summary>
    [ExecuteAlways]
    public class FlowerBloom : MonoBehaviour
    {
        private static readonly int OpenId = Shader.PropertyToID("_Open");
        private static readonly int WarnId = Shader.PropertyToID("_Warn");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");
        private static readonly int LengthId = Shader.PropertyToID("_Length");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        private static readonly int PitchId = Shader.PropertyToID("_Pitch");
        private static readonly int ReachId = Shader.PropertyToID("_Reach");
        private static readonly int TurnId = Shader.PropertyToID("_Turn");
        private static readonly int BaseCurlId = Shader.PropertyToID("_BaseCurl");
        private static readonly int RollId = Shader.PropertyToID("_Roll");
        private static readonly int SoftId = Shader.PropertyToID("_Soft");
        private static readonly int ShapeId = Shader.PropertyToID("_Shape");
        private static readonly int RoundnessId = Shader.PropertyToID("_Roundness");
        private static readonly int TipSkewId = Shader.PropertyToID("_TipSkew");
        private static readonly int BaseRadiusId = Shader.PropertyToID("_BaseRadius");
        private static readonly int BaseHeightId = Shader.PropertyToID("_BaseHeight");
        private static readonly int InnerColId = Shader.PropertyToID("_InnerCol");
        private static readonly int GapColId = Shader.PropertyToID("_GapCol");
        private static readonly int TipColId = Shader.PropertyToID("_TipCol");
        private static readonly int Band1Id = Shader.PropertyToID("_Band1");
        private static readonly int Band2Id = Shader.PropertyToID("_Band2");
        private static readonly int TowerAngleId = Shader.PropertyToID("_TowerAngle");
        private static readonly int CoreRadiusId = Shader.PropertyToID("_CoreRadius");
        private static readonly int RingId = Shader.PropertyToID("_Ring");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int RevealId = Shader.PropertyToID("_Reveal");

        [Serializable]
        private class Petal
        {
            public Transform Pivot;
            public MeshRenderer Renderer;
            public int Layer;
            public int Index;
            public float Seed;
            [NonSerialized] public float Delay;   // şu anki zaman gecikmesi (sn)
            [NonSerialized] public UiSpring Tip;  // uç eğriliği/yuvarlanması için ikinci (yavaş, az sönümlü) yay: follow-through
        }

        [Tooltip("Görünüm: şekil, yaylar, uyarı, iplik tacı ve materyaller. Aynı SO'yu kullanan bütün çiçekler aynı görünür; " +
                 "yaprak/katman sayısı, materyal ya da taç şeridi değişince Rebuild gerekir.")]
        [SerializeField] private FlowerBloomStyleSO style;
        [Tooltip("Oyun dışında / sürücü yokken uygulanan değer. 0 kapalı, 1 açık, >1 overshoot, <0 anticipation.")]
        [SerializeField, Range(-0.2f, 1.3f)] private float open = 1f;
        [Tooltip("Çiçeğin kendi ekseninde sabit dönüşü (derece). -90: bir yaprak yukarı bakar (mockup'taki duruş). Kule yönü bunu iptal eder.")]
        [SerializeField] private float orientationDeg = -90f;

        [SerializeField, HideInInspector] private MeshRenderer[] coronaRenderers;
        [SerializeField, HideInInspector] private int builtCoronaStrips;
        [SerializeField, HideInInspector] private List<Petal> petals = new List<Petal>();
        [SerializeField, HideInInspector] private MeshRenderer centerRenderer;
        [SerializeField, HideInInspector] private MeshRenderer haloRenderer;
        [SerializeField, HideInInspector] private Transform model;

        private static FlowerBloomStyle _fallbackStyle;
        /// <summary>Görünüm değerleri; SO atanmamışsa varsayılanlar (materyalsiz: çiçek çizilmez).</summary>
        private FlowerBloomStyle S => style != null ? style.style : _fallbackStyle ??= new FlowerBloomStyle();
        public FlowerBloomStyleSO Style => style;

        private static MaterialPropertyBlock _block;

        private UiSpring _spring = new UiSpring();
        private UiSpring _pop = new UiSpring();
        private bool _driven;
        private bool _wantOpen;
        private float _warn;
        private float _hint;
        private float _hintCycles;
        private float _clock;
        private float _stepDt;
        private float _warnAge = -1f;
        private float _windUp;
        private UiSpring _thud = new UiSpring(400f, 14f);
        private readonly FlowerOpenDelayLine _delayLine = new FlowerOpenDelayLine();
        private float _haloT = -1f;
        private float _tremblePhase;
        private float _anticipateLeft;

        /// <summary>Şu an çizilen açılma değeri (spring sürüyorsa spring değeri).</summary>
        public float Open
        {
            get => open;
            set { open = value; _driven = false; }
        }

        /// <summary>Kapanış uyarısı 0..1 (Warn fazı). Editörde önizleme için doğrudan da ayarlanabilir.</summary>
        public float Warn01 => _warn;

        // --- Karaktere tepki (FlowerReactor) için okuma API'si ve durum ---
        public int PetalCount => S.petalCount;
        /// <summary>Yaprak ucunun çiçek merkezinden (kök) dünya uzaklığı: (petalLength + coreRadius) x ölçek.</summary>
        public float PetalReach => (S.petalLength + S.coreRadius) * transform.lossyScale.x;
        /// <summary>Yaprakların bağlı olduğu modelin dünya dönüşü (viewTilt, orientationDeg, açılma dönüşü, kök dönüşü içinde).</summary>
        public Quaternion ModelRotation => model != null ? model.rotation : transform.rotation;
        /// <summary>
        /// Organ uçlarının çiçek merkezinden dünya uzaklığı: <c>Flower/Center</c> <c>_OrganRing</c> (diskin oranı) x disk yarıçapı
        /// (<c>coreRadius x towerScale</c>) x ölçek. Polen kaynak noktaları için.
        /// </summary>
        public float OrganRingRadius
        {
            get
            {
                float ring = S.centerMaterial != null && S.centerMaterial.HasProperty("_OrganRing") ? S.centerMaterial.GetFloat("_OrganRing") : 1.44f;
                return ring * S.coreRadius * S.towerScale * transform.lossyScale.x;
            }
        }
        /// <summary>İlk katmandaki <paramref name="index"/>. yaprağın çiçek-yerel azimutu (radyan).</summary>
        public float PetalAzimuthOf(int index) => PetalAzimuth(0, index);
        /// <summary>Karaktere tepki durumu (FlowerReactor yazar). Boşsa çiçek eskisi gibi çizilir.</summary>
        public FlowerReactionState Reaction { get; set; }

        /// <summary>Halka ilerlemesi 0..1; &lt; 0 = görünmez. Oyunda açılışta otomatik çalışır, editörde önizleme için ayarlanabilir.</summary>
        public float HaloProgress
        {
            get => _haloT;
            set => _haloT = value;
        }

        /// <summary>Açılış: anticipation, ardından overshoot'lu yayla 1'e. Halka dalgası başlar.</summary>
        public void OpenBloom()
        {
            _anticipateLeft = S.anticipationTime;
            BeginDrive(S.openStiffness, S.openDamping, S.anticipationTime > 0f ? S.anticipationDip : 1f);
            _wantOpen = true;
            _warn = 0f;
            _warnAge = -1f;
            _windUp = 0f;
            _hint = 0f;
            _haloT = 0f;
        }

        /// <summary>Kapanış hamlesi: sert yay, yaprak uçları öne geçerek rulo olur.</summary>
        public void CloseBloom()
        {
            BeginDrive(S.closeStiffness, S.closeDamping, 0f);
            _wantOpen = false;
            _warn = 0f;
            _warnAge = -1f;
            _windUp = 0f;
            _hint = 0f;
            // Thud: bütün model bir an ezilir, sonra geri seker.
            _thud = new UiSpring(S.thudStiffness, S.thudDamping) { Value = -S.thudDip, Target = 0f };
        }

        /// <summary>Kapanış uyarısı (0..1): yaprak uçları geri kıvrılır, çiçek titrer, renk kayar.</summary>
        /// <param name="secondsLeft">Uyarının bitimine kalan süre (bilinmiyorsa verilmez); son <c>windUpTime</c> saniyede nefes çekme başlar.</param>
        public void SetWarn(float warn01, float secondsLeft = float.PositiveInfinity)
        {
            float w = Mathf.Clamp01(warn01);
            if (_warn <= 0f && w > 0f && _wantOpen && _anticipateLeft <= 0f)
            {
                _warnAge = 0f;                      // ürperme darbesi: yay bir an geri çekilir, titreme patlar
                _spring.Kick(-S.warnStartKick);
            }
            _warn = w;
            _windUp = S.windUpOpen > 0f ? FlowerWarnMath.WindUp(secondsLeft, S.windUpTime) : 0f;
            if (_wantOpen && _anticipateLeft <= 0f) _spring.Target = Mathf.Lerp(1f, S.warnCurlTarget, _warn) + S.windUpOpen * _windUp;
        }

        /// <summary>Kapalıyken "şimdi açılacak" ipucu (0..1): tomurcuk çekirdeği nabız atar. Yaprak açılmaz (yaprak ilerlemesi
        /// bu kadar küçük açıklıkta görünmüyordu).</summary>
        public void SetHint(float hint01)
        {
            _hint = _wantOpen ? 0f : Mathf.Clamp01(hint01);
        }

        /// <summary>
        /// Yakalama darbesi (tutunma anı): kule kabarır (<paramref name="centerKick"/>, pop yayına hız) ve çiçek bir an çekinir
        /// ya da karşılar (<paramref name="openKick"/>, açılma yayına hız; negatif = çekinir). Açılma darbesi yalnızca çiçek
        /// açık ve uyarıda değilken verilir: uyarı/kapanış hedefe kilitli, oraya sıçrama eklenmez.
        /// </summary>
        public void Poke(float centerKick, float openKick)
        {
            if (!_driven) return;
            _pop.Kick(centerKick);
            if (_wantOpen && _anticipateLeft <= 0f && _warn <= 0f) _spring.Kick(openKick);
        }

        /// <summary>
        /// Editör önizlemesi (Edit Mode, çiçek zamanlayıcısı): yaylar olmadan bu açıklığı ve uyarıyı anında çizer.
        /// Sürücüyü kapatır; oyunda <see cref="FlowerCycle"/> zaten sürer, orada çağrılmaz.
        /// </summary>
        public void PreviewPose(float openValue, float warn01)
        {
            open = openValue;
            _driven = false;
            _warn = Mathf.Clamp01(warn01);
            _windUp = 0f;
            _hint = 0f;
            _haloT = -1f;
            _pop.Value = open >= S.centerRevealAt ? 1f : 0f;
            _pop.Velocity = 0f;
            Apply();
        }

        /// <summary>Yayları sıfırlayıp çiçeği anında bu açıklığa koyar (sürücü modunda).</summary>
        public void Snap(float value)
        {
            _driven = true;
            _wantOpen = value >= 0.5f;
            _spring = new UiSpring(S.openStiffness, S.openDamping) { Value = value, Target = value };
            _pop = new UiSpring(S.popStiffness, S.popDamping) { Value = value >= S.centerRevealAt ? 1f : 0f, Target = value >= S.centerRevealAt ? 1f : 0f };
            _haloT = -1f;
            open = value;
            _windUp = 0f;
            _thud = new UiSpring(S.thudStiffness, S.thudDamping);
            ResetPetalDelays(value);
        }

        private void BeginDrive(float stiffness, float damping, float target)
        {
            // Yaylar sabit katsayılı: açılış/kapanış katsayısı değişince durumu (değer + hız) yeni yaya taşı.
            var s = new UiSpring(stiffness, damping) { Value = _spring.Value, Velocity = _spring.Velocity, Target = target };
            _spring = s;
            _driven = true;
        }

        private void OnEnable()
        {
            // Görünüm atanmamışken kayıtlı bir modeli yeniden kurma: materyalsiz bir model onun yerine geçerdi.
            // Hiç model yoksa (yeni eklenmiş bileşen) korunacak bir şey yok, varsayılanlarla kurulur.
            if (!IsBuilt() && (style != null || model == null)) Rebuild();
            EnsureCoronaMeshes();
            _spring = new UiSpring(S.openStiffness, S.openDamping) { Value = open, Target = open };
            _pop = new UiSpring(S.popStiffness, S.popDamping);
            _thud = new UiSpring(S.thudStiffness, S.thudDamping);
            ResetPetalDelays(open);
        }

        private void ResetPetalDelays(float value)
        {
            _clock = 0f;
            _delayLine.Reset(0f, value);
            foreach (var p in petals)
            {
                if (p == null) continue;
                p.Delay = 0f;
                p.Tip = null;   // ilk kullanımda ilerlemeyle başlar
            }
        }

        // Her yaprak açılma değerini kendi gecikmesi kadar eski okur. Gecikme yönle değişir (açılış uzun, kapanış kısa);
        // yön, değer durağanken (kapalı bekleme, açık faz) değişir, bu yüzden gecikmenin aniden değişmesi görünmez.
        private void StepPetalDelays(float dt)
        {
            if (!Application.isPlaying || !_driven) return;
            _clock += dt;
            _delayLine.Push(_clock, open);
            foreach (var p in petals)
            {
                float target = FlowerBloomMath.PetalDelay(p.Index, _wantOpen, S.petalOpenDelay, S.petalCloseDelay);
                p.Delay = target;
            }
        }

        private void Update()
        {
            float dt = Application.isPlaying ? Time.deltaTime : 0f;
            _stepDt = dt;

            if (Application.isPlaying && _driven)
            {
                if (_anticipateLeft > 0f)
                {
                    _anticipateLeft -= dt;
                    if (_anticipateLeft <= 0f) _spring.Target = Mathf.Lerp(1f, S.warnCurlTarget, _warn);
                }

                _spring.Step(dt);
                open = _spring.Value;
            }
            StepPetalDelays(dt);
            if (Application.isPlaying && _driven) _thud.Step(dt);

            // Orta: açılma eşiğini geçince pop yayıyla büyür; kapanınca anında sıfırlanmaya yakın küçülür.
            float popTarget = open >= S.centerRevealAt ? 1f : 0f;
            _pop.Target = popTarget;
            if (Application.isPlaying)
            {
                // Gecikmeli "pop": kapanırken yay yerine hızlı çekil (negatif aşım görünmesin).
                if (popTarget < 0.5f) { _pop.Value = Mathf.MoveTowards(_pop.Value, 0f, dt * 12f); _pop.Velocity = 0f; }
                else _pop.Step(dt);
            }
            else
            {
                _pop.Value = popTarget;
                _pop.Velocity = 0f;
            }

            // Halka dalgası
            if (_haloT >= 0f && Application.isPlaying)
            {
                _haloT += dt / Mathf.Max(0.05f, S.haloDuration);
                if (_haloT >= 1f) _haloT = -1f;
            }

            if (Application.isPlaying)
                _hintCycles = _hint > 0f ? _hintCycles + dt * Mathf.Lerp(S.hintHz.x, S.hintHz.y, _hint) : 0f;

            if (_warnAge >= 0f && Application.isPlaying)
            {
                _warnAge += dt;
                if (_warnAge >= S.warnBurstTime) _warnAge = -1f;
            }

            if (_warn > 0f && Application.isPlaying)
                _tremblePhase += dt * Mathf.Lerp(S.trembleHz.x, S.trembleHz.y, _warn) * Mathf.PI * 2f;

            Apply();
            _stepDt = 0f;   // Rebuild gibi başka yerden gelen Apply yayları ilerletmesin
        }

        private bool IsBuilt()
        {
            if (model == null || centerRenderer == null || haloRenderer == null || petals.Count != S.petalCount * S.layerCount) return false;
            foreach (var p in petals)
                if (p == null || p.Pivot == null) return false;

            // İplik tacı: materyal varsa iki halka renderer'ı ve şerit sayısı tutmalı; materyal yoksa taç hiç üretilmemiş olmalı.
            if (S.coronaMaterial != null)
            {
                if (coronaRenderers == null || coronaRenderers.Length != 2 || builtCoronaStrips != S.coronaStrips) return false;
                foreach (var r in coronaRenderers)
                    if (r == null) return false;
            }
            else if (coronaRenderers != null && coronaRenderers.Length > 0)
            {
                return false;
            }

            return true;
        }

        [ContextMenu("Rebuild")]
        public void Rebuild()
        {
            // Yalnızca kendi ürettiği "Model" silinir: yanına konan çocuklar (kanca node'u collider'ı gibi) yaşar.
            Transform old = transform.Find("Model");
            if (old != null) Kill(old.gameObject);
            petals.Clear();

            model = new GameObject("Model").transform;
            model.SetParent(transform, false);

            var grid = S.petalMesh != null ? S.petalMesh : FlowerPetalMesh.Build();
            var quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

            // Halo: çiçeğin biraz arkasında, yaprakların altında kalan halka (yatay plane, normali +Y).
            haloRenderer = CreateRenderer("Halo", model, quad, S.haloMaterial, S.baseSortingOrder);
            haloRenderer.transform.localPosition = new Vector3(0f, -0.03f, 0f);
            haloRenderer.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Orta: yatay plane; derinlik testiyle kapalıyken yapraklar örter.
            centerRenderer = CreateRenderer("Center", model, quad, S.centerMaterial, S.baseSortingOrder + 1);
            centerRenderer.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            centerRenderer.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            int order = S.baseSortingOrder + 2;
            var rng = new System.Random(S.petalCount * 31 + S.layerCount);
            for (int layer = 0; layer < S.layerCount; layer++)
            {
                for (int i = 0; i < S.petalCount; i++)
                {
                    float az = PetalAzimuth(layer, i);
                    var go = new GameObject($"Petal L{layer}_{i}");
                    go.transform.SetParent(model, false);
                    // Yerel +X yaprağın uzandığı yöne baksın (XZ düzleminde az açısı).
                    go.transform.localRotation = Quaternion.Euler(0f, -az * Mathf.Rad2Deg, 0f);

                    var r = go.AddComponent<MeshRenderer>();
                    go.AddComponent<MeshFilter>().sharedMesh = grid;
                    // Gölge materyali aynı mesh'i ikinci kez çizer (son alt mesh tekrarlanır); kuyruğu yapraklardan sonradır.
                    r.sharedMaterials = S.petalShadowMaterial != null
                        ? new[] { S.petalMaterial, S.petalShadowMaterial }
                        : new[] { S.petalMaterial };
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    r.sortingLayerName = S.sortingLayerName;
                    r.sortingOrder = order;

                    petals.Add(new Petal { Pivot = go.transform, Renderer = r, Layer = layer, Index = i, Seed = (float)rng.NextDouble() });
                }
            }

            // İplik tacı: iki halka (dış, iç), yapraklardan sonra ve üstte çizilir. Mesh'ler EnsureCoronaMeshes'te atanır.
            coronaRenderers = null;
            builtCoronaStrips = 0;
            if (S.coronaMaterial != null)
            {
                coronaRenderers = new MeshRenderer[2];
                string[] names = { "CoronaOuter", "CoronaInner" };
                for (int r = 0; r < 2; r++)
                {
                    var go = new GameObject(names[r]);
                    go.transform.SetParent(model, false);
                    go.AddComponent<MeshFilter>();
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = S.coronaShadowMaterial != null
                        ? new[] { S.coronaMaterial, S.coronaShadowMaterial }
                        : new[] { S.coronaMaterial };
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    mr.sortingLayerName = S.sortingLayerName;
                    mr.sortingOrder = order + 1 + r;
                    coronaRenderers[r] = mr;
                }

                builtCoronaStrips = S.coronaStrips;
                EnsureCoronaMeshes();
            }

            Apply();
        }

        // Halka mesh'leri kaydedilen asset değil, çalışma zamanında üretilir (şerit sayısı ve dönüklüğe göre ortak önbellek);
        // böylece prefab'a gömülü mesh referansı bozulmaz.
        private static readonly Dictionary<(int, float), Mesh> CoronaMeshes = new Dictionary<(int, float), Mesh>();

        private static Mesh GetCoronaMesh(int strips, float phase)
        {
            var key = (strips, phase);
            if (!CoronaMeshes.TryGetValue(key, out var mesh) || mesh == null)
            {
                mesh = FlowerCoronaMesh.Build(strips, phase);
                mesh.hideFlags = HideFlags.HideAndDontSave;
                CoronaMeshes[key] = mesh;
            }

            return mesh;
        }

        private void EnsureCoronaMeshes()
        {
            if (S.coronaMaterial == null || coronaRenderers == null || coronaRenderers.Length != 2) return;
            var rings = new[] { S.coronaOuter, S.coronaInner };
            for (int r = 0; r < 2; r++)
            {
                if (coronaRenderers[r] == null) continue;
                var filter = coronaRenderers[r].GetComponent<MeshFilter>();
                if (filter != null) filter.sharedMesh = GetCoronaMesh(S.coronaStrips, rings[r].phase);
            }
        }

        private float PetalAzimuth(int layer, int index)
        {
            float step = 360f * Mathf.Deg2Rad / S.petalCount;
            return index * step + (layer % 2 == 1 ? step * 0.5f : 0f);
        }

        private MeshRenderer CreateRenderer(string objName, Transform parent, Mesh mesh, Material mat, int order)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingLayerName = S.sortingLayerName;
            r.sortingOrder = order;
            return r;
        }

        private void Apply()
        {
            if (!IsBuilt()) return;
            _block ??= new MaterialPropertyBlock();

            float over = Mathf.Max(0f, open - 1f);
            float under = Mathf.Max(0f, -open);
            float oc = Mathf.Clamp01(open);

            // Tüm çiçek: kendi ekseninde dönüş (açılırken çözülür, overshoot'ta ters yöne taşar), overshoot büyümesi,
            // anticipation büzülmesi ve uyarı titremesi.
            float twist = S.openTwist * (1f - open);
            model.localRotation = Quaternion.Euler(-S.viewTilt, 0f, 0f) * Quaternion.Euler(0f, twist + orientationDeg, 0f);
            model.localScale = Vector3.one * Mathf.Max(0.1f, (1f + over * S.overshootScale - under * 0.6f) * (1f + _thud.Value + S.windUpScale * _windUp));
            float tr = (_warn + S.warnBurstTremble * FlowerWarnMath.StartBurst(_warnAge, S.warnBurstTime)) * S.trembleAmplitude;
            model.localPosition = new Vector3(Mathf.Sin(_tremblePhase) * tr, Mathf.Cos(_tremblePhase * 1.31f) * tr, S.petalLength * S.depthBehind);

            // Rulo eğriliği sabit (yarıçap değişmez): kapalıyken sarılı kısım (1 - closedStraight) boyunca closedTurns tur atar.
            float closedTurnRate = S.closedTurns * Mathf.PI * 2f / Mathf.Max(0.1f, 1f - S.closedStraight);
            bool hasShape = S.petalMaterial != null && S.petalMaterial.HasProperty(ShapeId);
            bool hasRoundness = S.petalMaterial != null && S.petalMaterial.HasProperty(RoundnessId);
            float shape = hasShape ? S.petalMaterial.GetFloat(ShapeId) : 0f;
            float roundness = hasRoundness ? S.petalMaterial.GetFloat(RoundnessId) : 0f;
            foreach (var p in petals)
            {
                // Sürücü modunda yaprak kendi gecikmesiyle eski açılma değerini okur; editörde / sürücüsüz doğrudan open.
                float ocp = Application.isPlaying && _driven && p.Delay > 0f
                    ? Mathf.Clamp01(_delayLine.Sample(_clock - p.Delay))
                    : oc;
                float prog = FlowerBloomMath.PetalProgress(ocp, p.Layer, S.layerCount, p.Index, S.layerDelay, S.indexStagger);

                // Kapalıyken yaprak tabanları eksene toplanır (rulolar ortayı örter), açılırken çekirdeğin kenarına açılır.
                float baseRadius = S.coreRadius * Mathf.Lerp(S.closedBaseRadius, 0.9f, prog);
                float az = PetalAzimuth(p.Layer, p.Index);
                p.Pivot.localPosition = new Vector3(Mathf.Cos(az) * baseRadius, 0f, Mathf.Sin(az) * baseRadius);

                // Karaktere tepki (FlowerReactor): yaprağın tabanında menteşe gibi yana itme (yaw) ve aşağı bastırma (dip).
                // Tepki yoksa yaprak kurulu duruşunda kalır (eski çıktıyla birebir aynı).
                float reactYaw = 0f, reactDipDeg = 0f;
                var reaction = Reaction;
                if (reaction != null && p.Index < reaction.PetalYaw.Length)
                {
                    reactYaw = reaction.PetalYaw[p.Index];
                    reactDipDeg = reaction.PetalDip[p.Index] * Mathf.Rad2Deg;
                    p.Pivot.localRotation = Quaternion.Euler(0f, FlowerReactMath.PivotYawDegrees(az, reactYaw), 0f);
                }

                // Uyarıda yapraklar sırayla katlanır (sayaç): katlanan yaprağın ilerlemesi azalır.
                if (_warn > 0f) prog *= 1f - S.warnFoldDepth * FlowerWarnMath.Fold(_warn, p.Index, S.petalCount, S.warnFoldOverlap);

                // Uç yayı: sürücü modunda açılırken yaprağı yavaşça kovalar ve aşar, kapanırken (snap) yaprakla birebir gider.
                float tip = prog;
                if (Application.isPlaying && _driven)
                {
                    p.Tip ??= new UiSpring(S.tipStiffness, S.tipDamping) { Value = prog, Target = prog };
                    p.Tip.Target = prog;
                    if (_wantOpen) p.Tip.Step(_stepDt);
                    else { p.Tip.Value = prog; p.Tip.Velocity = 0f; }
                    tip = Mathf.Max(0f, p.Tip.Value);
                }

                float pitchDeg = Mathf.Lerp(S.closedPitch, S.openPitch + p.Layer * S.innerPitchBonus, prog) - over * S.overshootPitch
                                 + S.pitchFlutterDeg * (tip - prog) - reactDipDeg;
                float reach = Mathf.Lerp(S.closedStraight, 1f, prog);

                var cut = S.handCut ? FlowerCutMath.ForSeed(p.Seed) : FlowerCutMath.Cut.None;

                _block.Clear();
                _block.SetFloat(LengthId, S.petalLength * Mathf.Pow(S.layerLengthScale, p.Layer) * cut.Length);
                _block.SetFloat(WidthId, S.petalWidth * Mathf.Pow(S.layerWidthScale, p.Layer) * cut.Width);
                _block.SetFloat(TipSkewId, cut.TipSkew);
                // Yaprak şekli (damla) materyalden okunup bloğa yazılır: kesim gölgesi materyali aynı şekli buradan alır,
                // iki materyalin değeri birbirinden ayrılamaz.
                if (hasShape) _block.SetFloat(ShapeId, shape);
                if (hasRoundness) _block.SetFloat(RoundnessId, roundness);
                _block.SetFloat(PitchId, pitchDeg * Mathf.Deg2Rad);
                _block.SetFloat(ReachId, reach);
                _block.SetFloat(SoftId, S.reachSoftness);
                _block.SetFloat(TurnId, closedTurnRate);
                _block.SetFloat(BaseCurlId, S.openCurl * tip);
                _block.SetFloat(RollId, Mathf.LerpUnclamped(S.closedRoll, S.openRoll, tip));
                _block.SetFloat(OpenId, prog);
                _block.SetFloat(WarnId, _warn);
                _block.SetFloat(SeedId, p.Seed);
                p.Renderer.SetPropertyBlock(_block);
            }

            ApplyCorona();

            // Orta: disk shader'daki _CoreRadius (quad yarıçapının oranı) çiçek çekirdeğine oturacak şekilde ölçeklenir;
            // pop yayı ile 0 -> ~1,3 -> 1. Uyarıda hızlanan bir nabız (±%8).
            float fill = S.centerMaterial != null && S.centerMaterial.HasProperty(CoreRadiusId)
                ? Mathf.Max(0.05f, S.centerMaterial.GetFloat(CoreRadiusId))
                : 0.9f;
            float pulse = 1f + 0.08f * _warn * Mathf.Sin(_tremblePhase * 1.5f);
            // Kapalıyken küçük bir tomurcuk çekirdeği (budScale) görünür; açılınca sarıya dönüp pop yapar.
            float pop = _pop.Value;
            float popScale = pop <= 1f ? Mathf.Lerp(S.budScale, 1f, Mathf.Max(0f, pop)) : pop;
            popScale *= FlowerBloomMath.HintPulse(_hint, _hintCycles, S.hintPulse);
            float diameter = S.coreRadius * 2f / fill * popScale * pulse * S.towerScale;
            centerRenderer.transform.localScale = new Vector3(diameter, diameter, 1f);
            centerRenderer.transform.localPosition = new Vector3(0f, S.coronaMaterial != null ? S.towerHeight : 0.02f, 0f);

            _block.Clear();
            _block.SetFloat(WarnId, _warn);
            _block.SetFloat(RevealId, pop);
            _block.SetFloat(TowerAngleId, -orientationDeg);
            centerRenderer.SetPropertyBlock(_block);

            // Halka: açılışta yarıçap ease-out ile büyür, alfa söner.
            bool haloOn = _haloT >= 0f;
            haloRenderer.enabled = haloOn;
            if (haloOn)
            {
                float e = 1f - (1f - _haloT) * (1f - _haloT);
                haloRenderer.transform.localScale = new Vector3(S.haloRadius * 2f, S.haloRadius * 2f, 1f);
                _block.Clear();
                _block.SetFloat(RingId, Mathf.Lerp(0.18f, 0.95f, e));
                _block.SetFloat(AlphaId, (1f - _haloT) * 0.9f);
                haloRenderer.SetPropertyBlock(_block);
            }
        }

        // İplik tacı: açılma değerinden (ve uyarıdan) türeyen duruş (FlowerCoronaMath) her halkanın bloğuna yazılır;
        // bükme yaprakla aynı shader hesabı, yani eğrilik açıldıkça çözülür. Tamamen kapalıyken halkalar çizilmez.
        private void ApplyCorona()
        {
            if (S.coronaMaterial == null || coronaRenderers == null || coronaRenderers.Length != 2) return;

            var rings = new[] { S.coronaOuter, S.coronaInner };
            for (int r = 0; r < 2; r++)
            {
                var mr = coronaRenderers[r];
                var ring = rings[r];
                if (mr == null || ring == null) continue;

                // Tutunma yumruğu: şeritler tutan ele sarılır (Reaction yoksa grip 0 = eski duruş).
                var reaction = Reaction;
                var pose = FlowerCoronaMath.Evaluate(open, _warn, ring.openPitchDeg * Mathf.Deg2Rad,
                    ring.closedPitchDeg * Mathf.Deg2Rad, ring.openCurl, ring.closedCurl, S.coronaOpenStart,
                    reaction != null ? reaction.Grip01 : 0f, reaction != null ? reaction.Shape : FlowerCoronaMath.GripShape.Default);
                mr.enabled = pose.Visible;
                if (!pose.Visible) continue;

                _block.Clear();
                _block.SetFloat(LengthId, ring.length * pose.Length);
                _block.SetFloat(WidthId, ring.width);
                _block.SetFloat(PitchId, pose.Pitch);
                _block.SetFloat(BaseCurlId, pose.Curl);
                _block.SetFloat(RollId, 0.1f);
                _block.SetFloat(TurnId, 0f);
                _block.SetFloat(ReachId, 1f);
                _block.SetFloat(SoftId, S.reachSoftness);
                _block.SetFloat(BaseRadiusId, ring.baseRadius * pose.Radius);
                _block.SetFloat(BaseHeightId, ring.baseHeight * pose.Height);
                _block.SetFloat(WarnId, _warn);

                Color inner = ring.innerColor, gap = ring.gapColor;
                if (ring.warnTint)
                {
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.6f, _warn));
                    inner = Color.Lerp(inner, S.coronaWarnColor, k);
                    gap = Color.Lerp(gap, S.coronaWarnColor, k);
                }

                _block.SetColor(InnerColId, inner);
                _block.SetColor(GapColId, gap);
                _block.SetColor(TipColId, ring.warnTint ? inner : ring.tipColor);
                _block.SetFloat(Band1Id, ring.band1);
                _block.SetFloat(Band2Id, ring.band2);
                mr.SetPropertyBlock(_block);
            }
        }

        private static void Kill(GameObject go)
        {
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }
    }
}
