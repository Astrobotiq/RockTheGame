using New_Scripts.LevelChange;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.LevelTools
{
    public class RoomGraphFindContainingTests
    {
        private static RoomShape Shape(int id, params Rect[] areas) => new RoomShape(id, areas);

        [Test]
        public void PointInsideSingleRoom_ReturnsThatRoom()
        {
            var rooms = new[] { Shape(4, new Rect(0, 0, 20, 10)), Shape(7, new Rect(40, 0, 20, 10)) };

            Assert.AreEqual(7, RoomGraph.FindContaining(rooms, new Vector2(45, 5)));
        }

        [Test]
        public void PointInSecondAreaOfLShapedRoom_ReturnsThatRoom()
        {
            var rooms = new[] { Shape(9, new Rect(0, 0, 20, 10), new Rect(0, 10, 8, 10)) };

            Assert.AreEqual(9, RoomGraph.FindContaining(rooms, new Vector2(4, 15)));
        }

        [Test]
        public void PointOutsideEveryRoom_ReturnsNull()
        {
            var rooms = new[] { Shape(9, new Rect(0, 0, 20, 10), new Rect(0, 10, 8, 10)) };

            Assert.IsNull(RoomGraph.FindContaining(rooms, new Vector2(15, 15))); // L'nin boş köşesi
        }

        [Test]
        public void PointOnOneUnitSeam_ReturnsSmallestIdWhateverTheOrder()
        {
            var right = Shape(5, new Rect(19, 0, 20, 10));
            var left = Shape(3, new Rect(0, 0, 20, 10));
            var seam = new Vector2(19.5f, 5);

            Assert.AreEqual(3, RoomGraph.FindContaining(new[] { right, left }, seam));
            Assert.AreEqual(3, RoomGraph.FindContaining(new[] { left, right }, seam));
        }
    }
}
