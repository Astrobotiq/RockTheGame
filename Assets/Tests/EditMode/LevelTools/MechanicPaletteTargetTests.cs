using New_Scripts.Editor;
using New_Scripts.LevelChange;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RockTheGame.Tests.LevelTools
{
    public class MechanicPaletteTargetTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("oda");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private void AddRoom(GameObject dynamicContent)
        {
            var box = _root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(10, 6);
            var so = new SerializedObject(_root.AddComponent<Room>());
            so.FindProperty("roomBounds").objectReferenceValue = box;
            so.FindProperty("dynamicContent").objectReferenceValue = dynamicContent;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void StageTarget_IsDynamicContent()
        {
            var content = new GameObject("DynamicContent");
            content.transform.SetParent(_root.transform);
            AddRoom(content);

            Assert.IsTrue(MechanicPalette.TryGetStageTarget(_root, new Vector2(1, 1), out var parent, out _));
            Assert.AreSame(content.transform, parent);
        }

        [Test]
        public void StageTarget_WithoutDynamicContent_IsRoomRoot()
        {
            AddRoom(null);

            Assert.IsTrue(MechanicPalette.TryGetStageTarget(_root, new Vector2(1, 1), out var parent, out _));
            Assert.AreSame(_root.transform, parent);
        }

        [Test]
        public void StageTarget_OutsideRoomBounds_IsRejected()
        {
            AddRoom(null);

            Assert.IsFalse(MechanicPalette.TryGetStageTarget(_root, new Vector2(20, 0), out var parent, out var error));
            Assert.IsNull(parent);
            Assert.IsNotNull(error);
        }

        [Test]
        public void StageTarget_RootWithoutRoom_IsRejected()
        {
            Assert.IsFalse(MechanicPalette.TryGetStageTarget(_root, Vector2.zero, out var parent, out var error));
            Assert.IsNull(parent);
            Assert.IsNotNull(error);
        }
    }
}
