using New_Scripts.Editor;
using New_Scripts.LevelChange;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.LevelTools
{
    public class PlayFromHereLogicTests
    {
        private static readonly RoomShape[] Rooms = { new RoomShape(2, new[] { new Rect(0, 0, 20, 10) }) };

        [Test]
        public void SelectedCheckpointWinsOverMouse()
        {
            bool ok = PlayFromHereLogic.TryResolve(new Vector2(3, 3), new Vector2(8, 8), Rooms, out Vector2 start);

            Assert.IsTrue(ok);
            Assert.AreEqual(new Vector2(3, 3), start);
        }

        [Test]
        public void WithoutCheckpointUsesMouse()
        {
            bool ok = PlayFromHereLogic.TryResolve(null, new Vector2(8, 8), Rooms, out Vector2 start);

            Assert.IsTrue(ok);
            Assert.AreEqual(new Vector2(8, 8), start);
        }

        [Test]
        public void PointOutsideEveryRoom_Refuses()
        {
            Assert.IsFalse(PlayFromHereLogic.TryResolve(null, new Vector2(50, 8), Rooms, out _));
        }

        [Test]
        public void NoCheckpointAndNoMouse_Refuses()
        {
            Assert.IsFalse(PlayFromHereLogic.TryResolve(null, null, Rooms, out _));
        }
    }
}
