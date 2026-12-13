using NUnit.Framework;
using New_Scripts.Multiplayer.Ghost;
using UnityEngine;
using UnityEngine.Rendering;

namespace RockTheGame.Tests.Multiplayer
{
    /// <summary>
    /// GhostInk shader'ı ekrana çizilerek denenir: taç renkleri sarı kalır, _Blend ile mürekkebe kayar; diğer her piksel
    /// mürekkeptir. Örnek renkler oyuncunun gövde sprite'larından (docs/hayalet-kagit-kesik-plani.md).
    /// </summary>
    public class GhostInkTests
    {
        private static readonly Color32[] Crown =
        {
            new Color32(255, 241, 87, 255), new Color32(215, 208, 68, 255), new Color32(187, 181, 59, 255)
        };

        private static readonly Color32[] Body =
        {
            new Color32(255, 81, 222, 255), new Color32(255, 103, 54, 255), new Color32(151, 51, 138, 255),
            new Color32(206, 83, 43, 255), new Color32(199, 63, 173, 255), new Color32(226, 91, 47, 255),
            new Color32(255, 255, 255, 255), new Color32(0, 0, 0, 255)
        };

        private static GhostVisualSettingsSO Settings => GhostVisualSettingsSO.Load();

        [Test]
        public void Settings_PlanColors()
        {
            var settings = Settings;
            Assert.IsNotNull(settings, GhostVisualSettingsSO.ResourcePath);
            Assert.IsNotNull(settings.inkShader);
            AssertRgb(new Color32(0x3a, 0x37, 0x46, 255), settings.Ink(GhostRole.Recording), "kayıt hayaleti koyu mürekkep");
            AssertRgb(new Color32(0x18, 0xa3, 0xc8, 255), settings.Ink(GhostRole.Rival), "MP rakibi cyan");
            AssertRgb(new Color32(0xff, 0xf8, 0xe6, 255), settings.paper, "kâğıt");
        }

        [Test]
        public void Body_CrownStaysYellow_EverythingElseIsInk()
        {
            var material = Settings.CreateBodyMaterial(GhostRole.Rival);
            Color ink = Settings.Ink(GhostRole.Rival);

            foreach (var color in Crown) AssertRgb(color, Draw(material, color), $"taç {color} sarı kalır");
            foreach (var color in Body) AssertRgb(ink, Draw(material, color), $"{color} mürekkep");
            Object.DestroyImmediate(material);
        }

        [Test]
        public void Body_Blend1_CrownBecomesInk()
        {
            var material = Settings.CreateBodyMaterial(GhostRole.Recording);
            material.SetFloat("_Blend", 1f);
            Color ink = Settings.Ink(GhostRole.Recording);

            foreach (var color in Crown) AssertRgb(ink, Draw(material, color), $"taç {color}");
            foreach (var color in Body) AssertRgb(ink, Draw(material, color), $"{color}");
            Object.DestroyImmediate(material);
        }

        [Test]
        public void PlainInk_HasNoCrown_AndKeepsTextureAlpha()
        {
            var material = Settings.CreateMaterial(Settings.paper);

            foreach (var color in Crown) AssertRgb(Settings.paper, Draw(material, color), $"{color}: düz mürekkepte taç yok");
            Assert.AreEqual(0f, Draw(material, new Color32(255, 255, 255, 0)).a, 0.01f, "saydam piksel saydam kalır");
            Object.DestroyImmediate(material);
        }

        private static void AssertRgb(Color expected, Color actual, string message)
        {
            Assert.AreEqual(expected.r, actual.r, 0.01f, message + " (r)");
            Assert.AreEqual(expected.g, actual.g, 0.01f, message + " (g)");
            Assert.AreEqual(expected.b, actual.b, 0.01f, message + " (b)");
        }

        // Tek renkli dokulu bir dörtgeni materyalle 4x4 hedefe çizip ortadaki pikseli okur.
        private static Color Draw(Material material, Color32 texel)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            texture.SetPixels32(new[] { texel });
            texture.Apply();

            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-1, -1), new Vector3(-1, 1), new Vector3(1, 1), new Vector3(1, -1) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                colors32 = new[] { (Color32)Color.white, (Color32)Color.white, (Color32)Color.white, (Color32)Color.white },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };

            var target = RenderTexture.GetTemporary(4, 4, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", texture);
            // SpriteRenderer olmadan çizildiği için sprite rengi ve çevirme elle verilir.
            block.SetVector("unity_SpriteColor", Vector4.one);
            block.SetVector("unity_SpriteProps", new Vector4(1f, 1f, -1f, 0f));

            using (var cmd = new CommandBuffer())
            {
                cmd.SetRenderTarget(target);
                cmd.ClearRenderTarget(false, true, Color.clear);
                cmd.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.identity);
                cmd.DrawMesh(mesh, Matrix4x4.identity, material, 0, 0, block);
                Graphics.ExecuteCommandBuffer(cmd);
            }

            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var read = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, 4, 4), 0, 0);
            RenderTexture.active = previous;
            Color result = read.GetPixel(2, 2);

            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(read);
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(texture);
            return result;
        }
    }
}
