using System.Threading;
using Cysharp.Threading.Tasks;
using New_Scripts.LevelChange;
using New_Scripts.Player.States;
using Unity.Cinemachine;
using UnityEngine;

namespace New_Scripts.Player
{
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public class CameraController : MonoBehaviour, ICameraTransitionHandler
    {
        public static CameraController Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [Header("References")] [SerializeField]
        private CinemachineCamera virtualCamera;

        [SerializeField] private Rigidbody2D targetRigidbody;
        [SerializeField] private CinemachineConfiner2D confiner;
        [SerializeField] private Transform cameraFollowTarget;

        [Header("Zoom Settings")] [SerializeField]
        private float minOrthoSize = 8f;

        [SerializeField] private float zoomLerpSpeed = 3f;

        [Header("Camera Rig")]
        [SerializeField] private CameraFeelSO cameraFeel;

        private CameraRig rig;
        private Transform ropeNode;
        private float ropeLength;

        private CinemachineImpulseSource impulseSource;
        private float targetOrthoSize;
        private bool isTransitioning;

        private bool isZoomOverridden;
        private float currentOverrideSize;
        private float previousOrthoSize;

        private PlayerController playerController;

        private readonly System.Collections.Generic.List<ICameraOverrideProvider> activeOverrides = 
            new System.Collections.Generic.List<ICameraOverrideProvider>();

#if UNITY_EDITOR
        private Vector2 debugStartPos;
        private Vector2 debugEndPos;
        private Bounds debugNewBounds;
        private float debugTargetSize;
        private bool isDrawingTransitionGizmos;
#endif

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            impulseSource = GetComponent<CinemachineImpulseSource>();
            if (targetRigidbody != null)
            {
                playerController = targetRigidbody.GetComponent<PlayerController>();
            }

            if (cameraFeel == null)
            {
                Debug.LogError("CameraController: cameraFeel atanmamış, varsayılan kamera değerleriyle çalışılıyor.", this);
                cameraFeel = ScriptableObject.CreateInstance<CameraFeelSO>();
            }

            rig = new CameraRig(cameraFeel);
            if (cameraFollowTarget != null) rig.Snap(cameraFollowTarget.position);

            if (virtualCamera != null)
            {
                previousOrthoSize = virtualCamera.Lens.OrthographicSize;
                ConfigureForRig();
            }
        }

