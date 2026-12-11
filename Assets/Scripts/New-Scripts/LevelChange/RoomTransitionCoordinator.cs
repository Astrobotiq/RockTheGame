using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using New_Scripts.Audio;
using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.LevelChange
{
    /// <summary>
    /// Gecis anindaki senkronizasyonu saglayan ve cift tetiklenmeleri (Double Trigger) bloke eden asenkron koordinator sinifidir.
    /// </summary>
    public class RoomTransitionCoordinator : MonoBehaviour
    {
        [SerializeField] private float transitionDuration = 0.5f;
        [SerializeField] float physicsCooldownDelay = 0.5f;
        [SerializeField] private RoomManager roomManager;

        [Header("Audio")]
        [SerializeField] private AudioCuePlayEventChannelSO sfxPlayChannel;
        [SerializeField] private AudioCueSO transitionSoundCue;

        [Header("Vibration")]
        [SerializeField] private TransitionVibrationSettingsSO vibrationSettings;

        private ICameraTransitionHandler cameraHandler;
        private CancellationTokenSource transitionCts;

        private bool isTransitioning = false;

        /// <summary>Geçiş sürüyor mu (RoomTracker ikinci geçiş başlatmasın).</summary>
        public bool IsTransitioning => isTransitioning;

        private void Awake()
        {
            cameraHandler = GetComponent<ICameraTransitionHandler>();
        }
        
        public void ExecuteTransition(
            IPlayerTransitionable player,
            Room targetRoom,
            Collider2D newBounds,
            Vector2 spawnPosition,
            TransitionDirection direction,
            float targetSize,
            bool overrideZoom)
        {
            if (isTransitioning) return;

            if (sfxPlayChannel != null && transitionSoundCue != null)
            {
                sfxPlayChannel.RaisePlayEvent(transitionSoundCue);
            }

            transitionCts?.Cancel();
            transitionCts?.Dispose();
            transitionCts = CancellationTokenSource.CreateLinkedTokenSource(
                this.GetCancellationTokenOnDestroy());

            TransitionRoutineAsync(
                player, targetRoom, newBounds, spawnPosition,
                direction, targetSize, overrideZoom,
                transitionCts.Token
            ).Forget();
        }

        private async UniTask TransitionRoutineAsync(
            IPlayerTransitionable player,
            Room targetRoom,
            Collider2D newBounds,
            Vector2 spawnPosition,
            TransitionDirection direction,
            float targetSize,
            bool overrideZoom,
            CancellationToken token)
        {
            isTransitioning = true;

            player.FreezeForTransition();
            cameraHandler.PrepareForTransition();

            if (vibrationSettings != null && HapticManager.Instance != null)
            {
                RumbleProfile transitionProfile = default;
                switch (direction)
                {
                    case TransitionDirection.Left:
                        transitionProfile = vibrationSettings.TransitionLeft;
                        break;
                    case TransitionDirection.Right:
                        transitionProfile = vibrationSettings.TransitionRight;
                        break;
                    case TransitionDirection.Up:
                        transitionProfile = vibrationSettings.TransitionUp;
                        break;
                    case TransitionDirection.Down:
                        transitionProfile = vibrationSettings.TransitionDown;
                        break;
                }

                if (transitionProfile.duration <= 0f)
                {
                    transitionProfile.duration = transitionDuration;
                }

                HapticManager.Instance.Vibrate(transitionProfile);
            }

            await cameraHandler.PanAndZoomCameraAsync(
                spawnPosition, targetSize, overrideZoom,
                newBounds, transitionDuration, token);

            cameraHandler.FinalizeTransition(newBounds, targetSize, overrideZoom);

            roomManager.TransitionToRoom(targetRoom);

            player.UnfreezeFromTransition(direction);

            await UniTask.Delay(
                TimeSpan.FromSeconds(physicsCooldownDelay),
                cancellationToken: token);

            isTransitioning = false;
        }

        private void OnDestroy()
        {
            if (transitionCts != null)
            {
                transitionCts.Cancel();
                transitionCts.Dispose();
            }
        }
    }
}