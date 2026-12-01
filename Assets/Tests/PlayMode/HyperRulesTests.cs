using System.Collections;
using System.Reflection;
using New_Scripts.Player;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>docs/bozulmamali-davranislar.md HY1-HY8 (hyper / wavedash denemesi).</summary>
    public class HyperRulesTests : PlayerRuleTestBase
    {
        private bool _hyperEnabled;
        private float _hitStopDuration;

        [UnitySetUp]
        public IEnumerator SaveStats()
        {
            _hyperEnabled = Player.Stats.HyperEnabled;
            _hitStopDuration = Player.Stats.HitStopDuration;
            yield break;
        }

        [UnityTearDown]
        public IEnumerator RestoreStats()
        {
            Player.Stats.HyperEnabled = _hyperEnabled;
            Player.Stats.HitStopDuration = _hitStopDuration;
            Player.SetGravitySign(1);
            yield break;
        }

        // 1 sn: WaitForFixedUpdate ile sonraki adım arasındaki bir kare buffer'ı bitirmesin.
        private void FillJumpBuffer(float seconds = 1f)
        {
            var field = typeof(PlayerController).GetField("<JumpBufferTimer>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "PlayerController.JumpBufferTimer alani bulunamadi");
            field.SetValue(Player, seconds);
        }

        private void DashNow(Vector2 stick)
        {
            Input.LeftStick = stick;
            Input.IsDashPressed = true;
            ApplyInputNow();
            Input.IsDashPressed = false;
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "Dash baslamadi");
        }

        private IEnumerator StandOnFloor()
        {
            yield return LandOnFloor();
            yield return WaitForHitStopEnd();
        }

        private static Vector2 DiagonalDownRight => new Vector2(1f, -1f).normalized;

        [UnityTest]
        public IEnumerator HY2b_HitStopBuffersJump_EvenWhenHyperDisabled()
        {
            Player.Stats.HitStopDuration = 0.5f;
            Player.Stats.HyperEnabled = false;
            yield return StandOnFloor();

            DashNow(DiagonalDownRight);
            Assert.IsTrue(Player.IsPaused, "hit-stop baslamadi");

            yield return PressJump();

            Assert.IsTrue(Player.IsPaused);
            Assert.AreEqual(Player.Stats.JumpBufferDuration, Player.JumpBufferTimer, 1e-6f, "hit-stop'ta yazilmali");

            yield return null;
            yield return null;

            Assert.IsTrue(Player.IsPaused);
            Assert.AreEqual(Player.Stats.JumpBufferDuration, Player.JumpBufferTimer, 1e-6f, "donma boyunca azalmamali");
        }

        [UnityTest]
        public IEnumerator HY2c_RespawnFreeze_DoesNotBufferJump_AndClearsBuffer()
        {
            FillJumpBuffer();
            Player.OnStartRespawn();
            Assert.AreEqual(0f, Player.JumpBufferTimer, "respawn buffer'i temizlemeli");

            yield return PressJump();

            Assert.AreEqual(0f, Player.JumpBufferTimer, "respawn dondurmasinda yazilmamali");
            Player.OnEndRespawn();
        }
    }
}
