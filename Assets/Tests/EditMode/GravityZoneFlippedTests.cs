using New_Scripts.Gravity;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary><see cref="GravityZone.Flipped"/> yalnızca node çevirince yayınlanır; ölüm sıfırlaması yayınlamaz (kavanoz düşmemeli).</summary>
    public class GravityZoneFlippedTests
    {
        private GameObject _go;
        private GravityZone _zone;
        private int _flipped, _changed;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Zone");
            _go.AddComponent<BoxCollider2D>();
            _zone = _go.AddComponent<GravityZone>();
            _flipped = _changed = 0;
            _zone.Flipped += _ => _flipped++;
            _zone.DirectionChanged += _ => _changed++;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        [Test]
        public void FlipRaisesFlippedOnce()
        {
            _zone.Flip();
            Assert.AreEqual(1, _flipped);
            Assert.AreEqual(1, _changed);
        }

        [Test]
        public void ResetRaisesOnlyDirectionChanged()
        {
            _zone.Flip();
            _flipped = _changed = 0;
            _zone.ResetToAuthored();
            Assert.AreEqual(0, _flipped);
            Assert.AreEqual(1, _changed);
        }
    }
}
