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

            Vector2 p = _player.PlayerCollider.bounds.center;
            int targetId = RoomGraph.PickTarget(current.RoomId, p, _manager.Shapes);
            if (targetId < 0) return;

            Room target = _manager.GetRoom(targetId);
            if (target == null) return;

            TransitionDirection direction = RoomGraph.ExitDirection(current.Shape, p, _player.Velocity);
            _coordinator.ExecuteTransition(
                _player, target, target.RoomBounds, p, direction,
                target.OverrideCameraSize, target.OverrideDynamicZoom);

            target.FindNearestCheckpoint(p)?.ActivateCheckpoint();
        }
    }
}
