using System.Linq;
using New_Scripts.GhostScreens;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class GhostCueExtractorTests
    {
        private static RecordedFrame Ground() => new RecordedFrame { IsGrounded = true };

        private static GhostRecording Record(params RecordedFrame[] frames)
        {
            var recording = new GhostRecording(0.1f) { Duration = frames.Length * 0.1f };
            recording.Frames.AddRange(frames);
            return recording;
        }

        private static GhostInputStep[] Steps(GhostRecording r) => GhostCueExtractor.Extract(r).Select(c => c.Step).ToArray();

        [Test]
        public void LeavingGroundUpwards_IsJump()
        {
            var cues = GhostCueExtractor.Extract(Record(Ground(), Ground(), new RecordedFrame { VerticalVelocity = 20f }));

            Assert.AreEqual(1, cues.Count);
            Assert.AreEqual(GhostInputStep.Jump, cues[0].Step);
            Assert.AreEqual(0.2f, cues[0].Time, 1e-4f);
        }

        [Test]
        public void WalkingOffALedge_IsNotJump()
        {
            CollectionAssert.IsEmpty(Steps(Record(Ground(), new RecordedFrame { VerticalVelocity = -3f })));
        }

        [Test]
        public void AnchorAppearing_IsGrabOfThatSide_OnlyOnce()
        {
            var right = new RecordedFrame { RightAnchor = Vector2.one };
            var both = new RecordedFrame { RightAnchor = Vector2.one, LeftAnchor = Vector2.one };

            CollectionAssert.AreEqual(new[] { GhostInputStep.GrabRight, GhostInputStep.GrabLeft },
                Steps(Record(new RecordedFrame(), right, right, both, both)));
        }

        [Test]
        public void Dash_AimIsTheFirstMovementAfterTheHitStop()
        {
            var at = new Vector2(2f, 1f);
            var cues = GhostCueExtractor.Extract(Record(new RecordedFrame { Position = at },
                new RecordedFrame { Position = at, DashCount = 1 },
                new RecordedFrame { Position = at + new Vector2(0.05f, 0f), DashCount = 1 },
                new RecordedFrame { Position = at + new Vector2(1f, 1f), DashCount = 1 }));

            Assert.AreEqual(GhostInputStep.Dash, cues.Single().Step);
            Assert.AreEqual(45f, cues[0].AimDegrees, 1e-3f);
        }

        [Test]
        public void Refill_IsOnlyExhaustionEndingInTheAir()
        {
            var spent = new RecordedFrame { SlingshotExhausted = true };

            CollectionAssert.AreEqual(new[] { 0.2f },
                GhostCueExtractor.ExtractRefills(Record(spent, spent, new RecordedFrame())));
            CollectionAssert.IsEmpty(GhostCueExtractor.ExtractRefills(Record(spent, spent, Ground())));
        }

        [Test]
        public void Grab_CarriesDirectionFromPlayerToAnchor()
        {
            var at = new Vector2(2f, 1f);
            var cues = GhostCueExtractor.Extract(Record(new RecordedFrame { Position = at },
                new RecordedFrame { Position = at, RightAnchor = at + new Vector2(3f, 3f) },
                new RecordedFrame { Position = at, RightAnchor = at + new Vector2(3f, 3f), LeftAnchor = at + new Vector2(-2f, 0f) }));

            Assert.AreEqual(45f, cues[0].AimDegrees, 1e-3f);
            Assert.AreEqual(180f, Mathf.Abs(cues[1].AimDegrees), 1e-3f);
        }

        [Test]
        public void DashCountIncrease_IsDash_EvenWhenCounterWraps()
        {
            CollectionAssert.AreEqual(new[] { GhostInputStep.Dash, GhostInputStep.Dash },
                Steps(Record(new RecordedFrame { DashCount = 254 }, new RecordedFrame { DashCount = 255 },
                    new RecordedFrame { DashCount = 255 }, new RecordedFrame { DashCount = 0 })));
        }

        [Test]
        public void Slingshot_IsJumpRightLeft()
        {
            var air = new RecordedFrame { VerticalVelocity = 10f };
            var one = new RecordedFrame { RightAnchor = Vector2.one };
            var two = new RecordedFrame { RightAnchor = Vector2.one, LeftAnchor = Vector2.one };

            CollectionAssert.AreEqual(new[] { GhostInputStep.Jump, GhostInputStep.GrabRight, GhostInputStep.GrabLeft },
                Steps(Record(Ground(), air, one, two)));
        }

        [Test]
        public void RespawnFrames_GiveNoCue()
        {
            var dead = new RecordedFrame { IsHidden = true, IsGrounded = true };

            CollectionAssert.IsEmpty(Steps(Record(dead, new RecordedFrame { VerticalVelocity = 5f, RightAnchor = Vector2.one })));
        }

        [Test]
        public void EmptyOrMissingRecording_NoCues()
        {
            CollectionAssert.IsEmpty(GhostCueExtractor.Extract(null));
            CollectionAssert.IsEmpty(GhostCueExtractor.Extract(Record()));
        }
    }
}
