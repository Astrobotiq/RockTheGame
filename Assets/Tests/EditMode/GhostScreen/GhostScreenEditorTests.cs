using New_Scripts.Editor;
using New_Scripts.GhostScreens;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Kayıt düğmesinin gösterime yazdığı (docs/hayalet-ekran-plani.md, HE6).</summary>
    public class GhostScreenEditorTests
    {
        private GhostDemoSO _demo;

        [SetUp]
        public void SetUp() => _demo = ScriptableObject.CreateInstance<GhostDemoSO>();

        [TearDown]
        public void TearDown()
        {
            Undo.ClearUndo(_demo);
            Object.DestroyImmediate(_demo);
        }

        // İki kare: yerden zıplama.
        private static GhostRecording Jump(float x)
        {
            var r = new GhostRecording(0.5f) { Duration = 0.5f };
            r.Frames.Add(new RecordedFrame { Position = new Vector2(x, 0f), IsGrounded = true });
            r.Frames.Add(new RecordedFrame { Position = new Vector2(x, 1f), VerticalVelocity = 10f });
            return r;
        }

        [Test]
        public void Save_WritesRecordingAndCues_ResetsTrim_KeepsOtherSettings()
        {
            _demo.trimStart = 1f;
            _demo.trimEnd = 2f;
            _demo.slowWindow = new Vector2(0.1f, 0.2f);
            _demo.slowScale = 0.5f;
            _demo.waitSeconds = 3f;

            GhostScreenEditor.Save(_demo, Jump(4f));

            Assert.AreEqual(4f, _demo.Recording.Frames[0].Position.x);
            Assert.AreEqual(1, _demo.cues.Count);
            Assert.AreEqual(GhostInputStep.Jump, _demo.cues[0].Step);
            Assert.AreEqual(0f, _demo.trimStart);
            Assert.AreEqual(0f, _demo.trimEnd);
            Assert.AreEqual(Vector2.zero, _demo.slowWindow);
            Assert.AreEqual(0.5f, _demo.slowScale);
            Assert.AreEqual(3f, _demo.waitSeconds);
        }

        // Aynı boyda iki kayıt: Undo diziyi yerinde yazarsa çözülmüş önbellek eski kalırdı.
        [Test]
        public void Undo_BringsBackTheOldRecording()
        {
            GhostScreenEditor.Save(_demo, Jump(1f));
            Undo.IncrementCurrentGroup();
            GhostScreenEditor.Save(_demo, Jump(2f));
            Assert.AreEqual(2f, _demo.Recording.Frames[0].Position.x);
            Undo.IncrementCurrentGroup();

            Undo.PerformUndo();

            Assert.AreEqual(1f, _demo.Recording.Frames[0].Position.x);
        }
    }
}
