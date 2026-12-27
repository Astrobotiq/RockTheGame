using System;
using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using New_Scripts.Playtest;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>Bir tester'ın bir oturumu (bir <c>events.jsonl</c> + <c>moves.bin</c>).</summary>
    public sealed class PlaytestSession
    {
        public string Tester;
        /// <summary>Oturum klasörünün adı (tarih-saat); aynı tester'ın oturumlarını sıralar.</summary>
        public string Name;
        public List<PlaytestEvent> Events = new List<PlaytestEvent>();
        public List<PlaytestMoveBlock> Moves = new List<PlaytestMoveBlock>();
    }

    /// <summary>Birbirine yakın ölümler; konum odanın yerelinde.</summary>
    public sealed class PlaytestDeathCluster
    {
        public Vector2 Center;
        public int Deaths;
        public int Players;
        public string Reason;
    }

    public sealed class PlaytestRoomStats
    {
        public string Scene;
        public int RoomId;
        public string Name;
        public readonly HashSet<string> Entered = new HashSet<string>();
        /// <summary>Odayı geçen tester → ilk geçişine kadar odada oynadığı süre.</summary>
        public readonly Dictionary<string, float> PassSeconds = new Dictionary<string, float>();
        /// <summary>Son oturumunu bu odada bitiren tester'lar.</summary>
        public readonly HashSet<string> Quit = new HashSet<string>();
        /// <summary>Menüden Retry dışındaki ölümler.</summary>
        public readonly List<(string tester, PlaytestEvent death)> Deaths = new List<(string, PlaytestEvent)>();
        public int Retries;
        public List<PlaytestDeathCluster> Clusters = new List<PlaytestDeathCluster>();

        public float DeathsPerPlayer => Entered.Count == 0 ? 0f : (float)Deaths.Count / Entered.Count;
        public float PassRate => Entered.Count == 0 ? 0f : (float)PassSeconds.Count / Entered.Count;

        public float MedianPassSeconds
        {
            get
            {
                if (PassSeconds.Count == 0) return float.NaN;
                float[] sorted = PassSeconds.Values.OrderBy(s => s).ToArray();
                int middle = sorted.Length / 2;
                return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) * 0.5f;
            }
        }
    }

    public sealed class PlaytestSessionSummary
    {
        public PlaytestSession Session;
        public float PlayedSeconds;
        public int RoomsSeen;
        public int Deaths;
        public PlaytestRoomStats LastRoom;
        public float LastRoomSeconds;
        public bool ClosedCleanly;
    }

    /// <summary>
    /// Playtest oturumlarından oda oda sayılar (docs/playtest-kaydi-plani.md, PK4). Çok oyunculu bölümler sayılmaz.
    /// Dosyaya ve sahneye dokunmaz.
    /// </summary>
    public sealed class PlaytestAnalysis
    {
        /// <summary>Bundan az oyuncunun girdiği odanın sayıları "az veri".</summary>
        public const int EnoughPlayers = 3;
        /// <summary>Küme yarıçapı (birim).</summary>
        public const float ClusterRadius = 2f;

        /// <summary>Oyuncu başına ölüme göre, çoktan aza.</summary>
        public List<PlaytestRoomStats> Rooms = new List<PlaytestRoomStats>();
        public readonly List<PlaytestSessionSummary> Sessions = new List<PlaytestSessionSummary>();
        public int SkippedMultiplayerScenes;

        public static PlaytestAnalysis Run(IEnumerable<PlaytestSession> sessions)
        {
            var analysis = new PlaytestAnalysis();
            var rooms = new Dictionary<(string, int, string), PlaytestRoomStats>();
            foreach (PlaytestSession session in sessions.OrderBy(s => s.Tester, StringComparer.Ordinal)
                         .ThenBy(s => s.Name, StringComparer.Ordinal))
                analysis.Add(session, rooms);

            foreach (var tester in analysis.Sessions.Where(s => s.LastRoom != null).GroupBy(s => s.Session.Tester))
                tester.Last().LastRoom.Quit.Add(tester.Key);

            foreach (PlaytestRoomStats room in rooms.Values) room.Clusters = Cluster(room.Deaths);
            analysis.Rooms = rooms.Values.OrderByDescending(r => r.DeathsPerPlayer).ThenByDescending(r => r.Entered.Count)
                .ThenBy(r => r.RoomId).ToList();
            return analysis;
        }

        private void Add(PlaytestSession session, Dictionary<(string, int, string), PlaytestRoomStats> rooms)
        {
            var summary = new PlaytestSessionSummary { Session = session };
            Sessions.Add(summary);

            // Bir "tur": oyun sahnesinin yüklenmesinden çıkışına kadar. Menüye dönüp yeniden başlayan oyuncu baştan sayılır.
            var visited = new HashSet<PlaytestRoomStats>();
            var spent = new Dictionary<PlaytestRoomStats, float>();
            var seen = new HashSet<PlaytestRoomStats>();
            string scene = "";
            bool counted = true;
            PlaytestRoomStats current = null;
            float enteredAt = 0f;

            void Leave(float t)
            {
                if (current == null) return;
                float seconds = Mathf.Max(0f, PlayedUntil(session, t) - enteredAt);
                spent.TryGetValue(current, out float before);
                spent[current] = before + seconds;
                summary.PlayedSeconds += seconds;
                summary.LastRoom = current;
                summary.LastRoomSeconds = spent[current];
            }

            foreach (PlaytestEvent e in session.Events)
            {
                switch (e.type)
                {
                    case PlaytestEvent.Scene:
                        Leave(e.t);
                        current = null;
                        visited.Clear();
                        spent.Clear();
                        scene = e.scene;
                        counted = e.mode != "multiplayer";
                        if (!counted) SkippedMultiplayerScenes++;
                        break;

                    case PlaytestEvent.Room when counted:
                        var key = (scene, e.roomId, e.room);
                        if (!rooms.TryGetValue(key, out PlaytestRoomStats next))
                            rooms[key] = next = new PlaytestRoomStats { Scene = scene, RoomId = e.roomId, Name = e.room };
                        Leave(e.t);
                        // Geçmek: bu turda daha önce girilmemiş bir odaya çıkmak. Geri dönüş geçiş değildir.
                        if (visited.Add(next) && current != null && !current.PassSeconds.ContainsKey(session.Tester))
                            current.PassSeconds[session.Tester] = spent[current];
                        next.Entered.Add(session.Tester);
                        seen.Add(next);
                        current = next;
                        enteredAt = e.t;
                        break;

                    case PlaytestEvent.Death when counted && current != null:
                        if (e.cause == PlayerHealth.CauseRetry)
                        {
                            current.Retries++;
                            break;
                        }
                        current.Deaths.Add((session.Tester, e));
                        summary.Deaths++;
                        break;

                    case PlaytestEvent.End:
                        summary.ClosedCleanly = true;
                        break;
                }
            }

            Leave(EndTime(session));
            summary.RoomsSeen = seen.Count;
        }

        /// <summary>Oturumun son anı: çökmede son olaydan sonra yalnız hareket kaydı vardır.</summary>
        private static float EndTime(PlaytestSession session)
        {
            float end = session.Events.Count > 0 ? session.Events[session.Events.Count - 1].t : 0f;
            foreach (PlaytestMoveBlock block in session.Moves) end = Mathf.Max(end, BlockEnd(block));
            return end;
        }

        /// <summary><paramref name="t"/> anına kadar oynanan son an: ana menüde saat işler ama hareket yazılmaz.</summary>
        private static float PlayedUntil(PlaytestSession session, float t)
        {
            if (session.Moves.Count == 0) return t;
            float last = 0f;
            foreach (PlaytestMoveBlock block in session.Moves)
                if (block.StartTime <= t) last = Mathf.Max(last, Mathf.Min(t, BlockEnd(block)));
            return last;
        }

        private static float BlockEnd(PlaytestMoveBlock block) =>
            block.StartTime + block.Recording.Frames.Count * block.Recording.FrameInterval;

        /// <summary>
        /// En kalabalık noktadan başlayarak yarıçap içindeki ölümleri toplar. Zincirleme birleştirme yok: uzun bir diken
        /// sırası tek küme olmaz.
        /// </summary>
        public static List<PlaytestDeathCluster> Cluster(IReadOnlyList<(string tester, PlaytestEvent death)> deaths)
        {
            var clusters = new List<PlaytestDeathCluster>();
            var left = deaths.ToList();
            while (left.Count > 0)
            {
                List<(string tester, PlaytestEvent death)> best = null;
                foreach (var seed in left)
                {
                    var near = left.Where(d => Vector2.Distance(Point(d.death), Point(seed.death)) <= ClusterRadius).ToList();
                    if (best == null || near.Count > best.Count) best = near;
                }

                Vector2 sum = Vector2.zero;
                foreach (var d in best) sum += Point(d.death);
                clusters.Add(new PlaytestDeathCluster
                {
                    Center = sum / best.Count,
                    Deaths = best.Count,
                    Players = best.Select(d => d.tester).Distinct().Count(),
                    Reason = MostCommonReason(best.Select(d => d.death))
                });
                left.RemoveAll(best.Contains);
            }
            return clusters;
        }

        public static string MostCommonReason(IEnumerable<PlaytestEvent> deaths) =>
            deaths.GroupBy(Reason).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => g.Key).FirstOrDefault() ?? "";

        public static string Reason(PlaytestEvent death) => death.cause switch
        {
            PlayerHealth.CauseHazard => string.IsNullOrEmpty(death.killer) ? "tehlike" : death.killer,
            PlayerHealth.CauseSun => "güneş saati",
            PlayerHealth.CauseGhostWon => "kayıt hayaleti kazandı",
            _ => "bilinmiyor"
        };

        private static Vector2 Point(PlaytestEvent death) => new Vector2(death.x, death.y);
    }
}
