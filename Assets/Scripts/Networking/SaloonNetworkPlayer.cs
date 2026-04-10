using UnityEngine;
using Mirror;
using CowboySaloon.Chat;

namespace CowboySaloon.Networking
{
    /// <summary>
    /// Represents one connected cowboy's network identity.
    /// Syncs display name, hat colour, and ready-state across all clients.
    ///
    /// Every field that changes over the network must be a [SyncVar].
    /// Commands  run on the server (called from the local owner).
    /// ClientRpc runs on all clients (called from the server).
    /// </summary>
    [RequireComponent(typeof(NetworkIdentity))]
    public class SaloonNetworkPlayer : NetworkBehaviour
    {
        // ──────────────────────────────────────────────
        // Synced state
        // ──────────────────────────────────────────────

        [SyncVar(hook = nameof(OnDisplayNameChanged))]
        private string _displayName = "Stranger";

        [SyncVar(hook = nameof(OnHatColorChanged))]
        private Color _hatColor = Color.white;

        [SyncVar]
        private bool _isReady = false;

        // ──────────────────────────────────────────────
        // Public accessors
        // ──────────────────────────────────────────────

        public string DisplayName => _displayName;
        public Color  HatColor    => _hatColor;
        public bool   IsReady     => _isReady;

        // ──────────────────────────────────────────────
        // NetworkBehaviour lifecycle
        // ──────────────────────────────────────────────

        public override void OnStartLocalPlayer()
        {
            // Push Steam persona name (or a fallback) to the server.
            string steamName = GetSteamName();
            CmdSetDisplayName(steamName);

            // Announce arrival via the saloon manager.
            CmdAnnounceArrival();
        }

        public override void OnStartClient()
        {
            // Apply already-synced values for late-joiners.
            ApplyDisplayName(_displayName);
            ApplyHatColor(_hatColor);
        }

        public override void OnStopClient()
        {
            if (isLocalPlayer)
                CmdAnnounceDeparture();
        }

        // ──────────────────────────────────────────────
        // Commands  (client → server)
        // ──────────────────────────────────────────────

        [Command]
        public void CmdSetDisplayName(string newName)
        {
            newName = newName.Trim();
            if (newName.Length == 0) newName = "Stranger";
            if (newName.Length > 32) newName = newName[..32];
            _displayName = newName;
        }

        [Command]
        public void CmdSetHatColor(Color color)
        {
            _hatColor = color;
        }

        [Command]
        public void CmdSetReady(bool ready)
        {
            _isReady = ready;
        }

        /// <summary>Send a chat message from this client to the server for broadcast.</summary>
        [Command]
        public void CmdSendChatMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (message.Length > 256) message = message[..256];

            // Validate and then broadcast via the chat manager.
            RpcReceiveChatMessage(_displayName, message);
        }

        /// <summary>
        /// Request to sit at a specific BarSeat.
        /// The server validates ownership and calls ServerSit if the seat is free.
        /// </summary>
        [Command]
        public void CmdSitAtSeat(Saloon.BarSeat seat)
        {
            if (seat == null || seat.IsOccupied) return;
            var controller = GetComponent<Player.CowboyController>();
            if (controller == null) return;
            seat.ServerSit(controller, _displayName);
        }

        /// <summary>Stand up from the current seat.</summary>
        [Command]
        public void CmdStandUp(Saloon.BarSeat seat)
        {
            if (seat == null) return;
            seat.ServerStandUp();
        }

        [Command]
        private void CmdAnnounceArrival()
        {
            Saloon.SaloonManager.Instance?.AnnounceArrival(_displayName);
        }

        [Command]
        private void CmdAnnounceDeparture()
        {
            Saloon.SaloonManager.Instance?.AnnounceDeparture(_displayName);
        }

        // ──────────────────────────────────────────────
        // ClientRpcs  (server → all clients)
        // ──────────────────────────────────────────────

        [ClientRpc]
        private void RpcReceiveChatMessage(string sender, string message)
        {
            ChatManager.Instance?.ReceiveMessage(sender, message);
        }

        // ──────────────────────────────────────────────
        // SyncVar hooks
        // ──────────────────────────────────────────────

        private void OnDisplayNameChanged(string _, string newName) => ApplyDisplayName(newName);
        private void OnHatColorChanged(Color _, Color newColor)     => ApplyHatColor(newColor);

        private void ApplyDisplayName(string name)
        {
            var nameplate = GetComponentInChildren<Player.PlayerNameplate>();
            nameplate?.SetName(name);
        }

        private void ApplyHatColor(Color color)
        {
            var controller = GetComponent<Player.CowboyController>();
            controller?.SetHatColor(color);
        }

        // ──────────────────────────────────────────────
        // Helpers
        // ──────────────────────────────────────────────

        private static string GetSteamName()
        {
#if STEAMWORKS_NET
            if (Steamworks.SteamClient.IsValid)
                return Steamworks.SteamClient.Name;
#endif
            return $"Cowboy_{Random.Range(1000, 9999)}";
        }
    }
}
