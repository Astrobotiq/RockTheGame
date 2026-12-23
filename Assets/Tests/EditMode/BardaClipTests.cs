using System.IO;
using System.Linq;
using New_Scripts.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Üretilmiş Barda klipleri stüdyo verisiyle aynı mı (Rock The Game/Barda Kliplerini Üret).</summary>
    public class BardaClipTests
    {
        private static BardaClipBuilder.Strip[] Strips() => BardaClipBuilder.LoadStrips();

        [Test]
        public void EveryStripPngHasData()
        {
            var pngs = Directory.GetFiles(BardaClipBuilder.StripFolder, "barda-*.png")
                .Select(p => Path.GetFileNameWithoutExtension(p)).OrderBy(n => n);
            CollectionAssert.AreEqual(pngs, Strips().Select(s => "barda-" + s.name).OrderBy(n => n));
        }

        [Test]
        public void ClipsMatchStudioData()
        {
            foreach (var strip in Strips())
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(BardaClipBuilder.ClipPath(strip));
                Assert.IsNotNull(clip, strip.name);
                Assert.AreEqual(strip.fps, clip.frameRate, 1e-4f, strip.name + " fps");
                Assert.AreEqual(strip.frames / (float)strip.fps, clip.length, 1e-4f, strip.name + " süre");
                Assert.AreEqual(strip.loop, AnimationUtility.GetAnimationClipSettings(clip).loopTime, strip.name + " döngü");

                var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).Single();
                Assert.AreEqual("", binding.path, strip.name);
                Assert.AreEqual("m_Sprite", binding.propertyName, strip.name);
                Assert.AreEqual(typeof(SpriteRenderer), binding.type, strip.name);
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                Assert.AreEqual(strip.frames, keys.Length, strip.name + " kare");
                var x = Curve(clip, "m_LocalPosition.x");
                var y = Curve(clip, "m_LocalPosition.y");

                var look = PoseCurve(clip, "m_LocalPosition.x");
                var gaze = PoseCurve(clip, "m_LocalPosition.y");
                var lid = PoseCurve(clip, "m_LocalPosition.z");

                for (int i = 0; i < strip.frames; i++)
                {
                    Assert.AreEqual(i / (float)strip.fps, keys[i].time, 1e-4f, strip.name);
                    Assert.IsNotNull(keys[i].value, $"{strip.name} kare {i} boş");
                    Assert.AreEqual($"barda-{strip.name}_{i}", keys[i].value.name);
                    // Karenin sonuna doğru da aynı değer: basamaklı.
                    foreach (var t in new[] { (i + 0.01f) / strip.fps, (i + 0.99f) / strip.fps })
                    {
                        Assert.AreEqual(strip.eyeX[i] / 24f, x.Evaluate(t), 1e-5f, $"{strip.name} kare {i} x");
                        Assert.AreEqual(strip.eyeY[i] / 24f, y.Evaluate(t), 1e-5f, $"{strip.name} kare {i} y");
                        // BA7: bakış (stüdyoda aşağı artı) ve göz kapağı.
                        Assert.AreEqual(strip.look[i] / 24f, look.Evaluate(t), 1e-5f, $"{strip.name} kare {i} look");
                        Assert.AreEqual(-strip.gaze[i] / 24f, gaze.Evaluate(t), 1e-5f, $"{strip.name} kare {i} gaze");
                        Assert.AreEqual(strip.lid[i], lid.Evaluate(t), 1e-5f, $"{strip.name} kare {i} lid");
                    }
                }
            }
        }

        private static AnimationCurve PoseCurve(AnimationClip clip, string property) =>
            AnimationUtility.GetEditorCurve(clip,
                EditorCurveBinding.FloatCurve(BardaClipBuilder.EyePosePath, typeof(Transform), property));

        private static AnimationCurve Curve(AnimationClip clip, string property) =>
            AnimationUtility.GetEditorCurve(clip,
                EditorCurveBinding.FloatCurve(BardaClipBuilder.EyeAnchorPath, typeof(Transform), property));
    }
}
