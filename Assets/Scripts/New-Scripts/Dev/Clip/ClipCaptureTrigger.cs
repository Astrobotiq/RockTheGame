#if UNITY_EDITOR
using System.Threading;
using Cysharp.Threading.Tasks;
using New_Scripts.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace New_Scripts.Dev.Clip
{
    /// <summary>
    /// Select+Y = OBS "son 30 sn'yi kaydet", Select+B = kaydı başlat/bitir. Yalnızca Editör, Play Mode'da menüden
    /// (<c>Rock The Game/Klip/Klip tetiği</c>) açılınca çalışma anında yaratılır. Ekrana hiçbir şey çizmez (klibe girer):
    /// geri bildirim yalnızca titreşim. Oyuncu girdi koduna dokunmaz, ayrı InputAction'lar dinler.
    /// </summary>
    public class ClipCaptureTrigger : MonoBehaviour
    {
        public const string PasswordPref = "RockTheGame.Clip.ObsPassword";
        public const string SettingsPath = "Assets/Vibration/ClipCaptureSettings.asset";

        private ClipCaptureSettingsSO _settings;
        private InputAction _select, _north, _east;
        private readonly ObsWebSocketClient _client = new ObsWebSocketClient();
        private CancellationTokenSource _cts;
        private bool _busy;

        private void Awake()
        {
            _settings = LoadSettings();
            _cts = new CancellationTokenSource();
            _select = new InputAction("ClipSelect", InputActionType.Button, "<Gamepad>/select");
            _north = new InputAction("ClipNorth", InputActionType.Button, "<Gamepad>/buttonNorth");
            _east = new InputAction("ClipEast", InputActionType.Button, "<Gamepad>/buttonEast");
        }

        /// <summary>Ayar asset'i; yoksa varsayılanlarla geçici bir örnek.</summary>
        public static ClipCaptureSettingsSO LoadSettings()
        {
            var so = AssetDatabase.LoadAssetAtPath<ClipCaptureSettingsSO>(SettingsPath);
            if (so != null) return so;
            so = ScriptableObject.CreateInstance<ClipCaptureSettingsSO>();
            so.ApplyDefaultRumble();
            return so;
        }

        private void OnEnable()
        {
            _select.Enable(); _north.Enable(); _east.Enable();
        }

        private void OnDisable()
        {
            _select.Disable(); _north.Disable(); _east.Disable();
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _client.Dispose();
            _select?.Dispose(); _north?.Dispose(); _east?.Dispose();
        }

        private void Update()
        {
            var cmd = ClipComboDetector.Update(_select.IsPressed(), _north.WasPressedThisFrame(), _east.WasPressedThisFrame());
            if (cmd != ClipCommand.None && !_busy) HandleAsync(cmd).Forget();
        }

        /// <summary>Tek giriş noktası: yeni OBS istekleri (ör. dikey kanvas vendor isteği) buraya eklenir.</summary>
        public async UniTask HandleAsync(ClipCommand cmd)
        {
            if (cmd == ClipCommand.None) return;
            _busy = true;
            try
            {
                if (!_client.IsConnected && !await TryConnectAsync())
                {
                    Fail("OBS'e bağlanılamadı: OBS açık mı, WebSocket Server açık mı, şifre doğru mu? (Rock The Game/Klip)");
                    return;
                }

                if (cmd == ClipCommand.SaveReplay)
                {
                    var r = await _client.SendAsync("SaveReplayBuffer");
                    if (r.Ok) Vibrate(_settings.saved);
                    else Fail(r.Code == 501 || r.Code == 604
                        ? "OBS'te Replay Buffer başlatılmamış."
                        : $"OBS SaveReplayBuffer başarısız (kod {r.Code}): {r.Comment}");
                }
                else
                {
                    var r = await _client.SendAsync("ToggleRecord");
                    if (!r.Ok) { Fail($"OBS ToggleRecord başarısız (kod {r.Code}): {r.Comment}"); return; }
                    bool active = r.TryGetBool("outputActive", out bool a) && a;
                    Vibrate(active ? _settings.recordStarted : _settings.recordStopped);
                }
            }
            finally
            {
                _busy = false;
            }
        }

        private async UniTask<bool> TryConnectAsync()
        {
            string password = EditorPrefs.GetString(PasswordPref, "");
            // Bir kez yeniden dene (OBS yeni açılmış olabilir).
            for (int i = 0; i < 2; i++)
            {
                if (await _client.ConnectAsync(_settings.obsUrl, password, _cts.Token)) return true;
            }
            return false;
        }

        private void Fail(string warning)
        {
            Debug.LogWarning("[Klip] " + warning);
            Vibrate(_settings.error);
        }

        private static void Vibrate(RumbleProfile profile)
        {
            if (HapticManager.Instance != null) HapticManager.Instance.Vibrate(profile);
        }
    }
}
#endif
