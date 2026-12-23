using System;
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
        public const float PixelsPerUnit = 24f;

        [Serializable]
        public class Strip
        {
            public string name, preset;
            public int fps, frames;
            public bool loop;
            public int[] eyeX, eyeY;
            public float[] look, gaze, lid; // BA7 okuyacak; kliplere yazılmıyor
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
            for (int i = 0; i < strips.Length; i++) BuildClip(strips[i], frames[i]);
            Debug.Log($"[BardaClipBuilder] {strips.Length} klip güncellendi: {ClipFolder}");
        }

        private static void BuildClip(Strip strip, Sprite[] sprites)
        {
            var path = ClipPath(strip);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.ClearCurves();
            // Klip uzunluğu son sprite anahtarı + 1/frameRate olduğundan son kare de tam bir kare süresi görünür.
            clip.frameRate = strip.fps;

            var keys = sprites
                .Select((sprite, i) => new ObjectReferenceKeyframe { time = i / (float)strip.fps, value = sprite })
                .ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);

            SetStepped(clip, "m_LocalPosition.x", strip.eyeX, strip.fps);
            SetStepped(clip, "m_LocalPosition.y", strip.eyeY, strip.fps);
            SetStepped(clip, "m_LocalPosition.z", new int[strip.frames], strip.fps);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = strip.loop;
            settings.startTime = 0f;
            settings.stopTime = strip.frames / (float)strip.fps;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssetIfDirty(clip); // SaveAssets kullanıcının başka değişikliklerini de yazardı
        }

        private static void SetStepped(AnimationClip clip, string property, int[] pixels, int fps)
        {
            var curve = new AnimationCurve(pixels
                .Select((value, i) => new Keyframe(i / (float)fps, value / PixelsPerUnit))
                .ToArray());
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
            }
            AnimationUtility.SetEditorCurve(clip,
                EditorCurveBinding.FloatCurve(EyeAnchorPath, typeof(Transform), property), curve);
        }
    }
}
