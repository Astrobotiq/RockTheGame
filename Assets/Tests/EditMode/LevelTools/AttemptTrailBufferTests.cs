using New_Scripts.Editor;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class AttemptTrailBufferTests
    {
        private static AttemptTrailBuffer.Attempt Walk(AttemptTrailBuffer buffer, float x, Vector2? death = null)
        {
            buffer.Add(new Vector2(x, 0f));
            buffer.Add(new Vector2(x + 1f, 0f));
            buffer.EndAttempt(death);
            return buffer.Attempts[buffer.Attempts.Count - 1];
        }

        [Test]
        public void Add_SkipsPointCloserThanQuarterUnit()
        {
            var buffer = new AttemptTrailBuffer();
            buffer.Add(Vector2.zero);
            buffer.Add(new Vector2(0.24f, 0f));
            buffer.Add(new Vector2(0.25f, 0f));
            buffer.Add(new Vector2(0.4f, 0f));
            buffer.EndAttempt(null);

            CollectionAssert.AreEqual(new[] { Vector2.zero, new Vector2(0.25f, 0f) }, buffer.Attempts[0].points);
        }

        [Test]
        public void EndAttempt_ClosesAttemptAndKeepsDeathPoint()
        {
            var buffer = new AttemptTrailBuffer();
            var dead = Walk(buffer, 0f, new Vector2(1f, 0f));
            var left = Walk(buffer, 1.1f);

            Assert.AreEqual(2, buffer.Attempts.Count);
            Assert.IsTrue(dead.died);
            Assert.AreEqual(new Vector2(1f, 0f), dead.deathPoint);
            Assert.IsFalse(left.died);
            // Yeni deneme eski denemenin son noktasına yakın olsa da ilk noktasını alır.
            Assert.AreEqual(new Vector2(1.1f, 0f), left.points[0]);
        }

        [Test]
        public void EndAttempt_KeepsLastFive()
        {
            var buffer = new AttemptTrailBuffer();
            for (int i = 0; i < 7; i++) Walk(buffer, i * 10f);

            Assert.AreEqual(5, buffer.Attempts.Count);
            Assert.AreEqual(20f, buffer.Attempts[0].points[0].x);
            Assert.AreEqual(60f, buffer.Attempts[4].points[0].x);
        }

        [Test]
        public void EndAttempt_DoesNotStoreEmptyAttempt()
        {
            var buffer = new AttemptTrailBuffer();
            buffer.EndAttempt(null);
            buffer.EndAttempt(Vector2.one);
            buffer.Add(Vector2.zero);
            buffer.EndAttempt(null);

            Assert.AreEqual(0, buffer.Attempts.Count);
        }

        [Test]
        public void Clear_DropsClosedAndRunningAttempt()
        {
            var buffer = new AttemptTrailBuffer();
            Walk(buffer, 0f);
            buffer.Add(Vector2.zero);
            buffer.Add(Vector2.one);
            buffer.Clear();
            buffer.EndAttempt(null);

            Assert.AreEqual(0, buffer.Attempts.Count);
        }

        [Test]
        public void Alpha_NewestIsFullAndOldestIsFaintest()
        {
            Assert.AreEqual(1f, AttemptTrailBuffer.Alpha(0, 1));
            Assert.AreEqual(1f, AttemptTrailBuffer.Alpha(4, 5));
            Assert.AreEqual(0.3f, AttemptTrailBuffer.Alpha(0, 5), 1e-4f);
            Assert.Less(AttemptTrailBuffer.Alpha(1, 5), AttemptTrailBuffer.Alpha(2, 5));
        }
    }
}
