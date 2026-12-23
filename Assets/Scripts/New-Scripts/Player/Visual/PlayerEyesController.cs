using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    public enum EyeInsideShape
    {
        Normal,
        Heart,
        Key
    }

    [System.Serializable]
    public class SingleEyeSetup
    {
        [Tooltip("The parent GameObject container of this eye (used for offset flipping if not flipping parent).")]
        public Transform eyeContainer;
        
        [Tooltip("SpriteRenderer for the background shape of this eye.")]
        public SpriteRenderer eyeBgRenderer;
        
        [Tooltip("SpriteRenderer for the inside of this eye (pupil, heart, key).")]
        public SpriteRenderer pupilRenderer;
        
        [Tooltip("SpriteRenderer for the blinking foreground layer of this eye.")]
        public SpriteRenderer blinkRenderer;

        [HideInInspector] public Vector3 defaultContainerLocalPos;
        [HideInInspector] public Vector3 defaultPupilLocalPosition;
    }

    /// <summary>
    /// Karakterin kollarından ve gövdesinden bağımsız çalışan, göz kırpma, yönlü bakış
    /// ve toplanabilir eşyalara göre şekil değiştirme özelliklerini barındıran göz sistemi.
    /// </summary>
    public class PlayerEyesController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private SpriteRenderer mainSpriteRenderer;

        [Header("Eye Setups")]
        [SerializeField] private List<SingleEyeSetup> eyes = new List<SingleEyeSetup>();

        [Header("Flipping Settings")]
        [Tooltip("Eğer true ise, bu scriptin bağlı olduğu parent Transform (EyesSystem) pozisyon ve ölçek olarak flip edilir. (Önerilen)")]
        [SerializeField] private bool flipParentTransform = true;

        [Header("Blinking Settings")]
        [Tooltip("Gözün kapanması için sırayla oynatılacak 7 frame'li sprite dizisi.")]
        [SerializeField] private Sprite[] blinkFrames;
        [Tooltip("Kareler bittiğinde gözü ters sırada geri açsın mı? (Ping-Pong)")]
        [SerializeField] private bool pingPongBlink = true;
        [SerializeField] private float blinkFrameRate = 0.05f;
        [SerializeField] private float minBlinkDelay = 2.0f;
        [SerializeField] private float maxBlinkDelay = 6.0f;

        [Header("Inside Eye Settings (Look Direction)")]
        [Tooltip("Göz bebeğinin merkezden maksimum kayabileceği mesafe.")]
        [SerializeField] private float maxPupilOffset = 0.1f;
        [Tooltip("Karakterin hızının göz bebeği kaymasına olan etkisi.")]
        [SerializeField] private float velocitySensitivity = 0.01f;
        [Tooltip("Göz bebeğinin kayma yumuşaklığı.")]
        [SerializeField] private float pupilSmoothSpeed = 10f;

        [Header("Eye Inside Sprites (Collectible Shapes)")]
        [SerializeField] private Sprite normalPupilSprite;
        [SerializeField] private Sprite heartSprite;
        [SerializeField] private Sprite keySprite;
        [SerializeField] private float shapeDisplayDuration = 3.0f;

        [Header("Animation Sync")]
        [Tooltip("Animator altındaki, animasyon karelerine göre göz offsetini taşıyan boş GameObject.")]
        [SerializeField] private Transform animatedAnchor;

        [Tooltip("Animator altında, klibin bakışını (x, y) ve göz kapağını (z) oynattığı boş nokta.")]
        [SerializeField] private Transform poseAnchor;

        private PlayerAnimationController animationController;
        private bool posed;
        private PlayerGravityVisual gravityVisual;
        private EyeInsideShape currentShape = EyeInsideShape.Normal;
        private float shapeTimer = 0f;
        private Vector2 currentPupilOffset;
        private Vector3 defaultParentLocalPos;
        private Vector3 defaultAnchorLocalPos;
        
        private CancellationTokenSource blinkCts;

        // Multiplayer hayaleti gözleri kopyalarken okur; yalnız okunur, davranışı değiştirmez.
        public IReadOnlyList<SingleEyeSetup> Eyes => eyes;
        public Transform AnimatedAnchor => animatedAnchor;
        public Vector3 DefaultLocalPosition => defaultParentLocalPos;
        public Vector3 DefaultAnchorLocalPosition => defaultAnchorLocalPos;
        public float VelocitySensitivity => velocitySensitivity;
        public float MaxPupilOffset => maxPupilOffset;
        public float PupilSmoothSpeed => pupilSmoothSpeed;
        public bool FlipParentTransform => flipParentTransform;
        public Sprite NormalPupilSprite => normalPupilSprite;
        public IReadOnlyList<Sprite> BlinkFrames => blinkFrames;
        public bool PingPongBlink => pingPongBlink;
        public float BlinkFrameRate => blinkFrameRate;
        public float MinBlinkDelay => minBlinkDelay;
        public float MaxBlinkDelay => maxBlinkDelay;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponentInParent<PlayerController>() ?? FindFirstObjectByType<PlayerController>();
            }

            if (mainSpriteRenderer == null && playerController != null)
            {
                mainSpriteRenderer = playerController.GetComponentInChildren<SpriteRenderer>();
            }

            gravityVisual = GetComponentInParent<PlayerGravityVisual>();
            if (playerController != null)
                animationController = playerController.GetComponentInChildren<PlayerAnimationController>(true);

            // Gözlerin varsayılan pozisyonlarını önbelleğe al
            defaultParentLocalPos = transform.localPosition;

            if (animatedAnchor != null)
            {
                defaultAnchorLocalPos = animatedAnchor.localPosition;
            }

            foreach (var eye in eyes)
            {
                if (eye == null) continue;

                OutlineMaskFix.Apply(eye.eyeBgRenderer);
                OutlineMaskFix.Apply(eye.pupilRenderer);
                OutlineMaskFix.Apply(eye.blinkRenderer);

                if (eye.eyeContainer != null)
                {
                    eye.defaultContainerLocalPos = eye.eyeContainer.localPosition;
                }
                if (eye.pupilRenderer != null)
                {
                    eye.defaultPupilLocalPosition = eye.pupilRenderer.transform.localPosition;
                }
            }
        }

        private void OnEnable()
        {
            posed = false;
            StartBlinking();
        }

        private void OnDisable()
        {
            // Oynayan UniTask'ı durdur ve gözleri açık duruma sıfırla (Karakter öldüğünde kapalı kalmasını önler)
            StopBlinking();
        }

        // UniTask göz kırpma döngüsünü başlat
        private void StartBlinking()
        {
            if (blinkCts != null) return;
            blinkCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            StartRandomBlinkAsync(blinkCts.Token).Forget();
        }

        private void StopBlinking()
        {
            if (blinkCts != null)
            {
                blinkCts.Cancel();
                blinkCts.Dispose();
                blinkCts = null;
            }

            ResetBlinkState();
        }

        private void Start()
        {
            UpdatePupilSprites();
        }

        private void Update()
        {
            // Özel şekil sayacını güncelle
            if (currentShape != EyeInsideShape.Normal)
            {
                shapeTimer -= Time.deltaTime;
                if (shapeTimer <= 0f)
                {
                    SetEyeInsideShape(EyeInsideShape.Normal);
                }
            }

            UpdatePupilPositions();
        }

        private void LateUpdate()
        {
            HandleFlipping();
            ApplyPose();
            SetEyesHidden(gravityVisual != null && gravityVisual.IsFlipping);
        }

        // Klibin bakışı ve kapağı (BA7 bekleme, BA6 itme): Animator'dan sonra okunur. Bu sırada kendi kendine kırpma ve
        // hıza göre bakış susar; poz bitince gözler aynı karede normale döner. Ters yerçekiminde ve sola bakarken
        // aynalama göz kökünün ve görsel kökün dönüşünden gelir.
        private void ApplyPose()
        {
            Vector3 pose = poseAnchor != null ? poseAnchor.localPosition : Vector3.zero;
            bool now = pose != Vector3.zero
                       || (animationController != null && animationController.CurrentFidget != IdleFidget.None);
            if (now != posed)
            {
                posed = now;
                if (now) StopBlinking();
                else
                {
                    ResetBlinkState(); // kapak aynı karede açılır
                    StartBlinking();
                    currentPupilOffset = VelocityPupilOffset();
                    MovePupils(currentPupilOffset);
                }
            }
            if (!now) return;

            MovePupils(EyeFollowMath.PupilPose(pose, maxPupilOffset));
            int frame = blinkFrames == null ? 0 : EyeFollowMath.LidFrame(pose.z, blinkFrames.Length);
            foreach (var eye in eyes)
            {
                if (eye == null || eye.blinkRenderer == null) continue;
                eye.blinkRenderer.sprite = frame > 0 ? blinkFrames[frame] : null;
                eye.blinkRenderer.enabled = frame > 0;
            }
        }

        // Takla sprite'ı arkadan görünüm, yüz yok. forceRenderingOff: göz kırpmanın yönettiği enabled'a dokunmaz.
        private void SetEyesHidden(bool hidden)
        {
            foreach (var eye in eyes)
            {
                if (eye == null) continue;
                if (eye.eyeBgRenderer != null) eye.eyeBgRenderer.forceRenderingOff = hidden;
                if (eye.pupilRenderer != null) eye.pupilRenderer.forceRenderingOff = hidden;
                if (eye.blinkRenderer != null) eye.blinkRenderer.forceRenderingOff = hidden;
            }
        }

        /// <summary>
        /// Gözün içindeki şekli (Normal, Kalp, Anahtar) değiştirir.
        /// </summary>
        public void SetEyeInsideShape(EyeInsideShape shape)
        {
            currentShape = shape;
            UpdatePupilSprites();

            if (shape != EyeInsideShape.Normal)
            {
                shapeTimer = shapeDisplayDuration;
            }
        }

        private void UpdatePupilSprites()
        {
            Sprite spriteToUse = normalPupilSprite;
            switch (currentShape)
            {
                case EyeInsideShape.Normal:
                    spriteToUse = normalPupilSprite;
                    break;
                case EyeInsideShape.Heart:
                    spriteToUse = heartSprite;
                    break;
                case EyeInsideShape.Key:
                    spriteToUse = keySprite;
                    break;
            }

            foreach (var eye in eyes)
            {
                if (eye != null && eye.pupilRenderer != null)
                {
                    eye.pupilRenderer.sprite = spriteToUse;
                }
            }
        }

        private void UpdatePupilPositions()
        {
            if (playerController == null || posed) return;

            currentPupilOffset = Vector2.Lerp(currentPupilOffset, VelocityPupilOffset(), Time.deltaTime * pupilSmoothSpeed);
            MovePupils(currentPupilOffset);
        }

        private Vector2 VelocityPupilOffset()
        {
            if (playerController == null) return Vector2.zero;

            // Karakterin hareket hızına göre hedef kaymayı belirle
            Vector2 movementDir = playerController.Velocity;
            Vector2 targetOffset = Vector2.ClampMagnitude(movementDir * velocitySensitivity, maxPupilOffset);

            // Görsel kök yerçekimiyle döndüyse dünya yönünü köke göre yerel yöne çevir.
            if (gravityVisual != null)
            {
                targetOffset = Quaternion.Inverse(gravityVisual.transform.localRotation) * targetOffset;
            }

            // Eğer karakter flip edilmişse, eyesContainer scale.x = -1 olacağı için 
            // yerel offset yönünü tersine çevirmeliyiz ki dünya koordinatlarında doğru yöne baksınlar.
            bool isFlipped = mainSpriteRenderer != null && mainSpriteRenderer.flipX;
            if (isFlipped)
            {
                targetOffset.x *= -1f;
            }

            return targetOffset;
        }

        private void MovePupils(Vector2 offset)
        {
            foreach (var eye in eyes)
            {
                if (eye != null && eye.pupilRenderer != null)
                {
                    eye.pupilRenderer.transform.localPosition = eye.defaultPupilLocalPosition + (Vector3)offset;
                }
            }
        }

        private void HandleFlipping()
        {
            if (mainSpriteRenderer == null) return;

            bool isFlipped = mainSpriteRenderer.flipX;

            // Gövde klibinin oynattığı anchor: kafa yana ve dikey kayınca gözler de gider.
            Vector2 offset = animatedAnchor != null
                ? (Vector2)(animatedAnchor.localPosition - defaultAnchorLocalPos)
                : Vector2.zero;
            var scale = new Vector3(isFlipped ? -1f : 1f, 1f, 1f);

            if (flipParentTransform)
            {
                // Parent'ı (bu objeyi) flip et
                transform.localPosition = EyeFollowMath.LocalPosition(defaultParentLocalPos, offset, isFlipped);
                transform.localScale = scale;
            }
            else
            {
                // Alternatif: Alt gözleri ayrı ayrı flip et
                foreach (var eye in eyes)
                {
                    if (eye == null || eye.eyeContainer == null) continue;

                    eye.eyeContainer.localPosition =
                        EyeFollowMath.LocalPosition(eye.defaultContainerLocalPos, offset, isFlipped);
                    eye.eyeContainer.localScale = scale;
                }
            }
        }

        private async UniTaskVoid StartRandomBlinkAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    float delay = Random.Range(minBlinkDelay, maxBlinkDelay);
                    await UniTask.Delay(System.TimeSpan.FromSeconds(delay), cancellationToken: token);
                    await PlayBlinkAnimationAsync(token);
                }
            }
            catch (System.OperationCanceledException)
            {
                // Cancellation is expected on destroy/disable
            }
        }

        private async UniTask PlayBlinkAnimationAsync(CancellationToken token)
        {
            if (blinkFrames == null || blinkFrames.Length == 0) return;

            // Blink renderer'larını aktif et
            foreach (var eye in eyes)
            {
                if (eye != null && eye.blinkRenderer != null)
                {
                    eye.blinkRenderer.enabled = true;
                }
            }

            try
            {
                // Kapanma (İleri sarma)
                for (int i = 0; i < blinkFrames.Length; i++)
                {
                    token.ThrowIfCancellationRequested();
                    SetBlinkSprites(blinkFrames[i]);
                    await UniTask.Delay(System.TimeSpan.FromSeconds(blinkFrameRate), cancellationToken: token);
                }

                // Kısa bir bekleme (tamamen kapalıyken)
                token.ThrowIfCancellationRequested();
                await UniTask.Delay(System.TimeSpan.FromSeconds(blinkFrameRate), cancellationToken: token);

                // Açılma (Ping-Pong ise geriye sarma)
                if (pingPongBlink)
                {
                    for (int i = blinkFrames.Length - 2; i >= 0; i--)
                    {
                        token.ThrowIfCancellationRequested();
                        SetBlinkSprites(blinkFrames[i]);
                        await UniTask.Delay(System.TimeSpan.FromSeconds(blinkFrameRate), cancellationToken: token);
                    }
                }
            }
            catch (System.OperationCanceledException)
            {
                // Will be cleaned up by finally or caller
            }
            finally
            {
                ResetBlinkState();
            }
        }

        private void ResetBlinkState()
        {
            foreach (var eye in eyes)
            {
                if (eye != null && eye.blinkRenderer != null)
                {
                    eye.blinkRenderer.sprite = null;
                    eye.blinkRenderer.enabled = false;
                }
            }
        }

        private void SetBlinkSprites(Sprite sprite)
        {
            foreach (var eye in eyes)
            {
                if (eye != null && eye.blinkRenderer != null)
                {
                    eye.blinkRenderer.sprite = sprite;
                }
            }
        }
    }
}
