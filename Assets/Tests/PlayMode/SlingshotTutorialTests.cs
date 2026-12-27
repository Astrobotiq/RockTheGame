using System.Collections;
using System.Collections.Generic;
using New_Scripts.Collectible;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.Player.States;
using New_Scripts.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Oda 10 sapan tutorial'ı (docs/systems/slingshot-tutorial.md): odanın gerçek geometrisi ve node'ları, gerçek oyuncu, sahte girdi.
    /// Her test odanın kendi tutorial bileşenini kapatıp taze bir tane kurar. Asıl korunan şey zamanın her çıkışta geri gelmesi,
    /// sütundan sonra hiç durmaması ve dash'in kelebeğe ulaşmasıdır.
    /// </summary>
    public class SlingshotTutorialTests : PlayerRuleTestBase
    {
        private float _baseFixedDt;
        private SlingshotTutorial _roomTutorial;
        private SlingshotTutorial _tutorial;
        private Fairy _fairy;
        private Transform _n1;
        private Transform _n2;
        private Transform _n3;
        private readonly List<SlingshotTutorialStep> _steps = new List<SlingshotTutorialStep>();

        private static Transform FindIn(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        [UnitySetUp]
        public IEnumerator BuildTutorial()
        {
            _baseFixedDt = Time.fixedDeltaTime;
            _steps.Clear();

            Room room = null;
            foreach (var r in Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.transform.root.name.StartsWith("RoomNew-10-New")) room = r;
            Assert.IsNotNull(room, "NewScene'de oda 10 bulunamadı");
            room.SetAsCurrent();

            Transform root = room.transform.root;
            _roomTutorial = root.GetComponentInChildren<SlingshotTutorial>(true);
            Assert.IsNotNull(_roomTutorial, "Oda 10'da SlingshotTutorial yok");
            _roomTutorial.enabled = false;

            _n1 = FindIn(root, "Circle (1)");
            _n2 = FindIn(root, "Circle");
            _fairy = FindIn(root, "Fairy").GetComponent<Fairy>();
            Assert.IsNotNull(_fairy);

            var go = new GameObject("SlingshotTutorial_Test");
            go.SetActive(false);
            Track(go);
            _tutorial = go.AddComponent<SlingshotTutorial>();
            SetField(_tutorial, "settings", ScriptableObject.CreateInstance<SlingshotTutorialSettingsSO>());
            SetField(_tutorial, "player", Player);
            SetField(_tutorial, "node1", _n1);
            SetField(_tutorial, "node2", _n2);
            _n3 = FindIn(root, "Circle (2)");
            SetField(_tutorial, "fairy", _fairy);
            _tutorial.StepChanged += s => _steps.Add(s);
            go.SetActive(true);
            yield return null;
            Physics2D.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator RestoreAlways()
        {
            if (_tutorial != null) _tutorial.enabled = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _baseFixedDt;
            if (_roomTutorial != null) _roomTutorial.enabled = true;
            if (Player != null) Player.DashAssistPoint = null;
            yield break;
        }

        private IEnumerator WaitForStep(SlingshotTutorialStep step, float timeout = 6f)
        {
            float deadline = Time.unscaledTime + timeout;
            while (_tutorial.Step != step && Time.unscaledTime < deadline) yield return null;
            Assert.AreEqual(step, _tutorial.Step,
                $"Adım; geçilenler: {string.Join(",", _steps)}, durum {Player.CurrentState?.GetType().Name}, konum {Player.PlayerRigidbody.position}");
        }

        /// <summary>Kenara yakın zıplayıp node'a erişilen tepeye gelir (Wait → Hold).</summary>
        private IEnumerator JumpFromEdge(float startX, float jumpAtX, float groundY, SlingshotTutorialStep hold)
        {
            yield return ResetPlayerAt(new Vector2(startX, groundY));
            yield return new WaitForSeconds(0.3f);
            Input.LeftStick = Vector2.right;
            float deadline = Time.unscaledTime + 4f;
            bool jumped = false;
            while (Time.unscaledTime < deadline && _tutorial.Step != hold)
            {
                if (!jumped && Player.PlayerRigidbody.position.x >= jumpAtX && Player.IsInNormalGround)
                {
                    Input.IsJumpPressed = true;
                    Input.IsJumpHeld = true;
                    jumped = true;
                    yield return null;
                    Input.IsJumpPressed = false;
                }
                else yield return null;
            }
            Input.LeftStick = Vector2.zero;
            Input.IsJumpHeld = false;
            yield return WaitForStep(hold);
        }

        private void AimBothArmsAt(Vector2 node)
        {
            Vector2 toNode = (node - Player.PlayerRigidbody.position).normalized;
            Input.LeftStick = toNode;
            Input.RightStick = toNode;
            Input.IsLeftTriggerHeld = true;
            Input.IsRightTriggerHeld = true;
        }

        private void ReleaseArms()
        {
            Input.IsLeftTriggerHeld = false;
            Input.IsRightTriggerHeld = false;
            Input.RightStick = Vector2.zero;
            Input.LeftStick = Vector2.right;
        }

        /// <summary>Oyuncu zemin kenarından N1'e sapan atıp sütuna iner.</summary>
        private IEnumerator ReachColumn()
        {
            yield return JumpFromEdge(682f, 687.5f, 48.6f, SlingshotTutorialStep.Hold1);
            Assert.AreEqual(0f, Time.timeScale, "Hold1'de zaman durmalı");
            AimBothArmsAt(_tutorial.Node1Position);
            yield return WaitForStep(SlingshotTutorialStep.Sling1);
            Assert.AreEqual(1f, Time.timeScale, "Sapan atılınca zaman 1");
            yield return new WaitForSeconds(0.5f);
            ReleaseArms();
            yield return WaitForStep(SlingshotTutorialStep.Wait2, 6f);
        }

        /// <summary>
        /// Sütunun sağ kenarından zıplayıp N2'ye sapan atar ve kelebek dash menziline girene kadar uçar; zaman hiç durmaz.
        /// <paramref name="throwAtX"/> verilirse tepe beklenmez: oyuncu yükselirken o x'te atar.
        /// </summary>
        private IEnumerator FlyToFairyRange(float jumpAtX = 738.5f, float? throwAtX = null)
        {
            yield return ReachColumn();
            Input.Clear();
            yield return ResetPlayerAt(new Vector2(Player.PlayerRigidbody.position.x, 49.6f));
            Input.LeftStick = Vector2.right;
            float deadline = Time.unscaledTime + 4f;
            bool jumped = false;
            while (Time.unscaledTime < deadline)
            {
                if (!jumped && Player.PlayerRigidbody.position.x >= jumpAtX && Player.IsInNormalGround)
                {
                    Input.IsJumpPressed = true;
                    Input.IsJumpHeld = true;
                    jumped = true;
                    yield return null;
                    Input.IsJumpPressed = false;
                }
                else yield return null;
                if (!jumped || !Player.IsInNormalAir) continue;
                if (throwAtX.HasValue ? Player.PlayerRigidbody.position.x >= throwAtX.Value : Player.Velocity.y <= 0f) break;
            }
            if (throwAtX.HasValue)
                Assert.Greater(Player.Velocity.y, 0f, $"Erken atış yükselirken olmalı: {Player.PlayerRigidbody.position}");
            Input.IsJumpHeld = false;
            AimBothArmsAt(_tutorial.Node2Position);
            yield return WaitForStep(SlingshotTutorialStep.Sling2);
            deadline = Time.unscaledTime + 3f;
            while (Time.unscaledTime < deadline && (Player.CurrentState is SlingshotState || FairyDistance() > Player.Stats.DashDistance))
            {
                AssertTimeFlows();
                yield return null;
            }
            ReleaseArms();
            Assert.LessOrEqual(FairyDistance(), Player.Stats.DashDistance + 0.8f,
                $"Uçuş kelebeğin dash menzilinden geçmeli: {Player.PlayerRigidbody.position}");
            Assert.AreEqual(SlingshotTutorialStep.Sling2, _tutorial.Step);
        }

        private float FairyDistance() => Vector2.Distance(_tutorial.FairyPosition, Player.PlayerRigidbody.position);

        private static void AssertTimeFlows() => Assert.AreEqual(1f, Time.timeScale, "İkinci kısımda zaman durmamalı");

        [UnityTest]
        public IEnumerator SecondPart_DashReachesFairy_ThenNode3_WithoutStopping()
        {
            yield return FlyToFairyRange();
            yield return DashToFairyThenNode3();
        }

        [UnityTest]
        public IEnumerator EarlyThrow_WhileRising_StillReachesFairy()
        {
            yield return FlyToFairyRange(jumpAtX: 737f, throwAtX: 739f);
            yield return DashToFairyThenNode3();
        }

        /// <summary>Uçarken kabaca (30° sapmayla) kelebeğe dash, hak yenilenince N3'e sapan; zaman her karede akar.</summary>
        private IEnumerator DashToFairyThenNode3()
        {
            Assert.IsFalse(Player.CanSlingshot, "İkinci sapandan sonra hak bitmiş olmalı");
            Vector2 toFairy = _tutorial.FairyPosition - Player.PlayerRigidbody.position;
            Input.LeftStick = Quaternion.Euler(0f, 0f, 30f) * toFairy.normalized;
            yield return null;
            Input.IsDashPressed = true;
            float deadline = Time.unscaledTime + 1f;
            while (!(Player.CurrentState is DashState) && Time.unscaledTime < deadline) { AssertTimeFlows(); yield return null; }
            Input.IsDashPressed = false;
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "Uçuşta dash başlamalı");

            deadline = Time.unscaledTime + 1.5f;
            while (!Player.CanSlingshot && Time.unscaledTime < deadline) { AssertTimeFlows(); yield return null; }
            Assert.IsTrue(Player.CanSlingshot, $"Dash kelebeğe ulaşıp hakkı yenilemeli: {Player.PlayerRigidbody.position}");

            deadline = Time.unscaledTime + 2f;
            while (!(Player.CurrentState is SlingshotState) && Time.unscaledTime < deadline)
            {
                AssertTimeFlows();
                AimBothArmsAt(_n3.position);
                yield return null;
            }
            Assert.IsInstanceOf<SlingshotState>(Player.CurrentState, $"N3'e durmadan sapan atılabilmeli: {Player.PlayerRigidbody.position}");
            AssertTimeFlows();
            ReleaseArms();
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
            Assert.IsFalse(Player.DashAssistPoint.HasValue, "Dash yardımı bitince kalkmalı");
        }

        [UnityTest]
        public IEnumerator DeathAtHold1_RestoresTime()
        {
            yield return JumpFromEdge(682f, 687.5f, 48.6f, SlingshotTutorialStep.Hold1);
            Assert.AreEqual(0f, Time.timeScale);

            Player.GetComponent<PlayerHealth>().Kill();

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
            Assert.AreEqual(SlingshotTutorialStep.Wait1, _tutorial.Step);

            float deadline = Time.unscaledTime + 8f;
            while ((!Player.gameObject.activeInHierarchy || Player.IsPaused) && Time.unscaledTime < deadline) yield return null;
        }

        [UnityTest]
        public IEnumerator DeathInSecondFlight_RestartsFromColumn()
        {
            yield return FlyToFairyRange();

            Player.GetComponent<PlayerHealth>().Kill();

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _tutorial.Step, "Sütuna ulaşıldıysa ikinci turdan");
            Assert.IsFalse(Player.DashAssistPoint.HasValue, "Ölünce dash yardımı kalkar");

            float deadline = Time.unscaledTime + 8f;
            while ((!Player.gameObject.activeInHierarchy || Player.IsPaused) && Time.unscaledTime < deadline) yield return null;
        }

        [UnityTest]
        public IEnumerator DisableWhileHoldingRestoresTime()
        {
            yield return JumpFromEdge(682f, 687.5f, 48.6f, SlingshotTutorialStep.Hold1);

            _tutorial.enabled = false;

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
        }
    }
}
