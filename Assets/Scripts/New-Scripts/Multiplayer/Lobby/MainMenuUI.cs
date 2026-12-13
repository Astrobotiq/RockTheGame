using New_Scripts.Multiplayer.Transport;
using New_Scripts.UI.ModeSelect;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace New_Scripts.Multiplayer.Lobby
{
    /// <summary>
    /// Ana menü (build'in ilk sahnesi, gamepad ile gezilir): Tek kişilik ve Çok oyunculu önce nişan modunu sorar
    /// (<see cref="ModeSelectScreen"/>), sonra oyunu ya da lobiyi (Steam açıksa arkadaş daveti) açar, Çıkış oyunu kapatır. Menüdeyken bir Steam daveti kabul edilirse (ya da oyun
    /// davetle açıldıysa) lobiye geçilir; menü daveti dinlemediği için servis onu bekletir, lobi alıp kendiliğinden katılır.
    /// </summary>
    public sealed class MainMenuUI : MonoBehaviour
    {
        public const string SceneName = "MainMenu";

        [SerializeField] private Button singlePlayerButton;
        [SerializeField] private Button multiplayerButton;
        [SerializeField] private Button quitButton;

        private IInviteService _invites;
        private bool _loading;
        private ModeSelectScreen _modeSelect;

        public void Wire(Button singlePlayer, Button multiplayer, Button quit)
        {
            singlePlayerButton = singlePlayer;
            multiplayerButton = multiplayer;
            quitButton = quit;
        }

        private void Awake()
        {
            singlePlayerButton.onClick.AddListener(() => ChooseAimThen(MultiplayerSession.GameSceneName, singlePlayerButton));
            multiplayerButton.onClick.AddListener(() => ChooseAimThen(MultiplayerSession.LobbySceneName, multiplayerButton));
            quitButton.onClick.AddListener(Quit);

            _invites = InviteServices.Available ? InviteServices.Current : null;
        }

        private void Update()
        {
            if (_invites != null && _invites.HasPendingJoin) Load(MultiplayerSession.LobbySceneName);
        }

        /// <summary>Mod seçim ekranını açar; onayda sahneyi yükler, geri dönüşte seçim aynı düğmede kalır.</summary>
        private void ChooseAimThen(string sceneName, Button from)
        {
            if (_loading || _modeSelect != null) return;

            // Ekran açıkken arkadaki menü gezinmeyi ve A'yı almasın.
            var events = EventSystem.current;
            if (events != null) events.sendNavigationEvents = false;

            _modeSelect = ModeSelectScreen.Open(() => Load(sceneName), () =>
            {
                _modeSelect = null;
                if (events == null) return;
                events.sendNavigationEvents = true;
                events.SetSelectedGameObject(from.gameObject);
            });
        }

        private void Load(string sceneName)
        {
            if (_loading) return;
            _loading = true;
            SceneManager.LoadScene(sceneName);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
