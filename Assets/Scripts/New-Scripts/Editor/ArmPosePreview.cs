using System;
using System.IO;
using System.Linq;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Player;
using New_Scripts.Player.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Bir gövde şeridinin bütün karelerini gövde, gözler, iki kol ve ellerle PNG'ye çizer (yedişerli sıralar, soldan
    /// sağa). Kollar oyundaki <see cref="ArmVisual"/> koduyla, karışımı bitmiş ve yayları oturmuş halde çizilir; pozlar
    /// ArmVisualSettings'in bağlı olduğu ArmClipPoses'tan okunur. Açık sahneye dokunmaz (preview scene).
    /// </summary>
    public static class ArmPosePreview
    {
        private const string PlayerPrefabPath = "Assets/Prefab/New/Player/Player.prefab";
        private const int Columns = 7;
        private const float CellSize = 5f;
        private const int PixelsPerUnit = 72; // şerit pikselinin 3 katı
        private static readonly string[] WallStrips = { "tirmanma", "duvardan-kayma", "duvarda-yorulma" };
        private const string PushStrip = "duvari-itme"; // duvar dibinde ama yerde
        private static readonly string[] AirStrips =
        {
            "dash", "dusme", "ziplama", "seri-ziplama", "seri-ziplama-obur-ayak", "yerinde-ziplama", "sapan",
            "sallanma-one", "sallanma-geri", "yercekimi-donusu"
        };
        private static readonly Color Background = new Color32(0x8C, 0xA0, 0xB4, 0xFF);
        private static readonly Color Guide = new Color32(0x30, 0x38, 0x48, 0xFF);

        /// <param name="strip">Şerit adı, "barda-" ön ekiyle ya da onsuz ("bekleme-tac").</param>
        /// <param name="faceLeft">Karakterin dünyada baktığı yön.</param>
        public static void Render(string strip, string pngPath, bool faceLeft, bool gravityFlipped)
        {
            if (strip.StartsWith("barda-")) strip = strip.Substring("barda-".Length);
            var data = BardaClipBuilder.LoadStrips().FirstOrDefault(s => s.name == strip)
                       ?? throw new ArgumentException($"Şerit yok: {strip}");
            var frames = BardaClipBuilder.LoadFrames(data);
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath).GetComponent<PlayerController>();

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                int columns = Mathf.Min(Columns, frames.Length);
                int rows = (frames.Length + columns - 1) / columns;
                var arms = GhostEyeSourceFactory.ArmsFrom(player);
                for (int i = 0; i < frames.Length; i++)
                    BuildCell(scene, player, arms, data, frames[i], i, CellCenter(i, columns), faceLeft, gravityFlipped);

                var texture = Capture(scene, columns, rows);
                DrawGuides(texture, strip, arms, frames.Length, columns, rows, faceLeft, gravityFlipped);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(pngPath)));
                File.WriteAllBytes(pngPath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static Vector2 CellCenter(int index, int columns) =>
            new Vector2(index % columns * CellSize, -(index / columns) * CellSize);

        private static void BuildCell(Scene scene, PlayerController player, GhostArmSource arms,
            BardaClipBuilder.Strip data, Sprite sprite, int index, Vector2 center, bool faceLeft, bool gravityFlipped)
        {
            var root = new GameObject($"Cell{index}");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = center;

            var visual = Child("Visual", root.transform);
            visual.localRotation = Quaternion.Euler(0f, 0f, gravityFlipped ? 180f : 0f);

            var bodySource = player.GetComponentInChildren<PlayerAnimationController>(true).GetComponent<SpriteRenderer>();
            var squashSource = bodySource.GetComponentInParent<PlayerSquash>(true);
            var squash = Child("Squash", visual);
            if (squashSource != null) squash.localPosition = squashSource.transform.localPosition;

            var body = Child("Body", squash).gameObject.AddComponent<SpriteRenderer>();
            body.transform.localPosition = bodySource.transform.localPosition;
            body.transform.localScale = bodySource.transform.localScale;
            body.sprite = sprite;
            body.sharedMaterial = bodySource.sharedMaterial;
            body.sortingLayerID = bodySource.sortingLayerID;
            body.sortingOrder = bodySource.sortingOrder;
            // Kök 180° dönünce X aynalanır: bakış yönü korunsun diye flipX çevrilir (PlayerAnimationController).
            body.flipX = faceLeft ^ gravityFlipped;
            OutlineMaskFix.Apply(body);

            bool wall = WallStrips.Contains(data.name), push = data.name == PushStrip;
            if (wall || push)
            {
                var position = squash.localPosition;
                position.x = WallAnimMath.SquashOffsetX(body.flipX ? -1 : 1, body.transform.localPosition.x);
                squash.localPosition = position;
            }

            BuildEyes(player, squash, data, index, body.flipX);

            int facing = faceLeft ? -1 : 1;
            float gravity = gravityFlipped ? -1f : 1f;
            foreach (var side in new[] { arms.Left, arms.Right })
            {
                var view = ArmVisual.CreateDetached(side.Visual, root.transform, center + side.ShoulderOffset,
                    side.Visual.Line.sharedMaterial, 0);
                view.HandRenderer.sharedMaterial = side.Visual.GetComponentInChildren<SpriteRenderer>(true).sharedMaterial;
                var pose = new ArmPose
                {
                    Shoulder = center + side.ShoulderOffset,
                    BodyPosition = center,
                    GroundY = center.y + (gravityFlipped ? -arms.BodyTop : arms.BodyBottom),
                    IsGrounded = !wall && !AirStrips.Contains(data.name),
                    WallDirection = wall ? facing : 0,
                    IsClimbing = wall && data.name != "duvardan-kayma",
                    GravitySign = gravity,
                    TensionGravity = arms.Gravity
                };
                view.AddClipPose(ref pose, body);
                for (int step = 0; step < 90; step++) view.DrawPose(pose, 1f / 60f);
            }
        }

        // Gözler: oyuncudaki göz kökünün kopyası, şeridin kare kaymasıyla (bakış ve kapak çizilmez).
        private static void BuildEyes(PlayerController player, Transform squash, BardaClipBuilder.Strip data, int index,
            bool flipX)
        {
            var eyes = player.GetComponentInChildren<PlayerEyesController>(true);
            if (eyes == null || eyes.AnimatedAnchor == null) return;
            var copy = UnityEngine.Object.Instantiate(eyes.gameObject, squash, false);
            Vector2 offset = new Vector2(data.eyeX[index], data.eyeY[index]) / BardaClipBuilder.PixelsPerUnit
                             - (Vector2)eyes.AnimatedAnchor.localPosition;
            copy.transform.localPosition = EyeFollowMath.LocalPosition(eyes.transform.localPosition, offset, flipX);
            copy.transform.localScale = new Vector3(flipX ? -1f : 1f, 1f, 1f);
            foreach (var renderer in copy.GetComponentsInChildren<SpriteRenderer>(true)) OutlineMaskFix.Apply(renderer);
        }

        private static Transform Child(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Texture2D Capture(Scene scene, int columns, int rows)
        {
            var go = new GameObject("PreviewCamera");
            SceneManager.MoveGameObjectToScene(go, scene);
            var camera = go.AddComponent<Camera>();
            int width = Mathf.RoundToInt(columns * CellSize * PixelsPerUnit);
            int height = Mathf.RoundToInt(rows * CellSize * PixelsPerUnit);
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                camera.scene = scene;
                camera.cameraType = CameraType.Preview;
                camera.orthographic = true;
                camera.orthographicSize = rows * CellSize * 0.5f;
                camera.transform.position = new Vector3((columns - 1) * CellSize * 0.5f, -(rows - 1) * CellSize * 0.5f, -10f);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Background;
                camera.targetTexture = target;
                camera.Render();

                RenderTexture.active = target;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                return texture;
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        // Zemin (ters yerçekiminde tavan) ve duvar yüzeyi: el bunlara değmeli.
        private static void DrawGuides(Texture2D texture, string strip, GhostArmSource arms, int count, int columns,
            int rows, bool faceLeft, bool gravityFlipped)
        {
            bool wall = WallStrips.Contains(strip) || strip == PushStrip;
            bool ground = !WallStrips.Contains(strip) && !AirStrips.Contains(strip);
            for (int i = 0; i < count; i++)
            {
                Vector2 center = CellCenter(i, columns);
                int x = Mathf.RoundToInt((center.x + CellSize * 0.5f) * PixelsPerUnit);
                int y = Mathf.RoundToInt((center.y + (rows - 0.5f) * CellSize) * PixelsPerUnit);
                int half = Mathf.RoundToInt(CellSize * 0.4f * PixelsPerUnit);
                if (ground)
                {
                    int line = y + Mathf.RoundToInt((gravityFlipped ? arms.BodyTop : arms.BodyBottom) * PixelsPerUnit);
                    int below = gravityFlipped ? line : line - 2;
                    Fill(texture, x - half, below, half * 2, 2);
                }
                if (wall)
                {
                    int face = x + Mathf.RoundToInt((faceLeft ? -1 : 1) * WallAnimMath.WallFaceDistance * PixelsPerUnit);
                    Fill(texture, faceLeft ? face - 2 : face, y - half, 2, half * 2);
                }
            }
            texture.Apply();
        }

        private static void Fill(Texture2D texture, int x, int y, int width, int height)
        {
            for (int i = x; i < x + width; i++)
            for (int j = y; j < y + height; j++)
                texture.SetPixel(i, j, Guide);
        }
    }

    /// <summary>Menüden <see cref="ArmPosePreview"/>: PNG'yi projenin Temp klasörüne yazar ve gösterir.</summary>
    public class ArmPosePreviewWindow : EditorWindow
    {
        private string[] _strips;
        private int _strip;
        private bool _faceLeft, _gravityFlipped;

        [MenuItem("Rock The Game/Kol Pozu Önizleme")]
        private static void Open() => GetWindow<ArmPosePreviewWindow>("Kol Pozu");

        private void OnGUI()
        {
            _strips ??= BardaClipBuilder.LoadStrips().Select(s => s.name).ToArray();
            _strip = EditorGUILayout.Popup("Şerit", _strip, _strips);
            _faceLeft = EditorGUILayout.Toggle("Sola bakıyor", _faceLeft);
            _gravityFlipped = EditorGUILayout.Toggle("Ters yerçekimi", _gravityFlipped);
            if (!GUILayout.Button("PNG'ye çiz")) return;
            var path = Path.GetFullPath($"Temp/ArmPosePreview/{_strips[_strip]}.png");
            ArmPosePreview.Render(_strips[_strip], path, _faceLeft, _gravityFlipped);
            EditorUtility.RevealInFinder(path);
        }
    }
}
