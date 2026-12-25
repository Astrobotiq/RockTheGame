using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;

namespace New_Scripts.Door
{
    public class DoorJuicyVisual : MonoBehaviour
    {
        [FormerlySerializedAs("doorContext")]
        [Header("Dependency")] 
        [SerializeField]
        private RoomDoor roomDoorContext;

        [Header("Visual Settings")] [SerializeField]
        private Transform graphicTarget;

        [Header("Open Animation Settings")]
        [SerializeField] private float openTargetX = 0f;
        [SerializeField] private float openTargetY = 3.5f;

        [SerializeField] private float openDuration = 0.4f;

        [Header("Close Animation Settings")] [SerializeField]
        private float closeDuration = 0.25f;

        private Vector3 _initialLocalPosition;
        private Sequence _activeSequence;

        /// <summary>Kapanma hareketi yerine oturdu. Sessiz değişimde yayınlanmaz.</summary>
        public event Action OnImpact;

        public Transform GraphicTarget => graphicTarget != null ? graphicTarget : transform;

        /// <summary>Kapanınca yere çarpan uç: ortası ve kapının açılma yönü (dünya uzayı).</summary>
        public void ImpactEdge(out Vector2 point, out Vector2 up)
        {
            Transform target = GraphicTarget;
            var offset = new Vector3(openTargetX, openTargetY, 0f);
            if (target.parent != null) offset = target.parent.TransformVector(offset);
            up = offset.sqrMagnitude > 1e-6f ? ((Vector2)offset).normalized : Vector2.up;
            Vector3 size = target.lossyScale;
            float half = 0.5f * (Mathf.Abs(Vector2.Dot(up, target.right) * size.x)
                                 + Mathf.Abs(Vector2.Dot(up, target.up) * size.y));
            point = (Vector2)target.position - up * half;
        }

        private void Awake()
        {
            if (graphicTarget == null) graphicTarget = transform;
            _initialLocalPosition = graphicTarget.localPosition;
        }

        private void OnEnable()
        {
            if (roomDoorContext != null)
            {
                roomDoorContext.OnOpened += PlayOpenAnimation;
                roomDoorContext.OnClosed += PlayCloseAnimation;
                
                SnapToCurrentState();
            }
        }

        private void OnDisable()
        {
            _activeSequence?.Kill(); // sahne silinirken süren hareket yok olan kapıyı oynatmasın
            if (roomDoorContext != null)
            {
                roomDoorContext.OnOpened -= PlayOpenAnimation;
                roomDoorContext.OnClosed -= PlayCloseAnimation;
            }
        }

        private void SnapToCurrentState()
        {
            if (roomDoorContext != null && graphicTarget != null)
            {
                if (roomDoorContext.IsOpen)
                {
                    graphicTarget.localPosition = new Vector3(_initialLocalPosition.x + openTargetX, _initialLocalPosition.y + openTargetY, _initialLocalPosition.z);
                }
                else
                {
                    graphicTarget.localPosition = _initialLocalPosition;
                }
            }
        }

        // Ölçek tween'i yok: collider graphicTarget'ta, ölçek onu da büyütürdü. Çarpma hissini teller verir.
        private void PlayOpenAnimation()
        {
            _activeSequence?.Kill();
            _activeSequence = DOTween.Sequence();

            Vector3 targetPosition = new Vector3(_initialLocalPosition.x + openTargetX, _initialLocalPosition.y + openTargetY, _initialLocalPosition.z);
            // Baştaki bekleme, kopan telin okunması için.
            _activeSequence.AppendInterval(openDuration * 0.2f);
            _activeSequence.Append(graphicTarget
                .DOLocalMove(targetPosition, openDuration * 0.8f).SetEase(Ease.OutBack));
        }

        private void PlayCloseAnimation()
        {
            _activeSequence?.Kill();
            _activeSequence = DOTween.Sequence();

            bool silent = roomDoorContext != null && roomDoorContext.IsSilentChange;

            _activeSequence.Append(graphicTarget.DOLocalMove(_initialLocalPosition, closeDuration)
                .SetEase(Ease.InCubic));

            if (!silent) _activeSequence.AppendCallback(() => OnImpact?.Invoke());
        }

        private void OnDrawGizmosSelected()
        {
            if (graphicTarget == null) return;

            Transform parent = graphicTarget.parent != null ? graphicTarget.parent : transform;
            Vector3 localPos = Application.isPlaying ? _initialLocalPosition : graphicTarget.localPosition;
            Vector3 openLocalPos = new Vector3(localPos.x + openTargetX, localPos.y + openTargetY, localPos.z);
            Vector3 openWorldPos = parent.TransformPoint(openLocalPos);
            Vector3 currentWorldPos = parent.TransformPoint(localPos);

            // Draw a line from start to end position
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(currentWorldPos, openWorldPos);

            // Square'in sprite'ı kapalı (görünüm DoorStringsVisual'da): boy ölçekten okunur.
            Vector3 size = graphicTarget.lossyScale;
            Gizmos.color = new Color(0f, 1f, 1f, 0.5f);
            Gizmos.DrawWireCube(openWorldPos, new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), 0f));
        }
    }
}