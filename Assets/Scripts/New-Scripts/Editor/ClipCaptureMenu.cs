using New_Scripts.Dev.Clip;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Klip çekme aracının Editör menüsü: aç/kapa (varsayılan kapalı, EditorPrefs) ve OBS şifresi (EditorPrefs, repoya girmez).
    /// Play Mode'a girince açıksa tetik nesnesi çalışma anında yaratılır; sahne dosyalarına dokunulmaz.
    /// </summary>
    [InitializeOnLoad]
    public static class ClipCaptureMenu
    {
        private const string EnabledPref = "RockTheGame.Clip.Enabled";
        private const string MenuPath = "Rock The Game/Klip/Klip tetiği";
        private const string PasswordMenuPath = "Rock The Game/Klip/OBS şifresi...";

        static ClipCaptureMenu()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            EditorPrefs.SetBool(EnabledPref, !EditorPrefs.GetBool(EnabledPref, false));
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(EnabledPref, false));
            return true;
        }

        [MenuItem(PasswordMenuPath)]
        private static void OpenPasswordWindow() => EditorWindow.GetWindow<PasswordWindow>(true, "OBS şifresi");

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && EditorPrefs.GetBool(EnabledPref, false))
            {
                var go = new GameObject("~ClipCapture") { hideFlags = HideFlags.DontSave };
                go.AddComponent<ClipCaptureTrigger>();
                var vertical = go.AddComponent<VerticalClipCamera>();
                vertical.Init(ClipCaptureTrigger.LoadSettings());
            }
            else if (state == PlayModeStateChange.ExitingPlayMode)
            {
                var t = Object.FindFirstObjectByType<ClipCaptureTrigger>();
                if (t != null) Object.Destroy(t.gameObject);
            }
        }

        private class PasswordWindow : EditorWindow
        {
            private string _password;

            private void OnEnable()
            {
                _password = EditorPrefs.GetString(ClipCaptureTrigger.PasswordPref, "");
                minSize = new Vector2(320f, 70f);
            }

            private void OnGUI()
            {
                EditorGUILayout.HelpBox("OBS WebSocket şifresi bu makinenin EditorPrefs'inde saklanır, repoya girmez.", MessageType.None);
                _password = EditorGUILayout.PasswordField("Şifre", _password);
                if (GUILayout.Button("Kaydet"))
                {
                    EditorPrefs.SetString(ClipCaptureTrigger.PasswordPref, _password);
                    Close();
                }
            }
        }
    }
}
