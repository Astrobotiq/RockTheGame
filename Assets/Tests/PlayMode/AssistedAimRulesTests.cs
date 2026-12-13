using System.Collections;
using New_Scripts.Player;
using New_Scripts.Player.States;
using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>Assisted mod (docs/otomatik-nisan-plani.md): stick'siz tutunma, ikinci kol ve sağ stick (K2).</summary>
    public class AssistedAimRulesTests : PlayerRuleTestBase
    {
        private static readonly Vector2 Near = Origin + new Vector2(0f, 4f);
        private static readonly Vector2 Far = Origin + new Vector2(6f, 4f);

        // Taban SetUp'ından sonra çalışır; taban TearDown'u kayıtlı modu geri yazar.
        [SetUp]
        public void UseAssisted() => GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Auto;

        private IEnumerator Settle() => WaitFixedSteps(2);

        // İşaretin yayı gerçek zaman ister; oyuncu bu arada düşüp menzilden çıkmasın.
        private IEnumerator HoldStill(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                Teleport(Origin);
                Player.Velocity = Vector2.zero;
                yield return null;
            }
        }

        private static void AssertAt(Vector2 expected, Vector2? anchor)
        {
            Assert.IsTrue(anchor.HasValue, "Kol bağlı değil");
            Assert.Less(Vector2.Distance(expected, anchor.Value), 0.1f, $"Yanlış node: {anchor.Value}");
        }

        [UnityTest]
        public IEnumerator LeftTrigger_NoStick_GrabsNearestNode()
        {
            SpawnNode(Far);
            SpawnNode(Near);
            yield return Settle();
            Assert.IsTrue(Player.AutoTarget.HasValue, "Hedef seçilmedi");

            Input.IsLeftTriggerHeld = true;
            yield return WaitForState<SwingingState>();

            AssertAt(Near, Player.LeftAnchor);
        }

        [UnityTest]
        public IEnumerator RightTrigger_NoStick_GrabsNearestNode()
        {
            SpawnNode(Near);
            yield return Settle();

            Input.IsRightTriggerHeld = true;
            yield return WaitForState<SwingingState>();

            AssertAt(Near, Player.RightAnchor);
        }

        [UnityTest]
        public IEnumerator SecondTrigger_WithAnotherNode_DualSwings()
        {
            SpawnNode(Near);
            SpawnNode(Far);
            yield return Settle();
            Input.IsLeftTriggerHeld = true;
            yield return WaitForState<SwingingState>();

            Input.IsRightTriggerHeld = true;
            yield return WaitForState<DualSwingingState>();

            AssertAt(Near, Player.LeftAnchor);
            AssertAt(Far, Player.RightAnchor);
        }

        [UnityTest]
        public IEnumerator SecondTrigger_InTheSameFrameWindow_StillPicksTheOtherNode()
        {
            SpawnNode(Near);
            SpawnNode(Far);
            yield return Settle();

            // İkinci tetik, ilk tutunmadan sonra hiç fizik adımı geçmeden: bayat hedefle sapana düşmemeli.
            Input.IsLeftTriggerHeld = true;
            ApplyInputNow();
            Input.IsRightTriggerHeld = true;
            ApplyInputNow();

            Assert.IsInstanceOf<DualSwingingState>(Player.CurrentState);
        }

        [UnityTest]
        public IEnumerator SecondTrigger_WithOneNode_Slingshots()
        {
            SpawnNode(Near);
            yield return Settle();
            Input.IsLeftTriggerHeld = true;
            yield return WaitForState<SwingingState>();

            Input.IsRightTriggerHeld = true;
            yield return WaitForState<SlingshotState>();
        }

        [UnityTest]
        public IEnumerator RightStick_OverridesAutoTarget_ForRightArm()
        {
            SpawnNode(Near);
            SpawnNode(Far);
            yield return Settle();

            Input.RightStick = (Far - Player.PlayerRigidbody.position).normalized;
            Input.IsRightTriggerHeld = true;
            yield return WaitForState<SwingingState>();

            AssertAt(Far, Player.RightAnchor);
        }

        [UnityTest]
        public IEnumerator Ground_RightTrigger_TethersWithoutStick()
        {
            yield return LandOnFloor();
            var node = Player.PlayerRigidbody.position + new Vector2(2f, 4f);
            SpawnNode(node);
            yield return Settle();

            Input.IsLeftTriggerHeld = true;
            yield return WaitFixedSteps(2);
            Assert.IsFalse(Player.LeftAnchor.HasValue, "Yerde sol tetik bir şey yapmaz");

            Input.IsLeftTriggerHeld = false;
            Input.IsRightTriggerHeld = true;
            yield return WaitFixedSteps(2);

            AssertOnGround();
            AssertAt(node, Player.RightAnchor);
        }

        [UnityTest]
        public IEnumerator Marker_SitsOnTarget_ThenMovesToSecondNodeAfterGrab()
        {
            var marker = Player.GetComponent<AssistedAimMarker>();
            Assert.IsNotNull(marker, "Player prefab'ında AssistedAimMarker yok");
            SpawnNode(Near);
            SpawnNode(Far);
            yield return HoldStill(0.4f);
            AssertAt(Near, marker.PrimaryPosition);
            Assert.IsFalse(marker.SecondaryPosition.HasValue);

            Input.IsLeftTriggerHeld = true;
            yield return WaitForState<SwingingState>();
            yield return new WaitForSecondsRealtime(0.4f);

            Assert.IsFalse(marker.PrimaryPosition.HasValue, "Ana işaret tutununca kaybolmalı");
            AssertAt(Far, marker.SecondaryPosition);
        }

        [UnityTest]
        public IEnumerator Marker_IsHidden_InClassicMode()
        {
            GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Classic;
            var marker = Player.GetComponent<AssistedAimMarker>();
            SpawnNode(Near);
            yield return HoldStill(0.3f);

            Assert.IsFalse(marker.PrimaryPosition.HasValue);
            Assert.IsFalse(marker.SecondaryPosition.HasValue);
        }

        [UnityTest]
        public IEnumerator ClassicMode_NoStick_DoesNotGrab()
        {
            GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Classic;
            SpawnNode(Near);
            yield return Settle();

            Input.IsLeftTriggerHeld = true;
            yield return WaitFixedSteps(2);

            Assert.IsFalse(Player.AutoTarget.HasValue);
            Assert.IsFalse(Player.LeftAnchor.HasValue);
        }
    }
}
