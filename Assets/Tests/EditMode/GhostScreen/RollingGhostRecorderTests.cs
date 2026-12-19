using New_Scripts.GhostScreens;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Son birkaç saniyeyi tutan kayıt halkası (docs/hayalet-ekran-plani.md, HE6).</summary>
    public class RollingGhostRecorderTests
    {
        private static RecordedFrame At(float x) => new RecordedFrame { Position = new Vector2(x, 0f) };

        [Test]
        public void Empty_SnapshotIsNull()
        {
            var recorder = new RollingGhostRecorder(8f, 60f);

            Assert.IsNull(recorder.Snapshot());
        }

        [Test]
        public void AfterTwentySeconds_KeepsOnlyLastEight_InOrder()
        {
            var recorder = new RollingGhostRecorder(8f, 60f);

            // Konum = geçen süre; ilk kare t = 0 sonrasındaki ilk adımda.
            for (int i = 1; i <= 20 * 60; i++) recorder.Tick(1f / 60f, At(i / 60f));

            GhostRecording r = recorder.Snapshot();
            Assert.AreEqual(1f / 60f, r.FrameInterval, 1e-6f);
            Assert.AreEqual(8 * 60 + 1, r.Frames.Count);
            Assert.AreEqual(8f, r.Duration, 0.001f);
            Assert.AreEqual(12f, r.Frames[0].Position.x, 0.02f);
            Assert.AreEqual(20f, r.Frames[r.Frames.Count - 1].Position.x, 0.02f);
            for (int i = 1; i < r.Frames.Count; i++)
                Assert.Greater(r.Frames[i].Position.x, r.Frames[i - 1].Position.x);
        }

        [Test]
        public void BeforeTheBufferIsFull_DurationIsTheRecordedTime()
        {
            var recorder = new RollingGhostRecorder(8f, 60f);
            recorder.Tick(0f, At(0f));
            for (int i = 1; i <= 120; i++) recorder.Tick(1f / 60f, At(i));

            GhostRecording r = recorder.Snapshot();

            Assert.AreEqual(121, r.Frames.Count);
            Assert.AreEqual(2f, r.Duration, 0.001f);
            Assert.AreEqual(0f, r.Frames[0].Position.x);
        }

        // Kare i her zaman i * aralık anındadır: yavaş karede aynı poz tekrarlanır, hızlı karede fazlası yazılmaz.
        [TestCase(1f / 30f)]
        [TestCase(1f / 144f)]
        public void FrameTimingDoesNotChangeTheLength(float delta)
        {
            var recorder = new RollingGhostRecorder(8f, 60f);
            recorder.Tick(0f, At(0f));
            for (int i = Mathf.RoundToInt(3f / delta); i > 0; i--) recorder.Tick(delta, At(1f));

            GhostRecording r = recorder.Snapshot();

            Assert.AreEqual(181, r.Frames.Count, 1);
            Assert.AreEqual((r.Frames.Count - 1) / 60f, r.Duration, 0.001f);
        }

        [Test]
        public void PausedTime_AddsNothing()
        {
            var recorder = new RollingGhostRecorder(8f, 60f);
            recorder.Tick(0f, At(0f));
            recorder.Tick(1f / 60f, At(1f));

            for (int i = 0; i < 100; i++) recorder.Tick(0f, At(2f));

            Assert.AreEqual(2, recorder.Snapshot().Frames.Count);
        }

        // Tek adımda tamponu aşan takılma: tampon aynı pozla dolar, taşmaz.
        [Test]
        public void HugeStep_FillsTheBufferOnce()
        {
            var recorder = new RollingGhostRecorder(8f, 60f);
            recorder.Tick(0f, At(0f));

            recorder.Tick(100f, At(5f));

            GhostRecording r = recorder.Snapshot();
            Assert.AreEqual(481, r.Frames.Count);
            Assert.AreEqual(5f, r.Frames[0].Position.x);
        }
    }
}
