using UnityEngine;
using System;
using System.Collections.Generic;

// Steamworks.NET is required:  https://steamworks.github.io/
// FizzySteamworks Mirror transport is required: https://github.com/Chykary/FizzySteamworks
#if STEAMWORKS_NET
using Steamworks;
#endif

namespace CowboySaloon.Steam
{
    /// <summary>
    /// Manages Steam lobby creation, discovery, and joining.
    ///
    /// Works alongside SaloonNetworkManager. When a lobby is created,
    /// FizzySteamworks (the Mirror Steam transport) handles the actual
    /// peer-to-peer connection so no dedicated server or port-forwarding
    /// is needed.
    ///
    /// Attach to the same persistent GameObject as SaloonNetworkManager.
    ///
    /// Lobby metadata keys stored in Steam:
    ///   "name"    → display name shown in the lobby browser
    ///   "scene"   → current scene (always "Saloon" for now)
    ///   "version" → build version for compatibility check
    /// </summary>
    public class SteamLobbyManager : MonoBehaviour
    {
        public static SteamLobbyManager Instance { get; private set; }

        // ──────────────────────────────────────────────
        // Events (subscribed by UI)
        // ──────────────────────────────────────────────

        public event Action<List<SteamLobbyInfo>> OnLobbyListReceived;
        public event Action<bool>                 OnLobbyCreated;      // true = success
        public event Action<bool>                 OnLobbyJoined;       // true = success

        // ──────────────────────────────────────────────
        // Settings
        // ──────────────────────────────────────────────

        [SerializeField] private int   maxLobbySize = 16;
        [SerializeField] private int   lobbyListResultLimit = 50;

        // ──────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

#if STEAMWORKS_NET

        // ──────────────────────────────────────────────
        // Steam callbacks
        // ──────────────────────────────────────────────

        private CallResult<LobbyCreated_t>        _lobbyCreatedResult;
        private CallResult<LobbyMatchList_t>       _lobbyMatchListResult;
        private CallResult<LobbyEnter_t>           _lobbyEnterResult;

        private CSteamID _currentLobby;

        private void OnEnable()
        {
            _lobbyCreatedResult   = CallResult<LobbyCreated_t>.Create(OnLobbyCreatedCallback);
            _lobbyMatchListResult = CallResult<LobbyMatchList_t>.Create(OnLobbyMatchListCallback);
            _lobbyEnterResult     = CallResult<LobbyEnter_t>.Create(OnLobbyEnterCallback);
        }

        // ──────────────────────────────────────────────
        // Create
        // ──────────────────────────────────────────────

        /// <summary>Create a public Steam lobby and start hosting.</summary>
        public void CreateLobby(string lobbyName)
        {
            SteamAPICall_t call = SteamMatchmaking.CreateLobby(
                ELobbyType.k_ELobbyTypePublic, maxLobbySize);
            _lobbyCreatedResult.Set(call);

            PlayerPrefs.SetString("PendingLobbyName", lobbyName);
        }

        private void OnLobbyCreatedCallback(LobbyCreated_t result, bool ioFailure)
        {
            bool success = !ioFailure && result.m_eResult == EResult.k_EResultOK;

            if (success)
            {
                _currentLobby = new CSteamID(result.m_ulSteamIDLobby);

                // Write metadata so other clients can filter/find this lobby.
                string name    = PlayerPrefs.GetString("PendingLobbyName", "Unnamed Saloon");
                string version = Application.version;

                SteamMatchmaking.SetLobbyData(_currentLobby, "name",    name);
                SteamMatchmaking.SetLobbyData(_currentLobby, "scene",   "Saloon");
                SteamMatchmaking.SetLobbyData(_currentLobby, "version", version);

                // Store our Steam ID as the host address for FizzySteamworks.
                SteamMatchmaking.SetLobbyData(_currentLobby, "hostSteamID",
                    SteamUser.GetSteamID().ToString());

                // Now actually start the Mirror host.
                Networking.SaloonNetworkManager.Instance?.HostGame();
                Debug.Log($"[Steam] Lobby created: {_currentLobby}");
            }
            else
            {
                Debug.LogError($"[Steam] Lobby creation failed: {result.m_eResult}");
            }

            OnLobbyCreated?.Invoke(success);
        }

        // ──────────────────────────────────────────────
        // Browse
        // ──────────────────────────────────────────────

