namespace New_Scripts.Player
{
    /// <summary>
    /// Celeste'in hareket sabitleri (Celeste piksel birimi, açık kaynak Player.cs) ve RTG birimine çevirisi.
    /// Celeste'te tile 8 px, RTG'de 1 birim; üstüne <see cref="PlayerStatsSO.CelesteScale"/> çarpılır
    /// (docs/hareket-yeniden-yazim-plani.md §3.0). Süreler, oranlar ve dayanıklılık birimi ölçeklenmez.
    /// </summary>
    public static class CelesteReference
    {
        public const float PixelsPerTile = 8f;

        /// <summary>Tam zıplamayı 3.5 tile'dan RTG'nin 4 biriminine taşıyan ölçek.</summary>
        public const float DefaultScale = 4f / 3.5f;

        // Koşu
        public const float MaxRun = 90f;
        public const float RunAccel = 1000f;
        public const float RunReduce = 400f;
        public const float AirMult = 0.65f;

        // Zıplama ve düşüş
        public const float JumpSpeed = 105f;
        public const float VarJumpTime = 0.2f;
        public const float Gravity = 900f;
        public const float HalfGravThreshold = 40f;
        public const float JumpHBoost = 40f;
        public const float MaxFall = 160f;
        public const float FastMaxFall = 240f;
        public const float FastMaxAccel = 300f;

        // Dash
        public const float DashSpeed = 240f;
        public const float DashTime = 0.15f;
        public const float EndDashSpeed = 160f;
        public const float EndDashUpMult = 0.75f;
        public const float DashBufferTime = 0.08f;
        public const float DashRefillCooldown = 0.1f;

        // Duvar
        public const float WallSlideStartMax = 20f;
        public const float WallSlideTime = 1.2f;
        public const float ClimbUpSpeed = 45f;
        public const float ClimbDownSpeed = 80f;
        public const float ClimbMaxStamina = 110f;
        public const float ClimbUpCost = 100f / 2.2f;
        public const float ClimbStillCost = 100f / 10f;
        public const float ClimbJumpCost = 110f / 4f;
        public const float ClimbTiredThreshold = 20f;
        public const float ClimbJumpBoostTime = 0.2f;
        public const float WallJumpForceTime = 0.16f;
        public const float WallJumpHSpeed = MaxRun + JumpHBoost;
        public const float WallJumpCheckDist = 3f;
        public const float ClimbHopX = 100f;
        public const float ClimbHopY = 120f;
        public const float ClimbHopForceTime = 0.2f;

        // Çömelme
        public const float DuckFriction = 500f;
        public const float DuckCorrectCheck = 4f;
        public const float DuckCorrectSlide = 50f;

        // İleri teknikler
        public const float SuperJumpH = 260f;
        public const float SuperWallJumpSpeed = 160f;
        public const float SuperWallJumpH = MaxRun + JumpHBoost * 2f;
        public const float SuperWallJumpVarTime = 0.25f;
        public const float DuckSuperJumpXMult = 1.25f;
        public const float DuckSuperJumpYMult = 0.5f;

        // Yay (launch pad): Celeste Spring.SuperBounce / SideBounce (değerler Celeste kaynağından hatırlanan; His kararı)
        public const float SpringSpeed = 185f;
        public const float SpringForceTime = 0.3f;

        /// <summary>Celeste piksel cinsinden bir uzunluk, hız ya da ivmeyi RTG birimine çevirir.</summary>
        public static float ToUnits(float pixels, float scale) => pixels / PixelsPerTile * scale;
    }
}
