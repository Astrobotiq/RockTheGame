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
    /// kelebeğin ve N3'ün başta gizli olması ve uçtan uca akıştır.
    /// </summary>
    public class SlingshotTutorialTests : PlayerRuleTestBase
    {
        private float _baseFixedDt;
        private SlingshotTutorial _roomTutorial;
        private SlingshotTutorial _tutorial;
        private Fairy _fairy;
        private Transform _n1;
        private Transform _n2;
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
            SetField(_tutorial, "node3", FindIn(root, "Circle (2)"));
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
        /// Sütunun sağ kenarından zıplayıp N2'ye sapan atar (ipucusuz); Freeze3'te durur.
        /// <paramref name="throwAtX"/> verilirse tepe beklenmez: oyuncu yükselirken o x'te atar.
        /// </summary>
        private IEnumerator ReachFreeze3(float jumpAtX = 738.5f, float? throwAtX = null)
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
            Assert.AreEqual(1f, Time.timeScale, "N2'de zaman durmamalı");
            yield return WaitForStep(SlingshotTutorialStep.Freeze3);
            ReleaseArms();
            Input.LeftStick = Vector2.zero;
        }

        [UnityTest]
        public IEnumerator FullFlow_Node1_Node2_Fairy_RestoresTime()
        {
            yield return ReachFreeze3();

            yield return WaitForStep(SlingshotTutorialStep.AimFairy);
            Assert.AreEqual(0f, Time.timeScale, "Kelebek adımında zaman durmalı");
            yield return DashToFairy();
        }

        /// <summary>AimFairy'den: nişan, dash, kelebek, N3 sapanı ve Done; sonunda zaman 1.</summary>
        private IEnumerator DashToFairy()
        {
            Vector2 fairyPos = _tutorial.FairyPosition;
            float distance = Vector2.Distance(fairyPos, Player.PlayerRigidbody.position);
            Assert.Less(distance, Player.Stats.DashDistance + 0.8f, "Kelebek donan oyuncudan dash menzilinde olmalı");
            Assert.Greater(distance, 2f, "Kelebek oyuncunun içinde durmamalı, ulaşılacak bir nokta olmalı");

            // Nişan: kelebeğe yönel (yuvarlanmamış, 10° sapmayla), dash tuşuna bas; dash kelebeğe yardım eder.
            Vector2 toFairy = fairyPos - Player.PlayerRigidbody.position;
            float a = Mathf.Atan2(toFairy.y, toFairy.x) + 10f * Mathf.Deg2Rad;
            Input.LeftStick = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            yield return WaitForStep(SlingshotTutorialStep.DashFairy);
            Input.IsDashPressed = true;
            float deadline = Time.unscaledTime + 1f;
            while (!(Player.CurrentState is DashState) && Time.unscaledTime < deadline) yield return null;
            Input.IsDashPressed = false;
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "Zaman 0'dayken dash başlamalı");
            Input.LeftStick = Vector2.zero;

            yield return WaitForStep(SlingshotTutorialStep.Hold4, 3f);
            Assert.IsTrue(Player.CanSlingshot, "Kelebek hakkı yenilemeli");
            float hold = Time.unscaledTime + 0.5f;
            while (Time.unscaledTime < hold) yield return null;
            Assert.AreEqual(0f, Time.timeScale, "N3'te zaman durmalı");

            AimBothArmsAt(_tutorial.Node3Position);
            yield return WaitForStep(SlingshotTutorialStep.Done);
            deadline = Time.unscaledTime + 1f;
            while (Time.timeScale < 1f && Time.unscaledTime < deadline) yield return null;
            ReleaseArms();
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
            Assert.IsFalse(Player.DashAssistPoint.HasValue, "Dash yardımı bitince kalkmalı");
        }

        [UnityTest]
        public IEnumerator EarlyThrow_WhileRising_StillReachesFairy()
        {
            yield return ReachFreeze3(jumpAtX: 737f, throwAtX: 739f);
            yield return WaitForStep(SlingshotTutorialStep.AimFairy);
            Assert.AreEqual(0f, Time.timeScale, "Kelebek adımında zaman durmalı");
            yield return DashToFairy();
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
        public IEnumerator DeathAtFreeze3_RestoresTime_RestartsFromColumn()
        {
            yield return ReachFreeze3();
            yield return WaitForStep(SlingshotTutorialStep.AimFairy);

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
