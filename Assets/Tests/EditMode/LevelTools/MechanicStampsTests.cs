using New_Scripts.Editor;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.LevelTools
{
    public class MechanicStampsTests
    {
        [Test]
        public void CenterOf_IsBoundingBoxCenter_NotAverage()
        {
            var center = MechanicStamps.CenterOf(new[] { new Vector2(0, 0), new Vector2(0, 0), new Vector2(4, -2) });

            Assert.AreEqual(new Vector2(2, -1), center);
        }

        [Test]
        public void CenterOf_SinglePoint_IsThatPoint()
        {
            Assert.AreEqual(new Vector2(3, 7), MechanicStamps.CenterOf(new[] { new Vector2(3, 7) }));
        }
    }
}
