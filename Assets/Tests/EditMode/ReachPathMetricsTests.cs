using New_Scripts.LevelDesign;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class ReachPathMetricsTests
    {
        private static readonly Vector2[] Arc =
        {
            new Vector2(0f, 0f), new Vector2(1f, 2f), new Vector2(2f, 3f), new Vector2(3f, 2f),
            new Vector2(4f, 1f), new Vector2(5f, -1f), new Vector2(6f, -4f)
        };

        [Test]
        public void TheApexIsTheHighestPoint()
        {
            Assert.AreEqual(new Vector2(2f, 3f), ReachPathMetrics.Apex(Arc));
        }

        [Test]
        public void OnAFlatTopTheApexIsTheFirstPointReached()
        {
            var points = new[] { Vector2.zero, new Vector2(1f, 2f), new Vector2(2f, 2f), new Vector2(3f, 0f) };
            Assert.AreEqual(new Vector2(1f, 2f), ReachPathMetrics.Apex(points));
        }

        [Test]
        public void TheDistanceIsWhereThePathCrossesTheStartHeightAfterTheApex()
        {
            Assert.IsTrue(ReachPathMetrics.TryDistanceAtStartHeight(Arc, out float x));
            Assert.AreEqual(4.5f, x, 0.001f); // (4,1) ile (5,-1) arası
        }

        [Test]
        public void ALeftwardPathGivesANegativeDistance()
        {
            var points = new[] { Vector2.zero, new Vector2(-1f, 2f), new Vector2(-2f, 0f) };
            Assert.IsTrue(ReachPathMetrics.TryDistanceAtStartHeight(points, out float x));
            Assert.AreEqual(-2f, x, 0.001f);
        }

        [Test]
        public void APathThatNeverRisesHasNoDistance()
        {
            var fall = new[] { Vector2.zero, new Vector2(1f, 0f), new Vector2(2f, -1f), new Vector2(3f, -3f) };
            Assert.IsFalse(ReachPathMetrics.TryDistanceAtStartHeight(fall, out _));
        }

        [Test]
        public void APathThatNeverComesBackDownHasNoDistance()
        {
            var up = new[] { Vector2.zero, new Vector2(1f, 2f), new Vector2(2f, 3f), new Vector2(3f, 2.5f) };
            Assert.IsFalse(ReachPathMetrics.TryDistanceAtStartHeight(up, out _));
        }

        [Test]
        public void EmptyAndSinglePointPathsAreHarmless()
        {
            Assert.AreEqual(Vector2.zero, ReachPathMetrics.Apex(new Vector2[0]));
            Assert.AreEqual(Vector2.zero, ReachPathMetrics.Apex(null));
            Assert.IsFalse(ReachPathMetrics.TryDistanceAtStartHeight(new[] { Vector2.zero }, out _));
            Assert.AreEqual(0f, ReachPathMetrics.Duration(new[] { Vector2.zero }, 0.02f));
        }

        [Test]
        public void DurationCountsStepsBetweenPoints()
        {
            Assert.AreEqual(0.12f, ReachPathMetrics.Duration(Arc, 0.02f), 0.0001f);
        }
    }

    public class PlayerStatsFingerprintTests
    {
        private PlayerStatsSO _a, _b;

        [SetUp]
        public void SetUp()
        {
            _a = ScriptableObject.CreateInstance<PlayerStatsSO>();
            _b = ScriptableObject.CreateInstance<PlayerStatsSO>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
        }

        [Test]
        public void SameValuesGiveTheSameFingerprint()
        {
            Assert.AreEqual(PlayerStatsFingerprint.Compute(_a), PlayerStatsFingerprint.Compute(_b));
        }

        [Test]
        public void ChangingOneValueChangesTheFingerprint()
        {
            _b.JumpHeight += 0.1f;
            Assert.AreNotEqual(PlayerStatsFingerprint.Compute(_a), PlayerStatsFingerprint.Compute(_b));
        }

        [Test]
        public void TheHashIsStableAcrossSessions()
        {
            // FNV-1a 64 sabit değeri: string.GetHashCode'a dönülürse bu test kırılır.
            Assert.AreEqual("af63dc4c8601ec8c", PlayerStatsFingerprint.Hash("a"));
        }

        [Test]
        public void ALibraryIsStaleWhenStatsChangeOrItWasNeverCaptured()
        {
            var library = ScriptableObject.CreateInstance<ReachPathLibrarySO>();
            try
            {
                Assert.IsTrue(library.IsStale(_a), "hiç ölçülmemiş");

                library.StatsFingerprint = PlayerStatsFingerprint.Compute(_a);
                Assert.IsFalse(library.IsStale(_a));

                _a.MoveSpeed += 1f;
                Assert.IsTrue(library.IsStale(_a));
            }
            finally
            {
                Object.DestroyImmediate(library);
            }
        }
    }
}
