using System;
using System.Collections.Generic;
using System.IO;
using New_Scripts.SelfRace;

namespace New_Scripts.Playtest
{
    /// <summary>Art arda birkaç saniyelik hareket; i. kare <c>StartTime + i * FrameInterval</c> anındadır.</summary>
    public sealed class PlaytestMoveBlock
    {
        public float StartTime { get; }
        public GhostRecording Recording { get; }

        public PlaytestMoveBlock(float startTime, GhostRecording recording)
        {
            StartTime = startTime;
            Recording = recording ?? throw new ArgumentNullException(nameof(recording));
        }
    }

    /// <summary><c>moves.bin</c>: her blok kayıt uzunluğu (int32), başlangıç anı (float), <see cref="GhostRecordingCodec"/> verisi.</summary>
    public static class PlaytestMoves
    {
        private const int HeaderBytes = sizeof(int) + sizeof(float);

        /// <summary>Bloğu akışın sonuna tek yazmayla ekler.</summary>
        public static void Write(Stream stream, PlaytestMoveBlock block)
        {
            byte[] data = GhostRecordingCodec.Encode(block.Recording);
            using var buffer = new MemoryStream(HeaderBytes + data.Length);
            using var w = new BinaryWriter(buffer);
            w.Write(data.Length);
            w.Write(block.StartTime);
            w.Write(data);
            w.Flush();
            stream.Write(buffer.GetBuffer(), 0, (int)buffer.Length);
        }

        /// <summary>Yarım kalan son bloğu atar; uzunluğu sağlam ama içi bozuk bloğu atlar.</summary>
        public static List<PlaytestMoveBlock> Read(byte[] file)
        {
            var blocks = new List<PlaytestMoveBlock>();
            using var stream = new MemoryStream(file);
            using var r = new BinaryReader(stream);
            while (stream.Length - stream.Position >= HeaderBytes)
            {
                int length = r.ReadInt32();
                float start = r.ReadSingle();
                if (length <= 0 || length > stream.Length - stream.Position) break;
                GhostRecording recording = GhostRecordingCodec.Decode(r.ReadBytes(length));
                if (recording != null) blocks.Add(new PlaytestMoveBlock(start, recording));
            }
            return blocks;
        }

        /// <summary>
        /// Ölümden önceki son <paramref name="seconds"/> saniye, yalnız o hayattan: önceki ölümün gizli karesinde ya da
        /// kayıttaki bir boşlukta (ör. ana menü) durur. O hayattan hiç kare yoksa null.
        /// </summary>
        /// <param name="blocks">Zaman sırasındaki bloklar.</param>
        /// <param name="startTime">Dönen kaydın ilk karesinin oturum saati.</param>
        public static GhostRecording SliceBeforeDeath(IReadOnlyList<PlaytestMoveBlock> blocks, float deathTime, float seconds,
            out float startTime)
        {
            const float epsilon = 1e-3f;
            var frames = new List<RecordedFrame>();
            float interval = 0f;
            startTime = deathTime;

            for (int b = blocks.Count - 1; b >= 0; b--)
            {
                GhostRecording recording = blocks[b].Recording;
                for (int i = recording.Frames.Count - 1; i >= 0; i--)
                {
                    float time = blocks[b].StartTime + i * recording.FrameInterval;
                    if (time > deathTime + epsilon) continue;
                    if (time < deathTime - seconds - epsilon) return Build(frames, interval);

                    // Ölüm anına düşen kare ölümden hemen sonra yazılmış olabilir; ondan eski gizli kare önceki ölümdür.
                    if (recording.Frames[i].IsHidden)
                    {
                        if (frames.Count == 0 && time > deathTime - recording.FrameInterval) continue;
                        return Build(frames, interval);
                    }

                    if (frames.Count > 0 && startTime - time > 2f * recording.FrameInterval) return Build(frames, interval);

                    interval = recording.FrameInterval;
                    startTime = time;
                    frames.Add(recording.Frames[i]);
                }
            }
            return Build(frames, interval);
        }

        private static GhostRecording Build(List<RecordedFrame> newestFirst, float interval)
        {
            if (newestFirst.Count == 0) return null;
            newestFirst.Reverse();
            var recording = new GhostRecording(interval) { Duration = (newestFirst.Count - 1) * interval };
            recording.Frames.AddRange(newestFirst);
            return recording;
        }
    }
}
