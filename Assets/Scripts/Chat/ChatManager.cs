using System;
using System.Collections.Generic;
using UnityEngine;

namespace CowboySaloon.Chat
{
    /// <summary>
    /// Singleton that stores the in-memory chat log and raises events
    /// so any UI component can react without tight coupling.
    ///
    /// Message flow:
    ///   1. Local player types a message → ChatUI calls SendMessage().
    ///   2. SendMessage() forwards to SaloonNetworkPlayer.CmdSendChatMessage().
    ///   3. Server validates and calls RpcReceiveChatMessage() on ALL clients.
    ///   4. Each client's SaloonNetworkPlayer calls ChatManager.Instance.ReceiveMessage().
    ///   5. ChatManager raises OnMessageReceived → ChatUI updates the scroll view.
    /// </summary>
    public class ChatManager : MonoBehaviour
    {
        // ──────────────────────────────────────────────
        // Singleton
        // ──────────────────────────────────────────────

        public static ChatManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ──────────────────────────────────────────────
        // Settings
        // ──────────────────────────────────────────────

        [Tooltip("Maximum messages kept in the scrollable history.")]
        [SerializeField] private int maxHistory = 200;

        // ──────────────────────────────────────────────
        // Events
        // ──────────────────────────────────────────────

        /// <summary>Raised on every client when a new message arrives.</summary>
        public event Action<ChatMessage> OnMessageReceived;

        // ──────────────────────────────────────────────
        // State
        // ──────────────────────────────────────────────

        private readonly List<ChatMessage> _history = new();

        /// <summary>Read-only snapshot of chat history (newest last).</summary>
        public IReadOnlyList<ChatMessage> History => _history;

        // ──────────────────────────────────────────────
        // Public API
        // ──────────────────────────────────────────────

        /// <summary>
        /// Send a chat message from the local player.
        /// Validates locally, then forwards to the network.
        /// </summary>
        public void SendMessage(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            text = text.Trim();

            var localPlayer = GetLocalNetworkPlayer();
            if (localPlayer == null)
            {
                Debug.LogWarning("[Chat] No local network player found.");
                return;
            }

            localPlayer.CmdSendChatMessage(text);
        }

        /// <summary>
        /// Called by SaloonNetworkPlayer.RpcReceiveChatMessage on all clients.
        /// Stores the message and notifies listeners.
        /// </summary>
        public void ReceiveMessage(string sender, string text)
        {
            var msg = new ChatMessage
            {
                Sender    = sender,
                Text      = text,
                Timestamp = DateTime.Now
            };

            _history.Add(msg);

            // Trim oldest entries once the cap is exceeded.
            if (_history.Count > maxHistory)
                _history.RemoveAt(0);

            OnMessageReceived?.Invoke(msg);
        }

        /// <summary>Post a local system announcement (e.g. "PlayerX joined the saloon").</summary>
        public void SystemMessage(string text)
        {
            ReceiveMessage("★ Saloon", text);
        }

        // ──────────────────────────────────────────────
        // Helpers
        // ──────────────────────────────────────────────

        private static Networking.SaloonNetworkPlayer GetLocalNetworkPlayer()
        {
            // Mirror stores the local player on NetworkClient.localPlayer.
            var identity = Mirror.NetworkClient.localPlayer;
            return identity != null
                ? identity.GetComponent<Networking.SaloonNetworkPlayer>()
                : null;
        }
    }

    // ──────────────────────────────────────────────
    // Data model
    // ──────────────────────────────────────────────

    /// <summary>Immutable data container for a single chat entry.</summary>
    [Serializable]
    public sealed class ChatMessage
    {
        public string   Sender;
        public string   Text;
        public DateTime Timestamp;

        /// <summary>Formatted string for display in the chat scroll view.</summary>
        public string Formatted => $"[{Timestamp:HH:mm}] <b>{Sender}</b>: {Text}";
    }
}
