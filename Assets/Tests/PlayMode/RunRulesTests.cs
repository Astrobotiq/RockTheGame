using System.Collections;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>docs/bozulmamali-davranislar.md K1–K6 (koşu, hava kontrolü, hızlı düşüş; v2). Saf kurallar RunMathTests / JumpMathTests'te.</summary>
    public class RunRulesTests : PlayerRuleTestBase
    {
        private const float Eps = 0.05f;

        private IEnumerator StandStill()
        {
            yield return LandOnFloor();
            yield return WaitFixedSteps(10);
            yield return WaitForHitStopEnd();
            Player.Velocity = Vector2.zero;
            yield return WaitFixedSteps(1);
        }

        /// <summary>Fizik adımı başına yatay hız değişimi. WaitFixedSteps sonda bir kare de beklediği için o karede
        /// birden fazla adım koşabilir: geçen adım sayısı Time.fixedTime'dan hesaplanır.</summary>
        private IEnumerator MeasureDeltaX(System.Action<float> result)
        {
            yield return WaitFixedSteps(1);
            float before = Player.Velocity.x, t0 = Time.fixedTime;
            yield return WaitFixedSteps(1);
            int steps = Mathf.RoundToInt((Time.fixedTime - t0) / Time.fixedDeltaTime);
            Assert.GreaterOrEqual(steps, 1, "fizik adımı geçmedi");
            result((Player.Velocity.x - before) / steps);
        }

        [UnityTest]
        public IEnumerator K1_Run_IsDigital_TiltDoesNotChangeTopSpeed()
        {
            yield return StandStill();
            Input.LeftStick = new Vector2(0.5f, 0f);
            yield return WaitFixedSteps(30);
            float half = Player.Velocity.x;

            Input.LeftStick = Vector2.right;
            yield return WaitFixedSteps(10);
            Assert.AreEqual(Player.Stats.MaxRun, half, Eps, "yarım stick de tam hız");
            Assert.AreEqual(half, Player.Velocity.x, Eps);

            Input.LeftStick = Vector2.zero;
            yield return WaitFixedSteps(30);
            Input.LeftStick = new Vector2(Player.Stats.MoveXThreshold * 0.5f, 0f);
            yield return WaitFixedSteps(10);
            Assert.AreEqual(0f, Player.Velocity.x, Eps, "eşiğin altı koşmaz");
        }

        [UnityTest]
        public IEnumerator K2_Acceleration_IsGradual_AirIsAirMult_StoppingSameRate()
        {
            var s = Player.Stats;
            float dt = Time.fixedDeltaTime;
            yield return StandStill();

            Input.LeftStick = Vector2.right;
            float ground = 0f;
            yield return MeasureDeltaX(d => ground = d);
            Assert.AreEqual(s.RunAccel * dt, ground, 0.01f, "yerde ivme");
            Assert.Less(Player.Velocity.x, s.MaxRun, "anlık değil");

            yield return WaitFixedSteps(20);
            Input.LeftStick = Vector2.zero;
            float stop = 0f;
            yield return MeasureDeltaX(d => stop = d);
            Assert.AreEqual(-s.RunAccel * dt, stop, 0.01f, "durmak aynı ivmeyle");

            // Yükselirken ölç: yerde sıfır hızla havaya girmek hemen iniş sayılır.
            EnterAir(new Vector2(0f, 10f), AirEntry.Fall());
            Input.LeftStick = Vector2.right;
            float air = 0f;
            yield return MeasureDeltaX(d => air = d);
            Assert.AreEqual(s.RunAccel * s.AirMult * dt, air, 0.01f, "havada AirMult katı");
        }

        [UnityTest]
        public IEnumerator K3_AboveMaxRun_ForwardStickDecaysSlowerThanRelease()
        {
            yield return StandStill();

            Input.LeftStick = Vector2.right;
            Player.Velocity = new Vector2(Player.Stats.MaxRun * 2f, 0f);
            float forward = 0f;
            yield return MeasureDeltaX(d => forward = d);

            Input.LeftStick = Vector2.zero;
            Player.Velocity = new Vector2(Player.Stats.MaxRun * 2f, 0f);
            float released = 0f;
            yield return MeasureDeltaX(d => released = d);

            Assert.Less(forward, 0f, "sınırın üstünde söner");
            Assert.Greater(forward, released, $"ileri basmak daha yavaş söndürmeli: ileri {forward}, bırakınca {released}");
        }

        [UnityTest]
        public IEnumerator K4_Landing_KeepsHorizontalSpeed()
        {
            float fast = Player.Stats.MaxRun * 1.6f;
            SpawnFloor(Player.PlayerRigidbody.position.y - 1f);
            Input.LeftStick = Vector2.right;
            EnterAir(new Vector2(fast, -5f), AirEntry.Fall());

            yield return WaitForGround();

            Assert.Greater(Player.Velocity.x, Player.Stats.MaxRun + 1f, $"inişte hız kesilmemeli, hız {Player.Velocity}");
        }

        [UnityTest]
        public IEnumerator K5_Jump_AddsHorizontalBoostInStickDirection()
        {
            yield return StandStill();

            Input.LeftStick = Vector2.right;
            yield return PressJump();
            yield return WaitForAir();

            Assert.GreaterOrEqual(Player.Velocity.x, Player.Stats.JumpHBoost - Eps,
                $"stick yönünde JumpHBoost, hız {Player.Velocity}");
        }

        [UnityTest]
        public IEnumerator K6_StickTowardGravity_RaisesFallLimit_MirroredWhenFlipped()
        {
            var s = Player.Stats;
            try
            {
                EnterAir(new Vector2(0f, -s.MaxFall), AirEntry.Fall());
                yield return WaitFixedSteps(30);
                Assert.AreEqual(-s.MaxFall, Player.Velocity.y, 0.1f, "stick boş: normal düşüş sınırı");

                Input.LeftStick = Vector2.down;
                yield return WaitFixedSteps(30);
                Assert.Less(Player.Velocity.y, -s.MaxFall - 1f, "stick aşağı: hızlı düşüş");

                yield return ResetPlayerAt(Origin);
                Player.SetGravitySign(-1);
                Input.LeftStick = Vector2.up;
                EnterAir(new Vector2(0f, s.MaxFall), AirEntry.Fall());
                yield return WaitFixedSteps(30);
                Assert.Greater(Player.Velocity.y, s.MaxFall + 1f, "ters yerçekiminde stick yukarı: hızlı düşüş");
            }
            finally
            {
                Player.SetGravitySign(1);
            }
        }
    }
}
