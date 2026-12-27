using System.Collections;
using New_Scripts.Player;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>docs/bozulmamali-davranislar.md S1-S4, S9, S10, S12 (kanca v3) ve C1-C8 (çift kanca).</summary>
    public class SwingRulesTests : PlayerRuleTestBase
    {
        private static readonly Vector2 SwingAnchor = Origin + new Vector2(3f, 3f);

        [UnityTest]
        public IEnumerator S1_HittingGentleSlope_Lands([Values(0f, 15f, 20f, 30f, 40f)] float slopeDegrees)
        {
            // Hak harcanır, iniş yeniler: inildiğini durumdan değil haktan okur. Enerji korunan sarkaçta (KY3) iniş hızı
            // yüksek; eğimde aşağı kayan oyuncu aynı karede birkaç fizik adımında zeminden ayrılabiliyor (eğime yapışma yok).
            yield return SwingIntoSlope(slopeDegrees, spendDash: true);

            Assert.IsTrue(Player.HasDashCharge, "yüzeye inmek dash hakkını yenilemeli (kanca kopsaydı yenilemezdi)");
            Assert.IsNull(Player.RightAnchor);
        }

        [UnityTest]
        public IEnumerator S2_HittingSteepSlope_BreaksTheHook([Values(50f, 60f)] float slopeDegrees)
        {
            yield return SwingIntoSlope(slopeDegrees, spendDash: true);

            AssertInAir();
            Assert.IsFalse(Player.HasDashCharge);
            Assert.IsNull(Player.RightAnchor);
        }

        private IEnumerator SwingIntoSlope(float slopeDegrees, bool spendDash = false)
        {
            // Yay, capanin altina (Origin + (3, -1.24)) iner; yuzey bu noktanin ustunden gecer.
            Vector2 surfacePoint = Origin + new Vector2(3f, -1f);
            Vector2 normal = Quaternion.Euler(0f, 0f, slopeDegrees) * Vector2.up;
            SpawnBox("Slope", surfacePoint - normal * 0.5f, new Vector2(60f, 1f), slopeDegrees);

            StartSwingFrom(SwingAnchor);
            // Yere inmek hakki yenilerdi: hak harcanmis kalirsa karakter inmemis demektir.
            if (spendDash)
            {
                Player.UseDash();
                // D2 beklemesi iniş anındaki yenilemeyi bir adım sonraya atar; burada sınanan o kural değil.
                SetField(Player, "_dashRefillCooldownTimer", 0f);
            }
            yield return WaitWhileState<SwingingState>();
        }

        [UnityTest]
        public IEnumerator S2_HittingWall_BreaksTheHook()
        {
            SpawnWall(Origin.x + 2f);

            StartSwingFrom(SwingAnchor);
            // Yere inmek hakki yenilerdi: hak harcanmis kalirsa karakter inmemis, kanca kopmus demektir.
            Player.UseDash();
            yield return WaitWhileState<SwingingState>();

            AssertInAir();
            Assert.IsFalse(Player.HasDashCharge);
            Assert.IsNull(Player.RightAnchor);
            Assert.IsNull(Player.LeftAnchor);
        }

        [UnityTest]
        public IEnumerator S3_Swinging_CannotDash()
        {
            StartSwingFrom(Origin + new Vector2(0f, 3f));
            yield return WaitFixedSteps(3);
            Assert.IsTrue(Player.HasDashCharge);

            yield return PressDash();
            yield return null;

            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            Assert.IsTrue(Player.HasDashCharge);
        }

        [UnityTest]
        public IEnumerator S4_Swinging_CannotGrabWall()
        {
            SpawnWall(Origin.x + WallTouchOffset);
            StartSwingFrom(Origin + new Vector2(0f, 3f));
            yield return WaitFixedSteps(3);
            Assert.IsTrue(Player.IsTouchingRightWall, "Test duzeni: oyuncu duvara degmeli");

            Input.IsRightBumperHeld = true;
            yield return WaitFixedSteps(5);

            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
        }

        // ---- S9, S10 (kanca v3): kancadan yalnızca tetikle çıkılır ----

        private IEnumerator SwingAtBottom(Vector2 tangentVelocity)
        {
            Player.Velocity = tangentVelocity;
            StartSwingFrom(Origin + new Vector2(0f, 3f));
            yield return WaitFixedSteps(1);
        }

        [UnityTest]
        public IEnumerator S9_JumpWhileSwinging_DoesNothing()
        {
            yield return SwingAtBottom(new Vector2(10f, 0f));

            yield return PressJump();
            yield return WaitFixedSteps(3);

            Assert.IsInstanceOf<SwingingState>(Player.CurrentState, "sallanırken zıplama tuşu kancayı bırakmamalı");
            Assert.IsNotNull(Player.RightAnchor);
        }

        // S5: sarkaç dünya yerçekimiyle sallanır, bırakışın tepesi enerjinin vaat ettiği yükseklik (v²/2g, ±%5).
        [UnityTest]
        public IEnumerator S5_ReleaseWhileRising_ApexMatchesEnergy()
        {
            const float v0 = 20f;
            float g = Mathf.Abs(Player.Stats.CoreGravity);
            yield return SwingAtBottom(new Vector2(v0, 0f));
            float startY = Player.PlayerRigidbody.position.y;
            float anchorX = Origin.x;

            // Dibi geçip karşı tarafta yükselirken bırak.
            float deadline = Time.unscaledTime + Timeout;
            while (!(Player.PlayerRigidbody.position.y - startY > 0.6f && Player.PlayerRigidbody.position.x > anchorX && Player.Velocity.y > 0f)
                   && Time.unscaledTime < deadline)
                yield return new WaitForFixedUpdate();
            Assert.IsInstanceOf<SwingingState>(Player.CurrentState, $"bırakma noktasına varılmadı, hız {Player.Velocity}");

            float releaseVx = Player.Velocity.x;
            Input.IsRightTriggerHeld = false;
            yield return WaitForAir();

            float maxY = Player.PlayerRigidbody.position.y;
            deadline = Time.unscaledTime + Timeout;
            while (Player.Velocity.y > 0f && Time.unscaledTime < deadline)
            {
                yield return new WaitForFixedUpdate();
                maxY = Mathf.Max(maxY, Player.PlayerRigidbody.position.y);
            }

            // Enerji korunur: bırakış anındaki yatay hız dışında kalan kinetik enerji kadar yükselir.
            float expected = (v0 * v0 - releaseVx * releaseVx) / (2f * g);
            float actual = maxY - startY;
            Assert.AreEqual(expected, actual, Mathf.Max(0.1f, expected * 0.05f),
                $"tepe: beklenen {expected:F2}, ölçülen {actual:F2} (bırakış yatay hızı {releaseVx:F1}, g {g:F1})");
        }

        [UnityTest]
        public IEnumerator S10_TriggerRelease_IsPlainRelease()
        {
            yield return SwingAtBottom(new Vector2(10f, 0f));

            Input.IsRightTriggerHeld = false;
            yield return WaitForAir();
            Vector2 after = Player.Velocity;

            Assert.IsNull(Player.RightAnchor);
            Assert.Less(after.y, 3f, $"tetikle bırakış zıplama eklememeli, hız {after}");
        }

        // ---- S12 (kanca v3): yerden kanca gevşek ip, sıçrama yok ----

        private IEnumerator TetherFromGround(Vector2 nodeOffset, float floorRightEdge = float.NaN)
        {
            if (float.IsNaN(floorRightEdge)) yield return LandOnFloor();
            else
            {
                float topY = Player.PlayerRigidbody.position.y - 1f;
                SpawnBox("Ledge", new Vector2(floorRightEdge - 15f, topY - 0.5f), new Vector2(30f, 1f), 0f);
                yield return WaitForGround();
            }

            GameObject node = SpawnNode(Player.PlayerRigidbody.position + nodeOffset);
            Input.RightStick = nodeOffset.normalized;
            Input.IsRightTriggerHeld = true;
            yield return WaitFixedSteps(3);
            Assert.IsNotNull(Player.RightAnchor, "yerden kanca tutunmalı");
            Assert.IsTrue(Player.IsInNormalGround, "yerden kancada sıçrama yok, oyuncu yerde kalır");
        }

        [UnityTest]
        public IEnumerator S12_GroundGrapple_NoHop_PlayerRunsFreely()
        {
            yield return TetherFromGround(new Vector2(3f, 4f));
            float x0 = Player.PlayerRigidbody.position.x;

            Input.LeftStick = Vector2.left;
            yield return WaitFixedSteps(30);

            Assert.IsTrue(Player.IsInNormalGround, "ip yerde gevşek: koşu ipten etkilenmez");
            Assert.IsNotNull(Player.RightAnchor);
            Assert.Less(Player.PlayerRigidbody.position.x, x0 - 4f, "node'dan uzaklaşarak koşabilmeli");
        }

        [UnityTest]
        public IEnumerator S12_LeavingGround_StartsSwing()
        {
            // Zemin oyuncunun 1 birim sağında biter; node kenarın ötesinde yukarıda.
            yield return TetherFromGround(new Vector2(4f, 4f), Player.PlayerRigidbody.position.x + 1f);

            Input.LeftStick = Vector2.right;
            yield return WaitForState<SwingingState>();
            Assert.IsNotNull(Player.RightAnchor);
        }

        /// <summary>Kenardan yürür (ya da zıplar); sallanmaya girene kadarki son yer mesafesini <see cref="_lengthAtEdge"/>'e yazar.</summary>
        private IEnumerator SwingOffLedge(Vector2 offset, bool jump)
        {
            Vector2 start = Player.PlayerRigidbody.position;
            yield return TetherFromGround(offset, start.x + 1f);
            _tetherNode = new Vector2(start.x + offset.x, Player.PlayerRigidbody.position.y + offset.y);

            Input.LeftStick = Vector2.right;
            _lengthAtEdge = 0f;
            float deadline = Time.unscaledTime + Timeout;
            while (!(Player.CurrentState is SwingingState) && Time.unscaledTime < deadline)
            {
                if (Player.IsGrounded && Player.IsInNormalGround) _lengthAtEdge = Vector2.Distance(Player.PlayerRigidbody.position, _tetherNode);
                if (jump && Player.PlayerRigidbody.position.x > start.x + 0.5f) Input.IsJumpPressed = Input.IsJumpHeld = true;
                yield return new WaitForFixedUpdate();
                if (Player.JumpBufferTimer > 0f) Input.IsJumpPressed = false;
            }
            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
        }

        private Vector2 _tetherNode;
        private float _lengthAtEdge;

        private float RopeNow => Vector2.Distance(Player.PlayerRigidbody.position, _tetherNode);

        [UnityTest]
        public IEnumerator S12_WalkOff_NodeAhead_ReelsIn()
        {
            yield return SwingOffLedge(new Vector2(4f, 4f), jump: false);
            yield return WaitFixedSteps(30);

            Assert.AreEqual(_lengthAtEdge - Player.Stats.TetherReelLength, RopeNow, 0.05f,
                "kenardan yürüyünce ip kenardaki boydan kısalır");
        }

        [UnityTest]
        public IEnumerator S12_WalkOff_NodeAhead_BackSwingClearsTheLedge()
        {
            yield return SwingOffLedge(new Vector2(6f, 4.5f), jump: false);
            Input.LeftStick = Vector2.zero;
            // Sağ stick node'a tutulu kalır (oyuncunun atış yaptığı gibi): pompa geri sallanışı yükseltir.

            for (int i = 0; i < 220; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.IsInstanceOf<SwingingState>(Player.CurrentState,
                    $"geri sallanma bırakılan kenara çarpmamalı (adım {i}, node'a göre {Player.PlayerRigidbody.position - _tetherNode})");
            }
        }

        [UnityTest]
        public IEnumerator S12_WalkOff_NodeBehind_KeepsLengthAtTheEdge()
        {
            yield return SwingOffLedge(new Vector2(-4f, 4f), jump: false);
            yield return WaitFixedSteps(3);

            Assert.AreEqual(_lengthAtEdge, RopeNow, 0.05f, "node arkadayken ip kısalmaz");
        }

        [UnityTest]
        public IEnumerator S12_Jump_NodeAhead_KeepsLengthAtTheGround()
        {
            yield return SwingOffLedge(new Vector2(4f, 4f), jump: true);
            yield return WaitFixedSteps(30);

            // Zıplama Update'te olur: son yer boyu bir fizik adımı geriden gelebilir.
            Assert.AreEqual(_lengthAtEdge, RopeNow, 0.2f, "zıplayınca ip kısalmaz");
        }

        [UnityTest]
        public IEnumerator S12_JumpUnderNode_RopeStaysSlack()
        {
            yield return TetherFromGround(new Vector2(0f, 6f));

            yield return PressJump();
            yield return WaitForAir();
            yield return WaitFixedSteps(5);

            Assert.IsTrue(Player.IsInNormalAir, "node'a doğru yükselirken ip gevşek, salınım yok");
            Assert.IsNotNull(Player.RightAnchor);
        }

        [UnityTest]
        public IEnumerator S12_ReleasingTriggerOnGround_DropsRope()
        {
            yield return TetherFromGround(new Vector2(3f, 4f));

            Input.IsRightTriggerHeld = false;
            yield return WaitFixedSteps(2);

            Assert.IsNull(Player.RightAnchor);
            Assert.IsTrue(Player.IsInNormalGround);
        }

        // ---- Çift kanca: öbür kol başka node'u yakalarsa iki kol da tutar ----

        private static readonly Vector2 DualLeftNode = Origin + new Vector2(-3f, 4f);
        private static readonly Vector2 DualRightNode = Origin + new Vector2(3f, 4f);

        [UnityTest]
        public IEnumerator C1_C2_SecondTriggerOnAnotherNode_HoldsBoth_ReleasingOneFallsBackToSingle()
        {
            yield return GrabWithLeft(DualLeftNode);
            SpawnNode(DualRightNode);
            yield return WaitFixedSteps(12);

            Input.RightStick = (DualRightNode - Player.PlayerRigidbody.position).normalized;
            Input.IsRightTriggerHeld = true;
            ApplyInputNow();

            Assert.IsInstanceOf<DualSwingingState>(Player.CurrentState);
            Assert.IsNotNull(Player.LeftAnchor);
            Assert.IsNotNull(Player.RightAnchor);

            Input.IsLeftTriggerHeld = false;
            ApplyInputNow();

            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            Assert.IsNull(Player.LeftAnchor);
            Assert.IsNotNull(Player.RightAnchor);
        }

        /// <summary>İki node'a simetrik çift kanca, verilen dünya hızıyla.</summary>
        private void StartDual(Vector2 velocity)
        {
            GameObject left = SpawnNode(DualLeftNode), right = SpawnNode(DualRightNode);
            EnterAir(Vector2.zero, AirEntry.Fall());
            Player.Velocity = velocity;
            Player.AttachAnchor(ActiveArm.Left, DualLeftNode, left.transform);
            Player.AttachAnchor(ActiveArm.Right, DualRightNode, right.transform);
            Input.IsLeftTriggerHeld = Input.IsRightTriggerHeld = true;
            Player.TransitionToState(new DualSwingingState(Player));
        }

        [UnityTest]
        public IEnumerator C2_ReleasingRight_KeepsLeftArm()
        {
            StartDual(Vector2.zero);
            yield return WaitFixedSteps(5);

            Input.IsRightTriggerHeld = false;
            ApplyInputNow();

            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            Assert.IsNotNull(Player.LeftAnchor);
            Assert.IsNull(Player.RightAnchor);
        }

        [UnityTest]
        public IEnumerator C3_ReleasingBoth_GoesToAir_KeepingVelocity()
        {
            StartDual(new Vector2(0f, 8f));
            yield return WaitFixedSteps(3);
            Vector2 before = Player.Velocity;

            Input.IsLeftTriggerHeld = Input.IsRightTriggerHeld = false;
            ApplyInputNow();

            AssertInAir();
            Assert.IsNull(Player.LeftAnchor);
            Assert.IsNull(Player.RightAnchor);
            Assert.AreEqual(before.x, Player.Velocity.x, 0.01f);
            Assert.AreEqual(before.y, Player.Velocity.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator C4_SlackRopes_FallWithDualGravity_NotWorldOrGearGravity()
        {
            while (SwingGear.Shift(-1)) { } // en düşük vites: çift kancayı etkilemez
            StartDual(new Vector2(0f, 8f)); // node'lara doğru: ipler gevşek, yalnızca yerçekimi
            yield return WaitFixedSteps(1);
            float v0 = Player.Velocity.y;
            yield return WaitFixedSteps(5);

            float expected = Player.Stats.SwingGravity * Time.fixedDeltaTime * 5f;
            Assert.AreEqual(expected, v0 - Player.Velocity.y, expected * 0.25f);
        }

        [UnityTest]
        public IEnumerator C5_TautRopes_HoldThePlayer()
        {
            StartDual(Vector2.zero);
            yield return WaitFixedSteps(150);

            Assert.IsInstanceOf<DualSwingingState>(Player.CurrentState);
            float drop = Origin.y - Player.PlayerRigidbody.position.y;
            Assert.Greater(drop, 0f, "yay biraz uzar");
            Assert.Less(drop, 1f, "ipler oyuncuyu taşımalı");
            Assert.Less(Player.Velocity.magnitude, 1f, "sönümlenip durmalı");
        }

        [UnityTest]
        public IEnumerator C6_SticksPumpSideways()
        {
            StartDual(Vector2.zero);
            Input.LeftStick = Input.RightStick = Vector2.right;
            yield return WaitFixedSteps(15);

            Assert.Greater(Player.PlayerRigidbody.position.x, Origin.x + 0.3f);
        }

        [UnityTest]
        public IEnumerator C7_HittingSteepWall_BreaksBothHooks()
        {
            SpawnWall(Origin.x + 1.5f);
            StartDual(new Vector2(20f, 0f));
            yield return WaitWhileState<DualSwingingState>();

            AssertInAir();
            Assert.IsNull(Player.LeftAnchor);
            Assert.IsNull(Player.RightAnchor);
        }

        [UnityTest]
        public IEnumerator C8_NodeClosingOnOneArm_DropsToOtherArm_WithImpulse()
        {
            StartDual(Vector2.zero);
            yield return WaitFixedSteps(5);
            Vector2 before = Player.Velocity;
            var impulse = new Vector2(0f, 6f);

            ((INodeReleaseHandler)Player.CurrentState).ReleaseByNode(ActiveArm.Left, impulse);

            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            Assert.IsNull(Player.LeftAnchor);
            Assert.IsNotNull(Player.RightAnchor);
            Assert.AreEqual((before + impulse).x, Player.Velocity.x, 0.01f);
            Assert.AreEqual((before + impulse).y, Player.Velocity.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator C1_WorksFromGroundTether()
        {
            // S12: havadaki gevşek ip, öbür kol başka node'u yakalayınca çift kancaya dönüşür.
            yield return TetherFromGround(new Vector2(0f, 6f));
            yield return PressJump();
            yield return WaitForAir();
            yield return WaitFixedSteps(3);
            Assert.IsNotNull(Player.RightAnchor, "gevşek ip duruyor");

            Vector2 other = Player.PlayerRigidbody.position + new Vector2(-4f, 3f);
            SpawnNode(other);
            Input.LeftStick = (other - Player.PlayerRigidbody.position).normalized;
            Input.IsLeftTriggerHeld = true;
            yield return WaitForState<DualSwingingState>();
        }
    }
}
