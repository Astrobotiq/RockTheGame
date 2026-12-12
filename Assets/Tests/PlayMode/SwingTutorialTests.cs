using System.Collections;
using System.Collections.Generic;
using New_Scripts.Death;
using New_Scripts.Player;
using New_Scripts.Player.States;
using New_Scripts.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Oda 5 swing tutorial'ı (docs/systems/swing-tutorial.md) yeni kanca ritminde (KY13): gerçek oyuncu, kodla kurulan node,
    /// sahte girdi. Korunan: tepede durma, nişan → ateş → tutunma akışı ve zamanın her çıkışta geri gelmesi.
    /// </summary>
    public class SwingTutorialTests : PlayerRuleTestBase
    {
        private float _baseFixedDt;
        private SwingTutorial _tutorial;
        private GameObject _node;
        private readonly List<SwingTutorialStep> _steps = new List<SwingTutorialStep>();

        [UnitySetUp]
        public IEnumerator RememberTime()
        {
            _baseFixedDt = Time.fixedDeltaTime;
            _steps.Clear();
            yield break;
        }

        [UnityTearDown]
        public IEnumerator RestoreTimeAlways()
        {
            if (_tutorial != null) _tutorial.enabled = false;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _baseFixedDt;
            yield break;
        }

        private void Build()
        {
            _node = SpawnNode(Origin + new Vector2(3f, 8f));

            var go = new GameObject("SwingTutorial_Test");
            go.SetActive(false);
            Track(go);
            _tutorial = go.AddComponent<SwingTutorial>();
            SetField(_tutorial, "settings", ScriptableObject.CreateInstance<SwingTutorialSettingsSO>());
            SetField(_tutorial, "player", Player);
            SetField(_tutorial, "node", _node.transform);
            _tutorial.StepChanged += s => _steps.Add(s);
            go.SetActive(true);
            Physics2D.SyncTransforms();
        }

        private IEnumerator WaitForStep(SwingTutorialStep step, float timeout = 4f)
        {
            float deadline = Time.unscaledTime + timeout;
            while (_tutorial.Step != step && Time.unscaledTime < deadline) yield return null;
            Assert.AreEqual(step, _tutorial.Step, $"Adım; geçilenler: {string.Join(",", _steps)}, durum {Player.CurrentState?.GetType().Name}");
        }

        /// <summary>Oyuncuyu node'un yönüne yukarı fırlatır; tutorial tepede Aim'e varır.</summary>
        private IEnumerator ReachAim()
        {
            Build();
            yield return null;
            EnterAir(new Vector2(0f, 22f), AirEntry.Fall());
            yield return WaitForStep(SwingTutorialStep.Aim);
            Assert.AreEqual(0f, Time.timeScale, "Aim'de zaman durmalı");
            Assert.LessOrEqual(Player.Velocity.y, 0.05f, $"Aim tepede başlamalı, hâlâ yükseliyor (hız {Player.Velocity})");
        }

        private Vector2 ToNode() => ((Vector2)_node.transform.position - Player.PlayerRigidbody.position).normalized;

        [UnityTest]
        public IEnumerator FullFlow_AimFireAnchor_RestoresTime()
        {
            yield return ReachAim();

            Input.RightStick = ToNode();
            yield return WaitForStep(SwingTutorialStep.Fire);
            Assert.AreEqual(0f, Time.timeScale, "Fire'da zaman hâlâ durmalı");

            Input.IsRightTriggerHeld = true;
            yield return WaitForStep(SwingTutorialStep.Done);
            float deadline = Time.unscaledTime + 1f;
            while (Time.timeScale < 1f && Time.unscaledTime < deadline) yield return null;

            CollectionAssert.AreEqual(
                new[] { SwingTutorialStep.Slowing, SwingTutorialStep.Aim, SwingTutorialStep.Fire, SwingTutorialStep.Done },
                _steps);
            Assert.IsTrue(Player.RightAnchor.HasValue, "Node'a tutunulmalı");
            Assert.IsInstanceOf<SwingingState>(Player.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
        }

        // Assisted mod (ON9): stick'e dokunmadan nişan onaylanır, tetikle tutunulur.
        [UnityTest]
        public IEnumerator Assisted_NoStick_ReachesFire_AndAnchors()
        {
            GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Auto;
            Build();
            yield return null;
            EnterAir(new Vector2(0f, 22f), AirEntry.Fall());
            yield return WaitForStep(SwingTutorialStep.Fire);

            Input.IsRightTriggerHeld = true;
            yield return WaitForStep(SwingTutorialStep.Done);
            Assert.IsTrue(Player.RightAnchor.HasValue, "Node'a tutunulmalı");
        }

        // Yanlış kolun stick'i ilerletmez: Aim'de kalır, zaman durur.
        [UnityTest]
        public IEnumerator WrongArmStick_StaysInAim()
        {
            yield return ReachAim();

            Input.LeftStick = ToNode();
            yield return new WaitForSecondsRealtime(0.5f);

            Assert.AreEqual(SwingTutorialStep.Aim, _tutorial.Step);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator DisableWhileHoldingRestoresTime()
        {
            yield return ReachAim();

            _tutorial.enabled = false;

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
        }

        [UnityTest]
        public IEnumerator DeathWhileHoldingRestoresTimeAndResets()
        {
            yield return ReachAim();

            Player.GetComponent<PlayerHealth>().Kill();

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
            Assert.AreEqual(SwingTutorialStep.Waiting, _tutorial.Step);

            float deadline = Time.unscaledTime + 8f;
            while ((!Player.gameObject.activeInHierarchy || Player.IsPaused) && Time.unscaledTime < deadline) yield return null;
        }
    }
}
