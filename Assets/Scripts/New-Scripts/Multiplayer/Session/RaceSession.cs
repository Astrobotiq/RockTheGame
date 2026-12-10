using System;
using System.Collections.Generic;
using System.Linq;
using New_Scripts.Multiplayer.Messages;
using UnityEngine;

namespace New_Scripts.Multiplayer.Session
{
    /// <summary>
    /// Yarış ve birlikte modlarının kuralları; ağ ve Unity bilmez.
    /// Yerel olay metotları karşıya gidecek mesajları liste olarak döndürür; karşıdan gelenler Receive ile verilir.
    /// </summary>
    public sealed class RaceSession
    {
        private readonly HashSet<int> _capturedRooms = new HashSet<int>();
        private int _lastTrapId;

        public RaceMode Mode { get; }
        public int LocalRoomId { get; private set; }
        public int LocalFlagCount { get; private set; }
        public IReadOnlyCollection<int> LocalCapturedRoomIds => _capturedRooms;
        public bool LocalFinished { get; private set; }
        /// <summary>Harcanmamış dash tuzağı hakkı (öndeyken alınan her 3. bayrak bir hak; birikir).</summary>
        public int LocalTrapCharges { get; private set; }
        /// <summary>Yerel oyuncunun son 3. bayrağı ceza yerine tuzak hakkı verdi (HUD ceza bandını göstermez).</summary>
        public bool LocalEarnedTrap { get; private set; }
        /// <summary>Rakibin son 3. bayrağıyla ceza gelmedi, yani tuzak hakkı aldı.</summary>
        public bool OpponentEarnedTrap { get; private set; }

        /// <summary>
        /// Oda kimliğinden komşu kimlikleri (iki taraf aynı sahneyi oynar, rakibinki de buradan okunur).
        /// Boşsa her oda ana yolda sayılır.
        /// </summary>
        public Func<int, IEnumerable<int>> NeighborRoomsOf { get; set; }

        /// <summary>0 = henüz bilinmiyor.</summary>
        public int OpponentRoomId { get; private set; }
        public int OpponentFlagCount { get; private set; }
        public bool OpponentFinished { get; private set; }
        public float OpponentElapsedSeconds { get; private set; }

        /// <summary>
        /// Rakip ceza yolladı ve ceza bu oyuncuya işliyor. Hedef oda burada verilmez: ceza oda geçişi ya da respawn
        /// bitene kadar bekletilebilir; uygulayan taraf o an TryGetPenaltyTarget ile hedefi okur.
        /// </summary>
        public event Action PenaltyReceived;
        public event Action<int> OpponentRoomChanged;
        public event Action<int> OpponentFlagCountChanged;
        /// <summary>Rakip yarışı bitirdi; argüman rakibin süresi.</summary>
        public event Action<float> OpponentFinishedRace;

        /// <summary>Rakip bu oyuncunun dünyasına dash tuzağı kurdu.</summary>
        public event Action<DashTrapMessage> TrapReceived;
        /// <summary>Yolladığımız tuzak rakibi öldürdü; argüman tuzak kimliği.</summary>
        public event Action<int> OpponentSprungTrap;

        public RaceSession(RaceMode mode, int startRoomId = RaceRules.FirstRoomId)
        {
            Mode = mode;
            LocalRoomId = startRoomId;
        }

        /// <summary>Kayıttan yerel durumu geri yükler (devam etme). Mesaj üretmez; rakibe ProgressSync ile bildirilir.</summary>
        public void RestoreLocal(int roomId, int flagCount, IEnumerable<int> capturedRoomIds)
        {
            LocalRoomId = roomId;
            LocalFlagCount = flagCount;
            _capturedRooms.Clear();
            if (capturedRoomIds != null)
                foreach (int id in capturedRoomIds) _capturedRooms.Add(id);
        }

        public IReadOnlyList<IRaceMessage> OnLocalRoomEntered(int roomId)
        {
            if (LocalFinished || roomId == LocalRoomId) return Array.Empty<IRaceMessage>();

            LocalRoomId = roomId;
            return new IRaceMessage[] { new RoomEnteredMessage { RoomId = roomId } };
        }

        public IReadOnlyList<IRaceMessage> OnLocalFlagReached(int roomId)
        {
            if (LocalFinished || Mode != RaceMode.Race || !_capturedRooms.Add(roomId))
                return Array.Empty<IRaceMessage>();

            LocalFlagCount++;
            var sent = new List<IRaceMessage> { new FlagCapturedMessage { RoomId = roomId, NewCount = LocalFlagCount } };

            if (LocalFlagCount >= RaceRules.FlagsPerPenalty)
            {
                LocalFlagCount = 0;
                LocalEarnedTrap = IsLocalAhead();
                if (LocalEarnedTrap) LocalTrapCharges++;
                // Önde değilse ceza her zaman yollanır; boşa gidip gitmediğine alıcı karar verir (ilk odadaysa işlemez).
                // Burada bilinen oda eski olabilir (RoomEntered yolda); TargetRoomId yalnız bilgi.
                else sent.Add(new PenaltyMessage { TargetRoomId = Math.Max(0, OpponentRoomId - 1) });
            }

            return sent;
        }

