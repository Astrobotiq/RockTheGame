using New_Scripts.Player;
using New_Scripts.Player.Visual;
using New_Scripts.Player.Nodes.Rotation;
using New_Scripts.Death;
using New_Scripts.Gravity;
using System.Collections;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>docs/yercekimi-alani-plani.md G kurallari (GF1: isaret ve sensorler, GF2: hava hareketi).</summary>
    public class GravityRulesTests : PlayerRuleTestBase
    {
        private const int OneWayLayer = 10;

        [TearDown]
        public void RestoreGravity() => Player.SetGravitySign(1);

        // ---- GF1 ----

        // G1: Ters yerçekiminde oyuncu tavana "düşer" ve orada yerde sayılır.
        [UnityTest]
        public IEnumerator G1_FlippedGravity_LandsOnCeiling()
        {
            SpawnCeiling(Origin.y + 3f);
            yield return ResetPlayerAt(Origin);

            Player.SetGravitySign(-1);
            EnterAir(Vector2.zero, AirEntry.Fall());
            yield return WaitForGround();

            AssertOnGround();
            Assert.That(Player.PlayerRigidbody.position.y, Is.GreaterThan(Origin.y + 2f));
        }

        // G1b (GF1 kabulü): sensörler ters yönde bakar. Tavana değen oyuncu için IsGrounded true, IsTouchingCeiling false.
        [UnityTest]
        public IEnumerator G1b_FlippedGravity_CeilingSensorIsGround()
        {
            // SetUp'tan buraya oyuncu kare zamanlamasına göre birkaç adım düşmüş olabilir; sensör payı dar, baştan yerleştirilir.
            Teleport(Origin);
            EnterAir(Vector2.zero, AirEntry.Fall());
            SpawnCeiling(Origin.y + 0.53f);

            Player.SetGravitySign(-1);
            bool groundedSeen = false;
            bool ceilingSeen = false;
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForFixedUpdate();
                groundedSeen |= Player.PhysicsHandler.IsGrounded;
                ceilingSeen |= Player.PhysicsHandler.IsTouchingCeiling;
            }

            Assert.IsTrue(groundedSeen, "Tavan yerçekimi tarafı: IsGrounded true olmalı");
            Assert.IsFalse(ceilingSeen, "Karşı taraf (zemin) yok: IsTouchingCeiling false olmalı");
        }

        // G2 (a): Ters yerçekiminde platformun altından yerçekimi yönünde gelen oyuncu alt yüzde durur.
        [UnityTest]
        public IEnumerator G2a_FlippedGravity_OneWayStopsPlayerFromBelow()
        {
            var platform = SpawnBox("OneWay", Origin + new Vector2(0f, 2.1f), new Vector2(60f, 0.2f), 0f);
            platform.layer = OneWayLayer;
            Physics2D.SyncTransforms();

            Player.SetGravitySign(-1);
            EnterAir(Vector2.zero, AirEntry.Fall());
            yield return WaitForGround();

            // Platformun alt yüzü Origin.y + 2.0; oyuncu kutusu 1x1.
            Assert.That(Player.PlayerRigidbody.position.y, Is.EqualTo(Origin.y + 1.5f).Within(0.1f));
        }

        // G2 (b): Platformun üstündeki oyuncu yerçekimine karşı (aşağı) giderken platformdan geçer.
        [UnityTest]
        public IEnumerator G2b_FlippedGravity_OneWayLetsPlayerThroughAgainstGravity()
        {
            // Üst yüz Origin.y - 0.55, alt yüz Origin.y - 0.75.
            var platform = SpawnBox("OneWay", Origin + new Vector2(0f, -0.65f), new Vector2(60f, 0.2f), 0f);
            platform.layer = OneWayLayer;
            Physics2D.SyncTransforms();

            Player.SetGravitySign(-1);
            // CM5: yerçekimi 128; platformun 1.2 altına inecek kadar hız (v²/2g ≈ 2.4).
            EnterAir(new Vector2(0f, -25f), AirEntry.Fall());

            float minY = float.MaxValue;
            for (int i = 0; i < 40; i++)
            {
                yield return new WaitForFixedUpdate();
                minY = Mathf.Min(minY, Player.PlayerRigidbody.position.y);
            }

            Assert.That(minY, Is.LessThan(Origin.y - 1.2f), "Oyuncu tek yönlü platformdan geçip altına inmeliydi");
        }

        // G2b (plan adı): SetGravitySign hıza dokunmaz, aynı değerle event yayınlamaz, ±1 dışını reddeder.
        [UnityTest]
        public IEnumerator G2c_SetGravitySign_KeepsVelocity_NoDuplicateEvent()
        {
            EnterAir(new Vector2(3f, -5f), AirEntry.Fall());
            int events = 0;
            int lastSign = 0;
            void OnChanged(int s) { events++; lastSign = s; }
            Player.GravityChanged += OnChanged;

            Player.SetGravitySign(-1);
            Assert.AreEqual(new Vector2(3f, -5f), Player.Velocity);
            Assert.AreEqual(1, events);
            Assert.AreEqual(-1, lastSign);

            Player.SetGravitySign(-1);
            Assert.AreEqual(1, events);

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("SetGravitySign"));
            Player.SetGravitySign(0);
            Assert.AreEqual(-1, Player.GravitySign);
            Assert.AreEqual(1, events);

            Player.GravityChanged -= OnChanged;
            yield break;
        }

        // ---- GF2 ----

        /// <summary>Yüzeye oturmuş oyuncunun tam zıplamada yerçekimine karşı aldığı en büyük yol.</summary>
        private IEnumerator MeasureFullJump(int sign, System.Action<float> result)
        {
            float rest = Player.PlayerRigidbody.position.y;
            Input.IsJumpHeld = true;
            yield return PressJump();

            float best = 0f;
            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForFixedUpdate();
                best = Mathf.Max(best, (Player.PlayerRigidbody.position.y - rest) * sign);
            }

            Input.IsJumpHeld = false;
            result(best);
        }

        // G3 (H1 aynası): tavanda tam zıplama, normal tam zıplamayla aynı yüksekliği aşağı doğru verir (±0.05).
        [UnityTest]
        public IEnumerator G3_CeilingFullJump_MirrorsNormalHeight()
        {
            var floor = SpawnFloor(Origin.y - 1f);
            yield return WaitForGround();
            float normal = 0f;
            yield return MeasureFullJump(1, h => normal = h);
            Assert.That(normal, Is.GreaterThan(0.5f), "Normal zıplama ölçülemedi");

            Object.Destroy(floor);
            yield return ResetPlayerAt(Origin);
            yield return null;
            SpawnCeiling(Origin.y + 1f);
            Player.SetGravitySign(-1);
            yield return WaitForGround();

            float flipped = 0f;
            yield return MeasureFullJump(-1, h => flipped = h);

            Assert.That(flipped, Is.EqualTo(normal).Within(0.05f));
        }

        // G3b (D2 aynası): tavana inmek dash hakkını yeniler.
        [UnityTest]
        public IEnumerator G3b_LandingOnCeiling_RefillsDash()
        {
            SpawnCeiling(Origin.y + 3f);
            Player.UseDash();
            Player.SetGravitySign(-1);
            EnterAir(Vector2.zero, AirEntry.Fall());
            Assert.IsFalse(Player.HasDashCharge);

            yield return WaitForGround();

            Assert.IsTrue(Player.HasDashCharge);
        }

        // G4: yerdeyken yön dönerse coyote süresi içinde zıplanır.
        [UnityTest]
        public IEnumerator G4_FlipWhileGrounded_CoyoteJumpWorks()
        {
            var floor = SpawnFloor(Origin.y - 1f);
            yield return WaitForGround();
            // Zıplama yerçekimine karşı (aşağı) olacağından zemin yolda kalmasın: yön dönerken kaldırılır
            // (kalsaydı sensör "kafa vurdu" diye zıplamayı keserdi, G4c o durumu sınar).
            Object.Destroy(floor);

            Player.SetGravitySign(-1);
            yield return WaitFixedSteps(2);
            AssertInAir("Yön dönünce kenardan düşmüş gibi havaya geçmeli");

            yield return PressJump();
            yield return WaitFixedSteps(1);

            Assert.That(Player.Velocity.y, Is.LessThan(-1f),
                $"Coyote zıplaması yerçekimine karşı (aşağı) vermeli; hız {Player.Velocity}, konum {Player.PlayerRigidbody.position - Origin}");
        }

        // G4b (a): yerdeyken yön dönerse dash yenilenmez.
        [UnityTest]
        public IEnumerator G4b_FlipWhileGrounded_NoDashRefill()
        {
            yield return LandOnFloor();
            yield return WaitForHitStopEnd();
            Player.UseDash();

            Player.SetGravitySign(-1);
            yield return WaitFixedSteps(2);

            Assert.IsFalse(Player.HasDashCharge);
        }

        // G4b (b): tamponlanmış zıplama yön dönünce korunur; tavana inince tetiklenir.
        [UnityTest]
        public IEnumerator G4b_FlipWhileBuffered_JumpFiresOnCeilingLanding()
        {
            SpawnFloor(Origin.y - 3f);
            SpawnCeiling(Origin.y + 0.55f);
            EnterAir(Vector2.zero, AirEntry.Fall());

            yield return PressJump();
            Player.SetGravitySign(-1);

            float minVelocityY = 0f;
            for (int i = 0; i < 10; i++)
            {
                yield return new WaitForFixedUpdate();
                minVelocityY = Mathf.Min(minVelocityY, Player.Velocity.y);
            }

            Assert.That(minVelocityY, Is.LessThan(-1f), "Tamponlu zıplama tavana inince tetiklenmeliydi");
        }

        // G4c: ters yerçekiminde yerdeki "kafa vurma" (karşı yüzeye çarpma) yükselişi keser.
        [UnityTest]
        public IEnumerator G4c_Flipped_HeadHitOnFloor_CutsRise()
        {
            SpawnCeiling(Origin.y + 1f);
            SpawnFloor(Origin.y - 0.2f);
            Player.SetGravitySign(-1);
            yield return WaitForGround();

            Input.IsJumpHeld = true;
            yield return PressJump();
            for (int i = 0; i < 30 && !Player.IsTouchingCeiling; i++)
                yield return new WaitForFixedUpdate();
            Assert.IsTrue(Player.IsTouchingCeiling, "Karşı yüzeye (zemin) değilmedi");

            yield return WaitFixedSteps(1);
            Input.IsJumpHeld = false;

            Assert.That(Player.Velocity.y, Is.GreaterThanOrEqualTo(-0.01f), "Kafa vurunca düşey hız kesilmeli");
        }

        // ---- GF3 ----

        // G5 (W5/kayma aynası): ters yerçekiminde duvarda kayma yukarı doğrudur, hızı kayma sınırını (W11) geçmez.
        [UnityTest]
        public IEnumerator G5_Flipped_WallSlideGoesUp()
        {
            Player.SetGravitySign(-1);
            yield return SlideOnRightWall();

            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(Player.IsWallSliding, "kaymali");
            Assert.That(Player.Velocity.y, Is.GreaterThan(0f));
            var s = Player.Stats;
            float limit = New_Scripts.Player.WallSlideMath.MaxFall(Player.CurrentWallSlideTime, s.WallSlideTime, s.WallSlideStartMax, s.MaxFall);
            Assert.That(Player.Velocity.y, Is.LessThanOrEqualTo(limit + 0.01f));
        }

        // G5b: ters yerçekiminde kayarken zıplamak duvardan dışarı ve aşağı atar.
        [UnityTest]
        public IEnumerator G5b_Flipped_WallJumpGoesOutAndDown()
        {
            Player.SetGravitySign(-1);
            yield return SlideOnRightWall();
            yield return null;

            yield return PressJump();
            yield return new WaitForFixedUpdate();

            Assert.That(Player.Velocity.x, Is.LessThan(0f), $"duvardan dışarı atmalı, hız {Player.Velocity}");
            Assert.That(Player.Velocity.y, Is.LessThan(0f), $"yerçekimine karşı (aşağı) atmalı, hız {Player.Velocity}");
        }

        // G6: ters yerçekiminde climb hop duvarın alt ucundan yapılır, oyuncu duvarın alt yüzüne "çıkar".
        [UnityTest]
        public IEnumerator G6_Flipped_LedgeClimbAtBottomEdge()
        {
            Player.SetGravitySign(-1);
            float bottom = Player.PlayerRigidbody.position.y - 0.15f;
            SpawnWallHanging(Origin.x + WallTouchOffset, bottom);
            Input.IsRightBumperHeld = true;
            yield return WaitForState<ClimbState>();

            Input.LeftStick = Vector2.down;
            yield return WaitForAir();
            yield return WaitForGround();

            Vector2 position = Player.PlayerRigidbody.position;
            Assert.That(position.x, Is.GreaterThan(Origin.x + WallTouchOffset), "Duvarın alt yüzünün altına çıkmalı");
            Assert.That(position.y, Is.EqualTo(bottom - 0.5f).Within(0.1f));
        }

        // G6c: ters yerçekiminde stick yukarı (ekran-yönlü, yerçekimine göre aşağı) climb hop başlatmaz.
        [UnityTest]
        public IEnumerator G6c_Flipped_LedgeClimbNeedsStickAgainstGravityDirection()
        {
            Player.SetGravitySign(-1);
            SpawnWallHanging(Origin.x + WallTouchOffset, Player.PlayerRigidbody.position.y - 0.15f);
            Input.IsRightBumperHeld = true;
            yield return WaitForState<ClimbState>();

            Input.LeftStick = Vector2.up;
            yield return new WaitForSeconds(0.3f);

            Assert.IsInstanceOf<ClimbState>(Player.CurrentState);
        }

        // G6b: duvardayken yön dönerse duvarda kalınır.
        [UnityTest]
        public IEnumerator G6b_FlipOnWall_StaysOnWall()
        {
            yield return SlideOnRightWall();

            Player.SetGravitySign(-1);
            yield return WaitFixedSteps(3);

            Assert.IsTrue(Player.IsWallSliding || Player.CurrentState is ClimbState,
                $"duvarda kalinmali; durum {Player.CurrentState.GetType().Name}");
        }

        // ---- GF4 ----

        private static readonly Vector2 GravitySwingAnchor = Origin + new Vector2(2f, -3f);

        // G7: ters yerçekiminde durgun tutunan oyuncu node'un üstünde dinlenmeye gelir.
        [UnityTest]
        public IEnumerator G7_Flipped_SwingSettlesAboveAnchor()
        {
            Player.SetGravitySign(-1);
            StartSwingFrom(GravitySwingAnchor);

            yield return new WaitForSeconds(4f);

            Vector2 position = Player.PlayerRigidbody.position;
            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            Assert.That(position.y, Is.GreaterThan(GravitySwingAnchor.y), $"konum {position}");
            Assert.That(Mathf.Abs(position.x - GravitySwingAnchor.x), Is.LessThan(1.5f), $"konum {position}");
        }

        // G8: sallanırken yön dönerse ip kopmaz ve sarkaç yeni yöne salınır.
        [UnityTest]
        public IEnumerator G8_FlipMidSwing_KeepsRope_ReversesPendulum()
        {
            Vector2 anchor = Origin + new Vector2(3f, 3f);
            yield return GrabWithRight(anchor);
            yield return new WaitForSeconds(1f);

            Player.SetGravitySign(-1);
            float maxY = float.MinValue;
            for (int i = 0; i < 100; i++)
            {
                yield return new WaitForFixedUpdate();
                maxY = Mathf.Max(maxY, Player.PlayerRigidbody.position.y);
            }

            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            Assert.IsTrue(Player.RightAnchor.HasValue, "İp kopmamalı");
            Assert.That(maxY, Is.GreaterThan(anchor.y), "Sarkaç ters yöne, node'un üstüne doğru yükselmeli");
        }

        // G8b (S1/S2 aynası): ters yerçekiminde sallanırken tavana (yerçekimi tarafı) hafif eğik çarpınca iner,
        // dik çarpınca kanca kopar.
        [UnityTest]
        public IEnumerator G8b_Flipped_SwingIntoGentleCeiling_Lands([Values(0f, 30f)] float slopeDegrees)
        {
            yield return SwingIntoFlippedSlope(slopeDegrees);

            AssertOnGround();
        }

        [UnityTest]
        public IEnumerator G8c_Flipped_SwingIntoSteepCeiling_BreaksTheHook([Values(60f)] float slopeDegrees)
        {
            yield return SwingIntoFlippedSlope(slopeDegrees, spendDash: true);

            AssertInAir();
            Assert.IsFalse(Player.HasDashCharge);
            Assert.IsNull(Player.RightAnchor);
        }

        private IEnumerator SwingIntoFlippedSlope(float slopeDegrees, bool spendDash = false)
        {
            // SwingRulesTests.SwingIntoSlope'un aynası: yay çapanın üstüne çıkar, yüzey oradan geçer.
            Vector2 surfacePoint = Origin + new Vector2(3f, 1f);
            // Gerçek ayna: y'de yansıtılan eğim işaret değiştirir.
            Vector2 normal = Quaternion.Euler(0f, 0f, -slopeDegrees) * Vector2.down;
            SpawnBox("Slope", surfacePoint - normal * 0.5f, new Vector2(60f, 1f), -slopeDegrees);

            Player.SetGravitySign(-1);
            StartSwingFrom(Origin + new Vector2(3f, -3f));
            if (spendDash) Player.UseDash();
            yield return WaitWhileState<SwingingState>();
        }

        // ---- GF5: yerçekimi bölgesi ----

        private GravityZone SpawnZone(Vector2 center, Vector2 size, GravityDirection direction)
        {
            var go = new GameObject("GravityZone");
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = size;
            var zone = go.AddComponent<GravityZone>();
            SetField(zone, "direction", direction);
            Track(go);
            Physics2D.SyncTransforms();
            return zone;
        }

        private GravityZoneTracker Tracker => Player.GetComponent<GravityZoneTracker>();

        // G9: Up bölgesine düşerek girince hız korunur, yön döner.
        [UnityTest]
        public IEnumerator G9_EnterUpZone_KeepsVelocity_FlipsGravity()
        {
            SpawnZone(Origin + new Vector2(0f, -6f), new Vector2(40f, 8f), GravityDirection.Up);
            // Yatay hız sürtünmeyle sönmesin diye stick sağda tutulur.
            Input.LeftStick = Vector2.right;
            EnterAir(new Vector2(2f, -6f), AirEntry.Fall());
            float gravityStep = Player.Stats.CoreGravity * Time.fixedDeltaTime;

            Vector2 previous = Player.Velocity;
            int steps = 0;
            while (Player.GravitySign == 1 && steps++ < 60)
            {
                previous = Player.Velocity;
                yield return new WaitForFixedUpdate();
            }
            Assert.AreEqual(-1, Player.GravitySign, "Bölgeye girince yön dönmeli");
            Assert.That(Mathf.Abs(Player.Velocity.y - previous.y), Is.LessThanOrEqualTo(gravityStep + 0.01f));

            Vector2 atFlip = Player.Velocity;
            yield return new WaitForFixedUpdate();
            Assert.That(Mathf.Abs(Player.Velocity.y - atFlip.y), Is.LessThanOrEqualTo(gravityStep + 0.01f));
            Assert.That(Player.Velocity.y, Is.LessThan(0f), "Hız sıfırlanmamalı");
            Assert.That(Player.Velocity.x, Is.GreaterThanOrEqualTo(previous.x - 0.01f), "Yatay hız korunmalı");
        }

        // G10: bölgeden çıkınca Down.
        [UnityTest]
        public IEnumerator G10_ExitZone_ReturnsToDown()
        {
            SpawnZone(Origin, new Vector2(4f, 4f), GravityDirection.Up);
            yield return WaitFixedSteps(2);
            Assert.AreEqual(-1, Player.GravitySign);

            Teleport(Origin + new Vector2(20f, 0f));
            yield return WaitFixedSteps(2);

            Assert.AreEqual(1, Player.GravitySign);
        }

        // G10b: kenarı açık Up bölgesinde 5 sn salınım: oyuncu takılmaz ve hız büyümez.
        [UnityTest]
        public IEnumerator G10b_OpenEdgeZone_BobsWithoutGrowth()
        {
            // Üst kenar Origin.y - 2.
            SpawnZone(Origin + new Vector2(0f, -22f), new Vector2(40f, 40f), GravityDirection.Up);
            EnterAir(Vector2.zero, AirEntry.Fall());

            int flips = 0;
            int sign = Player.GravitySign;
            float entrySpeed = 0f;
            float maxSpeed = 0f;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = 0; i < 250; i++)
            {
                yield return new WaitForFixedUpdate();
                float speed = Mathf.Abs(Player.Velocity.y);
                if (Player.GravitySign != sign)
                {
                    sign = Player.GravitySign;
                    flips++;
                    if (entrySpeed == 0f) entrySpeed = speed;
                }
                maxSpeed = Mathf.Max(maxSpeed, speed);
                minY = Mathf.Min(minY, Player.PlayerRigidbody.position.y - Origin.y);
                maxY = Mathf.Max(maxY, Player.PlayerRigidbody.position.y - Origin.y);
            }

            Assert.That(flips, Is.GreaterThanOrEqualTo(4), "Sınırda salınmalı");
            // Örnekleme payı bir yerçekimi adımı (CM5'te 128 × dt ≈ 2.1; eskiden %10 yetiyordu).
            float oneStep = Player.Stats.CoreGravity * Time.fixedDeltaTime;
            Assert.That(maxSpeed, Is.LessThanOrEqualTo(entrySpeed + oneStep + 0.01f), $"giriş {entrySpeed}, en çok {maxSpeed}, dönüş {flips}");
            Assert.That(minY, Is.GreaterThan(-5f), $"min {minY}");
            Assert.That(maxY, Is.LessThan(1f), $"max {maxY}");
        }

        // G16 (onaylı): yakınsak sınırdaki dünya-sabit tek yönlü platform. Up bölgesinden yukarı gelen
        // oyuncu içinden geçer; Down tarafına geçince geri düşer, üstüne iner, yerde durur ve yön Down'da kalır.
        [UnityTest]
        public IEnumerator G16_WorldFixedOneWay_AtConvergentBoundary_PassesUpThenLandsOnTop()
        {
            // Up bölgesi: üst kenar Origin.y - 2. Platform ince (0.2), üst yüzü Origin.y - 1.9.
            SpawnZone(Origin + new Vector2(0f, -22f), new Vector2(40f, 40f), GravityDirection.Up);
            var platform = SpawnBox("OneWay", Origin + new Vector2(0f, -2f), new Vector2(30f, 0.2f), 0f);
            platform.layer = OneWayLayer;
            platform.AddComponent<New_Scripts.Platform.WorldFixedOneWay>();
            Physics2D.SyncTransforms();

            // Bölgenin içinde, Up yerçekiminde yukarı hızla başla.
            yield return ResetPlayerAt(Origin + new Vector2(0f, -8f));
            EnterAir(new Vector2(0f, 20f), AirEntry.Fall());

            float maxY = float.MinValue;
            for (int i = 0; i < 200; i++)
            {
                yield return new WaitForFixedUpdate();
                maxY = Mathf.Max(maxY, Player.PlayerRigidbody.position.y - Origin.y);
            }

            // Platformun içinden geçip üstüne çıkmış olmalı (üst yüz -1.9, kutu yarı boyu 0.5).
            Assert.That(maxY, Is.GreaterThan(-1.9f + 0.5f + 0.3f), $"platformdan geçmeliydi, en yüksek {maxY}");
            // Sonunda platformun üstünde, yerde, yön Down.
            Assert.IsTrue(Player.PhysicsHandler.IsGrounded, "platformun üstüne inip yerde durmalı");
            Assert.AreEqual(1, Player.GravitySign);
            Assert.That(Player.PlayerRigidbody.position.y - Origin.y, Is.EqualTo(-1.9f + 0.5f).Within(0.1f));
        }

        // G16b: işaretsiz tek yönlü platform bugünkü gibi: Up yerçekiminde alt yüzü zemin (G2a zaten kapsıyor);
        // işaretli olanın alt yüzü ise zemin değil.
        [UnityTest]
        public IEnumerator G16b_WorldFixedOneWay_UnderFace_IsNotGroundInUpGravity()
        {
            var platform = SpawnBox("OneWay", Origin + new Vector2(0f, 2.1f), new Vector2(60f, 0.2f), 0f);
            platform.layer = OneWayLayer;
            platform.AddComponent<New_Scripts.Platform.WorldFixedOneWay>();
            Physics2D.SyncTransforms();

            Player.SetGravitySign(-1);
            EnterAir(Vector2.zero, AirEntry.Fall());
            for (int i = 0; i < 30; i++) yield return new WaitForFixedUpdate();

            Assert.That(Player.PlayerRigidbody.position.y, Is.GreaterThan(Origin.y + 2.2f), "alt yüzden geçip üste çıkmalı");
        }

        // G10c: uyuyan odadaki (kapalı) bölge sayılmaz; uyanınca yine geçerli.
        [UnityTest]
        public IEnumerator G10c_DisabledZone_DoesNotCount()
        {
            var zone = SpawnZone(Origin, new Vector2(40f, 40f), GravityDirection.Up);
            yield return WaitFixedSteps(2);
            Assert.AreEqual(-1, Player.GravitySign);

            zone.gameObject.SetActive(false);
            yield return WaitFixedSteps(2);
            Assert.AreEqual(1, Player.GravitySign);

            zone.gameObject.SetActive(true);
            yield return WaitFixedSteps(2);
            Assert.AreEqual(-1, Player.GravitySign);
        }

        // G11: bölgenin içine ışınlanıp Recompute → bölgenin yönü hemen; dışında → Down.
        [UnityTest]
        public IEnumerator G11_Recompute_AfterTeleport_DerivesFromPosition()
        {
            SpawnZone(Origin + new Vector2(20f, 0f), new Vector2(4f, 4f), GravityDirection.Up);

            Teleport(Origin + new Vector2(20f, 0f));
            Tracker.Recompute();
            Assert.AreEqual(-1, Player.GravitySign);

            Teleport(Origin);
            Tracker.Recompute();
            Assert.AreEqual(1, Player.GravitySign);
            yield break;
        }

        // G11b: üst üste iki bölge, son girilen kazanır; ondan çıkınca alttaki geçerli.
        [UnityTest]
        public IEnumerator G11b_OverlappingZones_LastEnteredWins()
        {
            SpawnZone(Origin, new Vector2(40f, 40f), GravityDirection.Up);
            yield return WaitFixedSteps(2);
            Assert.AreEqual(-1, Player.GravitySign);

            var second = SpawnZone(Origin, new Vector2(40f, 40f), GravityDirection.Down);
            yield return WaitFixedSteps(2);
            Assert.AreEqual(1, Player.GravitySign);

            second.gameObject.SetActive(false);
            yield return WaitFixedSteps(2);
            Assert.AreEqual(-1, Player.GravitySign);
        }

        // ---- GF6: yerçekimi node'u ----

                private static readonly Vector2 FlipNodePosition = Origin + new Vector2(0f, 3f);

        private GameObject SpawnFlipNode(GravityZone zone)
        {
            GameObject node = SpawnNode(FlipNodePosition);
            node.SetActive(false);
            var effect = node.AddComponent<GravityFlipRotationEffect>();
            SetField(effect, "zone", zone);
            var rotation = node.AddComponent<FullRotationNode>();
            SetField(rotation, "rotationEffectComponent", effect);
            node.SetActive(true);
            return node;
        }

        /// <summary>Node'un altından yüksek teğet hızla tutunur: ip etrafında tam tur atacak kadar.
        /// Tam tur için dipte en az √(5·g·L) gerekir; hız sallanma yerçekiminden türetilir (KY0'da 32 → 128.6).</summary>
        private void StartLoopingSwing()
        {
            float rope = Vector2.Distance(Player.PlayerRigidbody.position, FlipNodePosition);
            Player.Velocity = new Vector2(1.3f * Mathf.Sqrt(5f * Player.Stats.CoreGravity * rope), 0f);
            StartSwingFrom(FlipNodePosition);
        }

        private IEnumerator WaitForZone(GravityZone zone, GravityDirection expected)
        {
            for (int i = 0; i < 150 && zone.Current != expected; i++)
                yield return new WaitForFixedUpdate();
            Assert.AreEqual(expected, zone.Current,
                $"Tam turda bölge çevrilmeli (oyuncu {Player.PlayerRigidbody.position}, hız {Player.Velocity}, yerçekimi {Player.GravitySign}, durum {Player.CurrentState?.GetType().Name})");
        }

        // G12: oda bölgesinin içinde node etrafında 360° → bölge ve GravitySign döner, ip kopmaz.
        [UnityTest]
        public IEnumerator G12_FullRotation_FlipsRoomZone()
        {
            var zone = SpawnZone(Origin, new Vector2(30f, 30f), GravityDirection.Down);
            SpawnFlipNode(zone);
            yield return null;

            StartLoopingSwing();
            Assert.AreEqual(1, Player.GravitySign);
            yield return WaitForZone(zone, GravityDirection.Up);
            yield return WaitFixedSteps(2);

            Assert.AreEqual(-1, Player.GravitySign);
            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            Assert.IsTrue(Player.RightAnchor.HasValue);
        }

        // G12b: aynı tutunuşta ikinci tur yeniden çevirmez (OncePerConnection); bırakıp tutununca çevirir.
        // Sarkaç sönümlendiği için aynı tutunuşta ikinci tam tur atılamıyor; kısıt efekt tekrar istenerek sınanır.
        [UnityTest]
        public IEnumerator G12b_OncePerConnection()
        {
            var zone = SpawnZone(Origin, new Vector2(30f, 30f), GravityDirection.Down);
            var rotation = SpawnFlipNode(zone).GetComponent<FullRotationNode>();
            yield return null;

            StartLoopingSwing();
            yield return WaitForZone(zone, GravityDirection.Up);

            Assert.IsFalse(rotation.CanTrigger);
            rotation.TriggerRotationEffect();
            Assert.AreEqual(GravityDirection.Up, zone.Current);

            Input.IsRightTriggerHeld = false;
            yield return WaitForAir();
            Teleport(Origin);
            StartLoopingSwing();

            yield return WaitForZone(zone, GravityDirection.Down);
        }

        // G12c: bölge çevrilince kanala bölge ve yeni yön yayınlanır.
        [UnityTest]
        public IEnumerator G12c_Flip_RaisesChannel()
        {
            var zone = SpawnZone(Origin + new Vector2(50f, 0f), new Vector2(4f, 4f), GravityDirection.Down);
            var channel = ScriptableObject.CreateInstance<GravityDirectionEventChannelSO>();
            SetField(zone, "changedChannel", channel);
            GravityZone raisedZone = null;
            var raised = GravityDirection.Down;
            int count = 0;
            channel.OnRaised += (z, d) => { raisedZone = z; raised = d; count++; };

            zone.Flip();
            Assert.AreSame(zone, raisedZone);
            Assert.AreEqual(GravityDirection.Up, raised);

            zone.ResetToAuthored();
            Assert.AreEqual(GravityDirection.Down, raised);
            zone.ResetToAuthored();
            Assert.AreEqual(2, count, "Zaten yazıldığı yöndeyken yayın yok");

            Object.Destroy(channel);
            yield break;
        }

        private IEnumerator KillAndWaitForRespawn()
        {
            Player.GetComponent<PlayerHealth>().Kill();
            float deadline = Time.unscaledTime + 8f;
            while ((!Player.gameObject.activeInHierarchy || Player.IsPaused) && Time.unscaledTime < deadline)
                yield return null;
            Assert.IsTrue(Player.gameObject.activeInHierarchy && !Player.IsPaused, "Respawn tamamlanmadı");
        }

        private static Vector2 RespawnPosition()
        {
            var manager = Object.FindFirstObjectByType<RespawnManager>();
            var field = typeof(RespawnManager).GetField("_currentRespawnPoint",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return ((Transform)field.GetValue(manager)).position;
        }

        // G13: ölünce çevrilmiş bölge yazıldığı yöne döner; bölge dışında doğan oyuncu Down.
        [UnityTest]
        public IEnumerator G13_Death_ResetsZone_ThenRecomputes()
        {
            var zone = SpawnZone(Origin, new Vector2(30f, 30f), GravityDirection.Down);
            yield return null;
            zone.Flip();
            yield return WaitFixedSteps(2);
            Assert.AreEqual(-1, Player.GravitySign);

            yield return KillAndWaitForRespawn();

            Assert.AreEqual(GravityDirection.Down, zone.Current);
            Assert.AreEqual(1, Player.GravitySign);
        }

        // G13c: respawn noktası bir Up bölgesinin içindeyse oyuncu ters yerçekimiyle doğar.
        [UnityTest]
        public IEnumerator G13c_RespawnInsideUpZone_StartsFlipped()
        {
            SpawnZone(RespawnPosition(), new Vector2(3f, 3f), GravityDirection.Up);
            yield return null;

            yield return KillAndWaitForRespawn();

            Assert.AreEqual(-1, Player.GravitySign);
        }

        // G13b: odadan çıkınca Down; geri dönünce bölgenin son yönü (ölüm yoksa korunur).
        [UnityTest]
        public IEnumerator G13b_LeaveAndReturn_ZoneKeepsDirection()
        {
            var zone = SpawnZone(Origin, new Vector2(6f, 6f), GravityDirection.Down);
            yield return null;
            zone.Flip();
            yield return WaitFixedSteps(2);
            Assert.AreEqual(-1, Player.GravitySign);

            Teleport(Origin + new Vector2(20f, 0f));
            yield return WaitFixedSteps(2);
            Assert.AreEqual(1, Player.GravitySign);

            Teleport(Origin);
            yield return WaitFixedSteps(2);
            Assert.AreEqual(-1, Player.GravitySign);
        }

        // ---- GF7: görsel ----

        // G14: yön dönünce baktığı yön korunur (dash yönü de), sprite X'te telafi edilir.
        [UnityTest]
        public IEnumerator G14_Flip_KeepsFacing()
        {
            Input.LeftStick = Vector2.right;
            yield return null;
            yield return null;
            Input.LeftStick = Vector2.zero;
            EnterAir(Vector2.zero, AirEntry.Fall());
            yield return null;
            Assert.AreEqual(Vector2.right, Player.FacingDirection);

            Player.SetGravitySign(-1);
            Assert.AreEqual(Vector2.right, Player.FacingDirection, "Yön dönünce aynı karede de korunmalı");
            yield return null;
            Assert.AreEqual(Vector2.right, Player.FacingDirection);
            Assert.IsFalse(Player.SpriteRenderer.flipX, "takla başlamadan sprite ters yöne bakmamalı");
            yield return new WaitForSeconds(Player.Stats.GravityFlipSettleTime + 0.05f);
            Assert.AreEqual(Vector2.right, Player.FacingDirection);
            Assert.IsTrue(Player.SpriteRenderer.flipX, "180°'de X aynalandığı için flipX telafi etmeli");

            Input.LeftStick = Vector2.left;
            yield return null;
            yield return null;
            Assert.AreEqual(Vector2.left, Player.FacingDirection);
            Assert.IsFalse(Player.SpriteRenderer.flipX);
        }

        // G14b: görsel kök ~0.15 sn'de 180°'ye döner ve geri gelir; Rigidbody'li obje dönmez.
        [UnityTest]
        public IEnumerator G14b_VisualRoot_FlipsAndReturns()
        {
            var visual = Player.GetComponentInChildren<PlayerGravityVisual>();
            Assert.IsNotNull(visual, "Player altında PlayerGravityVisual'lı görsel kök olmalı");
            Assert.IsTrue(Player.SpriteRenderer.transform.IsChildOf(visual.transform), "gövde sprite'ı görsel kökle birlikte dönmeli");

            Player.SetGravitySign(-1);
            yield return new WaitForSeconds(Player.Stats.GravityFlipVisualDuration + 0.1f);
            Assert.That(visual.transform.localEulerAngles.z, Is.EqualTo(180f).Within(0.5f));
            Assert.That(Player.transform.eulerAngles.z, Is.EqualTo(0f).Within(0.01f));

            Player.SetGravitySign(1);
            yield return new WaitForSeconds(Player.Stats.GravityFlipVisualDuration + 0.1f);
            Assert.That(Mathf.DeltaAngle(visual.transform.localEulerAngles.z, 0f), Is.EqualTo(0f).Within(0.5f));
        }

        // G15: bölge görseli bölge boyutundadır ve bölgenin o anki yönünü (uyanınca da) gösterir.
        [UnityTest]
        public IEnumerator G15_Arrows_FollowZoneDirection()
        {
            var zone = SpawnZone(Origin + new Vector2(50f, 0f), new Vector2(6f, 4f), GravityDirection.Down);
            var visual = zone.gameObject.AddComponent<GravityZoneVisual>();
            var renderer = visual.GetComponent<MeshRenderer>();
            var block = new MaterialPropertyBlock();
            float Direction()
            {
                renderer.GetPropertyBlock(block);
                return block.GetFloat("_Direction");
            }

            Assert.AreEqual(new Vector2(6f, 4f), (Vector2)visual.GetComponent<MeshFilter>().sharedMesh.bounds.size);
            Assert.AreEqual(1f, Direction());

            zone.Flip();
            Assert.AreEqual(-1f, Direction());

            zone.gameObject.SetActive(false);
            zone.ResetToAuthored();
            zone.gameObject.SetActive(true);
            Assert.AreEqual(1f, Direction());
            yield break;
        }

        // G14c: animatöre giden dikey hız yerçekimine göredir (ters yerçekiminde aşağı gitmek "yükselmek").
        [UnityTest]
        public IEnumerator G14c_AnimatorVerticalVelocity_IsRelativeToGravity()
        {
            var animator = Player.SpriteRenderer.GetComponent<Animator>();
            Player.SetGravitySign(-1);
            EnterAir(new Vector2(0f, -10f), AirEntry.Fall());
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;

            Assert.That(Player.Velocity.y, Is.LessThan(0f), "test kurulumu");
            Assert.That(animator.GetFloat("VerticalVelocity"), Is.GreaterThan(0f));
        }

        // G7b: node'un asılan tarafında (normalde altı, tersken üstü) kancayı tutan kolun stick'i ekran-yönlü iter.
        // Gerçek tutunuş, iki kol; normal yerçekimi (gravity = 1) davranışın değişmediğini sınar.
        [UnityTest]
        public IEnumerator G7b_SwingStickIsScreenDirected([Values(1, -1)] int gravity,
            [Values(ActiveArm.Left, ActiveArm.Right)] ActiveArm arm, [Values(1f, -1f)] float stick)
        {
            Player.SetGravitySign(gravity);
            // Normal: node oyuncunun üstünde. Ters: node oyuncunun altında.
            Vector2 node = Origin + new Vector2(0f, 3f * gravity);
            if (arm == ActiveArm.Left) yield return GrabWithLeft(node);
            else yield return GrabWithRight(node);

            if (arm == ActiveArm.Left) Input.LeftStick = new Vector2(stick, 0f);
            else Input.RightStick = new Vector2(stick, 0f);
            float startX = Player.PlayerRigidbody.position.x;

            yield return WaitFixedSteps(10);

            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            float moved = Player.PlayerRigidbody.position.x - startX;
            Assert.That(moved * stick, Is.GreaterThan(0.05f), $"stick {stick}, kayma {moved}, hız {Player.Velocity}");
        }

        // G7c: üst yarısı ters olan node'da stick bırakılmadan tutulursa dönüş yönü değişmez, tam tur atılır.
        [UnityTest]
        public IEnumerator G7c_HeldStickKeepsRotationDirectionAcrossGravityFlip()
        {
            Vector2 node = Origin + new Vector2(0f, 4f);
            SpawnZone(node + new Vector2(0f, 10.5f), new Vector2(40f, 20f), GravityDirection.Up);
            yield return GrabWithLeft(node);

            Input.LeftStick = Vector2.right;
            float rotation = 0f;
            yield return MeasureRotation(node, 150, total => rotation = total);

            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            Assert.That(rotation, Is.GreaterThan(360f));
        }
    }
}
