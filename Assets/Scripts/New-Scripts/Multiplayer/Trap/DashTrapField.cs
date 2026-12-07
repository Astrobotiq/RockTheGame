using System;
using System.Collections.Generic;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.Multiplayer.Messages;
using New_Scripts.Multiplayer.Session;
using UnityEngine;

namespace New_Scripts.Multiplayer.Trap
{
    /// <summary>
    /// Rakibin yolladığı tuzakları hedef odaya kurar; tuzak yerel oyuncuyu öldürünce onu harcar ve TrapSprung yollar.
    /// Başka bir şeyle ölünürse tuzaklar yerinde kalır.
    /// </summary>
    public sealed class DashTrapField : MonoBehaviour
    {
        private readonly List<DashTrap> _traps = new List<DashTrap>();
        private DashTrapSettingsSO _settings;
        private RaceSession _session;
        private PlayerHealth _health;
        private Func<int, Room> _roomById;
        private Color _color;
        private Action<IRaceMessage> _send;

        public IReadOnlyList<DashTrap> Traps => _traps;

        public static DashTrapField Create(RaceSession session, PlayerHealth health, Func<int, Room> roomById, Color color,
            Action<IRaceMessage> send)
        {
            var field = new GameObject("[MP Dash Traps]").AddComponent<DashTrapField>();
            field._settings = DashTrapSettingsSO.Load();
            field._session = session;
            field._health = health;
            field._roomById = roomById;
            field._color = color;
            field._send = send;
            session.TrapReceived += field.OnTrapReceived;
            if (health != null) health.OnDeath += field.OnPlayerDeath;
            return field;
        }

        private void OnTrapReceived(DashTrapMessage message)
        {
            Room room = _roomById(message.RoomId);
            if (room == null || _settings == null || _settings.prefab == null)
            {
                Debug.LogWarning($"[MP] Tuzak {message.TrapId} kurulamadı (oda {message.RoomId} ya da ayar yok)");
                return;
            }

            Transform parent = room.DynamicContent != null ? room.DynamicContent.transform : room.transform;
            _traps.Add(DashTrap.Spawn(_settings, message.TrapId, message.Start, message.End, parent, _color,
                grow: message.RoomId == _session.LocalRoomId));
        }

        private void OnPlayerDeath()
        {
            Transform killer = _health.LastKiller;
            if (killer == null) return;

            for (int i = _traps.Count - 1; i >= 0; i--)
            {
                DashTrap trap = _traps[i];
                if (trap == null || trap.transform != killer) continue;
                _traps.RemoveAt(i);
                trap.Spend();
                _send(new TrapSprungMessage { TrapId = trap.Id });
                return;
            }
        }

        private void OnDestroy()
        {
            if (_session != null) _session.TrapReceived -= OnTrapReceived;
            if (_health != null) _health.OnDeath -= OnPlayerDeath;
            foreach (var trap in _traps)
                if (trap != null) Destroy(trap.gameObject);
            _traps.Clear();
        }
    }
}
