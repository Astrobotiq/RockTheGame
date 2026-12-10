using System.Collections;
using System.Collections.Generic;
using New_Scripts.Collectible;
using New_Scripts.Death;
using New_Scripts.Player.States;
using New_Scripts.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Oda 6 kavanoz tutorial'ı (docs/systems/dash-jar-tutorial.md): gerçek oyuncu, kodla kurulan kavanoz ve node, sahte girdi.
    /// Asıl korunan şey zamanın her çıkışta (bitiş, kapanma, ölüm) geri gelmesidir.
    /// </summary>
    public class DashJarTutorialTests : PlayerRuleTestBase
    {
        private float _baseFixedDt;
        private DashJarTutorial _tutorial;
        private FairyJar _jar;
        private GameObject _node;
        private readonly List<DashJarTutorialStep> _steps = new List<DashJarTutorialStep>();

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

        /// <summary>Oyuncu Origin'de; kavanoz sağ-yukarıda dash menzilinde, slingshot node'u dash'in bittiği yerin üstünde.</summary>
        private void Build() => Build(new Vector2(3f, 4f), new Vector2(6f, 8f));

        private void Build(Vector2 jarOffset, Vector2 nodeOffset)
        {
            var jarGo = new GameObject("Jar_Test") { layer = GroundLayer };
            jarGo.SetActive(false);
            jarGo.transform.position = Origin + jarOffset;
            Track(jarGo);
            jarGo.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 1f);
            _jar = jarGo.AddComponent<FairyJar>();
            SetField(_jar, "surfaceMask", (LayerMask)(1 << GroundLayer));
            jarGo.SetActive(true);

            _node = SpawnNode(Origin + nodeOffset);

            var go = new GameObject("DashJarTutorial_Test");
            go.SetActive(false);
            Track(go);
            _tutorial = go.AddComponent<DashJarTutorial>();
            SetField(_tutorial, "settings", ScriptableObject.CreateInstance<DashJarTutorialSettingsSO>());
            SetField(_tutorial, "player", Player);
            SetField(_tutorial, "jar", _jar);
            SetField(_tutorial, "slingshotNode", _node.transform);
            SetField(_tutorial, "obstacleMask", (LayerMask)(1 << GroundLayer));
            _tutorial.StepChanged += s => _steps.Add(s);
            go.SetActive(true);
            Physics2D.SyncTransforms();
        }

        private IEnumerator WaitForStep(DashJarTutorialStep step, float timeout = 4f)
        {
            float deadline = Time.unscaledTime + timeout;
            while (_tutorial.Step != step && Time.unscaledTime < deadline) yield return null;
            Assert.AreEqual(step, _tutorial.Step, $"Adım; geçilenler: {string.Join(",", _steps)}, durum {Player.CurrentState?.GetType().Name}");
        }

        /// <summary>Hakkı bitmiş, dash'i duran oyuncuyu yukarı fırlatır; tutorial tepede Aim'e varır.</summary>
        private IEnumerator ReachAim()
        {
            Build();
            yield return null;
            Player.UseSlingshot();
            Player.ResetDash();
            EnterAir(new Vector2(0f, 8f), AirEntry.Fall());
            yield return WaitForStep(DashJarTutorialStep.Aim);
            Assert.AreEqual(0f, Time.timeScale, "Aim'de zaman durmalı");
            // Zaman 0'da hız korunur: tepede durulduysa dikey hız yükselişte değildir.
            Assert.LessOrEqual(Player.Velocity.y, 0.05f, $"Aim tepede başlamalı, hâlâ yükseliyor (hız {Player.Velocity})");
        }

        private IEnumerator ReachRefilled()
        {
            yield return ReachAim();
            Input.LeftStick = (((Vector2)_jar.transform.position) - Player.PlayerRigidbody.position).normalized;
            yield return WaitForStep(DashJarTutorialStep.Dash);

            Input.IsDashPressed = true;
            float deadline = Time.unscaledTime + 1f;
            while (!(Player.CurrentState is DashState) && Time.unscaledTime < deadline) yield return null;
            Input.IsDashPressed = false;
            Input.LeftStick = Vector2.zero;
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "Zaman 0'dayken dash başlamalı");

            yield return WaitForStep(DashJarTutorialStep.Refilled);
            Assert.AreEqual(FairyJarState.Broken, _jar.State);
            Assert.IsTrue(Player.CanSlingshot, "Kavanoz hakkı yenilemeli");
        }

        [UnityTest]
        public IEnumerator FullFlowRestoresTime()
        {
            yield return ReachRefilled();

            // İki kol node'a: ilk kol SwingingState, ikinci kol Update'te SlingshotState (zaman 0'da da).
            Vector2 toNode = ((Vector2)_node.transform.position - Player.PlayerRigidbody.position).normalized;
            Input.RightStick = toNode;
            Input.LeftStick = toNode;
            Input.IsRightTriggerHeld = true;
            Input.IsLeftTriggerHeld = true;

            yield return WaitForStep(DashJarTutorialStep.Done);
            float deadline = Time.unscaledTime + 1f;
            while (Time.timeScale < 1f && Time.unscaledTime < deadline) yield return null;

            CollectionAssert.Contains(_steps, DashJarTutorialStep.Refilled);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
        }

        // Güçlü fırlatış: oyuncu tepeye varmadan, kavanozun altında durmalı (yoksa dash aşağı olur).
        [UnityTest]
        public IEnumerator FastRiseHoldsBelowJar()
        {
            Build(new Vector2(0f, 5f), new Vector2(0f, 14f));
            yield return null;
            Player.UseSlingshot();
            Player.ResetDash();
            EnterAir(new Vector2(0f, 30f), AirEntry.Fall());
            yield return WaitForStep(DashJarTutorialStep.Aim);

            Assert.Greater(Player.Velocity.y, 0f, "Kurulum: hâlâ yükseliyor olmalı");
            Assert.Greater(_jar.transform.position.y - Player.PlayerRigidbody.position.y, 0f, "Kavanoz oyuncunun üstünde kalmalı");
        }

        // Review Focus 4: pause'dan Retry/Quit tutorial'ı kapatır; zaman takılı kalmamalı.
        [UnityTest]
        public IEnumerator DisableWhileHoldingRestoresTime()
        {
            yield return ReachAim();

            _tutorial.enabled = false;

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
        }

        [UnityTest]
        public IEnumerator DeathDuringRefilledRestoresTime()
        {
            yield return ReachRefilled();
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.AreEqual(0f, Time.timeScale, "Kurulum: Refilled'da zaman durmalı");

            Player.GetComponent<PlayerHealth>().Kill();

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(_baseFixedDt, Time.fixedDeltaTime, 1e-6f);
            Assert.AreEqual(DashJarTutorialStep.Waiting, _tutorial.Step);

            float deadline = Time.unscaledTime + 8f;
            while ((!Player.gameObject.activeInHierarchy || Player.IsPaused) && Time.unscaledTime < deadline) yield return null;
        }
    }
}
