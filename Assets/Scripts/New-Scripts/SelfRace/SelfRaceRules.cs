namespace New_Scripts.SelfRace
{
    /// <summary>Oda 25 yarışının sonucu (docs/kendine-karsi-yaris-plani.md, karar 4).</summary>
    public static class SelfRaceRules
    {
        public enum Outcome
        {
            Running,
            PlayerWon,
            GhostWon
        }

        /// <param name="raceTime">Koşu başından beri geçen süre.</param>
        /// <param name="ghostDuration">Hayaletin kaydının süresi (oda 24 koşusu).</param>
        /// <param name="playerAtFinish">Oyuncu bu karede bitişte.</param>
        /// <remarks>Aynı karede ikisi birden bitirirse oyuncu kazanır.</remarks>
        public static Outcome Evaluate(float raceTime, float ghostDuration, bool playerAtFinish)
        {
            if (playerAtFinish) return Outcome.PlayerWon;
            return raceTime >= ghostDuration ? Outcome.GhostWon : Outcome.Running;
        }
    }
}
