using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>
    /// Kayıt hayaletinin başındaki küçük kronometre diski ("bizim hayalet", docs/hayalet-isaret / KR7). Hayaletin çocuğudur:
    /// hayaletle birlikte çizilir, hayalet gizlenince kapanır, sıralaması hayaletin gövdesiyle aynıdır. Glif dönmez;
    /// ters yerçekiminde hayaletin baş tarafına geçer. Konum 1 CRT pikseline oturur.
    /// </summary>
    public sealed class GhostMarker : MonoBehaviour
    {
        public const string ObjectName = "Marker";

        private SpriteRenderer _renderer;
        private Texture2D _texture;
        private GhostVisualSettingsSO _settings;
        private float _glyphHeight;
        private bool _shown;
        private float _shownSeconds;

        public bool IsShown => _shown;
        public SpriteRenderer Renderer => _renderer;

        public static GhostMarker Create(Transform parent, SpriteRenderer sortingSource, GhostVisualSettingsSO settings, GhostRole role)
        {
            var go = new GameObject(ObjectName);
            go.transform.SetParent(parent, false);
            var marker = go.AddComponent<GhostMarker>();
            marker._settings = settings;
            Sprite sprite = GhostMarkerSprite.Build(settings.Ink(role), settings.markerPaper, settings.markerShadow,
                settings.markerPixelsPerUnit, out marker._texture);
            marker._glyphHeight = GhostMarkerSprite.GlyphRows / settings.markerPixelsPerUnit;
            var renderer = marker._renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerID = sortingSource.sortingLayerID;
            renderer.sortingOrder = sortingSource.sortingOrder; // hayaletin gövdesiyle aynı: gerçek oyuncunun arkasında
            renderer.enabled = false;
            return marker;
        }

        /// <param name="headEdgeY">Hayalet sprite sınırının baş tarafındaki dünya y'si (normalde üst, ters yerçekiminde alt).</param>
        public void Tick(bool ghostShown, float centerX, float headEdgeY, bool gravityFlipped, float deltaTime)
        {
            if (!ghostShown)
            {
                _shown = false;
                _shownSeconds = 0f;
                _renderer.enabled = false;
                return;
            }

            _shownSeconds = _shown ? _shownSeconds + deltaTime : 0f; // yeniden görününce pop baştan
            _shown = true;

            float ppu = _settings.markerPixelsPerUnit;
            int bob = GhostMarkerMath.BobPixels(_shownSeconds, _settings.markerBobSeconds);
            Vector2 at = GhostMarkerMath.Position(centerX, headEdgeY, gravityFlipped,
                _settings.markerGapPixels / ppu, bob / ppu, _glyphHeight);
            transform.SetPositionAndRotation(new Vector3(Snap(at.x, ppu), Snap(at.y, ppu), transform.position.z), Quaternion.identity);
            transform.localScale = Vector3.one * GhostMarkerMath.PopScale(_shownSeconds, _settings.markerPopSeconds);
            _renderer.enabled = true;
        }

        private static float Snap(float value, float ppu) => Mathf.Round(value * ppu) / ppu;

        private void OnDestroy()
        {
            if (_texture == null) return;
            if (Application.isPlaying) Destroy(_texture); else DestroyImmediate(_texture);
        }
    }
}
