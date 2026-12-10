using New_Scripts.Multiplayer.Ghost;
using UnityEngine;

namespace New_Scripts.Multiplayer.Trap
{
    /// <summary>
    /// Gönderenin kendi dünyasında, tuzağın kurulduğu çizginin 1–2 sn kalan soluk kesik konturu
    /// (hayalet konturunun materyali). Yalnız görseldir; dokunmaz, öldürmez.
    /// </summary>
    public sealed class DashTrapMarker : MonoBehaviour
    {
        private static readonly int PeriodId = Shader.PropertyToID("_Period");
        private static readonly int DutyId = Shader.PropertyToID("_Duty");

        private DashTrapSettingsSO _settings;
        private GhostOutlineSettingsSO _outline;
        private LineRenderer _line;
        private Material _material;
        private float _age;

        public static DashTrapMarker Create(DashTrapSettingsSO settings, GhostOutlineSettingsSO outline, Vector2 start, Vector2 end)
        {
            if (outline == null || outline.dashMaterial == null) return null;

            var marker = new GameObject("[MP Dash Trap Marker]").AddComponent<DashTrapMarker>();
            marker._settings = settings;
            marker._outline = outline;
            marker._material = new Material(outline.dashMaterial);

            var line = marker.gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = true;
            line.textureMode = LineTextureMode.Tile;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = marker._material;
            line.sortingLayerName = "VFX";

            Vector2 along = (end - start).normalized * settings.markerHalfWidth;
            Vector2 side = new Vector2(-along.y, along.x);
            line.positionCount = 6;
            line.SetPositions(new Vector3[]
            {
                start + side, end + side, end + along, end - side, start - side, start - along
            });
            marker._line = line;
            marker.Apply();
            return marker;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _settings.markerHoldSeconds + _settings.markerFadeSeconds) Destroy(gameObject);
            else Apply();
        }

        private void Apply()
        {
            float fade = _settings.markerFadeSeconds > 0f
                ? 1f - Mathf.Clamp01((_age - _settings.markerHoldSeconds) / _settings.markerFadeSeconds)
                : 1f;
            Color color = _outline.color;
            color.a = _settings.markerAlpha * fade;
            _line.startColor = _line.endColor = color;

            // Kalınlık ve kesikler hayalet konturuyla aynı: ekran pikseli.
            var camera = Camera.main;
            if (camera == null || !camera.orthographic) return;
            float ortho = camera.orthographicSize;
            _line.widthMultiplier = GhostOutlineMath.PixelsToWorld(_outline.widthPixels, ortho, Screen.height);
            float dash = GhostOutlineMath.PixelsToWorld(_outline.dashPixels, ortho, Screen.height);
            float gap = GhostOutlineMath.PixelsToWorld(_outline.gapPixels, ortho, Screen.height);
            float period = Mathf.Max(dash + gap, 1e-3f);
            _material.SetFloat(PeriodId, period);
            _material.SetFloat(DutyId, Mathf.Clamp(dash / period, 0.05f, 0.95f));
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
