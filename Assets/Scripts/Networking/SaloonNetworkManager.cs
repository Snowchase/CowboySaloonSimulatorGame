using UnityEngine;
using Mirror;
using System.Collections.Generic;

namespace CowboySaloon.Networking
{
    /// <summary>
    /// Central network manager for the Cowboy Saloon.
    /// Uses Mirror networking (https://mirror-networking.gitbook.io/).
    /// Attach to a persistent NetworkManager GameObject in the MainMenu scene.
    ///
    /// Required packages (install via Unity Package Manager or .unitypackage):
    ///   - Mirror  (com.mirror-networking.mirror)
    ///   - FizzySteamworks  (Mirror Steam transport)
    ///   - Steamworks.NET
    /// </summary>
    public class SaloonNetworkManager : NetworkManager
    {
        // ──────────────────────────────────────────────
        // Inspector fields
        // ──────────────────────────────────────────────
        [Header("Saloon Settings")]
        [Tooltip("Maximum cowboys allowed in one saloon session.")]
        [SerializeField] private int maxPlayers = 16;

        [Tooltip("Prefab spawned for every connected player. Must have a NetworkIdentity.")]
        [SerializeField] private GameObject cowboyPlayerPrefab;

        [Header("Scene Names")]
        [SerializeField] private string mainMenuScene  = "MainMenu";
        [SerializeField] private string saloonScene    = "Saloon";

        // ──────────────────────────────────────────────
        // Runtime state
        // ──────────────────────────────────────────────

        /// <summary>All cowboys currently inside the saloon, keyed by connection ID.</summary>
        public static readonly Dictionary<int, SaloonNetworkPlayer> ConnectedPlayers
            = new Dictionary<int, SaloonNetworkPlayer>();

        public static SaloonNetworkManager Instance { get; private set; }

        // ──────────────────────────────────────────────
        // Unity lifecycle
        // ──────────────────────────────────────────────

        public override void Awake()
        {
            base.Awake();

            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            maxConnections = maxPlayers;
        }

        // ──────────────────────────────────────────────
        // Server callbacks
        // ──────────────────────────────────────────────

        public override void OnServerConnect(NetworkConnectionToClient conn)
        {
            base.OnServerConnect(conn);

            if (numPlayers >= maxPlayers)
            {
                conn.Disconnect();
                Debug.Log($"[Server] Rejected connection {conn.connectionId}: saloon is full.");
                return;
            }

            Debug.Log($"[Server] Player connected: connectionId={conn.connectionId}");
        }

        public override void OnServerDisconnect(NetworkConnectionToClient conn)
        {
            // Remove from registry before base call destroys the object.
            if (conn.identity != null)
            {
                var networkPlayer = conn.identity.GetComponent<SaloonNetworkPlayer>();
                if (networkPlayer != null)
                    ConnectedPlayers.Remove(conn.connectionId);
            }

            base.OnServerDisconnect(conn);
            Debug.Log($"[Server] Player disconnected: connectionId={conn.connectionId}");
        }

        public override void OnServerAddPlayer(NetworkConnectionToClient conn)
        {
            // Spawn the cowboy prefab and assign ownership to this connection.
            GameObject playerObj = Instantiate(playerPrefab);
            NetworkServer.AddPlayerForConnection(conn, playerObj);

            var networkPlayer = playerObj.GetComponent<SaloonNetworkPlayer>();
            if (networkPlayer != null)
                ConnectedPlayers[conn.connectionId] = networkPlayer;
        }

        public override void OnServerSceneChanged(string sceneName)
        {
            base.OnServerSceneChanged(sceneName);
            Debug.Log($"[Server] Scene changed to: {sceneName}");
        }

        // ──────────────────────────────────────────────
        // Client callbacks
        // ──────────────────────────────────────────────

        public override void OnClientConnect()
        {
            base.OnClientConnect();
            Debug.Log("[Client] Connected to saloon server.");
        }

        public override void OnClientDisconnect()
        {
            base.OnClientDisconnect();
            Debug.Log("[Client] Disconnected from saloon server.");

            // Return to main menu on unexpected disconnect.
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != mainMenuScene)
                ServerChangeScene(mainMenuScene);
        }

        // ──────────────────────────────────────────────
        // Public helpers
        // ──────────────────────────────────────────────

        /// <summary>Host a new saloon session (server + client on the same machine).</summary>
        public void HostGame()
        {
            StartHost();
            ServerChangeScene(saloonScene);
        }

        /// <summary>Join an existing saloon session by IP / Steam lobby.</summary>
        public void JoinGame(string address)
        {
            networkAddress = address;
            StartClient();
        }

        /// <summary>Gracefully leave the current session.</summary>
        public void LeaveGame()
        {
            if (NetworkServer.active && NetworkClient.isConnected)
                StopHost();
            else if (NetworkClient.isConnected)
                StopClient();
            else if (NetworkServer.active)
                StopServer();
        }
    }
}
