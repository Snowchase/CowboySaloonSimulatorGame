using UnityEngine;
using TMPro;

namespace CowboySaloon.UI
{
    /// <summary>
    /// Top-level manager for the in-game HUD (Saloon scene).
    ///
    /// Responsibilities:
    ///   - Interaction prompt (shown when looking at an interactable)
    ///   - Player count display
    ///   - Escape / pause menu toggle
    ///   - Delegates chat focus requests to ChatUI
    ///
    /// Attach to the HUD Canvas root GameObject.
    /// </summary>
    public class HUDManager : MonoBehaviour
    {
        public static HUDManager Instance { get; private set; }

        // ──────────────────────────────────────────────
        // Inspector references
        // ──────────────────────────────────────────────

        [Header("Interaction Prompt")]
        [SerializeField] private GameObject interactionPrompt;
        [SerializeField] private TMP_Text   interactionLabel;

        [Header("Player Count")]
        [SerializeField] private TMP_Text playerCountLabel;

        [Header("Pause Menu")]
        [SerializeField] private GameObject pausePanel;

        [Header("Chat")]
        [SerializeField] private Chat.ChatUI chatUI;

        // ──────────────────────────────────────────────

        private bool _isPaused;

        // ──────────────────────────────────────────────
        // Unity lifecycle
        // ──────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            HideInteractionPrompt();
            pausePanel.SetActive(false);
            UpdatePlayerCount();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                TogglePause();

            UpdatePlayerCount();
        }

        // ──────────────────────────────────────────────
        // Interaction prompt
        // ──────────────────────────────────────────────

        /// <summary>Show the interaction prompt with the given label text.</summary>
        public void ShowInteractionPrompt(string label)
        {
            interactionPrompt.SetActive(true);
            interactionLabel.text = label;
        }

        /// <summary>Hide the interaction prompt.</summary>
        public void HideInteractionPrompt()
        {
            interactionPrompt.SetActive(false);
        }

        // ──────────────────────────────────────────────
        // Chat
        // ──────────────────────────────────────────────

        /// <summary>Called by CowboyController when the player presses T or Enter.</summary>
        public void FocusChatInput() => chatUI?.FocusInput();

        // ──────────────────────────────────────────────
        // Player count
        // ──────────────────────────────────────────────

        private void UpdatePlayerCount()
        {
            if (playerCountLabel == null) return;
            int count = Networking.SaloonNetworkManager.ConnectedPlayers.Count;
            playerCountLabel.text = $"Cowboys in saloon: {count}";
        }

        // ──────────────────────────────────────────────
        // Pause menu
        // ──────────────────────────────────────────────

        private void TogglePause()
        {
            _isPaused = !_isPaused;
            pausePanel.SetActive(_isPaused);
            Cursor.lockState = _isPaused ? CursorLockMode.None : CursorLockMode.Locked;
            Time.timeScale   = _isPaused ? 0f : 1f;
        }

        // ──────────────────────────────────────────────
        // Pause menu buttons (wire up in Inspector)
        // ──────────────────────────────────────────────

        public void OnResumeClicked()
        {
            if (_isPaused) TogglePause();
        }

        public void OnLeaveClicked()
        {
            Time.timeScale = 1f;
            Networking.SaloonNetworkManager.Instance?.LeaveGame();
        }
    }
}
