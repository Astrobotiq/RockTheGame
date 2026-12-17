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
        private TutorialNodeDrop _node3;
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
            _node3 = FindIn(root, "Circle (2)").GetComponent<TutorialNodeDrop>();
            _fairy = FindIn(root, "Fairy").GetComponent<Fairy>();
            Assert.IsNotNull(_node3);
            Assert.IsNotNull(_fairy);

            var go = new GameObject("SlingshotTutorial_Test");
            go.SetActive(false);
            Track(go);
            _tutorial = go.AddComponent<SlingshotTutorial>();
            SetField(_tutorial, "settings", ScriptableObject.CreateInstance<SlingshotTutorialSettingsSO>());
            SetField(_tutorial, "player", Player);
            SetField(_tutorial, "node1", _n1);
            SetField(_tutorial, "node2", _n2);
            SetField(_tutorial, "node3", _node3);
            SetField(_tutorial, "fairy", _fairy);
            SetField(_tutorial, "obstacleMask", (LayerMask)(1 << GroundLayer));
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
            if (_fairy != null) _fairy.Hide();
            if (_node3 != null) _node3.Hide();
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

        /// <summary>Sütunun sağ kenarından N2'ye sapan atar; Freeze3'te durur.</summary>
        private IEnumerator ReachFreeze3()
        {
            yield return ReachColumn();
            Input.Clear();
            yield return JumpFromEdge(Player.PlayerRigidbody.position.x, 738.5f, 49.6f, SlingshotTutorialStep.Hold2);
            AimBothArmsAt(_tutorial.Node2Position);
            yield return WaitForStep(SlingshotTutorialStep.Sling2);
            yield return WaitForStep(SlingshotTutorialStep.Freeze3);
            ReleaseArms();
            Input.LeftStick = Vector2.zero;
        }

        [UnityTest]
        public IEnumerator Fairy_And_Node3_StartHidden()
        {
            Assert.AreEqual(FairyState.Hidden, _fairy.State);
            Assert.IsFalse(_fairy.GetComponent<Collider2D>().enabled, "Gizli kelebek toplanamaz");
            Assert.IsTrue(_node3.IsHidden);
            Assert.IsFalse(_node3.GetComponent<Collider2D>().enabled, "Gizli N3 kancalanamaz");
            yield break;
        }

        [UnityTest]
        public IEnumerator FullFlow_Node1_Node2_Fairy_Node3_RestoresTime()
        {
            yield return ReachFreeze3();

            // Sapan bitti, zaman duruyor, kelebek unscaled uçuyor.
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(0f, Time.timeScale, "Freeze3'te zaman durmalı");
            Assert.AreEqual(FairyState.Flying, _fairy.State, "Kelebek zaman 0'dayken uçmalı");

            yield return WaitForStep(SlingshotTutorialStep.AimFairy);
            Assert.AreEqual(FairyState.Live, _fairy.State);
            Assert.IsTrue(_fairy.GetComponent<Collider2D>().enabled, "Gelen kelebek toplanabilir");
            Vector2 fairyPos = _tutorial.FairyPosition;
            Assert.Less(Vector2.Distance(fairyPos, _fairy.transform.position), 0.9f, "Kelebek planlanan yerde süzülmeli");

            // Nişan: kelebeğe yönel, dash tuşuna bas.
            Input.LeftStick = (fairyPos - Player.PlayerRigidbody.position).normalized;
            yield return WaitForStep(SlingshotTutorialStep.DashFairy);
            Input.IsDashPressed = true;
            float deadline = Time.unscaledTime + 1f;
            while (!(Player.CurrentState is DashState) && Time.unscaledTime < deadline) yield return null;
            Input.IsDashPressed = false;
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "Zaman 0'dayken dash başlamalı");
            yield return WaitForStep(SlingshotTutorialStep.Dashing, 1f);
            Assert.AreEqual(1f, Time.timeScale, "Dash sırasında zaman akmalı");
            Input.LeftStick = Vector2.zero;

            // Kelebek toplanınca zaman durur, N3 iner.
            yield return WaitForStep(SlingshotTutorialStep.Freeze4, 3f);
            Assert.IsTrue(Player.CanSlingshot, "Kelebek hakkı yenilemeli");
            Assert.IsFalse(_node3.GetComponent<Collider2D>().enabled, "N3 inerken kancalanamaz");
            yield return WaitForStep(SlingshotTutorialStep.Hold4, 3f);
            Assert.IsTrue(_node3.IsSettled);
            Assert.IsTrue(_node3.GetComponent<Collider2D>().enabled, "Oturan N3 kancalanabilir");
            Assert.AreEqual(0f, Time.timeScale);

            AimBothArmsAt(_node3.RestPosition);
            yield return WaitForStep(SlingshotTutorialStep.Done);
            deadline = Time.unscaledTime + 1f;
            while (Time.timeScale < 1f && Time.unscaledTime < deadline) yield return null;

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
            ReleaseArms();
        }

        [UnityTest]
        public IEnumerator DeathAtHold1_RestoresTime_AndStaysHidden()
        {
            yield return JumpFromEdge(682f, 687.5f, 48.6f, SlingshotTutorialStep.Hold1);
            Assert.AreEqual(0f, Time.timeScale);

            Player.GetComponent<PlayerHealth>().Kill();

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
            Assert.AreEqual(SlingshotTutorialStep.Wait1, _tutorial.Step);
            Assert.AreEqual(FairyState.Hidden, _fairy.State);
            Assert.IsTrue(_node3.IsHidden);

            float deadline = Time.unscaledTime + 8f;
            while ((!Player.gameObject.activeInHierarchy || Player.IsPaused) && Time.unscaledTime < deadline) yield return null;
        }

        [UnityTest]
        public IEnumerator DeathAtFreeze3_RestoresTime_FairyHiddenAgain_RestartsFromColumn()
        {
            yield return ReachFreeze3();
            yield return WaitForStep(SlingshotTutorialStep.AimFairy);

            Player.GetComponent<PlayerHealth>().Kill();

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(SlingshotTutorialStep.Wait2, _tutorial.Step, "Sütuna ulaşıldıysa ikinci turdan");
            Assert.AreEqual(FairyState.Hidden, _fairy.State, "Ölünce kelebek yeniden gizlenir");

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
