using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class GhostScreenCastersTests
    {
        private GameObject _screen;

        [SetUp]
        public void SetUp() => _screen = new GameObject("screen");

        [TearDown]
        public void TearDown()
        {
            if (_screen == null) return;
            GhostScreenCasters.Unregister(_screen);
            Object.DestroyImmediate(_screen);
        }

        [Test]
        public void Any_FalseWhenNothingRegistered() => Assert.IsFalse(GhostScreenCasters.Any);

        [Test]
        public void Any_TrueAfterRegister()
        {
            GhostScreenCasters.Register(_screen);
            Assert.IsTrue(GhostScreenCasters.Any);
        }

        [Test]
        public void Any_FalseWhileInactive_TrueAgainWhenActive()
        {
            GhostScreenCasters.Register(_screen);
            _screen.SetActive(false);
            Assert.IsFalse(GhostScreenCasters.Any);
            _screen.SetActive(true);
            Assert.IsTrue(GhostScreenCasters.Any);
        }

        [Test]
        public void Any_FalseWhenParentInactive()
        {
            var room = new GameObject("room");
            _screen.transform.SetParent(room.transform);
            GhostScreenCasters.Register(_screen);
            room.SetActive(false);
            Assert.IsFalse(GhostScreenCasters.Any);
            Object.DestroyImmediate(room);
        }

        [Test]
        public void Any_FalseAfterDestroy()
        {
            GhostScreenCasters.Register(_screen);
            Object.DestroyImmediate(_screen);
            Assert.IsFalse(GhostScreenCasters.Any);
        }

        [Test]
        public void Unregister_RemovesEvenIfRegisteredTwice()
        {
            GhostScreenCasters.Register(_screen);
            GhostScreenCasters.Register(_screen);
            GhostScreenCasters.Unregister(_screen);
            Assert.IsFalse(GhostScreenCasters.Any);
        }
    }
}