        /// <summary>Request a list of open saloon lobbies from Steam.</summary>
        public void FetchLobbyList()
        {
            SteamMatchmaking.AddRequestLobbyListStringFilter(
                "version", Application.version, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListResultCountFilter(lobbyListResultLimit);

            SteamAPICall_t call = SteamMatchmaking.RequestLobbyList();
            _lobbyMatchListResult.Set(call);
        }

        private void OnLobbyMatchListCallback(LobbyMatchList_t result, bool ioFailure)
        {
            if (ioFailure) { OnLobbyListReceived?.Invoke(new List<SteamLobbyInfo>()); return; }

            var list = new List<SteamLobbyInfo>((int)result.m_nLobbiesMatching);

            for (int i = 0; i < result.m_nLobbiesMatching; i++)
            {
                CSteamID id = SteamMatchmaking.GetLobbyByIndex(i);
                list.Add(new SteamLobbyInfo
                {
                    LobbyID     = id,
                    Name        = SteamMatchmaking.GetLobbyData(id, "name"),
                    CurrentSize = SteamMatchmaking.GetNumLobbyMembers(id),
                    MaxSize     = SteamMatchmaking.GetLobbyMemberLimit(id),
                    HostSteamID = SteamMatchmaking.GetLobbyData(id, "hostSteamID")
                });
            }

            OnLobbyListReceived?.Invoke(list);
        }

        // ──────────────────────────────────────────────
        // Join
        // ──────────────────────────────────────────────

        /// <summary>Join a specific lobby (discovered via FetchLobbyList or Steam invite).</summary>
        public void JoinLobby(SteamLobbyInfo info)
        {
            SteamAPICall_t call = SteamMatchmaking.JoinLobby(info.LobbyID);
            _lobbyEnterResult.Set(call);
        }

        private void OnLobbyEnterCallback(LobbyEnter_t result, bool ioFailure)
        {
            bool success = !ioFailure
                        && result.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess;

            if (success)
            {
                _currentLobby = new CSteamID(result.m_ulSteamIDLobby);
                string hostID = SteamMatchmaking.GetLobbyData(_currentLobby, "hostSteamID");

                // Tell FizzySteamworks to connect to the host by Steam ID.
                Networking.SaloonNetworkManager.Instance?.JoinGame(hostID);
                Debug.Log($"[Steam] Joined lobby: {_currentLobby}, host={hostID}");
            }
            else
            {
                Debug.LogError($"[Steam] Failed to join lobby: response={result.m_EChatRoomEnterResponse}");
            }

            OnLobbyJoined?.Invoke(success);
        }

        // ──────────────────────────────────────────────
        // Leave
        // ──────────────────────────────────────────────

        public void LeaveLobby()
        {
            if (_currentLobby.IsValid())
            {
                SteamMatchmaking.LeaveLobby(_currentLobby);
                _currentLobby = CSteamID.Nil;
            }
        }

#else
        // ──────────────────────────────────────────────
        // Stub implementations when Steam is not present
        // (allows play-in-editor without Steamworks)
        // ──────────────────────────────────────────────

        public void CreateLobby(string lobbyName)
        {
            Debug.LogWarning("[Steam] Steamworks not available. Hosting locally.");
            Networking.SaloonNetworkManager.Instance?.HostGame();
            OnLobbyCreated?.Invoke(true);
        }

        public void FetchLobbyList()
        {
            Debug.LogWarning("[Steam] Steamworks not available. Lobby list empty.");
            OnLobbyListReceived?.Invoke(new List<SteamLobbyInfo>());
        }

        public void JoinLobby(SteamLobbyInfo info)
        {
            Debug.LogWarning("[Steam] Steamworks not available. Joining by IP.");
            Networking.SaloonNetworkManager.Instance?.JoinGame(info.HostSteamID);
            OnLobbyJoined?.Invoke(true);
        }

        public void LeaveLobby() { }
#endif
    }

    // ──────────────────────────────────────────────
    // Data
    // ──────────────────────────────────────────────

    /// <summary>Plain data container for one Steam lobby entry.</summary>
    [Serializable]
    public class SteamLobbyInfo
    {
#if STEAMWORKS_NET
        public CSteamID LobbyID;
#endif
        public string Name;
        public int    CurrentSize;
        public int    MaxSize;
        public string HostSteamID;   // Used as Mirror network address for FizzySteamworks.

        public string DisplayString => $"{Name}  ({CurrentSize}/{MaxSize})";
    }
}
