using System;
using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.LevelChange
{
    public class RoomManager : MonoBehaviour
    {
        [SerializeField] private List<Room> rooms;

        /// <summary>Oyuncunun bulunduğu oda (<see cref="TransitionToRoom"/> yazar).</summary>
        public Room CurrentRoom { get; private set; }

        public IReadOnlyList<Room> Rooms => rooms;

        public event Action<Room> CurrentRoomChanged;

        private void Awake()
        {
            // Liste doluysa onu kullan; boşsa sahnedeki tüm odaları kendimiz bul.
            if (rooms == null || rooms.Count == 0)
                rooms = new List<Room>(FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None));

            BuildGraph();
        }

        private void BuildGraph()
        {
            var byId = new Dictionary<int, Room>();
            var shapes = new List<RoomShape>();
            foreach (var room in rooms)
            {
                if (room == null) continue;
                RoomShape shape = room.Shape;
                if (shape.Areas.Count == 0) continue; // sınırı olmayan oda grafiğe girmez
                shapes.Add(shape);
                byId[room.RoomId] = room;
            }

            var neighbors = RoomGraph.BuildNeighbors(shapes);
            foreach (var kv in neighbors)
            {
                var list = new List<Room>();
                foreach (int id in kv.Value)
                    if (byId.TryGetValue(id, out Room other)) list.Add(other);
                if (byId.TryGetValue(kv.Key, out Room room)) room.SetNeighbors(list);
            }
        }

        public void InitializeRooms()
        {
            foreach (var room in rooms)
                room.Sleep();
        }

        public void TransitionToRoom(Room newRoom)
        {
            if (newRoom == null) return;

            foreach (var room in rooms)
            {
                if (room == newRoom)
                    room.SetAsCurrent();
                else if (newRoom.NeighborRooms != null && newRoom.NeighborRooms.Contains(room))
                    room.SetAsNeighbor();
                else
                    room.Sleep();
            }

            if (CurrentRoom != newRoom)
            {
                CurrentRoom = newRoom;
                CurrentRoomChanged?.Invoke(newRoom);
            }
        }

        public Room FindRoomById(int id)
        {
            return rooms.Find(r => r.RoomId == id);
        }
    }
}