        /// <summary>Karar 3. bayrak anında verilir; rakibin odası bilinmiyorsa önde sayılmaz.</summary>
        private bool IsLocalAhead() => OpponentRoomId > 0 && Rank(LocalRoomId) > Rank(OpponentRoomId);

        private int Rank(int roomId) => RaceRules.ProgressRank(roomId, NeighborRoomsOf?.Invoke(roomId));

        /// <summary>Bir tuzak hakkı harcayıp yollanacak mesajı üretir; hak yoksa boş.</summary>
        public IReadOnlyList<IRaceMessage> CreateDashTrap(int roomId, Vector2 start, Vector2 end)
        {
            if (LocalFinished || LocalTrapCharges <= 0) return Array.Empty<IRaceMessage>();

            LocalTrapCharges--;
            return new IRaceMessage[]
            {
                new DashTrapMessage { TrapId = ++_lastTrapId, RoomId = roomId, Start = start, End = end }
            };
        }

        public IReadOnlyList<IRaceMessage> OnLocalFinished(float elapsedSeconds)
        {
            if (LocalFinished) return Array.Empty<IRaceMessage>();

            LocalFinished = true;
            return new IRaceMessage[] { new FinishedMessage { ElapsedSeconds = elapsedSeconds } };
        }

        public ProgressSyncMessage CreateProgressSync(float elapsedSeconds)
        {
            return new ProgressSyncMessage
            {
                RoomId = LocalRoomId,
                FlagCount = LocalFlagCount,
                CapturedRoomIds = _capturedRooms.OrderBy(id => id).ToArray(),
                ElapsedSeconds = elapsedSeconds
            };
        }

        /// <summary>
        /// Rakipten gelen mesajı işler. Rakibin odası yalnız güvenilir mesajlardan (RoomEntered, ProgressSync) alınır:
        /// Snapshot güvenilmez kanalda gelir ve RoomEntered'a göre sırasız olabilir. Hello ve Snapshot burada yok sayılır.
        /// </summary>
        public void Receive(IRaceMessage message)
        {
            switch (message)
            {
                case RoomEnteredMessage room:
                    SetOpponentRoom(room.RoomId);
                    break;
                case FlagCapturedMessage flag:
                    // Gönderen 3. bayrakta kendi sayacını sıfırladı; buradaki kopya da sıfırlanır (HUD önce 3'ü görür).
                    SetOpponentFlagCount(flag.NewCount);
                    if (flag.NewCount >= RaceRules.FlagsPerPenalty)
                    {
                        SetOpponentFlagCount(0);
                        // Ceza geliyorsa hemen ardından gelir (güvenilir, sıralı) ve bunu geri alır.
                        OpponentEarnedTrap = true;
                    }
                    break;
                case PenaltyMessage _:
                    OpponentEarnedTrap = false;
                    // Hedefi alıcı belirler: gecikme sırasında oda değişmiş olabilir, gönderenin TargetRoomId'si yalnız bilgi.
                    if (TryGetPenaltyTarget(out _)) PenaltyReceived?.Invoke();
                    break;
                case DashTrapMessage trap:
                    if (Mode == RaceMode.Race && !LocalFinished) TrapReceived?.Invoke(trap);
                    break;
                case TrapSprungMessage sprung:
                    OpponentSprungTrap?.Invoke(sprung.TrapId);
                    break;
                case ProgressSyncMessage sync:
                    SetOpponentRoom(sync.RoomId);
                    SetOpponentFlagCount(sync.FlagCount);
                    break;
                case FinishedMessage finished:
                    if (OpponentFinished) break;
                    OpponentFinished = true;
                    OpponentElapsedSeconds = finished.ElapsedSeconds;
                    OpponentFinishedRace?.Invoke(finished.ElapsedSeconds);
                    break;
            }
        }

        /// <summary>
        /// Cezanın şu an uygulanacağı oda: yerel oyuncunun o anki odasının bir öncesi. Birlikte modunda, yarışı bitirmişken
        /// ya da ilk odadayken ceza işlemez ve false döner.
        /// </summary>
        public bool TryGetPenaltyTarget(out int roomId)
        {
            roomId = LocalRoomId - 1;
            return Mode == RaceMode.Race && !LocalFinished && LocalRoomId > RaceRules.FirstRoomId;
        }

        /// <summary>
        /// TryGetPenaltyTarget ile aynı kapı; hedef oda grafiğinden bulunur (RaceRules.PreviousRoomId), yan odada da doğru.
        /// </summary>
        public bool TryGetPenaltyTarget(IEnumerable<int> localNeighborRoomIds, out int roomId)
        {
            bool applies = TryGetPenaltyTarget(out roomId);
            roomId = RaceRules.PreviousRoomId(LocalRoomId, localNeighborRoomIds);
            return applies;
        }

        private void SetOpponentRoom(int roomId)
        {
            if (roomId == OpponentRoomId) return;
            OpponentRoomId = roomId;
            OpponentRoomChanged?.Invoke(roomId);
        }

        private void SetOpponentFlagCount(int count)
        {
            if (count == OpponentFlagCount) return;
            OpponentFlagCount = count;
            OpponentFlagCountChanged?.Invoke(count);
        }
    }
}
