using System;
using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.UI.ModeSelect
{
    /// <summary>Kumandadaki stick'in o anki işi: rengini belirler.</summary>
    public enum ModeStickRole
    {
        Idle,
        Swing,
        Aim
    }

    /// <summary>Stick altındaki sabit etiketler; <see cref="None"/> "free" demek.</summary>
    [Flags]
    public enum ModeStickTags
    {
        None = 0,
        Swing = 1,
        Aim = 2
    }

    /// <summary>Sahnenin ve kumandanın bir anlık resmi. Konumlar sahne birimi (diskin içi, y yukarı).</summary>
    public struct ModeDemoFrame
    {
        public Vector2 Position;
        /// <summary>İpin düşeyle açısı (radyan); uçuşta 0.</summary>
        public float Lean;
        /// <summary>Yatay gidiş yönü, −1..1: göz bebekleri ve boştaki kol geride kalır.</summary>
        public float Drift;
        /// <summary>Tutan kol; <see cref="ActiveArm.None"/> uçuş.</summary>
        public ActiveArm Holding;
        /// <summary>Sıradaki node'a atacak (boştaki) kol.</summary>
        public ActiveArm Caster;
        /// <summary>Tutulan ya da uçuşta hedeflenen node.</summary>
        public Vector2 Node;
        /// <summary>Nişan işaretinin durduğu node; yalnız <see cref="HasTarget"/> iken.</summary>
        public bool HasTarget;
        public Vector2 Target;
        /// <summary>Boşa atış: 0 yok, yoksa 0–1 ilerleme; kol <see cref="MissDirection"/>'a uzanıp döner.</summary>
        public float Miss;
        public Vector2 MissDirection;
        public Vector2 LeftStick, RightStick;
        public ModeStickRole LeftRole, RightRole;
        public bool LeftTrigger, RightTrigger;
        /// <summary>Sallayan stick aynı anda nişan alıyor: ortası swing renginde kalır, yön yayı nişan renginde.</summary>
        public bool LeftAlsoAims, RightAlsoAims;
        /// <summary>Oyuncunun denemesi (döngülü sahne değil): boştaki kol hedefe yayla döner.</summary>
        public bool IsTry;
    }

    /// <summary>
    /// Mod ekranının döngülü sahnesi (docs/mod-ekrani-kumanda-plani.md): sol kolla soldaki node'da salınım, uçuş, sağ
    /// kolla sağdakinde salınım, geri uçuş. Saf: yalnızca zamana ve iki ayara bağlı, ayar değişince aynı andan sürer.
    /// </summary>
    public static class ModeDemoSim
    {
        public static readonly Vector2 LeftNode = new Vector2(-215f, 140f);
        public static readonly Vector2 RightNode = new Vector2(215f, 140f);

        public const float Rope = 235f;
        public const float Amplitude = 0.8f;
        public const float SwingTime = 2.5f;
        public const float FlightTime = 0.85f;
        public const float Period = 2f * (SwingTime + FlightTime);
        private const float FlightRise = 95f;

        public static ModeDemoFrame Evaluate(float time, NodeAimMode aim, SwingStickMode swing)
        {
            float t = Mathf.Repeat(time, Period);
            bool second = t >= SwingTime + FlightTime;
            float u = second ? t - SwingTime - FlightTime : t;
            ActiveArm arm = second ? ActiveArm.Right : ActiveArm.Left;
            Vector2 node = second ? RightNode : LeftNode;
            Vector2 next = second ? LeftNode : RightNode;
            float side = second ? -1f : 1f;
            var frame = new ModeDemoFrame();

            if (u < SwingTime)
            {
                float w = 2f * Mathf.PI / SwingTime;
                float angle = side * Amplitude * Mathf.Cos(w * u);
                float direction = -side * Mathf.Sin(w * u);
                frame.Position = OnRope(node, angle);
                frame.Lean = angle;
                frame.Drift = direction;
                frame.Holding = arm;
                frame.Node = node;
                frame.LeftTrigger = arm == ActiveArm.Left;
                frame.RightTrigger = arm == ActiveArm.Right;

                var stick = new Vector2(Mathf.Clamp(direction * 1.7f, -1f, 1f), 0f);
                if (Drives(swing, arm, ActiveArm.Left))
                {
                    frame.LeftStick = stick;
                    frame.LeftRole = ModeStickRole.Swing;
                }
                else
                {
                    frame.RightStick = stick;
                    frame.RightRole = ModeStickRole.Swing;
                }

                return frame;
            }

            float k = (u - SwingTime) / FlightTime;
            Vector2 from = OnRope(node, side * Amplitude);
            Vector2 to = OnRope(next, -side * Amplitude);
            frame.Position = Vector2.Lerp(from, to, k) + Vector2.up * (4f * FlightRise * k * (1f - k));
            frame.Drift = side;
            frame.Node = next;
            frame.HasTarget = true;
            frame.Target = next;
            frame.Caster = arm == ActiveArm.Left ? ActiveArm.Right : ActiveArm.Left;

            // Assisted: stick nişan almaz, yalnızca havada hareket için itilir (gri kalır).
            if (aim == NodeAimMode.Auto)
            {
                frame.LeftStick = new Vector2(side * 0.8f, 0f);
                return frame;
            }

            Vector2 toTarget = (next - frame.Position).normalized * Mathf.Min(1f, k * 4f);
            if (frame.Caster == ActiveArm.Left)
            {
                frame.LeftStick = toTarget;
                frame.LeftRole = ModeStickRole.Aim;
            }
            else
            {
                frame.RightStick = toTarget;
                frame.RightRole = ModeStickRole.Aim;
            }

            return frame;
        }

        /// <summary>Verilen kolla sallanırken hangi stick'in sallandırdığı: oyunun kuralına sorulur.</summary>
        public static bool Drives(SwingStickMode swing, ActiveArm arm, ActiveArm stick) =>
            SwingInput.PumpStick(swing, arm, Vector2.left, Vector2.right) == Vector2.left
                ? stick == ActiveArm.Left
                : stick == ActiveArm.Right;

        public static ModeStickTags Tags(NodeAimMode aim, SwingStickMode swing, ActiveArm stick)
        {
            var tags = ModeStickTags.None;
            if (Drives(swing, ActiveArm.Left, stick) || Drives(swing, ActiveArm.Right, stick)) tags |= ModeStickTags.Swing;
            if (aim == NodeAimMode.Classic) tags |= ModeStickTags.Aim;
            return tags;
        }

        private static Vector2 OnRope(Vector2 node, float angle) =>
            node + Rope * new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
    }
}
