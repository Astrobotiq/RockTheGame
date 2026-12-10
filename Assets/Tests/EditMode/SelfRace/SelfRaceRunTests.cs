using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.SelfRace
{
    public class SelfRaceRunTests
    {
        private static RecordedFrame At(float x) => new RecordedFrame { Position = new Vector2(x, 0f) };

        [Test]
        public void Finish_ReturnsRecordingWithRunTime()
        {
            var run = new SelfRaceRun(10f);
            run.Begin(At(0));
            run.Advance(0.1f, At(1));
            run.Advance(0.15f, At(2));
            GhostRecording recording = run.Finish(At(3));

            Assert.IsNotNull(recording);
            Assert.AreEqual(0.25f, recording.Duration, 1e-5f);
            Assert.AreEqual(0f, recording.Frames[0].Position.x);
            Assert.AreEqual(3, recording.Frames.Count); // 0, 0.1, 0.2; 0.25'teki bitiş ara kare eklemez
            Assert.AreEqual(2f, recording.Frames[2].Position.x);
            Assert.IsFalse(run.IsRunning);
        }

        [Test]
        public void CancelledRun_DoesNotFinishOrAdvance()
        {
            var run = new SelfRaceRun(10f);
            run.Begin(At(0));
            run.Cancel();
            run.Advance(1f, At(1));
            Assert.IsNull(run.Finish(At(2)));
            Assert.AreEqual(0f, run.RunTime);
        }

        [Test]
        public void RestartAfterDeath_KeepsOnlyLastAttempt()
        {
            var run = new SelfRaceRun(10f);
            run.Begin(At(0));
            run.Advance(2f, At(5)); // ilk deneme, ölüm
            run.Cancel();

            run.Begin(At(100)); // respawn: yeni deneme
            run.Advance(0.1f, At(101));
            GhostRecording recording = run.Finish(At(102));

            Assert.AreEqual(0.1f, recording.Duration, 1e-5f);
            Assert.AreEqual(2, recording.Frames.Count);
            Assert.AreEqual(100f, recording.Frames[0].Position.x);
        }
    }
}
