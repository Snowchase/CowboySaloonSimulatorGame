using UnityEngine;

namespace CowboySaloon.Core
{
    /// <summary>
    /// Persistent singleton that lives across all scenes.
    /// Bootstraps other managers and exposes a global game state enum.
    ///
    /// Place on a "Managers" GameObject in the MainMenu scene.
    /// All other manager singletons (ChatManager, SteamLobbyManager, etc.)
    /// should also live on this object so they share the same DontDestroyOnLoad lifetime.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // ──────────────────────────────────────────────
        // Game state
        // ──────────────────────────────────────────────

        public enum State
        {
            MainMenu,
            Lobby,
            InSaloon,
            Paused
        }

        public State CurrentState { get; private set; } = State.MainMenu;

        // ──────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 60;
            Debug.Log($"[GameManager] Cowboy Saloon Simulator v{Application.version} starting up.");
        }

        // ──────────────────────────────────────────────
        // State transitions
        // ──────────────────────────────────────────────

        public void SetState(State newState)
        {
            Debug.Log($"[GameManager] State: {CurrentState} → {newState}");
            CurrentState = newState;
        }
    }
}
