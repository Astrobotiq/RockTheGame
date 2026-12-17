namespace New_Scripts.Dev.Clip
{
    public enum ClipCommand { None, SaveReplay, ToggleRecord }

    /// <summary>
    /// Select basılıyken Y / B'ye basma anını komuta çevirir (saf mantık).
    /// Yalnızca "bu karede basıldı" kenarı tetikler: tuşu basılı tutmak tekrar göndermez,
    /// Y'ye önce basıp sonra Select'e basmak tetiklemez.
    /// </summary>
    public static class ClipComboDetector
    {
        public static ClipCommand Update(bool selectHeld, bool northPressedThisFrame, bool eastPressedThisFrame)
        {
            if (!selectHeld) return ClipCommand.None;
            if (northPressedThisFrame) return ClipCommand.SaveReplay;
            if (eastPressedThisFrame) return ClipCommand.ToggleRecord;
            return ClipCommand.None;
        }
    }
}