        /// <summary>
        /// Konumu yalnız rig yazar: composer yumuşatmasız ve ölü bölgesiz izler, confiner yumuşatmasız sınırlar.
        /// Çalışma anında bir kez uygulanır; prefab değerleri değişmez.
        /// </summary>
        private void ConfigureForRig()
        {
            var composer = virtualCamera.GetComponent<CinemachinePositionComposer>();
            if (composer != null)
            {
                LookaheadSettings lookahead = composer.Lookahead;
                lookahead.Enabled = false;
                ScreenComposerSettings composition = composer.Composition;
                composition.DeadZone.Enabled = false;
                composition.HardLimits.Enabled = false;

                composer.Damping = Vector3.zero;
                composer.Lookahead = lookahead;
                composer.Composition = composition;
            }

            if (confiner != null)
            {
                confiner.Damping = 0f;
                confiner.SlowingDistance = 0f;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void RegisterOverride(ICameraOverrideProvider provider)
        {
            if (provider != null && !activeOverrides.Contains(provider))
            {
                activeOverrides.Add(provider);
            }
        }

        public void UnregisterOverride(ICameraOverrideProvider provider)
        {
            if (provider != null)
            {
                activeOverrides.Remove(provider);
            }
        }

        private ICameraOverrideProvider GetHighestPriorityOverride(bool skipFrameAreas = false)
        {
            ICameraOverrideProvider highest = null;
            for (int i = 0; i < activeOverrides.Count; i++)
            {
                var provider = activeOverrides[i];
                if (provider != null && provider.IsActive)
                {
                    if (skipFrameAreas && provider.Settings != null && provider.Settings.focusType == CameraFocusType.FrameArea)
                    {
                        continue;
                    }

                    if (highest == null || provider.Priority > highest.Priority)
                    {
                        highest = provider;
                    }
                }
            }
            return highest;
        }

        private void OnEnable()
        {
            Player.PlayerController.OnHighImpact += TriggerShake;
        }

        private void OnDisable()
        {
            Player.PlayerController.OnHighImpact -= TriggerShake;
        }

        private void LateUpdate()
        {
            if (isTransitioning) return;

            EvaluateZones();
            UpdateFrameCamera();

            if (virtualCamera != null) UpdateRig();
        }

        // --- Takip (CameraRig) ---
        // Kutu odada sınırı rig uygular ve confiner kapalıdır; diğer şekillerde confiner açık kalır.

        private void UpdateRig()
        {
            CameraOverrideSettings settings = GetHighestPriorityOverride(true)?.Settings;
            CameraFocusType focus = settings != null ? settings.focusType : CameraFocusType.Player;
            Vector2 playerPos = targetRigidbody.transform.position;
            float ortho = NormalOrthoSize(settings);

            var input = new CameraRigInput
            {
                FollowPoint = playerPos,
                Calm = GameplaySettingsSO.Instance.CalmCamera,
                Aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f
            };

            if (focus == CameraFocusType.StaticPosition)
            {
                input.FollowPoint = settings.staticFocusPosition;
                input.ExactFocus = true;
            }
            else if (focus == CameraFocusType.TargetTransform && settings.targetFocusTransform != null)
            {
                input.FollowPoint = settings.targetFocusTransform.position;
                input.ExactFocus = true;
            }
            else if (focus == CameraFocusType.Player && playerController != null && playerController.SpiralCameraAnchor.HasValue)
            {
                ComputeSpiralFraming(playerPos, ortho, out input.FollowPoint, out ortho);
                input.ExactFocus = true;
            }
            else
            {
                FillPlayerInput(ref input);
                if (focus == CameraFocusType.PlayerAndTransform && settings.targetFocusTransform != null)
                {
                    input.PullPoint = settings.targetFocusTransform.position;
                    input.PullWeight = settings.focusWeight;
                }
            }

            // Önce zoom: oda sınırı bu karedeki ortho ile hesaplanır.
            ApplyZoom(ortho);
            input.OrthoSize = virtualCamera.Lens.OrthographicSize;

            // Kutu odada sınırı rig uygular (dar eksen tek başına ortalanır); diğer şekillerde confiner.
            Collider2D shape = confiner != null ? confiner.BoundingShape2D : null;
            if (shape != null)
            {
                Bounds b = shape.bounds;
                bool box = shape is BoxCollider2D && b.size.x > 0f;
                if (box) input.RoomBounds = Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y);
                confiner.enabled = !box;
            }

            rig.Step(input, Time.deltaTime);
            cameraFollowTarget.position = new Vector3(rig.Position.x, rig.Position.y, cameraFollowTarget.position.z);
        }

        private void FillPlayerInput(ref CameraRigInput input)
        {
            if (playerController == null) return;

            input.Velocity = playerController.Velocity;
            input.GravitySign = playerController.GravitySign;
            input.Burst = playerController.CurrentState is DashState
                          || playerController.CurrentState is SlingshotState { IsLaunching: false };
            input.MaxRun = playerController.Stats.MaxRun;
            input.NodeA = playerController.LeftAnchor;
            input.NodeB = playerController.RightAnchor;
            input.SlingTarget = playerController.SlingCameraTarget;
            input.SlingDirection = playerController.SlingCameraDirection ?? Vector2.zero;

            // İp boyu tutunma anında alınır: her kare ölçmek gevşek ipte odağı oyuncuyla oynatırdı.
            Vector2? anchor = input.NodeA ?? input.NodeB;
            if (!anchor.HasValue)
            {
                ropeNode = null;
                ropeLength = 0f;
                return;
            }

            ActiveArm arm = input.NodeA.HasValue ? ActiveArm.Left : ActiveArm.Right;
            Transform node = arm == ActiveArm.Left ? playerController.LeftAnchorNode : playerController.RightAnchorNode;
            if (node != ropeNode || ropeLength <= 0f)
            {
                ropeNode = node;
                ropeLength = playerController.ArmRopeLength(arm) ?? Vector2.Distance(input.FollowPoint, anchor.Value);
            }

            input.RopeLength = ropeLength;
        }

        private void ApplyZoom(float target)
        {
            float newSize = Mathf.Lerp(virtualCamera.Lens.OrthographicSize, target, Time.deltaTime * zoomLerpSpeed);
            virtualCamera.Lens.OrthographicSize = newSize;

            if (confiner != null && Mathf.Abs(newSize - previousOrthoSize) > 0.001f)
            {
                confiner.InvalidateLensCache();
            }
            previousOrthoSize = newSize;
        }

        /// <summary>Kayıtlı konum-bazlı bölgelere oyuncunun merkezini sorar; aktiflik buradan gelir.</summary>
        private void EvaluateZones()
        {
            // transform.position: ışınlama (transform ataması) rigidbody.position'a bir fizik adımı sonra yansır.
            Vector2 playerPos = targetRigidbody.transform.position;
            for (int i = 0; i < activeOverrides.Count; i++)
            {
                if (activeOverrides[i] is IPositionCameraOverride zone)
                {
                    zone.UpdateActive(playerPos);
                }
            }
        }

        // --- Çerçeve kameraları (FrameArea) ---
        // Çerçeve, oyuncu kamerasından ayrı, sabit bir CinemachineCamera'dır (composer ve confiner yok).
        // Bölge aktifken önceliği yükselir; geçişi (konum + ortho boyu) Cinemachine Brain'in blend'i yapar.
        // Confiner/composer'a dokunulmaz: confiner uzantısı composer'dan sonra kamerayı çeker, açıp kapamak sıçratır.
        private const int FrameCameraCount = 2; // iki çerçeve bölgesi arası geçiş de blend'lensin diye dönüşümlü
        private const int FrameActivePriority = 10;
        private const int FrameInactivePriority = -1;

        private CinemachineCamera[] frameCameras;
        private int activeFrameCamera = -1;
        private ICameraOverrideProvider activeFrameProvider;
        private float lastBlendTime = 0.35f;
        private CinemachineBrain brain;
        private bool frameSnapPending;

        private void EnsureFrameCameras()
        {
            if (frameCameras != null || virtualCamera == null) return;

            frameCameras = new CinemachineCamera[FrameCameraCount];
            CinemachineImpulseListener listenerSource = virtualCamera.GetComponent<CinemachineImpulseListener>();
            for (int i = 0; i < FrameCameraCount; i++)
            {
                var go = new GameObject("FrameCamera_" + i);
                go.transform.SetParent(transform, false);
                var cam = go.AddComponent<CinemachineCamera>();
                cam.Lens = virtualCamera.Lens;
                cam.Priority = FrameInactivePriority;

                // Çerçevedeyken de kamera sarsıntısı (hit impulse) çalışsın.
                if (listenerSource != null)
                {
                    var listener = go.AddComponent<CinemachineImpulseListener>();
                    JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(listenerSource), listener);
                }

                frameCameras[i] = cam;
            }
        }

