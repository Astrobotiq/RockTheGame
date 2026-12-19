using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.UI.ModeSelect
{
    /// <summary>
    /// Mod ekranındaki "X try" (docs/mod-ekrani-kumanda-plani.md): sahnede tek node'da oyuncunun salladığı sarkaç.
    /// Hesap oyununkidir (<see cref="SwingMath"/>, <see cref="PlayerStatsSO"/>, <see cref="SwingInput.PumpStick"/>),
    /// dünya biriminde sabit iple; sahne yalnız ölçekler. LT / RT kolu değiştirir, hız korunur, bırakınca düşülmez.
    /// </summary>
    public sealed class ModeTrySim
    {
        public const float RopeLength = 5f;
        public const float SceneUnitsPerWorld = ModeDemoSim.Rope / RopeLength;
        /// <summary>Girişte ipin düşeyle açısı: durgun ama sallanmaya hazır.</summary>
        private const float StartAngle = 0.35f;

        private readonly PlayerStatsSO _stats;
        private float _accumulator;
        private bool _leftWasHeld, _rightWasHeld;

        /// <summary>Node'a göre konum, dünya birimi.</summary>
        public Vector2 Position { get; private set; }
        public float TangentSpeed { get; private set; }
        public ActiveArm Arm { get; private set; }

        public ModeTrySim(PlayerStatsSO stats)
        {
            _stats = stats;
            Reset();
        }

        /// <summary>Sağ kolla asılı başlar: iki swing ayarının farkı yalnız sağ kolda görünür.</summary>
        public void Reset()
        {
            Position = new Vector2(Mathf.Sin(StartAngle), -Mathf.Cos(StartAngle)) * RopeLength;
            TangentSpeed = 0f;
            Arm = ActiveArm.Right;
            _accumulator = 0f;
            // Girişte zaten basılı tetik sayılmaz.
            _leftWasHeld = _rightWasHeld = true;
        }

        /// <param name="step">Sabit fizik adımı: sonuç kare hızından etkilenmez.</param>
        public ModeDemoFrame Advance(float dt, float step, SwingStickMode mode, Vector2 leftStick, Vector2 rightStick,
            bool leftTrigger, bool rightTrigger)
        {
            if (leftTrigger && !_leftWasHeld) Arm = ActiveArm.Left;
            if (rightTrigger && !_rightWasHeld) Arm = ActiveArm.Right;
            _leftWasHeld = leftTrigger;
            _rightWasHeld = rightTrigger;

            float input = SwingInput.PumpStick(mode, Arm, leftStick, rightStick).x;
            var gravity = new Vector2(0f, -_stats.CoreGravity);
            _accumulator = Mathf.Min(_accumulator + dt, 0.1f);
            while (_accumulator >= step)
            {
                _accumulator -= step;
                float speed = SwingMath.Pump(TangentSpeed, input * _stats.SwingForceMultiplier * step,
                    _stats.MaxSwingSpeed);
                Vector2 position = Position;
                SwingMath.Step(Vector2.zero, ref position, ref speed, RopeLength, gravity, step);
                Position = position;
                TangentSpeed = speed;
            }

            float angle = Mathf.Atan2(Position.x, -Position.y);
            float velocityX = SwingMath.Tangent(Vector2.zero, Position).x * TangentSpeed;
            var frame = new ModeDemoFrame
            {
                Position = ModeDemoSim.CenterNode + Position * SceneUnitsPerWorld,
                Lean = angle,
                Drift = Mathf.Clamp(velocityX / (_stats.MaxSwingSpeed * 0.5f), -1f, 1f),
                Holding = Arm,
                Node = ModeDemoSim.CenterNode,
                LeftStick = leftStick,
                RightStick = rightStick,
                LeftTrigger = leftTrigger,
                RightTrigger = rightTrigger
            };
            // O an işe yaramayan stick gri kalır.
            if (ModeDemoSim.Drives(mode, Arm, ActiveArm.Left)) frame.LeftRole = ModeStickRole.Swing;
            else frame.RightRole = ModeStickRole.Swing;
            return frame;
        }
    }
}
