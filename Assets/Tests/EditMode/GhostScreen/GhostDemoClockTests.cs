using New_Scripts.GhostScreens;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Duvar saati -> kırpılmış kayıt zamanı (docs/hayalet-ekran-plani.md, HE4).</summary>
    public class GhostDemoClockTests
    {
        private GhostDemoSO _demo;

        [SetUp]
        public void SetUp()
        {
            _demo = ScriptableObject.CreateInstance<GhostDemoSO>();
            var recording = new GhostRecording(0.1f) { Duration = 3f };
            recording.Frames.Add(new RecordedFrame());
            _demo.SetRecording(recording);
            _demo.trimStart = 0.5f;
            _demo.trimEnd = 0.5f; // uzunluk 2 sn
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_demo);

        [Test]
        public void Elapsed_IsTheInverseOfSampleTime()
        {
            _demo.slowWindow = new Vector2(0.5f, 1f);
            _demo.slowScale = 0.25f;

            foreach (float time in new[] { 0f, 0.3f, 0.7f, 1f, 1.8f })
                Assert.AreEqual(time, GhostDemoClock.SampleTime(_demo, GhostDemoClock.Elapsed(_demo, time)), 0.001f);
        }

        [TestCase(0f)]
        [TestCase(0.7f)]
        [TestCase(2.5f)]
        public void NoSlowWindow_TimeIsElapsed(float elapsed)
        {
            Assert.AreEqual(elapsed, GhostDemoClock.SampleTime(_demo, elapsed), 1e-4f);
        }

        [TestCase(0.4f, 0.4f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(0.9f, 0.6f)]   // pencerede 0,25 hız
        [TestCase(1.7f, 0.8f)]   // 0,3 sn'lik pencere 1,2 sn sürer
        [TestCase(2.0f, 1.1f)]   // sonrası kesintisiz, normal hız
        public void SlowWindow_SlowsInsideAndContinuesAfter(float elapsed, float expected)
        {
            _demo.slowWindow = new Vector2(0.5f, 0.8f);

            Assert.AreEqual(expected, GhostDemoClock.SampleTime(_demo, elapsed), 1e-4f);
        }

        [Test]
        public void Period_IsLengthPlusSlowExtraPlusFadeAndWait()
        {
            Assert.AreEqual(2f + 0.6f + 1.6f, GhostDemoClock.Period(_demo), 1e-4f);

            _demo.slowWindow = new Vector2(0.5f, 0.8f);

            Assert.AreEqual(2f + 0.9f + 0.6f + 1.6f, GhostDemoClock.Period(_demo), 1e-4f);
        }

        [Test]
        public void SlowWindowPastTheEnd_CountsOnlyThePlayedPart()
        {
            _demo.slowWindow = new Vector2(1.5f, 5f);

            Assert.AreEqual(2f + 1.5f + 0.6f + 1.6f, GhostDemoClock.Period(_demo), 1e-4f);
        }
    }
}
