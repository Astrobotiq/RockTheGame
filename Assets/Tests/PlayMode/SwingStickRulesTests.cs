using System.Collections;
using New_Scripts.Player;
using New_Scripts.Player.Nodes.Spiral;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>"Swing stick: left stick" ayarı (docs/sallanma-stick-secenegi-plani.md, grapple.md).</summary>
    public class SwingStickRulesTests : PlayerRuleTestBase
    {
        private static void UseLeftStickMode() => GameplaySettingsSO.Instance.SwingStickMode = SwingStickMode.LeftStick;

        /// <summary>Node'un tam altında durgun sağ kol salınımı; verilen stick'lerle kazanılan yatay hız.</summary>
        private IEnumerator PumpRightArm(Vector2 left, Vector2 right, System.Action<float> result)
        {
            yield return ResetPlayerAt(Origin);
            StartSwingFrom(Origin + new Vector2(0f, 4f));
            Input.LeftStick = left;
            Input.RightStick = right;
            yield return WaitFixedSteps(5);
            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            result(Player.Velocity.x);
            Input.Clear();
        }

        [UnityTest]
        public IEnumerator LeftStickMode_RightArm_PumpsWithLeftStickOnly()
        {
            UseLeftStickMode();
            float withLeft = 0f, withRight = 0f;
            yield return PumpRightArm(Vector2.right, Vector2.zero, v => withLeft = v);
            yield return PumpRightArm(Vector2.zero, Vector2.right, v => withRight = v);

            Assert.Greater(withLeft, 1f);
            Assert.AreEqual(0f, withRight, 0.05f);
        }

        [UnityTest]
        public IEnumerator EachArm_RightArm_IgnoresLeftStick()
        {
            float withLeft = 0f;
            yield return PumpRightArm(Vector2.right, Vector2.zero, v => withLeft = v);

            Assert.AreEqual(0f, withLeft, 0.05f);
        }

        /// <summary>İki simetrik node'da çift kanca; verilen stick'lerle kazanılan yatay hız.</summary>
        private IEnumerator PumpDual(Vector2 left, Vector2 right, System.Action<float> result)
        {
            yield return ResetPlayerAt(Origin);
            Player.LeftAnchor = Origin + new Vector2(-3f, 3f);
            Player.RightAnchor = Origin + new Vector2(3f, 3f);
            Input.IsLeftTriggerHeld = Input.IsRightTriggerHeld = true;
            Player.TransitionToState(new DualSwingingState(Player));
            Input.LeftStick = left;
            Input.RightStick = right;
            yield return WaitFixedSteps(5);
            Assert.IsInstanceOf<DualSwingingState>(Player.CurrentState);
            result(Player.Velocity.x);
            Input.Clear();
        }

        [UnityTest]
        public IEnumerator LeftStickMode_Dual_ListensToLeftStickOnly()
        {
            UseLeftStickMode();
            float withLeft = 0f, withRight = 0f;
            yield return PumpDual(Vector2.right, Vector2.zero, v => withLeft = v);
            yield return PumpDual(Vector2.zero, Vector2.right, v => withRight = v);

            Assert.Greater(withLeft, 0.5f);
            Assert.AreEqual(0f, withRight, 0.05f);
        }

        /// <summary>Sağ kolla spiralde, stick her adım spin teğetini izlerken dönülen açı.</summary>
        private IEnumerator SpinAngle(bool useLeftStick, System.Action<float> result)
        {
            yield return ResetPlayerAt(Origin);
            GameObject node = SpawnNode(Origin + new Vector2(0f, 4f));
            SetField(node.AddComponent<SpiralNode>(), "direction", SpinDirection.CounterClockwise);
            Vector2 anchor = node.transform.position;
            EnterAir(Vector2.zero, AirEntry.Fall());
            yield return GrabExistingWithRight(node);
            Input.RightStick = Vector2.zero;

            Vector2 previous = Player.PlayerRigidbody.position - anchor;
            float total = 0f;
            for (int i = 0; i < 150; i++)
            {
                Vector2 radius = (Player.PlayerRigidbody.position - anchor).normalized;
                Vector2 tangent = new Vector2(-radius.y, radius.x);
                if (useLeftStick) Input.LeftStick = tangent;
                else Input.RightStick = tangent;
                yield return new WaitForFixedUpdate();
                Vector2 current = Player.PlayerRigidbody.position - anchor;
                total += Vector2.SignedAngle(previous, current);
                previous = current;
            }

            result(total);
            Input.Clear();
            Object.Destroy(node);
        }

        [UnityTest]
        public IEnumerator LeftStickMode_Spiral_ListensToLeftStickOnly()
        {
            UseLeftStickMode();
            float withLeft = 0f, withRight = 0f;
            yield return SpinAngle(true, v => withLeft = v);
            yield return SpinAngle(false, v => withRight = v);

            Assert.Greater(withLeft, withRight * 1.15f, $"sol {withLeft}, sağ {withRight}");
        }

        private static readonly Vector2 NodeA = Origin + new Vector2(3f, 3f);
        private static readonly Vector2 NodeB = Origin + new Vector2(-3f, 3f);

        /// <summary>Sağ kol A'da sallanırken verilen stick'lerle LT.</summary>
        private IEnumerator CastLeftWhileRightSwings(Vector2 leftTarget, Vector2? rightTarget)
        {
            UseLeftStickMode();
            GameObject nodeA = SpawnNode(NodeA);
            SpawnNode(NodeB);
            EnterAir(Vector2.zero, AirEntry.Fall());
            GrabNowWithRight(nodeA);

            Vector2 position = Player.PlayerRigidbody.position;
            Input.LeftStick = (leftTarget - position).normalized;
            Input.RightStick = rightTarget.HasValue ? (rightTarget.Value - position).normalized : Vector2.zero;
            Input.IsLeftTriggerHeld = true;
            ApplyInputNow();
            yield return null;
        }

        [UnityTest]
        public IEnumerator LeftStickMode_RightStickOnSameNode_Slingshots()
        {
            yield return CastLeftWhileRightSwings(NodeB, NodeA);

            Assert.IsInstanceOf<SlingshotState>(Player.CurrentState);
        }

        [UnityTest]
        public IEnumerator LeftStickMode_RightStickOnOtherNode_GoesDual()
        {
            yield return CastLeftWhileRightSwings(NodeA, NodeB);

            Assert.IsInstanceOf<DualSwingingState>(Player.CurrentState);
        }

        [UnityTest]
        public IEnumerator LeftStickMode_RightStickIdle_LeftStickAims()
        {
            yield return CastLeftWhileRightSwings(NodeB, null);

            Assert.IsInstanceOf<DualSwingingState>(Player.CurrentState);
            Assert.AreEqual(0f, Vector2.Distance(Player.LeftAnchor.Value, NodeB), 0.1f);
        }
    }
}
