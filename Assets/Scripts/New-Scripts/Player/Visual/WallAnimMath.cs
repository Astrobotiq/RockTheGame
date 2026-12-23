using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>Duvar animasyonlarının saf hesapları (BA3); oyuncu ve hayalet ortak kullanır.</summary>
    public static class WallAnimMath
    {
        /// <summary>
        /// Bir tırmanma döngüsünde (8 kare) gövdenin yükseldiği yol. His değeri, gamepad ile karar verilir. Stüdyodaki
        /// ayak yolu 0.875 birim (21 px), ama oyundaki tırmanma hızlarında saniyede 59–104 kare eder: kareler atlanır,
        /// ayaklar titrer. 3 birimde yukarı ~17, aşağı ~30 kare/sn; ayaklar duvarda biraz kayar.
        /// </summary>
        public const float ClimbCycleDistance = 3f;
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
