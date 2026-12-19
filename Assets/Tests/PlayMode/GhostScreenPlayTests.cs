using System.Collections;
using System.Linq;
using New_Scripts.GhostScreens;
using New_Scripts.Pause;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>Hayalet ekranının gerçek oyun döngüsündeki saati ve oynama alanı (docs/systems/ghost-screen.md, HE9).</summary>
    public class GhostScreenPlayTests : PlayerRuleTestBase
    {
        private GhostScreen _screen;

        [UnitySetUp]
        public IEnumerator BuildScreen()
        {
            var demo = ScriptableObject.CreateInstance<GhostDemoSO>();
            var recording = new GhostRecording(0.1f) { Duration = 4f };
            for (int i = 0; i <= 40; i++)
                recording.Frames.Add(new RecordedFrame { Position = new Vector2(i * 0.2f, 1f), FacingRight = true, Speed = 2f });
            demo.SetRecording(recording);

            var go = new GameObject("GhostScreen_Test");
            go.transform.position = Origin;
            Track(go);
            _screen = go.AddComponent<GhostScreen>();
            _screen.Configure(demo, new[] { new Rect(-10f, -10f, 30f, 20f) }, new Transform[0]);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator ResumeAlways()
        {
            if (PauseManager.IsPaused) PauseManager.Instance.Resume();
            Time.timeScale = 1f;
            yield break;
        }

        private static IEnumerator Realtime(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private bool GhostShown => _screen.Ghost != null
                                   && _screen.Ghost.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled);

        [UnityTest]
        public IEnumerator Screen_PlaysWhileTimeIsStopped_AndStopsInPause()
        {
            Time.timeScale = 0f;
            float before = _screen.Elapsed;
            yield return Realtime(0.5f);
            Assert.Greater(_screen.Elapsed - before, 0.3f, "tutorial zamanı durdurunca ekran akmalı");

            Time.timeScale = 1f;
            PauseManager.Instance.Pause();
            yield return null;
            before = _screen.Elapsed;
            yield return Realtime(0.5f);
            Assert.AreEqual(before, _screen.Elapsed, "pause'da ekran durmalı");
        }

        [UnityTest]
        public IEnumerator OutsideActiveArea_HidesDemo_AndStartsOverOnReturn()
        {
            _screen.ActiveArea = new Rect(-50f, -500f, 100f, 1000f);
            Teleport(Origin);
            yield return Realtime(0.5f);
            Assert.IsTrue(GhostShown);
            Assert.Greater(_screen.VisiblePoses, 0);

            Teleport(Origin + new Vector2(200f, 0f));
            yield return null;
            yield return null;
            Assert.IsFalse(GhostShown, "alan dışında hayalet gizli");
            Assert.AreEqual(0, _screen.VisiblePoses);
            Assert.AreEqual(0, _screen.GetComponent<GhostScreenPrompts>().Icons.Count);
            Assert.IsFalse(_screen.GetComponent<MeshRenderer>().forceRenderingOff, "pano açık kalır");
            Assert.AreEqual(0f, _screen.Elapsed);

            Teleport(Origin);
            yield return null;
            yield return null;
            Assert.IsTrue(GhostShown);
            Assert.Less(_screen.Elapsed, 0.2f, "girince baştan");
        }

        [UnityTest]
        public IEnumerator ZeroSizedActiveArea_AlwaysPlays()
        {
            Teleport(Origin + new Vector2(200f, 0f));
            yield return Realtime(0.3f);

            Assert.IsTrue(GhostShown);
            Assert.Greater(_screen.Elapsed, 0.2f);
        }
    }
}
