using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>Zıplama anında oynayacak gövde klibi (BA8).</summary>
    public enum JumpClip { Normal, Hop }

    /// <summary>Zıplama klibinin seçimi ve yerinde zıplamanın karesi. Saf; oyuncu ve hayalet ortak kullanır.</summary>
    public static class JumpClipMath
    {
        /// <summary>Zemine göre yatay hız bunun altındaysa "yerinde" (controller'daki Idle / Run sınırı).</summary>
        public const float StillSpeed = 0.5f;
        /// <summary>"yerinde-hava" alt klibinin kare sayısı: şeridin 2–7. kareleri.</summary>
        public const int HopFrames = 6;

        // Kare sınırları, yerçekimine karşı hız / zıplama hızı: fırlama, yükselme ×2, tepe, düşme ×2.
        private static readonly float[] FrameAbove = { 0.8f, 0.45f, 0.15f, -0.15f, -0.5f };

        /// <param name="ducking">Çömelik zıplamada gövde çömelik kalır.</param>
        /// <param name="stickDirection">Koşarken ve duvara basarken dolu: normal zıplama.</param>
        /// <param name="groundVelocityX">Zemine göre yatay hız; platformun zıplama hızı içinde değil.</param>
        public static JumpClip Pick(JumpKind kind, bool ducking, int stickDirection, float groundVelocityX) =>
            (kind == JumpKind.Ground || kind == JumpKind.Coyote) && !ducking && stickDirection == 0
            && Mathf.Abs(groundVelocityX) < StillSpeed
                ? JumpClip.Hop
                : JumpClip.Normal;

        /// <summary>Hayalette zıplama türü pozdan (mesajda yok): yerden kalkmadıysa yatay hızlı olan duvar zıplaması,
        /// dik olan tırmanma zıplaması.</summary>
        public static JumpKind PoseKind(bool fromGround, float speed, float jumpSpeed) =>
            fromGround ? JumpKind.Ground : speed > jumpSpeed * 0.4f ? JumpKind.Wall : JumpKind.Climb;

        /// <summary>Havada stick'le belirgin yatay hız oluşunca yerinde zıplama biter.</summary>
        /// <param name="velocityX">Kalkış platformunun verdiği hız düşülmüş yatay hız.</param>
        public static bool KeepsHop(int stickDirection, float velocityX) =>
            stickDirection == 0 || Mathf.Abs(velocityX) < StillSpeed;

        /// <summary>Animator'ın HopPhase değeri (0..1): dikey hıza karşılık gelen karenin başı.</summary>
        public static float HopPhase(float upSpeed, float jumpSpeed)
        {
            int frame = 0;
            while (frame < FrameAbove.Length && upSpeed <= FrameAbove[frame] * jumpSpeed) frame++;
            return frame / (float)HopFrames;
        }
    }
}