        /// <summary>Blend süresini Brain'e verir; Brain bunu bir sonraki öncelik değişiminde kullanır. 0 = kesme.</summary>
        private void SetBlend(float time)
        {
            if (brain == null)
            {
                brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
                if (brain == null) brain = FindFirstObjectByType<CinemachineBrain>();
                if (brain == null) return;
            }

            brain.DefaultBlend = time <= 0f
                ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f)
                : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, time);
        }

        private void PlaceFrameCamera(CinemachineCamera cam, ICameraOverrideProvider provider)
        {
            (Vector2 center, float size) fit = ComputeFrameFit(provider);
            cam.transform.position = new Vector3(fit.center.x, fit.center.y, virtualCamera.transform.position.z);
            LensSettings lens = virtualCamera.Lens;
            lens.OrthographicSize = fit.size;
            cam.Lens = lens;
        }

        /// <summary>En yüksek öncelikli override bir çerçeveyse çerçeve kamerasını etkinleştirir, değilse bırakır.</summary>
        private void UpdateFrameCamera()
        {
            ICameraOverrideProvider highest = GetHighestPriorityOverride();
            CameraOverrideSettings s = highest?.Settings;
            bool wantFrame = s != null && s.focusType == CameraFocusType.FrameArea;

            // Oda geçişi/ışınlama sonrası ilk karede blend'siz oturur.
            bool instant = frameSnapPending;
            frameSnapPending = false;

            if (wantFrame)
            {
                EnsureFrameCameras();
                if (frameCameras == null) return;

                if (!ReferenceEquals(highest, activeFrameProvider))
                {
                    int next = activeFrameCamera < 0 ? 0 : (activeFrameCamera + 1) % FrameCameraCount;
                    PlaceFrameCamera(frameCameras[next], highest);
                    SetBlend(instant ? 0f : s.blendTime);
                    for (int i = 0; i < FrameCameraCount; i++)
                    {
                        frameCameras[i].Priority = i == next ? FrameActivePriority : FrameInactivePriority;
                    }

                    activeFrameCamera = next;
                    activeFrameProvider = highest;
                    lastBlendTime = s.blendTime;
                }
                else
                {
                    // Çerçeve ya da en-boy oranı canlı değişebilir; hep güncel tut.
                    PlaceFrameCamera(frameCameras[activeFrameCamera], highest);
                }
            }
            else if (activeFrameProvider != null)
            {
                DeactivateFrameCamera(false);
            }
        }

        /// <summary>Oda geçişi başlıyor: çerçeve kamerası kesilerek bırakılır; pan şu an ekranda görünen boyla başlasın.</summary>
        private void ReleaseFrameCameraForTransition()
        {
            if (activeFrameProvider == null) return;

            if (virtualCamera != null && Camera.main != null)
            {
                virtualCamera.Lens.OrthographicSize = Camera.main.orthographicSize;
            }

            DeactivateFrameCamera(true);
        }

        private void DeactivateFrameCamera(bool instant)
        {
            if (frameCameras == null || activeFrameProvider == null) return;

            SetBlend(instant ? 0f : lastBlendTime);
            for (int i = 0; i < FrameCameraCount; i++)
            {
                frameCameras[i].Priority = FrameInactivePriority;
            }

            activeFrameCamera = -1;
            activeFrameProvider = null;
        }

        /// <summary>Çerçeveli sağlayıcının dünya merkezi ve ortho boyu (elle zoom açıksa o boy).</summary>
        private (Vector2 center, float size) ComputeFrameFit(ICameraOverrideProvider provider)
        {
            CameraOverrideSettings s = provider.Settings;
            float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
            Rect worldFrame = CameraFraming.ToWorldRect(provider.FrameSpace, s.frame);
            (Vector2 center, float size) fit = CameraFraming.Fit(worldFrame, aspect, s.framePadding);
            if (s.overrideZoom) fit.size = s.cameraSize;
            return fit;
        }

        /// <summary>Oda override'larını temizler; bölgeler (konum-bazlı) kayıtlı kalır.</summary>
        private void ClearRoomOverrides()
        {
            for (int i = activeOverrides.Count - 1; i >= 0; i--)
            {
                if (!(activeOverrides[i] is IPositionCameraOverride))
                {
                    activeOverrides.RemoveAt(i);
                }
            }
        }


        [Header("Spiral Camera")]
        [Tooltip("Spiral dönüş dairesi ekranın kısa kenarının en fazla bu oranını kaplar (docs/spiral-kamera-plani.md).")]
        [SerializeField, Range(0.3f, 1f)] private float spiralScreenFill = 0.7f;
        [Tooltip("Spiralde zoom en az taban ortho × bu kadar açılır.")]
        [SerializeField] private float spiralMinZoomFactor = 1.1f;
        [Tooltip("Dönüş dairesinin çevresine eklenen pay (birim).")]
        [SerializeField] private float spiralFrameMargin = 1.5f;

        /// <summary>
        /// Spiral dönüş dairesi için odak ve ortho boyu (SpiralCameraMath): en az %10 açılır, daire sığsın diye
        /// gerekirse daha fazla; oda sınırını (confiner şekli) aşmaz, tabanın altına inmez.
        /// </summary>
        private void ComputeSpiralFraming(Vector2 playerPos, float baseOrtho, out Vector2 focus, out float ortho)
        {
            Vector2 anchor = playerController.SpiralCameraAnchor.Value;
            float radius = playerController.SpiralCameraRadius;
            float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
            Collider2D bounds = confiner != null ? confiner.BoundingShape2D : null;

            float fit = SpiralCameraMath.FitCircleOrtho(radius, aspect, spiralScreenFill, spiralFrameMargin);
            Rect boundsRect = Rect.zero;
            if (bounds != null)
            {
                Bounds b = bounds.bounds;
                boundsRect = Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y);
            }
            float maxOrtho = bounds != null ? SpiralCameraMath.MaxOrthoInBounds(boundsRect, aspect) : float.MaxValue;
            ortho = SpiralCameraMath.TargetOrtho(baseOrtho, spiralMinZoomFactor, fit, maxOrtho);
            focus = SpiralCameraMath.Focus(anchor, playerPos, radius, ortho, aspect, spiralFrameMargin);

            // Kutu odada eksen hizalı sınır kesin; dikdörtgen olmayan odada (L gibi) köşeler collider dışına
            // taşıyorsa küçült. Köşeler, sınırdaki noktalar "dışarıda" sayılmasın diye merkeze doğru biraz içeriden denenir.
            if (bounds != null && !(bounds is BoxCollider2D) && ortho > baseOrtho)
            {
                Vector2 center = bounds.ClosestPoint(focus);
                ortho = SpiralCameraMath.ShrinkToFit(center, ortho, baseOrtho, aspect,
                    p => bounds.OverlapPoint(Vector2.MoveTowards(p, center, 0.05f)), 6);
            }
        }

        private float NormalOrthoSize(CameraOverrideSettings settings)
        {
            if (settings != null && settings.overrideZoom) return settings.cameraSize;
            return isZoomOverridden ? currentOverrideSize : minOrthoSize;
        }

        private void TriggerShake(Vector3 velocity)
        {
            // Oyuncunun sarsıntı ayarı tek yerde uygulanır; 0'da impulse hiç üretilmez.
            float strength = GameplaySettingsSO.Instance.CameraShake;
            if (strength <= 0f) return;
            impulseSource.GenerateImpulseWithVelocity(velocity * strength);
        }

        /// <summary>Dışarıdan kısa kamera sarsıntısı (ölüm efekti). Yön ve şiddet velocity ile verilir.</summary>
        public void ShakeImpulse(Vector3 velocity)
        {
            TriggerShake(velocity);
        }

        private Vector2 transitionStartCameraPosition;

        public void PrepareForTransition()
        {
            isTransitioning = true;
            ClearRoomOverrides();
            ReleaseFrameCameraForTransition();
            isZoomOverridden = false;

            if (Camera.main != null)
            {
                transitionStartCameraPosition = (Vector2)Camera.main.transform.position;
            }
            else
            {
                transitionStartCameraPosition = (Vector2)virtualCamera.transform.position;
            }

            if (confiner != null) confiner.enabled = false;
        }

        [Header("Transition Settings")] [SerializeField]
        private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        public async UniTask PanAndZoomCameraAsync(Vector2 targetPosition, float targetSize, bool isOverridden,
            Collider2D newBounds, float duration, CancellationToken token)
        {
            Vector2 startPosition = transitionStartCameraPosition;
            cameraFollowTarget.position = startPosition;
            virtualCamera.PreviousStateIsValid = false;
            float startSize = virtualCamera.Lens.OrthographicSize;

            float actualTargetSize = isOverridden ? targetSize : minOrthoSize;
            Vector2 clampedTargetPosition = CalculateConfinedPosition(targetPosition, newBounds, actualTargetSize);

#if UNITY_EDITOR
            // Gizmo verilerini kaydet
            debugStartPos = startPosition;
            debugEndPos = clampedTargetPosition;
            debugNewBounds = newBounds.bounds;
            debugTargetSize = actualTargetSize;
            isDrawingTransitionGizmos = true;
#endif

            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float linearT = elapsedTime / duration;
                float t = transitionCurve.Evaluate(linearT);

                cameraFollowTarget.position = Vector2.Lerp(startPosition, clampedTargetPosition, t);
                virtualCamera.Lens.OrthographicSize = Mathf.Lerp(startSize, actualTargetSize, t);
                // Eğri zaten yumuşak; Composer'ın damping/lookahead'i üstüne binerse kamera hedefi aşar
                // ve FinalizeTransition'da tek karede geri zıplar (titreme). Her kare kamerayı hedefe kilitle.
                virtualCamera.PreviousStateIsValid = false;

                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }

            cameraFollowTarget.position = clampedTargetPosition;
            virtualCamera.Lens.OrthographicSize = actualTargetSize;
            virtualCamera.PreviousStateIsValid = false;

            await UniTask.WaitForEndOfFrame(this, token);
        }

        private Vector2 CalculateConfinedPosition(Vector2 rawPosition, Collider2D bounds, float targetSize)
        {
            Bounds b = bounds.bounds;
            float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;

            float halfHeight = targetSize;
            float halfWidth = targetSize * aspect;

            float minX = b.min.x + halfWidth;
            float maxX = b.max.x - halfWidth;
            float minY = b.min.y + halfHeight;
            float maxY = b.max.y - halfHeight;

            if (maxX < minX) minX = maxX = b.center.x;
            if (maxY < minY) minY = maxY = b.center.y;

            return new Vector2(Mathf.Clamp(rawPosition.x, minX, maxX), Mathf.Clamp(rawPosition.y, minY, maxY));
        }

        public void FinalizeTransition(Collider2D newBounds, float targetSize, bool isOverridden)
        {
            confiner.BoundingShape2D = newBounds;
            confiner.InvalidateBoundingShapeCache();

            if (confiner != null)
                confiner.enabled = true;

            isZoomOverridden = isOverridden;
            currentOverrideSize = targetSize;

            // Takip hedefi pan'in bittiği yerde kalır; oyuncuya LateUpdate'te yumuşakça kayar.
            // Oyuncuya ışınlamak, pan kapı merkezine gittiği için son karede sıçrama yapıyordu.
            virtualCamera.PreviousStateIsValid = false;
            rig?.Snap(cameraFollowTarget.position);

            isTransitioning = false;

#if UNITY_EDITOR
            isDrawingTransitionGizmos = false;
#endif
        }

        public void SnapToRoomBounds(Collider2D newBounds, Vector2 targetPosition, float targetSize, bool isOverridden)
        {
            // Işınlama (ceza, kayıtlı yarışa devam): eski odanın kamera override'ı yeni odaya taşınmasın.
            // Normal geçiş aynısını PrepareForTransition'da yapar; yeni odanınki SetAsCurrent'te yeniden kaydolur.
            ClearRoomOverrides();
            DeactivateFrameCamera(true);
            frameSnapPending = true; // bölgeler bir sonraki LateUpdate'te değerlendirilir (oda henüz uyuyor olabilir)

            confiner.BoundingShape2D = newBounds;
            confiner.InvalidateBoundingShapeCache();
            confiner.enabled = true;

            isZoomOverridden = isOverridden;
            currentOverrideSize = isOverridden ? targetSize : minOrthoSize;
            virtualCamera.Lens.OrthographicSize = currentOverrideSize;

            Vector2 confinedPos = CalculateConfinedPosition(targetPosition, newBounds, currentOverrideSize);

            cameraFollowTarget.position = confinedPos;
            rig?.Snap(confinedPos);
            virtualCamera.transform.position =
                new Vector3(confinedPos.x, confinedPos.y, virtualCamera.transform.position.z);

            virtualCamera.PreviousStateIsValid = false;

            isTransitioning = false;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Rock The Game/Kamera: sarsıntı 0 - 50 - 100")]
        private static void CycleShakeMenu()
        {
            var settings = GameplaySettingsSO.Instance;
            float shake = settings.CameraShake;
            settings.CameraShake = shake < 0.25f ? 0.5f : shake < 0.75f ? 1f : 0f;
            Debug.Log($"Kamera sarsıntısı: %{settings.CameraShake * 100f:0}");
        }

        [UnityEditor.MenuItem("Rock The Game/Kamera: sakin kamera aç - kapat")]
        private static void ToggleCalmMenu()
        {
            var settings = GameplaySettingsSO.Instance;
            settings.CalmCamera = !settings.CalmCamera;
            Debug.Log("Sakin kamera: " + (settings.CalmCamera ? "AÇIK" : "KAPALI"));
        }

        private void OnDrawGizmos()
        {
            if (!isDrawingTransitionGizmos) return;

            // 1. Yeni odanın sınırlarını Sarı çiz
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(debugNewBounds.center, debugNewBounds.size);

            // 2. Başlangıç (Yeşil) ve Bitiş (Kırmızı) noktalarını çiz ve aralarını birleştir
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(debugStartPos, 0.5f);

            Gizmos.color = Color.red;
            Gizmos.DrawSphere(debugEndPos, 0.5f);

            Gizmos.color = Color.white;
            Gizmos.DrawLine(debugStartPos, debugEndPos);

            // 3. Kameranın varacağı noktadaki (ClampedTargetPosition) tahmini kamera görüş alanını (Cyan) çiz
            float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
            Vector2 cameraViewSize = new Vector2(debugTargetSize * aspect * 2, debugTargetSize * 2);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(debugEndPos, cameraViewSize);
        }
#endif
    }
}