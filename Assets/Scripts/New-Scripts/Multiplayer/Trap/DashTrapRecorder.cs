using System;
using System.Collections.Generic;
using New_Scripts.LevelChange;
using New_Scripts.Multiplayer.Messages;
using New_Scripts.Multiplayer.Session;
using New_Scripts.Player;
using New_Scripts.Player.States;
using UnityEngine;

namespace New_Scripts.Multiplayer.Trap
{
    /// <summary>
    /// Hak varken atılan dash'i kaydeder, odasına kırpar ve rakibe yollanacak tuzağı üretir. Oyuncuyu yalnız okur.
    /// PlayerController'ın FixedUpdate'inden sonra çalışır: o anki konum henüz bu adımın hareketini içermez, yani
    /// dash'in görüldüğü ilk adımda başlangıç noktası, bittiği ilk adımda bitiş noktasıdır.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class DashTrapRecorder : MonoBehaviour
    {
        // Bundan uzun "dash" bir ışınlanmadır (dash mesafesinin katı).
        private const float MaxLengthFactor = 2f;

        private readonly DashTrapTracker _tracker = new DashTrapTracker();
        private PlayerController _player;
        private RaceSession _session;
        private Func<int, Room> _roomById;
        private Func<bool> _isTeleporting;
        private Action<IReadOnlyList<IRaceMessage>> _send;

        /// <summary>Tuzak yollandı; argümanlar kırpılmış çizginin uçları (gönderendeki kontur için).</summary>
        public event Action<Vector2, Vector2> TrapPlaced;

        public static DashTrapRecorder Create(PlayerController player, RaceSession session, Func<int, Room> roomById,
            Func<bool> isTeleporting, Action<IReadOnlyList<IRaceMessage>> send)
        {
            var recorder = new GameObject("[MP Dash Trap Recorder]").AddComponent<DashTrapRecorder>();
            recorder._player = player;
            recorder._session = session;
            recorder._roomById = roomById;
            recorder._isTeleporting = isTeleporting;
            recorder._send = send;
            return recorder;
        }

        private void FixedUpdate()
        {
            if (_player == null || _session == null) return;

            bool interrupted = !_player.gameObject.activeInHierarchy || (_isTeleporting != null && _isTeleporting());
            if (!_tracker.Step(_player.CurrentState as DashState, _player.PlayerRigidbody.position, _session.LocalRoomId,
                    interrupted, out var record, armed: _session.LocalTrapCharges > 0)) return;

            if (Vector2.Distance(record.Start, record.End) > _player.Stats.DashDistance * MaxLengthFactor) return;

            Room room = _roomById(record.RoomId);
            if (room == null || room.RoomBounds == null) return;

            // Ek alanlı oda tek dikdörtgen değil: iki uç da odanın içindeyse olduğu gibi, değilse ucu içeren alana kırpılır.
            RoomShape shape = room.Shape;
            Vector2 a = record.Start, b = record.End;
            if (!RoomGraph.Contains(shape, a) || !RoomGraph.Contains(shape, b))
            {
                int index = 0;
                for (int i = 0; i < shape.Areas.Count; i++)
                    if (shape.Areas[i].Contains(record.Start) || shape.Areas[i].Contains(record.End)) { index = i; break; }
                if (shape.Areas.Count == 0 || !DashTrapMath.TryClip(record.Start, record.End, shape.Areas[index], out a, out b)) return;
            }

            var messages = _session.CreateDashTrap(record.RoomId, a, b);
            if (messages.Count == 0) return;
            _send(messages);
            TrapPlaced?.Invoke(a, b);
        }
    }
}
