namespace New_Scripts.Player
{
    /// <summary>
    /// Tutunma kuralları (Celeste StClimb; bozulmamali-davranislar.md W1, W10). Saf: test edilebilir.
    /// </summary>
    public static class ClimbMath
    {
        /// <summary>
        /// W1: dayanıklılık yapılana göre harcanır (saniye başına). Yukarı tırmanmak <paramref name="upCost"/>,
        /// sabit durmak <paramref name="stillCost"/>, aşağı inmek bedava. <paramref name="moveUp"/>: +1 yukarı, 0, −1 aşağı.
        /// </summary>
        public static float CostPerSecond(int moveUp, float upCost, float stillCost) =>
            moveUp > 0 ? upCost : moveUp == 0 ? stillCost : 0f;

        /// <summary>Tırmanma hızı ("yukarı" uzayında): yukarı <paramref name="upSpeed"/>, aşağı −<paramref name="downSpeed"/>, boşta 0.</summary>
        public static float Velocity(int moveUp, float upSpeed, float downSpeed) =>
            moveUp > 0 ? upSpeed : moveUp < 0 ? -downSpeed : 0f;

        /// <summary>W5: tutunurken zıplama. Stick dijital olarak duvardan uzaksa duvar zıplaması, değilse tırmanma zıplaması.</summary>
        public static bool IsWallJump(int moveX, int wallDirection) => moveX != 0 && moveX == -wallDirection;

        /// <summary>
        /// W14 (Celeste wallBoost): stick boşken yapılan tırmanma zıplamasından sonra iade penceresi açılır, yön duvardan uzağa.
        /// Stick duvara doğru ya da uzaktaysa pencere yok (0).
        /// </summary>
        public static int WallBoostDirection(int moveX, int wallDirection) => moveX == 0 ? -wallDirection : 0;

        /// <summary>W14: pencere açıkken stick o yöne basılırsa zıplama duvar zıplamasına döner.</summary>
        public static bool TriggersWallBoost(float boostTimer, int boostDirection, int moveX) =>
            boostTimer > 0f && boostDirection != 0 && moveX == boostDirection;

        /// <summary>W13: stick yatay basılıysa duvar zıplamasında yatay girdi kilitlenir; boşsa kilit yok (neutral jump).</summary>
        public static float WallJumpForceTime(int moveX, float forceTime) => moveX != 0 ? forceTime : 0f;

        /// <summary>W15: kenar bulunmuşken (tepesi güvenli) yukarı tırmanmak otomatik climb hop'tur.</summary>
        public static bool ShouldHop(bool ledgeDetected, int moveUp) => ledgeDetected && moveUp > 0;

        /// <summary>
        /// W15 hop bekleme (Celeste hopWaitX): gövde hâlâ duvarın yanındayken yatay hız verilmez. Düşmeye başlarsa iptal
        /// (−1), önü açıldıysa yatay hız verilir (1), yoksa beklenir (0). <paramref name="up"/> "yukarı" uzayında.
        /// </summary>
        public static int HopWaitStep(float up, bool wallAhead) => up < 0f ? -1 : wallAhead ? 0 : 1;

        /// <summary>
        /// W10: iki bumper'dan herhangi biri basılıysa hangi duvar tutulur. Önce baktığı yöndeki, yoksa diğer taraftaki;
        /// hiçbiri yoksa 0. <paramref name="canGrab"/>: o yönde tutulabilir duvar var mı.
        /// </summary>
        public static int GrabDirection(bool grabHeld, int facing, System.Func<int, bool> canGrab)
        {
            if (!grabHeld) return 0;
            int first = facing < 0 ? -1 : 1;
            if (canGrab(first)) return first;
            if (canGrab(-first)) return -first;
            return 0;
        }
    }
}
