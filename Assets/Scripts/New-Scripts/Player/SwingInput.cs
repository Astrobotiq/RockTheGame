using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>Sallanırken hangi stick'in okunacağı (docs/sallanma-stick-secenegi-plani.md). Saf mantık.</summary>
    public static class SwingInput
    {
        /// <summary>Tek kancada pompa ve spiral stick'i.</summary>
        public static Vector2 PumpStick(SwingStickMode mode, ActiveArm swingingArm, Vector2 left, Vector2 right) =>
            mode == SwingStickMode.LeftStick || swingingArm == ActiveArm.Left ? left : right;

        /// <summary>Çift kanca pompası. LeftStick'te tek stick tam güç: üst sınır iki stick'in ortalamasıyla aynı.</summary>
        public static float DualX(SwingStickMode mode, Vector2 left, Vector2 right) =>
            mode == SwingStickMode.LeftStick ? left.x : (left.x + right.x) * 0.5f;

        /// <summary>
        /// Tek kancayla sallanırken boştaki kolun nişan stick'i. LeftStick'te sol stick pompada olduğu için eğik sağ
        /// stick önceliklidir; sağ stick ölü bölgedeyse kol kendi stick'inde kalır.
        /// </summary>
        public static Vector2 FreeArmAim(SwingStickMode mode, Vector2 own, Vector2 right) =>
            mode == SwingStickMode.LeftStick && PlayerController.IsAimOverride(right) ? right : own;
    }
}
