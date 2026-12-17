#if UNITY_EDITOR
using System;
using System.Reflection;
using New_Scripts.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace New_Scripts.Dev.Clip
{
    /// <summary>
    /// Oyuncuyu ortalayan 9:16 dikey klip kamerası (Display 2). Yalnızca Editör, klip tetiğiyle birlikte çalışma anında
    /// yaratılır. CRT, kameraya özel bir Volume ile (yataydakiyle aynı piksel boyu) uygulanır: Volume ayrı bir katmanda,
    /// ana kameranın Volume maskesinden o katman çıkarılır, Play bitince geri verilir.
    /// </summary>
    public class VerticalClipCamera : MonoBehaviour
    {
        /// <summary>Adsız boş katman: TagManager'a (ProjectSettings) dokunmadan kameraya özel Volume katmanı.</summary>
        public const int VolumeLayer = 31;
        private const float SnapDistance = 8f;
        private const float VerticalAspect = 9f / 16f;
        private const string CrtTypeName = "CRTEffect.CrtFilterVolume, Assembly-CSharp";

        private ClipCaptureSettingsSO _settings;
        private Camera _cam, _main;
        private UniversalAdditionalCameraData _mainData;
        private LayerMask _mainMaskBackup;
        private bool _maskTaken;
        private Volume _volume;
        private VolumeProfile _profile;
        private VolumeComponent _crt;
        private VolumeStack _mainStack; // Ana kameranın Volume değerlerini kendi başımıza hesaplamak için (URP kamera yığını EveryFrame modunda boş).
        private FieldInfo _pixelField;
        private Type _crtType;
        private PlayerController _player;
        private Vector2 _pos, _vel;
        private bool _hasPos;
        private GameObject _background;

        public Camera Camera => _cam;

        public void Init(ClipCaptureSettingsSO settings)
        {
            _settings = settings;
            _main = Camera.main;
            if (_main == null) { Debug.LogWarning("[Klip] Ana kamera yok, dikey kamera kurulamadı."); enabled = false; return; }

            var go = new GameObject("~VerticalClipCamera") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            _cam = go.AddComponent<Camera>();
            _cam.CopyFrom(_main);
            _cam.targetDisplay = 1;
            _cam.orthographic = true;
            _cam.orthographicSize = settings.verticalOrtho;
            _cam.aspect = VerticalAspect;
            _cam.rect = new Rect(0f, 0f, 1f, 1f);
            _cam.tag = "Untagged";
            _cam.depth = _main.depth;

            var mainData = _main.GetUniversalAdditionalCameraData();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = mainData.renderPostProcessing;
            data.antialiasing = mainData.antialiasing;
            data.volumeTrigger = go.transform;
            data.volumeLayerMask = 1 << VolumeLayer;
            _mainData = mainData;
            _mainMaskBackup = mainData.volumeLayerMask;
            mainData.volumeLayerMask = _mainMaskBackup & ~(1 << VolumeLayer);
            _maskTaken = true;

            // Kameraya özel CRT Volume (profil çalışma anında yaratılır, kaydedilmez).
            _crtType = Type.GetType(CrtTypeName);
            if (_crtType != null)
            {
                _pixelField = _crtType.GetField("pixelResolution");
                _profile = ScriptableObject.CreateInstance<VolumeProfile>();
                _profile.hideFlags = HideFlags.HideAndDontSave;
                _crt = _profile.Add(_crtType, true);
                var vgo = new GameObject("~VerticalClipVolume") { hideFlags = HideFlags.DontSave, layer = VolumeLayer };
                vgo.transform.SetParent(transform, false);
                _volume = vgo.AddComponent<Volume>();
                _volume.isGlobal = true;
                _volume.priority = 100f;
                _volume.sharedProfile = _profile;
            }

            // Arka plan: ana kameranın LevelBackground çocuğunun kopyası dikey kameranın çocuğu olur.
            var bg = _main.transform.Find("LevelBackground");
            if (bg != null)
            {
                _background = Instantiate(bg.gameObject, _cam.transform, false);
                _background.name = "LevelBackground(Clip)";
                _background.hideFlags = HideFlags.DontSave;
            }
        }

        private void LateUpdate() => Tick();

        /// <summary>Konum + CRT güncellemesi (Edit Mode denemesinde elle de çağrılabilir).</summary>
        public void Tick()
        {
            if (_cam == null) return;
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();

            if (_player != null)
            {
                Vector2 target = _player.transform.position;
                if (!_hasPos || (target - _pos).sqrMagnitude > SnapDistance * SnapDistance)
                {
                    _pos = target; _vel = Vector2.zero; _hasPos = true; // ilk kare / ışınlama / respawn: kes
                }
                else
                {
                    _pos = Vector2.SmoothDamp(_pos, target, ref _vel, _settings.followSmoothTime);
                }
            }

            Vector3 shake = Vector3.zero;
            if (CinemachineImpulseManager.Instance != null
                && CinemachineImpulseManager.Instance.GetImpulseAt(new Vector3(_pos.x, _pos.y, 0f), true, 1, out Vector3 ip, out _))
                shake = ip;

            _cam.orthographicSize = _settings.verticalOrtho;
            _cam.transform.position = new Vector3(_pos.x + shake.x, _pos.y + shake.y, _main != null ? _main.transform.position.z : -10f);

            UpdateCrt();
        }

        private void UpdateCrt()
        {
            if (_crt == null || _main == null) return;
            // URP varsayılan modda kameraya yığın vermez, global yığını her kamera çizilmeden önce günceller; bu yüzden
            // ana kameranın değerini render sırasından bağımsız, kendi yığınımızla hesaplarız.
            _mainStack ??= VolumeManager.instance.CreateStack();
            VolumeManager.instance.Update(_mainStack, _mainData.volumeTrigger != null ? _mainData.volumeTrigger : _main.transform,
                _mainMaskBackup);
            var mainCrt = _mainStack.GetComponent(_crtType);
            if (mainCrt == null) return;

            // Ana kameranın canlı değerlerini kopyala, yalnızca piksel çözünürlüğünü dikeye çevir.
            for (int i = 0; i < _crt.parameters.Count && i < mainCrt.parameters.Count; i++)
                _crt.parameters[i].SetValue(mainCrt.parameters[i]);
            _crt.SetAllOverridesTo(true);

            var mainRes = ((Vector2Parameter)_pixelField.GetValue(mainCrt)).value;
            var res = VerticalCrtMath.PixelResolution(mainRes, _main.orthographicSize, _main.aspect, _settings.verticalOrtho, VerticalAspect);
            ((Vector2Parameter)_pixelField.GetValue(_crt)).value = res;
        }

        private void OnDestroy()
        {
            if (_maskTaken && _mainData != null) _mainData.volumeLayerMask = _mainMaskBackup;
            if (_mainStack != null) VolumeManager.instance.DestroyStack(_mainStack);
            if (_profile != null) DestroyImmediate(_profile);
            // Çocuk nesneler (kamera, Volume, arka plan) bu nesneyle birlikte yok edilir.
        }
    }
}
#endif
