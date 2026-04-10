using System.Collections.Generic;
using UnityEngine;
using Mirror;
using CowboySaloon.Chat;

namespace CowboySaloon.Saloon
{
    /// <summary>
    /// Scene-level manager for the Saloon scene.
    /// Tracks ambient state: time of day, NPC bartender, ambient music, etc.
    /// Also fires system chat messages when players arrive or leave.
    ///
    /// Attach to a singleton GameObject in the Saloon scene.
    /// Requires NetworkIdentity if you want server-authoritative state.
    /// </summary>
    public class SaloonManager : NetworkBehaviour
    {
        public static SaloonManager Instance { get; private set; }

        // ──────────────────────────────────────────────
        // Inspector fields
        // ──────────────────────────────────────────────

        [Header("Atmosphere")]
        [SerializeField] private AudioSource ambientMusic;
        [SerializeField] private AudioClip[] ambientTracks;
        [SerializeField] private Light       sunLight;

        [Header("Spawn Points")]
        [Tooltip("List of transforms where newly connected players will be placed.")]
        [SerializeField] private List<Transform> spawnPoints = new();

        [SyncVar(hook = nameof(OnTimeOfDayChanged))]
        private float _timeOfDay = 0.5f; // 0 = midnight, 0.5 = noon, 1 = midnight again

        // ──────────────────────────────────────────────
        // Unity / Mirror lifecycle
        // ──────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            InvokeRepeating(nameof(TickDayCycle), 0f, 1f);
            PlayNextTrack();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ChatManager.Instance?.SystemMessage("Welcome to the Saloon, partner. Mind yer manners.");
        }

        // ──────────────────────────────────────────────
        // Day cycle  (server-authoritative)
        // ──────────────────────────────────────────────

        private const float DayDurationSeconds = 1200f; // 20 real minutes = 1 in-game day

        [Server]
        private void TickDayCycle()
        {
            _timeOfDay = (_timeOfDay + 1f / DayDurationSeconds) % 1f;
        }

        private void OnTimeOfDayChanged(float _, float t)
        {
            if (sunLight == null) return;

            // Simple sun angle: noon at t=0.5, midnight at 0/1.
            sunLight.transform.rotation = Quaternion.Euler((t * 360f) - 90f, 170f, 0f);
            sunLight.intensity = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI));
        }

        // ──────────────────────────────────────────────
        // Music
        // ──────────────────────────────────────────────

        private int _trackIndex;

        private void PlayNextTrack()
        {
            if (ambientMusic == null || ambientTracks == null || ambientTracks.Length == 0) return;

            ambientMusic.clip = ambientTracks[_trackIndex % ambientTracks.Length];
            ambientMusic.Play();
            _trackIndex++;
            Invoke(nameof(PlayNextTrack), ambientMusic.clip.length + 2f);
        }

        // ──────────────────────────────────────────────
        // Spawn helpers
        // ──────────────────────────────────────────────

        /// <summary>
        /// Returns the next available spawn transform in round-robin order.
        /// Override NetworkManager.GetStartPosition() to use this.
        /// </summary>
        public Transform GetSpawnPoint(int playerIndex)
        {
            if (spawnPoints == null || spawnPoints.Count == 0)
                return transform;  // fallback to manager position

            return spawnPoints[playerIndex % spawnPoints.Count];
        }

        // ──────────────────────────────────────────────
        // Player arrival / departure  (server only)
        // ──────────────────────────────────────────────

        [Server]
        public void AnnounceArrival(string displayName)
        {
            RpcSystemMessage($"{displayName} has saddled up to the saloon.");
        }

        [Server]
        public void AnnounceDeparture(string displayName)
        {
            RpcSystemMessage($"{displayName} has rode off into the sunset.");
        }

        [ClientRpc]
        private void RpcSystemMessage(string text)
        {
            ChatManager.Instance?.SystemMessage(text);
        }
    }
}
