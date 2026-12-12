using System.Collections.Generic;
using New_Scripts.LevelChange;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class RoomGraphTests
    {
        private static RoomShape Room(int id, params Rect[] areas) => new RoomShape(id, areas);
        private static RoomShape Room(int id, float x, float y, float w, float h) => Room(id, new Rect(x, y, w, h));

        [Test]
        public void BuildNeighbors_Touching_AreNeighbors()
        {
            var n = RoomGraph.BuildNeighbors(new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10) });
            Assert.That(n[1], Is.EqualTo(new List<int> { 2 }));
            Assert.That(n[2], Is.EqualTo(new List<int> { 1 }));
        }

        [Test]
        public void BuildNeighbors_GapWithinTolerance_AreNeighbors()
        {
            var n = RoomGraph.BuildNeighbors(new[] { Room(1, 0, 0, 10, 10), Room(2, 10.4f, 0, 10, 10) });
            Assert.That(n[1], Contains.Item(2));
        }

        [Test]
        public void BuildNeighbors_GapBeyondTolerance_NotNeighbors()
        {
            var n = RoomGraph.BuildNeighbors(new[] { Room(1, 0, 0, 10, 10), Room(2, 10.6f, 0, 10, 10) });
            Assert.That(n[1], Is.Empty);
        }

        [Test]
        public void BuildNeighbors_Overlap_AreNeighbors()
        {
            var n = RoomGraph.BuildNeighbors(new[] { Room(1, 0, 0, 10, 10), Room(2, 8, 0, 10, 10) });
            Assert.That(n[1], Contains.Item(2));
        }

        [Test]
        public void BuildNeighbors_IsSymmetric()
        {
            var n = RoomGraph.BuildNeighbors(new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10), Room(3, 0, 10, 10, 10) });
            foreach (var kv in n)
                foreach (int other in kv.Value)
                    Assert.That(n[other], Contains.Item(kv.Key));
        }

        [Test]
        public void BuildNeighbors_ExtraArea_CountsForRoom()
        {
            var a = Room(1, new Rect(0, 0, 10, 10), new Rect(10, 0, 5, 3));
            var c = Room(3, 15, 0, 10, 10);
            var n = RoomGraph.BuildNeighbors(new[] { a, c });
            Assert.That(n[1], Contains.Item(3));
        }

        [Test]
        public void TryGetSharedEdge_Vertical()
        {
            bool ok = RoomGraph.TryGetSharedEdge(Room(1, 0, 0, 10, 10), Room(2, 10, 2, 10, 20),
                out var from, out var to, out var dir);
            Assert.That(ok);
            Assert.That(from, Is.EqualTo(new Vector2(10, 2)));
            Assert.That(to, Is.EqualTo(new Vector2(10, 10)));
            Assert.That(dir, Is.EqualTo(TransitionDirection.Right));
        }

        [Test]
        public void TryGetSharedEdge_Stacked()
        {
            bool ok = RoomGraph.TryGetSharedEdge(Room(1, 0, 0, 10, 10), Room(2, 0, 10, 10, 10),
                out var from, out var to, out var dir);
            Assert.That(ok);
            Assert.That(from, Is.EqualTo(new Vector2(0, 10)));
            Assert.That(to, Is.EqualTo(new Vector2(10, 10)));
            Assert.That(dir, Is.EqualTo(TransitionDirection.Up));
        }

        [Test]
        public void PickTarget_InsideCurrent_ReturnsNone()
        {
            var rooms = new[] { Room(1, 0, 0, 10, 10), Room(2, 8, 0, 10, 10) };
            Assert.That(RoomGraph.PickTarget(1, new Vector2(9, 5), rooms), Is.EqualTo(-1));
        }

        [Test]
        public void PickTarget_NoRoomAtPoint_ReturnsNone()
        {
            var rooms = new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10) };
            Assert.That(RoomGraph.PickTarget(1, new Vector2(5, 30), rooms), Is.EqualTo(-1));
        }

        [Test]
        public void PickTarget_OneCandidate()
        {
            var rooms = new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10) };
            Assert.That(RoomGraph.PickTarget(1, new Vector2(12, 5), rooms), Is.EqualTo(2));
        }

        [Test]
        public void PickTarget_TwoCandidates_PicksDeepest()
        {
            // B (10..20) ortasına yakın, C (19..29) kenarında.
            var rooms = new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10), Room(3, 19, 0, 10, 10) };
            Assert.That(RoomGraph.PickTarget(1, new Vector2(19.5f, 5), rooms), Is.EqualTo(2));
        }

        [Test]
        public void PickTarget_MarkerNoTransition_ReturnsNone()
        {
            var rooms = new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10) };
            Assert.That(RoomGraph.PickTarget(1, new Vector2(12, 5), rooms, ExitMarkerMode.NoTransition), Is.EqualTo(-1));
        }

        [Test]
        public void PickTarget_MarkerWall_ReturnsNone()
        {
            var rooms = new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10) };
            Assert.That(RoomGraph.PickTarget(1, new Vector2(12, 5), rooms, ExitMarkerMode.Wall), Is.EqualTo(-1));
        }

        [Test]
        public void PickTarget_MarkerToRoom_ReturnsForced()
        {
            var rooms = new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10) };
            Assert.That(RoomGraph.PickTarget(1, new Vector2(5, 30), rooms, ExitMarkerMode.ToRoom, 7), Is.EqualTo(7));
        }

        [Test]
        public void ExitDirection_LeftEdge_Left()
        {
            Assert.That(RoomGraph.ExitDirection(Room(1, 0, 0, 10, 10), new Vector2(-1, 5), Vector2.zero),
                Is.EqualTo(TransitionDirection.Left));
        }

        [Test]
        public void ExitDirection_Top_Up()
        {
            Assert.That(RoomGraph.ExitDirection(Room(1, 0, 0, 10, 10), new Vector2(5, 11), Vector2.zero),
                Is.EqualTo(TransitionDirection.Up));
        }

        [Test]
        public void ExitDirection_Corner_UsesVelocity()
        {
            Assert.That(RoomGraph.ExitDirection(Room(1, 0, 0, 10, 10), new Vector2(11, 11), new Vector2(0, 5)),
                Is.EqualTo(TransitionDirection.Up));
        }

        [Test]
        public void TryGetOpening_SkipsWall()
        {
            bool ok = RoomGraph.TryGetOpening(new Vector2(10, 0), new Vector2(10, 10), p => p.y < 6f, out var mid);
            Assert.That(ok);
            Assert.That(mid.x, Is.EqualTo(10f));
            Assert.That(mid.y, Is.EqualTo(8f).Within(0.3f));
        }

        [Test]
        public void TryGetOpening_AllBlocked_ReturnsFalse()
        {
            Assert.That(RoomGraph.TryGetOpening(new Vector2(0, 0), new Vector2(0, 10), p => true, out _), Is.False);
        }

        [Test]
        public void ApplyPreviousRoom_SideRoom_KeepsOnlyChosenLowerNeighbor()
        {
            var ids = RoomGraph.ApplyPreviousRoom(22, new[] { 8, 9, 10, 11, 16, 23 }, 11);
            Assert.That(ids, Is.EquivalentTo(new[] { 11, 23 }));
        }

        [Test]
        public void ApplyPreviousRoom_Zero_LeavesList()
        {
            Assert.That(RoomGraph.ApplyPreviousRoom(5, new[] { 4, 6 }, 0), Is.EquivalentTo(new[] { 4, 6 }));
        }

        [Test]
        public void NearestIndex_PicksClosest()
        {
            var pts = new List<Vector2> { new Vector2(0, 0), new Vector2(5, 0), new Vector2(20, 0) };
            Assert.That(RoomGraph.NearestIndex(new Vector2(6, 0), pts), Is.EqualTo(1));
        }

        [Test]
        public void NearestIndex_Empty_ReturnsMinusOne()
        {
            Assert.That(RoomGraph.NearestIndex(Vector2.zero, new List<Vector2>()), Is.EqualTo(-1));
        }
    }
}
