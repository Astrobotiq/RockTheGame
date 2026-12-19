using New_Scripts.GhostScreens;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class GhostDemoSOTests
    {
        private GhostDemoSO _demo;
        private GhostDemoSO _copy;

        [SetUp]
        public void SetUp() => _demo = ScriptableObject.CreateInstance<GhostDemoSO>();

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_demo);
            if (_copy != null) Object.DestroyImmediate(_copy);
        }

        private static GhostRecording Recording()
        {
            var r = new GhostRecording(1f / 60f) { Duration = 2f };
            r.Frames.Add(new RecordedFrame { Position = new Vector2(1f, 2f), IsGrounded = true });
            r.Frames.Add(new RecordedFrame { Position = new Vector2(3f, 4f), RightAnchor = new Vector2(5f, 6f), DashCount = 1 });
            return r;
        }

        [Test]
        public void SetRecording_SurvivesSerialization()
        {
            _demo.SetRecording(Recording());
            _copy = Object.Instantiate(_demo); // yalnız serileşen alanlar kopyalanır: çözme baştan

            var read = _copy.Recording;

            Assert.AreEqual(2, read.Frames.Count);
            Assert.AreEqual(1f / 60f, read.FrameInterval);
            Assert.AreEqual(new Vector2(3f, 4f), read.Frames[1].Position);
            Assert.AreEqual(new Vector2(5f, 6f), read.Frames[1].RightAnchor);
            Assert.AreEqual(1, read.Frames[1].DashCount);
            Assert.AreSame(read, _copy.Recording, "önbellekli");
        }

        [Test]
        public void EmptyOrCorruptData_NullRecordingZeroLength()
        {
            Assert.IsNull(_demo.Recording);
            Assert.AreEqual(0f, _demo.Length);

            var serialized = new SerializedObject(_demo);
            var data = serialized.FindProperty("data");
            data.arraySize = 7;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.IsNull(_demo.Recording);
            Assert.AreEqual(0f, _demo.Length);
        }

        [Test]
        public void Length_IsDurationMinusTrim_NeverNegative()
        {
            _demo.SetRecording(Recording());
            _demo.trimStart = 0.5f;
            _demo.trimEnd = 0.25f;
            Assert.AreEqual(1.25f, _demo.Length, 1e-4f);

            _demo.trimStart = 1.5f;
            _demo.trimEnd = 1f;
            Assert.AreEqual(0f, _demo.Length);
        }
    }
}
