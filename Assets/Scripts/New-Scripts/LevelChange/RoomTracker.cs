using New_Scripts.Death;
using New_Scripts.Player;
using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.LevelChange
{
    /// <summary>
    /// Oyuncunun noktasını her FixedUpdate'te sorar; güncel odanın dışına çıkıp başka bir odanın sınırına
    /// girdiyse mevcut geçiş sekansını başlatır. Kapı tetikleyicilerinin yerini alır (docs/oda-gecis-plani.md).
    /// RoomManager ile aynı objede yaşar; RoomManager yoksa kendisi ekler.
    /// </summary>
    public class RoomTracker : MonoBehaviour
    {
        private RoomManager _manager;
        private RoomTransitionCoordinator _coordinator;
        private PlayerController _player;

        private void Awake()
        {
            _manager = GetComponent<RoomManager>();
        }

        private void FixedUpdate()
        {
            Evaluate();
        }

        /// <summary>Tek karar adımı (testler elle de çağırır).</summary>
        public void Evaluate()
        {
            if (_manager == null) _manager = GetComponent<RoomManager>();
            if (_coordinator == null) _coordinator = FindFirstObjectByType<RoomTransitionCoordinator>(FindObjectsInactive.Include);
            if (_player == null) _player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (_manager == null || _coordinator == null || _player == null) return;

            Room current = _manager.CurrentRoom;
            if (current == null) return;

            // Geçiş sürerken, oyuncu donukken ya da respawn/hitstop'tayken karar verme.
            if (_coordinator.IsTransitioning) return;
            if (!_player.gameObject.activeInHierarchy || _player.IsPaused) return;
            if (_player.CurrentState is PlayerTransitionState) return;

            // collider.bounds ışınlamadan sonra bir fizik senkronuna kadar eski konumu verir; transform her zaman günceldir.
            Vector2 p = _player.transform.TransformPoint(_player.PlayerCollider.offset);
            if (!_manager.TryGetShape(current.RoomId, out RoomShape currentShape)) return;
            if (RoomGraph.Contains(currentShape, p)) return; // sınırın içinde: işaret/aday aranmaz

            RoomExitMarker marker = current.FindExitMarker(p);
            int targetId = RoomGraph.PickTarget(current.RoomId, p, _manager.Shapes,
                marker != null ? marker.Mode : (ExitMarkerMode?)null,
                marker != null && marker.TargetRoom != null ? marker.TargetRoom.RoomId : -1);
            if (targetId < 0) return;

            Room target = _manager.GetRoom(targetId);
            if (target == null) return;

            TransitionDirection direction = RoomGraph.ExitDirection(currentShape, p, _player.Velocity);
            _coordinator.ExecuteTransition(
                _player, target, target.RoomBounds, p, direction,
                target.OverrideCameraSize, target.OverrideDynamicZoom);

            Checkpoint checkpoint = marker != null && marker.CheckpointOverride != null
                ? marker.CheckpointOverride
                : target.FindNearestCheckpoint(p);
            if (checkpoint != null) checkpoint.ActivateCheckpoint();
        }
    }
}
