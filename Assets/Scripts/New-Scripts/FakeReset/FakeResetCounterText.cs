namespace New_Scripts.FakeReset
{
    /// <summary>Sayaç rakamının metni (saf, EditMode'da sınanır).</summary>
    public static class FakeResetCounterText
    {
        /// <summary>Şaka açığa çıkınca sayaç "—" olarak kalır (varsayım, plan açık soru 2).</summary>
        public const string RevealedText = "—";

        public static string Format(int remaining, FakeResetPhase phase) =>
            phase == FakeResetPhase.Revealed ? RevealedText : remaining.ToString();
    }
}
