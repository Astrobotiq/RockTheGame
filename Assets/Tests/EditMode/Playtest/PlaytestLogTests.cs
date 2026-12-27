using System;
using System.Collections.Generic;
using System.IO;
using New_Scripts.Playtest;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.Playtest
{
    /// <summary>PK1: playtest kaydının dosya biçimi ve ölümden önceki saniyeleri kesme (docs/playtest-kaydi-plani.md).</summary>
    public class PlaytestLogTests
    {
        private const float Interval = 0.1f;

        /// <summary>Karenin x'i oturum saatidir; <paramref name="hidden"/> aralığındaki kareler ölü.</summary>
        private static PlaytestMoveBlock Block(float start, int count, Func<float, bool> hidden = null)
        {
            var recording = new GhostRecording(Interval) { Duration = (count - 1) * Interval };
            for (int i = 0; i < count; i++)
            {
                float time = start + i * Interval;
                recording.Frames.Add(new RecordedFrame
                {
                    RoomId = 63, Position = new Vector2(time, 2f), IsHidden = hidden != null && hidden(time)
                });
            }
            return new PlaytestMoveBlock(start, recording);
        }

        private static byte[] Write(params PlaytestMoveBlock[] blocks)
        {
            using var stream = new MemoryStream();
            foreach (var block in blocks) PlaytestMoves.Write(stream, block);
            return stream.ToArray();
        }

        [Test]
        public void Event_RoundTrips_OnOneLine()
        {
            string line = PlaytestEventCodec.ToLine(new PlaytestEvent
            {
                type = PlaytestEvent.Death, t = 12.5f, real = 20f, roomId = 63, room = "Oda \"24\"\nKuyu",
                x = -3.25f, y = 7f, cause = "hazard", killer = "Diken", speed = 9f, roomSeconds = 4f
            });

            StringAssert.DoesNotContain("\n", line);
            var e = PlaytestEventCodec.Read(new[] { line })[0];
            Assert.AreEqual(PlaytestEvent.Death, e.type);
            Assert.AreEqual(12.5f, e.t);
            Assert.AreEqual("Oda \"24\"\nKuyu", e.room);
            Assert.AreEqual(-3.25f, e.x);
            Assert.AreEqual("hazard", e.cause);
            Assert.AreEqual("Diken", e.killer);
        }

        [Test]
        public void BuildInfo_SurvivesInsideSessionEvent()
        {
            var info = new PlaytestBuildInfo { builtAt = "2026-12-27 21:40", commit = "7ae76ff", hasLocalChanges = true };
            info.rooms.Add(new PlaytestRoomHash { prefab = "RoomNew-24 Variant", hash = "ab12" });
            string line = PlaytestEventCodec.ToLine(new PlaytestEvent { type = PlaytestEvent.Session, build = info.ToJson() });

            PlaytestBuildInfo read = PlaytestBuildInfo.FromJson(PlaytestEventCodec.Read(new[] { line })[0].build);

            Assert.AreEqual("7ae76ff", read.commit);
            Assert.IsTrue(read.hasLocalChanges);
            Assert.AreEqual("RoomNew-24 Variant", read.rooms[0].prefab);
            Assert.AreEqual("ab12", read.rooms[0].hash);
            Assert.IsNull(PlaytestBuildInfo.FromJson(""), "dosyası olmayan build");
            Assert.IsNull(PlaytestBuildInfo.FromJson("{yarım"));
        }

        [Test]
        public void Events_SkipBrokenLines()
        {
            string good = PlaytestEventCodec.ToLine(new PlaytestEvent { type = PlaytestEvent.Room, roomId = 5 });

            var events = PlaytestEventCodec.Read(new[] { good, "", "bozuk", "{}", good, good.Substring(0, good.Length / 2) });

            Assert.AreEqual(2, events.Count);
            Assert.AreEqual(5, events[1].roomId);
        }

        [Test]
        public void Moves_RoundTrip_ManyBlocks()
        {
            var blocks = PlaytestMoves.Read(Write(Block(0f, 50), Block(5f, 20)));

            Assert.AreEqual(2, blocks.Count);
            Assert.AreEqual(5f, blocks[1].StartTime);
            Assert.AreEqual(20, blocks[1].Recording.Frames.Count);
            Assert.AreEqual(63, blocks[1].Recording.Frames[3].RoomId);
            Assert.AreEqual(5.3f, blocks[1].Recording.Frames[3].Position.x, 1e-4f);
        }

        [Test]
        public void Moves_HalfWrittenLastBlock_IsDropped_AtEveryLength()
        {
            int first = Write(Block(0f, 5)).Length;
            byte[] file = Write(Block(0f, 5), Block(0.5f, 5));

            for (int length = first; length < file.Length; length++)
            {
                var cut = new byte[length];
                Array.Copy(file, cut, length);
                Assert.AreEqual(1, PlaytestMoves.Read(cut).Count, $"{length} bayt");
            }
        }

        [Test]
        public void Slice_TakesLastSeconds_AcrossBlocks()
        {
            var blocks = new List<PlaytestMoveBlock> { Block(0f, 50), Block(5f, 50), Block(10f, 50) };

            GhostRecording slice = PlaytestMoves.SliceBeforeDeath(blocks, 12f, 10f, out float start);

            Assert.AreEqual(2f, start, 1e-3f);
            Assert.AreEqual(101, slice.Frames.Count);
            Assert.AreEqual(10f, slice.Duration, 1e-3f);
            Assert.AreEqual(2f, slice.Frames[0].Position.x, 1e-3f, "eskiden yeniye");
            Assert.AreEqual(12f, slice.Frames[100].Position.x, 1e-3f, "ölümden sonrası yok");
        }

        [Test]
        public void Slice_ShortLife_StopsAtPreviousDeath()
        {
            // 3.0'da ölüm, 4.0'da doğuş, 6.0'da ikinci ölüm.
            var blocks = new List<PlaytestMoveBlock> { Block(0f, 80, t => t > 2.95f && t < 3.95f || t > 5.95f) };

            GhostRecording slice = PlaytestMoves.SliceBeforeDeath(blocks, 6f, 10f, out float start);

            Assert.AreEqual(4f, start, 1e-3f);
            Assert.AreEqual(5.9f, slice.Frames[slice.Frames.Count - 1].Position.x, 1e-3f);
            Assert.IsFalse(slice.Frames.Exists(f => f.IsHidden));
        }

        [Test]
        public void Slice_DeathBeforeAnyFrameOfNewLife_DoesNotReturnOldLife()
        {
            var blocks = new List<PlaytestMoveBlock> { Block(0f, 60, t => t > 2.95f) };

            Assert.IsNull(PlaytestMoves.SliceBeforeDeath(blocks, 4f, 10f, out _));
        }

        [Test]
        public void Slice_StopsAtGapInRecording()
        {
            var blocks = new List<PlaytestMoveBlock> { Block(0f, 20), Block(5f, 20) };

            PlaytestMoves.SliceBeforeDeath(blocks, 6f, 10f, out float start);

            Assert.AreEqual(5f, start, 1e-3f);
        }

        [Test]
        public void Slice_NoFrames_IsNull()
        {
            Assert.IsNull(PlaytestMoves.SliceBeforeDeath(new List<PlaytestMoveBlock>(), 3f, 10f, out _));
        }
    }
}
