using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using CowboySaloon.Steam;

namespace CowboySaloon.UI
{
    /// <summary>
    /// Drives the Main Menu scene UI.
    ///
    /// Panels (activate/deactivate):
    ///   mainPanel      – Host / Browse / Quit buttons
    ///   lobbyNamePanel – Input lobby name before hosting
    ///   lobbyListPanel – Scrollable list of open lobbies
    ///   connectingPanel – Spinner shown while joining
    ///
    /// Assign all references in the Inspector.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        // ──────────────────────────────────────────────
        // Panel references
        // ──────────────────────────────────────────────

        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject lobbyNamePanel;
        [SerializeField] private GameObject lobbyListPanel;
        [SerializeField] private GameObject connectingPanel;

        // ──────────────────────────────────────────────
        // Main panel controls
        // ──────────────────────────────────────────────

        [Header("Main Panel")]
        [SerializeField] private Button hostButton;
        [SerializeField] private Button browseButton;
        [SerializeField] private Button quitButton;

        // ──────────────────────────────────────────────
        // Lobby name panel
        // ──────────────────────────────────────────────

        [Header("Lobby Name Panel")]
        [SerializeField] private TMP_InputField lobbyNameInput;
        [SerializeField] private Button         confirmHostButton;
        [SerializeField] private Button         backFromHostButton;

        // ──────────────────────────────────────────────
        // Lobby list panel
        // ──────────────────────────────────────────────

        [Header("Lobby List Panel")]
        [SerializeField] private Transform      lobbyRowContainer;
        [SerializeField] private LobbyRowUI     lobbyRowPrefab;
        [SerializeField] private Button         refreshButton;
        [SerializeField] private Button         backFromBrowseButton;
        [SerializeField] private TMP_Text       statusText;

        // ──────────────────────────────────────────────
        // Unity lifecycle
        // ──────────────────────────────────────────────

        private void Start()
        {
            // Main panel
            hostButton.onClick.AddListener(ShowLobbyNamePanel);
            browseButton.onClick.AddListener(ShowLobbyListPanel);
            quitButton.onClick.AddListener(Application.Quit);

            // Lobby name panel
            confirmHostButton.onClick.AddListener(OnConfirmHost);
            backFromHostButton.onClick.AddListener(ShowMainPanel);

            // Lobby list panel
            refreshButton.onClick.AddListener(RefreshLobbyList);
            backFromBrowseButton.onClick.AddListener(ShowMainPanel);

            // Steam callbacks
            SteamLobbyManager.Instance.OnLobbyListReceived += PopulateLobbyList;
            SteamLobbyManager.Instance.OnLobbyCreated      += OnLobbyCreated;
            SteamLobbyManager.Instance.OnLobbyJoined       += OnLobbyJoined;

            ShowMainPanel();
        }

        private void OnDestroy()
        {
            if (SteamLobbyManager.Instance == null) return;
            SteamLobbyManager.Instance.OnLobbyListReceived -= PopulateLobbyList;
            SteamLobbyManager.Instance.OnLobbyCreated      -= OnLobbyCreated;
            SteamLobbyManager.Instance.OnLobbyJoined       -= OnLobbyJoined;
        }

        // ──────────────────────────────────────────────
        // Panel navigation
        // ──────────────────────────────────────────────

        private void ShowMainPanel()
        {
            mainPanel.SetActive(true);
            lobbyNamePanel.SetActive(false);
            lobbyListPanel.SetActive(false);
            connectingPanel.SetActive(false);
        }

        private void ShowLobbyNamePanel()
        {
            mainPanel.SetActive(false);
            lobbyNamePanel.SetActive(true);

            // Pre-fill with a default lobby name.
            lobbyNameInput.text = $"Cowboy Saloon";
        }

        private void ShowLobbyListPanel()
        {
            mainPanel.SetActive(false);
            lobbyListPanel.SetActive(true);
            RefreshLobbyList();
        }

        // ──────────────────────────────────────────────
        // Hosting
        // ──────────────────────────────────────────────

        private void OnConfirmHost()
        {
            string name = lobbyNameInput.text.Trim();
            if (name.Length == 0) name = "Unnamed Saloon";

            ShowConnecting("Setting up the saloon...");
            SteamLobbyManager.Instance.CreateLobby(name);
        }

        private void OnLobbyCreated(bool success)
        {
            if (!success)
            {
                ShowMainPanel();
                statusText.text = "Failed to create lobby. Try again, partner.";
            }
            // On success the NetworkManager.HostGame() transitions the scene automatically.
        }

        // ──────────────────────────────────────────────
        // Browsing & joining
        // ──────────────────────────────────────────────

        private void RefreshLobbyList()
        {
            // Clear old rows.
            foreach (Transform child in lobbyRowContainer)
                Destroy(child.gameObject);

            statusText.text = "Searching the frontier...";
            SteamLobbyManager.Instance.FetchLobbyList();
        }

        private void PopulateLobbyList(List<SteamLobbyInfo> lobbies)
        {
            foreach (Transform child in lobbyRowContainer)
                Destroy(child.gameObject);

            if (lobbies.Count == 0)
            {
                statusText.text = "No saloons found. Be the first to open one!";
                return;
            }

            statusText.text = $"Found {lobbies.Count} saloon(s).";
            foreach (var info in lobbies)
            {
                LobbyRowUI row = Instantiate(lobbyRowPrefab, lobbyRowContainer);
                row.Populate(info, OnJoinLobby);
            }
        }

        private void OnJoinLobby(SteamLobbyInfo info)
        {
            ShowConnecting($"Riding to {info.Name}...");
            SteamLobbyManager.Instance.JoinLobby(info);
        }

        private void OnLobbyJoined(bool success)
        {
            if (!success)
            {
                ShowLobbyListPanel();
                statusText.text = "Couldn't get through the saloon doors. Try another.";
            }
        }

        // ──────────────────────────────────────────────
        // Connecting spinner
        // ──────────────────────────────────────────────

        private void ShowConnecting(string message)
        {
            mainPanel.SetActive(false);
            lobbyNamePanel.SetActive(false);
            lobbyListPanel.SetActive(false);
            connectingPanel.SetActive(true);

            var label = connectingPanel.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = message;
        }
    }
}
