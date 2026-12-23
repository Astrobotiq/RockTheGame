using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>Duvar animasyonlarının saf hesapları (BA3); oyuncu ve hayalet ortak kullanır.</summary>
    public static class WallAnimMath
    {
        /// <summary>
        /// Bir tırmanma döngüsünde (8 kare) gövdenin yükseldiği yol. Poz Stüdyosu <c>climbKeys</c>: basan ayak 4 karede
        /// 46'dan 56.5 px'e iner (10.5 px), döngüde iki basış var: 21 px, 24 px = 1 birim.
        /// </summary>
        public const float ClimbCycleDistance = 21f / 24f;
        /// <summary>Duvar boyunca hız bunun altındaysa tırmanmıyor, duruyor.</summary>
        public const float StillSpeed = 0.1f;
        /// <summary>Şeritte duvar x = 46'da, kare merkezi 32'de.</summary>
        public const float SpriteWallDistance = (46f - 32f) / 24f;
        /// <summary>Gövde merkezinden duvar yüzeyine: çarpışma kutusunun yarısı + <c>WallSnapSafetyOffset</c>.</summary>
        public const float WallFaceDistance = 0.5f + 0.02f;

        /// <param name="alongWall">Duvara göre hız, + = karakterin yukarısı. Aşağı inerken faz geri gider.</param>
        public static float AdvanceClimbPhase(float phase, float alongWall, float deltaTime) =>
            Mathf.Repeat(phase + alongWall * deltaTime / ClimbCycleDistance, 1f);

        public static bool IsClimbMoving(float alongWall) => Mathf.Abs(alongWall) > StillSpeed;

        /// <summary>
        /// Gövde ve gözleri taşıyan Squash objesinin duvardaki yerel x'i: sprite'ın ayakları duvar yüzeyine değsin.
        /// </summary>
        /// <param name="localSide">Duvarın görsel kökteki yönü: flipX kapalıyken +1, açıkken −1.</param>
        /// <param name="bodyLocalX">Gövde sprite'ının Squash altındaki yerel x'i.</param>
        public static float SquashOffsetX(int localSide, float bodyLocalX) =>
            localSide * (WallFaceDistance - SpriteWallDistance) - bodyLocalX;
    }
}
