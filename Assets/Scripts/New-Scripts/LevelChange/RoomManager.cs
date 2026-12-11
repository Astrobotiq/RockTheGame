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

        private readonly List<RoomShape> _shapes = new List<RoomShape>();
        private readonly Dictionary<int, Room> _byId = new Dictionary<int, Room>();

        /// <summary>Sınırı olan odaların şekilleri (Awake'te bir kez hesaplanır).</summary>
        public IReadOnlyList<RoomShape> Shapes => _shapes;

        private readonly Dictionary<int, RoomShape> _shapeById = new Dictionary<int, RoomShape>();

        public bool TryGetShape(int id, out RoomShape shape) => _shapeById.TryGetValue(id, out shape);

        private void Awake()
        {
            // Liste doluysa onu kullan; boşsa sahnedeki tüm odaları kendimiz bul.
            if (rooms == null || rooms.Count == 0)
                rooms = new List<Room>(FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None));

            BuildGraph();

            // Yeni odada elle bağlantı gerekmesin: izleyici yoksa kendimiz ekleriz.
            if (GetComponent<RoomTracker>() == null)
                gameObject.AddComponent<RoomTracker>();
        }

        /// <summary>Kimliğe göre oda (sınırı olanlar); yoksa null.</summary>
        public Room GetRoom(int id) => _byId.TryGetValue(id, out Room room) ? room : null;

        /// <summary>Noktayı içeren oda; birden çoksa en derin olan. Yoksa null.</summary>
        public Room FindRoomAt(Vector2 point)
        {
            Room best = null;
            float bestDepth = -1f;
            foreach (var shape in _shapes)
            {
                if (!RoomGraph.Contains(shape, point)) continue;
                float depth = RoomGraph.Depth(shape, point);
                if (depth > bestDepth && _byId.TryGetValue(shape.Id, out Room room))
                {
                    bestDepth = depth;
                    best = room;
                }
            }
            return best;
        }

        private void BuildGraph()
        {
            var byId = _byId;
            var shapes = _shapes;
            byId.Clear();
            shapes.Clear();
            _shapeById.Clear();
            foreach (var room in rooms)
            {
                if (room == null) continue;
                RoomShape shape = room.Shape;
                if (shape.Areas.Count == 0) continue; // sınırı olmayan oda grafiğe girmez
                shapes.Add(shape);
                _shapeById[room.RoomId] = shape;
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
