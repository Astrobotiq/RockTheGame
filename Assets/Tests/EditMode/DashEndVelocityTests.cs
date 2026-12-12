using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.EditMode
{
    /// <summary>Dash bitiş hızı (Celeste EndDashSpeed / EndDashUpMult; CM8).</summary>
    public class DashEndVelocityTests
    {
        private const float End = 22.857f, Up = 0.75f;
        private static readonly float D = Mathf.Sqrt(0.5f);
        private static readonly Vector2 Current = new Vector2(30f, -10f);

        private static Vector2 Exit(Vector2 dir, int gravitySign = 1, float scale = 1f) =>
            DashState.EndVelocity(dir, Current, End, Up, scale, gravitySign);

        private static void AssertV(Vector2 expected, Vector2 actual) =>
            Assert.That(Vector2.Distance(expected, actual), Is.LessThan(1e-3f), $"beklenen {expected}, gelen {actual}");

        [Test]
        public void Horizontal_EndsAtEndSpeed() => AssertV(new Vector2(End, 0f), Exit(Vector2.right));

        [Test]
        public void Up_EndSpeedTimesUpMult() => AssertV(new Vector2(0f, End * Up), Exit(Vector2.up));

        [Test]
        public void DiagonalUp_OnlyVerticalIsReduced() =>
            AssertV(new Vector2(End * D, End * D * Up), Exit(new Vector2(D, D)));

        [Test]
        public void Down_AndDiagonalDown_KeepCurrentVelocity()
        {
            AssertV(Current, Exit(Vector2.down));
            AssertV(Current, Exit(new Vector2(-D, -D)));
        }

        [Test]
        public void FlippedGravity_Mirrors()
        {
            AssertV(Current, Exit(Vector2.up, -1));
            AssertV(new Vector2(0f, -End * Up), Exit(Vector2.down, -1));
        }

        [Test]
        public void EndingInsideMaterial_ExitsSlower() => AssertV(new Vector2(End * 0.5f, 0f), Exit(Vector2.right, 1, 0.5f));
    }
}
