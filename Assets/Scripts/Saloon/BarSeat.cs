using UnityEngine;
using Mirror;

namespace CowboySaloon.Saloon
{
    /// <summary>
    /// A bar stool (or any seat) the player can sit in.
    ///
    /// Seat occupancy is tracked on the server via [SyncVar] so all clients
    /// know which seats are taken. The occupant's name is shown on hover.
    ///
    /// Setup:
    ///   1. Place an empty GameObject at the exact sit position/rotation.
    ///      Assign it to sitPoint.
    ///   2. Add a Collider (trigger = false) for the spherecast to hit.
    ///   3. Add NetworkIdentity so SyncVars work.
    /// </summary>
    [RequireComponent(typeof(NetworkIdentity))]
    public class BarSeat : InteractableBase
    {
        [Header("Seat")]
        [Tooltip("Transform at the exact position/rotation the cowboy snaps to when seated.")]
        [SerializeField] private Transform sitPoint;

        // ──────────────────────────────────────────────
        // Networked state
        // ──────────────────────────────────────────────

        [SyncVar(hook = nameof(OnOccupancyChanged))]
        private bool _isOccupied = false;

        [SyncVar]
        private string _occupantName = string.Empty;

        public bool   IsOccupied    => _isOccupied;
        public string OccupantName  => _occupantName;

        // Reference kept on the server only.
        private Player.CowboyController _currentOccupant;

        // ──────────────────────────────────────────────
        // InteractableBase overrides
        // ──────────────────────────────────────────────

        public override string InteractionLabel =>
            _isOccupied ? $"Occupied by {_occupantName}" : "[E] Sit down";

        public override bool CanInteract(Player.CowboyController cowboy) => !_isOccupied;

        public override void Interact(Player.CowboyController cowboy)
        {
            if (!CanInteract(cowboy)) return;

            var networkPlayer = cowboy.GetComponent<Networking.SaloonNetworkPlayer>();
            if (networkPlayer != null && networkPlayer.isLocalPlayer)
                networkPlayer.CmdSitAtSeat(this);
        }

        // ──────────────────────────────────────────────
        // Server-side seat management
        // ──────────────────────────────────────────────

        [Server]
        public void ServerSit(Player.CowboyController cowboy, string displayName)
        {
            if (_isOccupied) return;

            _currentOccupant = cowboy;
            _isOccupied      = true;
            _occupantName    = displayName;

            cowboy.Sit(sitPoint.position, sitPoint.rotation);
        }

        [Server]
        public void ServerStandUp()
        {
            if (!_isOccupied) return;

            _currentOccupant?.StandUp();
            _currentOccupant = null;
            _isOccupied      = false;
            _occupantName    = string.Empty;
        }

        // ──────────────────────────────────────────────
        // SyncVar hook
        // ──────────────────────────────────────────────

        private void OnOccupancyChanged(bool _, bool newValue)
        {
            // Update highlight tint so other players see the seat is taken.
            OnUnhighlight();
        }
    }
}
