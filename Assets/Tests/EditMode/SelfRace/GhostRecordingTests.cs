using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.SelfRace
{
    public class GhostRecordingTests
    {
        private static RecordedFrame At(float x, int room = 1, bool hidden = false) =>
            new RecordedFrame { RoomId = room, Position = new Vector2(x, 0f), IsHidden = hidden, FacingRight = true };

        [Test]
        public void Recorder_WritesOneFramePerInterval()
        {
            var recorder = new GhostRecorder(10f);
            recorder.Tick(0f, At(0));
            recorder.Tick(0.05f, At(0.5f));
            recorder.Tick(0.1f, At(1));
            recorder.Tick(0.35f, At(3.5f)); // takılma: eksik kareler aynı pozla doldurulur
            Assert.AreEqual(4, recorder.Recording.Frames.Count);
            Assert.AreEqual(1f, recorder.Recording.Frames[1].Position.x, 1e-4f);
            Assert.AreEqual(3.5f, recorder.Recording.Frames[3].Position.x, 1e-4f);
        }

        [Test]
        public void Recorder_FinishSetsDuration_ResetClears()
        {
            var recorder = new GhostRecorder(10f);
            recorder.Tick(0f, At(0));
            var recording = recorder.Finish(0.42f, At(4));
            Assert.AreEqual(0.42f, recording.Duration, 1e-5f);
            Assert.AreEqual(5, recording.Frames.Count);
            recorder.Reset();
            Assert.AreEqual(0, recorder.Recording.Frames.Count);
            Assert.AreNotSame(recording, recorder.Recording);
        }

        private static GhostRecording Linear(params RecordedFrame[] frames)
        {
            var recording = new GhostRecording(0.1f);
            recording.Frames.AddRange(frames);
            recording.Duration = (frames.Length - 1) * 0.1f;
            return recording;
        }

        [Test]
        public void Sampler_InterpolatesBetweenFrames()
        {
            var recording = Linear(At(0), At(1), At(2));
            Assert.IsTrue(GhostRecordingSampler.TrySample(recording, 0.15f, out var pose));
            Assert.AreEqual(1.5f, pose.Position.x, 1e-4f);
        }

        [Test]
        public void Sampler_ClampsAtEnds()
        {
            var recording = Linear(At(0), At(1));
            GhostRecordingSampler.TrySample(recording, -1f, out var before);
            GhostRecordingSampler.TrySample(recording, 5f, out var after);
            Assert.AreEqual(0f, before.Position.x, 1e-4f);
            Assert.AreEqual(1f, after.Position.x, 1e-4f);
        }

        [Test]
        public void Sampler_DoesNotBlendAcrossTeleportOrRespawn()
        {
            var jump = Linear(At(0), At(10));
            GhostRecordingSampler.TrySample(jump, 0.05f, out var pose);
            Assert.AreEqual(0f, pose.Position.x, 1e-4f);

            var respawn = Linear(At(0, hidden: true), At(1));
            GhostRecordingSampler.TrySample(respawn, 0.05f, out var hidden);
            Assert.IsTrue(hidden.IsHidden);
            Assert.AreEqual(0f, hidden.Position.x, 1e-4f);
        }

        [Test]
        public void Sampler_EmptyRecording_ReturnsFalse()
        {
            Assert.IsFalse(GhostRecordingSampler.TrySample(new GhostRecording(0.1f), 0f, out _));
            Assert.IsFalse(GhostRecordingSampler.TrySample(null, 0f, out _));
        }

        [Test]
        public void Codec_RoundTrips()
        {
            var frame = new RecordedFrame
            {
                RoomId = 7, Position = new Vector2(1.5f, -2f), FacingRight = false, Speed = 3f, IsGrounded = true,
                VerticalVelocity = -4f, IsSwinging = true, IsDashing = true, IsWallClimbing = true, IsWallSliding = true,
                DashCount = 9, IsHidden = true, LeftAnchor = new Vector2(5f, 6f), RightAnchor = null
            };
            var recording = Linear(frame, At(2));
            recording.Duration = 1.25f;

            var decoded = GhostRecordingCodec.Decode(GhostRecordingCodec.Encode(recording));

            Assert.IsNotNull(decoded);
            Assert.AreEqual(0.1f, decoded.FrameInterval, 1e-6f);
            Assert.AreEqual(1.25f, decoded.Duration, 1e-6f);
            Assert.AreEqual(2, decoded.Frames.Count);
            var f = decoded.Frames[0];
            Assert.AreEqual(7, f.RoomId);
            Assert.AreEqual(new Vector2(1.5f, -2f), f.Position);
            Assert.IsFalse(f.FacingRight);
            Assert.IsTrue(f.IsGrounded && f.IsSwinging && f.IsDashing && f.IsWallClimbing && f.IsWallSliding && f.IsHidden);
            Assert.AreEqual(3f, f.Speed);
            Assert.AreEqual(-4f, f.VerticalVelocity);
            Assert.AreEqual(9, f.DashCount);
            Assert.AreEqual(new Vector2(5f, 6f), f.LeftAnchor);
            Assert.IsNull(f.RightAnchor);
            Assert.IsTrue(decoded.Frames[1].FacingRight);
        }

        [Test]
        public void Codec_GravityAndCharges_RoundTrip()
        {
            var frame = At(0);
            frame.GravityFlipped = true;
            frame.DashExhausted = true;
            frame.SlingshotExhausted = true;
            frame.RightAnchor = new Vector2(2f, 3f);

            var f = GhostRecordingCodec.Decode(GhostRecordingCodec.Encode(Linear(frame, At(1)))).Frames[0];

            Assert.IsTrue(f.GravityFlipped && f.DashExhausted && f.SlingshotExhausted);
            Assert.AreEqual(new Vector2(2f, 3f), f.RightAnchor);
            Assert.IsTrue(GhostRecordingSampler.TrySample(Linear(frame, At(1)), 0f, out var pose));
            Assert.IsTrue(pose.GravityFlipped && pose.DashExhausted && pose.SlingshotExhausted);
        }

        [Test]
        public void Codec_ReadsVersion1_WithNormalGravity()
        {
            // Sürüm 1 aynı düzende; yeni bitler orada hep 0. Oda 24'ün eski kaydı kaybolmasın.
            byte[] data = GhostRecordingCodec.Encode(Linear(At(0), At(1)));
            data[4] = 1;

            var decoded = GhostRecordingCodec.Decode(data);

            Assert.IsNotNull(decoded);
            Assert.AreEqual(2, decoded.Frames.Count);
            Assert.IsFalse(decoded.Frames[0].GravityFlipped);
        }

        [Test]
        public void Codec_CorruptOrTruncated_ReturnsNull()
        {
            byte[] data = GhostRecordingCodec.Encode(Linear(At(0), At(1)));
            Assert.IsNull(GhostRecordingCodec.Decode(null));
            Assert.IsNull(GhostRecordingCodec.Decode(new byte[] { 1, 2, 3 }));
            Assert.IsNull(GhostRecordingCodec.Decode(data[..(data.Length - 3)]));
            data[0] ^= 0xFF;
            Assert.IsNull(GhostRecordingCodec.Decode(data));
        }

        [Test]
        public void Codec_BodyScale_RoundTrips_AndSamplerBlends()
        {
            var squashed = At(0);
            squashed.BodyScale = new Vector2(1.4f, 0.6f);

            var decoded = GhostRecordingCodec.Decode(GhostRecordingCodec.Encode(Linear(squashed, At(1))));

            Assert.AreEqual(1.4f, decoded.Frames[0].BodyScale.x, 0.005f);
            Assert.AreEqual(0.6f, decoded.Frames[0].BodyScale.y, 0.005f);
            Assert.AreEqual(Vector2.zero, decoded.Frames[1].BodyScale);
            Assert.IsTrue(GhostRecordingSampler.TrySample(decoded, 0.05f, out var pose));
            Assert.AreEqual(1.2f, pose.BodyScale.x, 0.005f);
            Assert.AreEqual(0.8f, pose.BodyScale.y, 0.005f);
        }
    }
}
