using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Poz Stüdyosu şeritlerinden gövde kliplerini üretir. Hız, döngü ve göz kayması
    /// tools/poz-studyosu/goz-verisi.json'dan gelir (node tools/poz-studyosu/goz-verisi.mjs).
    /// Tekrar çalışınca aynı asset yerinde güncellenir.
    /// </summary>
    public static class BardaClipBuilder
    {
        public const string StripFolder = "Assets/Sprites/Candy/PozStudyosu";
        public const string ClipFolder = StripFolder + "/Klipler";
        public const string EyeAnchorPath = "EyePosition";
        /// <summary>Bakış (x, y) ve göz kapağı (z) eğrisi; EyePosition gibi gövdenin boş çocuğu (BA7).</summary>
        public const string EyePosePath = "EyePose";
        public const float PixelsPerUnit = 24f;

        [Serializable]
        public class Strip
        {
            public string name, preset;
            public int fps, frames;
            public bool loop;
            public int[] eyeX, eyeY;
            public float[] look, gaze, lid; // stüdyo pikseli (sağa ve AŞAĞI artı), kapak 0 açık 1 kapalı
        }

        [Serializable]
        private class Data
        {
            public Strip[] strips;
        }

        public static Strip[] LoadStrips()
        {
            var path = Path.Combine(Application.dataPath, "../tools/poz-studyosu/goz-verisi.json");
            return JsonUtility.FromJson<Data>(File.ReadAllText(path)).strips;
        }

        /// <summary>Bir şeridin kare aralığı.</summary>
        public readonly struct Cut
        {
            public readonly string Strip;
            public readonly int From, Count;
            public Cut(string strip, int from, int count) { Strip = strip; From = from; Count = count; }
        }

        /// <summary>Şeritlerin parçalarından kurulan klip (dash sürüşü, sallanma döngüsü). Hız ilk parçanın şeridinden gelir.</summary>
        public sealed class SubClip
        {
            public readonly string Name;
            public readonly bool Loop;
            public readonly Cut[] Cuts;
            public SubClip(string name, bool loop, params Cut[] cuts) { Name = name; Loop = loop; Cuts = cuts; }
        }

        public static readonly SubClip[] SubClips =
        {
            // Dash sürdükçe yatık poz (son karede bekler), bitince toparlanma karesi.
            new SubClip("dash-surus", false, new Cut("dash", 1, 2)),
            new SubClip("dash-cikis", false, new Cut("dash", 3, 1)),
            new SubClip("dash-yukari-capraz-surus", false, new Cut("dash-yukari-capraz", 1, 2)),
            new SubClip("dash-yukari-capraz-cikis", false, new Cut("dash-yukari-capraz", 3, 1)),
            new SubClip("dash-yukari-surus", false, new Cut("dash-yukari", 1, 2)),
            new SubClip("dash-yukari-cikis", false, new Cut("dash-yukari", 3, 1)),
            new SubClip("dash-asagi-capraz-surus", false, new Cut("dash-asagi-capraz", 1, 2)),
            new SubClip("dash-asagi-capraz-cikis", false, new Cut("dash-asagi-capraz", 3, 1)),
            new SubClip("dash-asagi-surus", false, new Cut("dash-asagi", 1, 2)),
            new SubClip("dash-asagi-cikis", false, new Cut("dash-asagi", 3, 1)),
            // Yerinde zıplamanın havadaki kareleri (hazırlık ve iniş yok); kareyi JumpClipMath.HopPhase sürer.
            new SubClip("yerinde-hava", false, new Cut("yerinde-ziplama", 2, 6)),
            // Zıplama olmadan yükselme: zıplamanın son karesi.
            new SubClip("yukselis", true, new Cut("ziplama", 4, 1)),
            // Sapan şeridinin üç parçası: gerilme, etek geride uçuş, toparlanma.
            new SubClip("sapan-gerilme", false, new Cut("sapan", 0, 3)),
            new SubClip("sapan-ucus", false, new Cut("sapan", 3, 4)),
            new SubClip("sapan-cikis", false, new Cut("sapan", 7, 2)),
            // Çömelme: iniş (1–2) ve nefesli bekleme (3–4) tek klip, kareyi DuckAnimMath sürer; kalkış 5–6.
            new SubClip("comelik", false, new Cut("comelme", 1, 4)),
            new SubClip("comelme-kalkis", false, new Cut("comelme", 5, 2)),
            // İki şeridin uç pozları aynı; tekrar eden uçlar atlanır: 12 kare, 0..0.5 öne, 0.5..1 geri.
            new SubClip("sallanma-dongu", true, new Cut("sallanma-one", 0, 7), new Cut("sallanma-geri", 1, 5)),
        };

        public static string ClipPath(string name) => $"{ClipFolder}/barda-{name}.anim";

        public static string ClipPath(Strip strip) => $"{ClipFolder}/barda-{strip.name}.anim";

        /// <summary>Şeridin kareleri, ad sonundaki sayıya göre sıralı.</summary>
        public static Sprite[] LoadFrames(Strip strip) =>
            AssetDatabase.LoadAllAssetsAtPath($"{StripFolder}/barda-{strip.name}.png")
                .OfType<Sprite>()
                .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1)))
                .ToArray();

        [MenuItem("Rock The Game/Barda Kliplerini Üret")]
        public static void Build()
        {
            var strips = LoadStrips();

            // Yarım üretim olmasın: önce hepsi denetlenir.
            var pngCount = Directory.GetFiles(StripFolder, "barda-*.png").Length;
            if (pngCount != strips.Length)
                throw new InvalidOperationException($"{pngCount} şerit var, goz-verisi.json'da {strips.Length}.");
            var frames = strips.Select(LoadFrames).ToArray();
            for (int i = 0; i < strips.Length; i++)
                if (frames[i].Length != strips[i].frames)
                    throw new InvalidOperationException(
                        $"barda-{strips[i].name}: {frames[i].Length} sprite, preset {strips[i].frames} kare.");

            if (!AssetDatabase.IsValidFolder(ClipFolder)) AssetDatabase.CreateFolder(StripFolder, "Klipler");
            for (int i = 0; i < strips.Length; i++)
                BuildClip(ClipPath(strips[i]), strips[i].fps, strips[i].loop, frames[i], strips[i]);
            foreach (var sub in SubClips) BuildSubClip(sub, strips, frames);
            Debug.Log($"[BardaClipBuilder] {strips.Length} klip + {SubClips.Length} alt klip güncellendi: {ClipFolder}");
        }

        private static void BuildSubClip(SubClip sub, Strip[] strips, Sprite[][] frames)
        {
            var sprites = new List<Sprite>();
            var parts = new List<(Strip strip, Cut cut)>();
            foreach (var cut in sub.Cuts)
            {
                int i = Array.FindIndex(strips, s => s.name == cut.Strip);
                sprites.AddRange(frames[i].Skip(cut.From).Take(cut.Count));
                parts.Add((strips[i], cut));
            }
            T[] Join<T>(Func<Strip, T[]> of) =>
                parts.SelectMany(p => of(p.strip).Skip(p.cut.From).Take(p.cut.Count)).ToArray();
            var eyes = new Strip
            {
                eyeX = Join(s => s.eyeX), eyeY = Join(s => s.eyeY),
                look = Join(s => s.look), gaze = Join(s => s.gaze), lid = Join(s => s.lid),
            };
            var fps = strips.First(s => s.name == sub.Cuts[0].Strip).fps;
            BuildClip(ClipPath(sub.Name), fps, sub.Loop, sprites.ToArray(), eyes);
        }

        private static void BuildClip(string path, int fps, bool loop, Sprite[] sprites, Strip eyes)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.ClearCurves();
            // Klip uzunluğu son sprite anahtarı + 1/frameRate olduğundan son kare de tam bir kare süresi görünür.
            clip.frameRate = fps;

            var keys = sprites
                .Select((sprite, i) => new ObjectReferenceKeyframe { time = i / (float)fps, value = sprite })
                .ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);

            SetStepped(clip, EyeAnchorPath, "x", eyes.eyeX.Select(v => v / PixelsPerUnit), fps);
            SetStepped(clip, EyeAnchorPath, "y", eyes.eyeY.Select(v => v / PixelsPerUnit), fps);
            SetStepped(clip, EyeAnchorPath, "z", new float[sprites.Length], fps);
            SetStepped(clip, EyePosePath, "x", eyes.look.Select(v => v / PixelsPerUnit), fps);
            SetStepped(clip, EyePosePath, "y", eyes.gaze.Select(v => -v / PixelsPerUnit), fps);
            SetStepped(clip, EyePosePath, "z", eyes.lid, fps);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.startTime = 0f;
            settings.stopTime = sprites.Length / (float)fps;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssetIfDirty(clip); // SaveAssets kullanıcının başka değişikliklerini de yazardı
        }

        private static void SetStepped(AnimationClip clip, string path, string axis, IEnumerable<float> values, int fps)
        {
            var curve = new AnimationCurve(values
                .Select((value, i) => new Keyframe(i / (float)fps, value))
                .ToArray());
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
            }
            AnimationUtility.SetEditorCurve(clip,
                EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition." + axis), curve);
        }
    }
}
