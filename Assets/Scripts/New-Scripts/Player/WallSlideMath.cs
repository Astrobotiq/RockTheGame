using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Duvar kayması (Celeste StNormal; bozulmamali-davranislar.md W11). Kayma bir durum değil, havadaki düşüş sınırının
    /// duvara basarken daralmasıdır: zorla düşürme yok, süre bitince sınır normal düşüşe varmış olur.
    /// Hızlar "yukarı" uzayında (+ yerçekimine karşı).
    /// </summary>
    public static class WallSlideMath
    {
        /// <summary>
        /// Kayıyor mu: stick dijital olarak bir duvara doğru (<paramref name="wallTowardMoveX"/>), stick yerçekimi yönüne
        /// basılmıyor (hızlı düşüş kaymayı iptal eder), yükselmiyor ve kayma süresi bitmemiş.
        /// </summary>
        public static bool ShouldSlide(float up, int moveX, bool stickTowardGravity, bool wallTowardMoveX, float slideTimer) =>
            moveX != 0 && wallTowardMoveX && !stickTowardGravity && up <= 0f && slideTimer > 0f;

        /// <summary>Kayarken düşüş sınırı: süre doluyken <paramref name="startMax"/>, süre azaldıkça <paramref name="maxFall"/>'a açılır.</summary>
        public static float MaxFall(float slideTimer, float slideTime, float startMax, float maxFall) =>
            Mathf.Lerp(maxFall, startMax, slideTime > 0f ? slideTimer / slideTime : 0f);
    }
}
