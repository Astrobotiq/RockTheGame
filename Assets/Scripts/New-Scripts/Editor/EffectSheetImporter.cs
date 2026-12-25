using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Efekt Stüdyosu'ndan (<c>tools/efekt-studyosu</c>) inen bir toz ya da patlama PNG'sini oynatılabilir prefab yapar: kırpılmış
    /// doku, malzeme ve tek parçacıklı Particle System (kareleri Texture Sheet Animation oynatır). Ayarlar aynı klasördeki
    /// <c>efektler.json</c>'dan gelir. Aynı efekt yeniden aktarılınca dosyalar yerinde güncellenir, GUID'ler değişmez; prefab'da
    /// elle yapılan ayar silinir. İzler desteklenmez. Belge: docs/superpowers/specs/2026-12-24-efekt-studyosu-design.md.
    /// </summary>
    public static class EffectSheetImporter
    {
        private const string TextureFolder = "Assets/Sprites/VFX/EfektStudyosu";
        private const string MaterialFolder = "Assets/Material/VFX/EfektStudyosu";
        private const string PrefabFolder = "Assets/Prefab/New/Player/FX";
        private const string ShaderName = "Universal Render Pipeline/2D/Sprite-Unlit-Default";

        [Serializable]
        private sealed class Export
        {
            public Effect[] efektler;
        }

        // Alan adları sitenin JSON'u ile aynı.
        [Serializable]
        private sealed class Effect
        {
            public string id, tur, dosya;
            public float ppu, sure;
            public int kare, sutun, hucre;
        }

        [MenuItem("Rock The Game/Efekt Stüdyosu/Efekt içe aktar")]
        private static void ImportFromMenu()
        {
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            string path = EditorUtility.OpenFilePanel("Efekt PNG'si (efekt-….png)", downloads, "png");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                EditorGUIUtility.PingObject(Import(path));
            }
            catch (Exception e) when (e is InvalidDataException || e is IOException)
            {
                EditorUtility.DisplayDialog("Efekt içe aktarılamadı", e.Message, "Tamam");
            }
        }

        /// <summary>PNG'yi ve yanındaki <c>efektler.json</c>'u okuyup prefab'ı üretir ya da günceller.</summary>
        public static GameObject Import(string pngPath)
        {
            Effect effect = ReadEffect(pngPath);
            string texturePath = $"{TextureFolder}/efekt-{effect.id}.png";
            RectInt bounds = WriteCroppedTexture(pngPath, texturePath, effect);
            Material material = WriteMaterial(AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath), $"{MaterialFolder}/M_FX_{effect.id}.mat");
            return WritePrefab(effect, bounds, material, $"{PrefabFolder}/FX_Studyo_{effect.id}.prefab");
        }

        private static Effect ReadEffect(string pngPath)
        {
            string jsonPath = Path.Combine(Path.GetDirectoryName(pngPath) ?? "", "efektler.json");
            if (!File.Exists(jsonPath))
                throw new InvalidDataException("PNG'nin yanında efektler.json yok. Sitede \"Onaylananları indir\" ikisini birlikte indirir.");

            string file = Path.GetFileName(pngPath);
            Effect effect = JsonUtility.FromJson<Export>(File.ReadAllText(jsonPath))?.efektler?.FirstOrDefault(e => e.dosya == file);
            if (effect == null) throw new InvalidDataException($"efektler.json içinde {file} yok.");
            if (effect.tur == "iz") throw new InvalidDataException("İzler henüz içe aktarılamıyor, yalnız toz ve patlamalar.");
            if (!Regex.IsMatch(effect.id ?? "", "^[a-z0-9]+$") || effect.ppu <= 0f || effect.sure <= 0f || effect.kare <= 0 ||
                effect.sutun <= 0 || effect.hucre <= 0)
                throw new InvalidDataException($"{file} için efektler.json'daki ayarlar bozuk.");
            return effect;
        }

        private static RectInt WriteCroppedTexture(string source, string target, Effect effect)
        {
            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D cropped = null;
            try
            {
                int width = effect.sutun * effect.hucre, height = Mathf.CeilToInt(effect.kare / (float)effect.sutun) * effect.hucre;
                if (!sheet.LoadImage(File.ReadAllBytes(source)) || sheet.width != width || sheet.height != height)
                    throw new InvalidDataException($"Resim {width}×{height} olmalı. PNG ile efektler.json aynı indirmeden mi?");

                Color32[] pixels = sheet.GetPixels32();
                RectInt bounds = EffectSheetMath.SharedBounds(pixels, width, effect.hucre);
                if (bounds.width == 0) throw new InvalidDataException("Resim tamamen boş.");

                cropped = new Texture2D(effect.sutun * bounds.width, height / effect.hucre * bounds.height, TextureFormat.RGBA32, false);
                cropped.SetPixels32(EffectSheetMath.Crop(pixels, width, effect.hucre, bounds));
                Directory.CreateDirectory(TextureFolder);
                File.WriteAllBytes(target, cropped.EncodeToPNG());
                AssetDatabase.ImportAsset(target);

                var importer = (TextureImporter)AssetImporter.GetAtPath(target);
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true; // saydam pikselin siyahı kenara sızmasın
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
                return bounds;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(sheet);
                if (cropped != null) UnityEngine.Object.DestroyImmediate(cropped);
            }
        }

        private static Material WriteMaterial(Texture2D texture, string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Directory.CreateDirectory(MaterialFolder);
                AssetDatabase.ImportAsset(MaterialFolder);
                material = new Material(Shader.Find(ShaderName));
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material); // SaveAssets değil: kullanıcının başka kaydedilmemiş asset'lerine dokunmaz
            return material;
        }

        private static GameObject WritePrefab(Effect effect, RectInt bounds, Material material, string path)
        {
            Scene preview = EditorSceneManager.NewPreviewScene(); // açık sahneye obje girmesin
            try
            {
                var go = new GameObject(Path.GetFileNameWithoutExtension(path));
                SceneManager.MoveGameObjectToScene(go, preview);
                Configure(go.AddComponent<ParticleSystem>(), effect, bounds, material);
                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static void Configure(ParticleSystem system, Effect effect, RectInt bounds, Material material)
        {
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Vector2 size = (Vector2)bounds.size / effect.ppu;
            Vector2 offset = EffectSheetMath.CenterOffset(bounds, effect.hucre, effect.ppu);

            ParticleSystem.MainModule main = system.main;
            main.duration = effect.sure;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = effect.sure;
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = size.x;
            main.startSizeY = size.y;
            main.startSizeZ = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World; // bulut çıktığı yerde kalır, oyuncuyla gitmez
            main.maxParticles = 8;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            ParticleSystem.TextureSheetAnimationModule sheet = system.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = effect.sutun;
            sheet.numTilesY = Mathf.CeilToInt(effect.kare / (float)effect.sutun);
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));

            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.alignment = ParticleSystemRenderSpace.Local; // ters yerçekiminde oyuncunun görseliyle döner
            renderer.pivot = new Vector3(offset.x / size.x, offset.y / size.y, 0f);
            renderer.maxParticleSize = 10f; // ekranın yarısından büyük efekt küçültülmesin
            renderer.sortingLayerName = "Player";
            renderer.sortingOrder = -3; // gövdenin ve kolların arkasında
        }
    }
}
