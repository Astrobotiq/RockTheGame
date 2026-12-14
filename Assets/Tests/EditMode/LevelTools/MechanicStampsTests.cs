using New_Scripts.Editor;
using New_Scripts.LevelChange;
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
        public void SaveBlocker_AllowsSceneAndRoomPrefab_RejectsOtherPrefab()
        {
            var root = new GameObject("prefab");
            try
            {
                Assert.IsNull(MechanicStamps.SaveBlocker(false, null, 1));
                Assert.IsNotNull(MechanicStamps.SaveBlocker(false, root, 1));
                root.AddComponent<Room>();
                Assert.IsNull(MechanicStamps.SaveBlocker(false, root, 1));
                Assert.IsNotNull(MechanicStamps.SaveBlocker(false, root, 0));
                Assert.IsNotNull(MechanicStamps.SaveBlocker(true, root, 1));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CenterOf_SinglePoint_IsThatPoint()
        {
            Assert.AreEqual(new Vector2(3, 7), MechanicStamps.CenterOf(new[] { new Vector2(3, 7) }));
        }
    }
}
