using System;
using System.Collections.Generic;
using System.Linq;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Playtest;
using New_Scripts.SelfRace;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>Kayıttaki bir ölüm, hangi oturumdan ve sahneden olduğuyla.</summary>
    public sealed class PlaytestDeath
    {
        public PlaytestSession Session;
        public string Scene;
        public PlaytestEvent Event;
    }

    /// <summary>Ölümden önceki hareketi sahneye oturtur (docs/systems/playtest-kaydi.md).</summary>
    public static class PlaytestReplay
    {
        /// <summary>İzlenen süre (saniye).</summary>
        public const float Seconds = 10f;

        /// <summary>Tek kişilik bölümlerdeki ölümler, kayıt sırasıyla.</summary>
        public static List<PlaytestDeath> Deaths(IEnumerable<PlaytestSession> sessions)
        {
            var deaths = new List<PlaytestDeath>();
            foreach (PlaytestSession session in sessions)
            {
                string scene = "";
                bool counted = true;
                foreach (PlaytestEvent e in session.Events)
                {
                    if (e.type == PlaytestEvent.Scene)
                    {
                        scene = e.scene;
                        counted = e.mode != "multiplayer";
                    }
                    else if (e.type == PlaytestEvent.Death && counted)
                        deaths.Add(new PlaytestDeath { Session = session, Scene = scene, Event = e });
                }
            }
            return deaths;
        }

        /// <summary>
        /// Son <see cref="Seconds"/> saniye, dünya koordinatında; son kare tam ölüm noktasıdır. Kareler ara değer alınmadan
        /// önce çevrilir, çünkü bu süre iki odaya yayılabilir. Sahnede olmayan bir odadan önceki kareler atılır.
        /// Hareket kaydı ya da ölüm odası yoksa null.
        /// </summary>
        /// <param name="room">Oda kimliğinden sahnedeki oda; yoksa null.</param>
        public static GhostRecording ToWorld(PlaytestDeath death, Func<int, Transform> room)
        {
            Transform deathRoom = room(death.Event.roomId);
            if (deathRoom == null) return null;
            GhostRecording slice = PlaytestMoves.SliceBeforeDeath(death.Session.Moves, death.Event.t, Seconds, out _);
            if (slice == null) return null;

            var world = new GhostRecording(slice.FrameInterval);
            foreach (RecordedFrame local in slice.Frames)
            {
                Transform frameRoom = room(local.RoomId);
                if (frameRoom == null)
                {
                    world.Frames.Clear();
                    continue;
                }
                RecordedFrame frame = local;
                frame.Position = RoomSpace.ToWorld(frameRoom, frame.Position);
                if (frame.LeftAnchor.HasValue) frame.LeftAnchor = RoomSpace.ToWorld(frameRoom, frame.LeftAnchor.Value);
                if (frame.RightAnchor.HasValue) frame.RightAnchor = RoomSpace.ToWorld(frameRoom, frame.RightAnchor.Value);
                world.Frames.Add(frame);
            }
            if (world.Frames.Count == 0) return null;

            RecordedFrame last = world.Frames[world.Frames.Count - 1];
            last.Position = DeathPoint(death, deathRoom);
            world.Frames.Add(last);
            world.Duration = (world.Frames.Count - 1) * world.FrameInterval;
            return world;
        }

        /// <summary>Kayıttan poz; ışınlanma sınırı kaydın kare aralığına göre (15 Hz'de hızlı dash 3 birimi aşar).</summary>
        public static bool TrySample(GhostRecording recording, float time, out GhostPose pose) =>
            GhostRecordingSampler.TrySample(recording, time, out pose,
                GhostRecordingSampler.TeleportDistance * Mathf.Max(1f, recording.FrameInterval * GhostRecorder.DefaultFrameRate));

        public static Vector2 DeathPoint(PlaytestDeath death, Transform room) =>
            RoomSpace.ToWorld(room, new Vector2(death.Event.x, death.Event.y));

        /// <summary>
        /// Oda, kaydın build'inden beri değişti mi. Odanın prefab'ı build bilgisinde yoksa null (bilinmiyor).
        /// </summary>
        /// <param name="hashOf">Prefab adından bugünkü özet; prefab yoksa null.</param>
        public static bool? RoomChanged(PlaytestBuildInfo build, string roomName, Func<string, string> hashOf)
        {
            // Sahnedeki oda prefab'ın adını " Variant" eki olmadan taşıyabilir.
            PlaytestRoomHash recorded = build?.rooms.FirstOrDefault(r => r.prefab == roomName)
                                        ?? build?.rooms.FirstOrDefault(r => r.prefab == roomName + " Variant");
            string now = recorded != null ? hashOf(recorded.prefab) : null;
            return now == null ? (bool?)null : now != recorded.hash;
        }
    }
}
