namespace New_Scripts.Multiplayer.Session
{
    /// <summary>Yarış kurallarının sabitleri (docs/systems/multiplayer.md → "Kararlar").</summary>
    public static class RaceRules
    {
        /// <summary>Bu kadar bayrak toplayan oyuncu rakibini bir oda geri gönderir; sayaç sıfırlanır.</summary>
        public const int FlagsPerPenalty = 3;

        /// <summary>İlk odanın RoomId'si. Bu odadaki oyuncuya ceza işlemez.</summary>
        public const int FirstRoomId = 1;

        /// <summary>
        /// Kimin önde olduğunu karşılaştırmak için odanın sırası: ana yolda RoomId; yan oda (RoomId − 1 komşusu değil,
        /// daha küçük bir komşusu var) asıldığı odayla aynı sayılır (22 = 11).
        /// </summary>
        public static int ProgressRank(int roomId, System.Collections.Generic.IEnumerable<int> neighborRoomIds)
        {
            int lower = 0;
            if (neighborRoomIds != null)
                foreach (int id in neighborRoomIds)
                {
                    if (id == roomId - 1) return roomId;
                    if (id < roomId && id > lower) lower = id;
                }
            return lower > 0 ? lower : roomId;
        }

        /// <summary>
        /// Cezada gidilecek oda: RoomId − 1 komşuysa o (ana yol); değilse komşular içinde bu odadan küçük en büyük kimlik
        /// (yan oda: RoomNew-22'nin öncesi 11). Komşu bilgisi yoksa RoomId − 1.
        /// </summary>
        public static int PreviousRoomId(int currentRoomId, System.Collections.Generic.IEnumerable<int> neighborRoomIds)
        {
            int best = 0;
            if (neighborRoomIds != null)
                foreach (int id in neighborRoomIds)
                {
                    if (id == currentRoomId - 1) return id;
                    if (id < currentRoomId && id > best) best = id;
                }
            return best > 0 ? best : currentRoomId - 1;
        }
    }
}
