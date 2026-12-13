namespace New_Scripts.Multiplayer
{
    /// <summary>
    /// Ağ protokolünün sabitleri. Sürüm, mesaj biçimi değiştiğinde artırılır;
    /// farklı sürümdeki iki oyun birbirine bağlanmaz (docs/systems/multiplayer.md).
    /// </summary>
    public static class RaceProtocol
    {
        public const ushort Version = 11; // 11: Snapshot gövde ölçeği (KH8); 10: mesaj biçimi aynı, sallanma dünya yerçekiminde, sapan fırlatışı yerçekimsiz sabit mesafe (KY, kanca v3; eski ve yeni sürüm aynı odada farklı oynar); 9: mesaj biçimi aynı, hareket fiziği Celeste'e geçti (CM14; eski ve yeni sürüm aynı odada farklı oynar); 2: ReadyMessage (MP 7), 3: Hello.Resume (MP 8), 4: Snapshot taşıyıcı/node + DeathMessage (MPG2), 5: LeaveMessage (MPP2), 6: Snapshot.InBubble (BB6), 7: DashTrap + TrapSprung (DT2), 8: Snapshot yerçekimi + dash/sapan hakkı (HG4)
        public const int MaxPlayerNameLength = 32;
    }
}
