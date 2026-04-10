# Cowboy Saloon Simulator — Multiplayer Foundation

A Unity-based Steam multiplayer game where cowboys hang out, chat, and cause
trouble in a procedurally-populated Wild West saloon.

---

## Architecture Overview

```
Assets/Scripts/
├── Core/
│   └── GameManager.cs          Persistent singleton; global state enum
├── Networking/
│   ├── SaloonNetworkManager.cs Mirror NetworkManager; host/join/leave helpers
│   └── SaloonNetworkPlayer.cs  Per-connection identity; SyncVars, Commands, RPCs
├── Player/
│   ├── CowboyController.cs     Third-person movement, mouselook, interact + chat hotkeys
│   └── PlayerNameplate.cs      Billboard name tag above each cowboy
├── Chat/
│   ├── ChatManager.cs          Singleton chat log + OnMessageReceived event
│   └── ChatUI.cs               Scroll view, input field, idle fade
├── Saloon/
│   ├── InteractableBase.cs     Abstract base for all interactable objects
│   ├── BarSeat.cs              Sit-down seat with networked occupancy SyncVar
│   └── SaloonManager.cs        Scene-level manager: day cycle, music, spawn points,
│                               arrival/departure announcements
├── Steam/
│   └── SteamLobbyManager.cs   Create / browse / join Steam lobbies (Steamworks.NET)
│                               Stubs compile when STEAMWORKS_NET symbol is absent
└── UI/
    ├── MainMenuUI.cs           Host panel, lobby browser panel, connecting spinner
    ├── LobbyRowUI.cs           Single row in the lobby list
    └── HUDManager.cs           Interaction prompt, player count, pause menu, chat focus
```

---

## Required Unity Packages

| Package | Where to get |
|---|---|
| **Mirror** | [Mirror on OpenUPM](https://mirror-networking.gitbook.io/docs/general/getting-started) or Asset Store |
| **FizzySteamworks** (Mirror transport) | https://github.com/Chykary/FizzySteamworks |
| **Steamworks.NET** | https://steamworks.github.io/ |
| **TextMeshPro** | Built-in via Unity Package Manager |
| **Cinemachine** (optional, for camera) | Unity Package Manager |

Define the scripting symbol `STEAMWORKS_NET` in **Player Settings → Scripting Define Symbols**
once Steamworks.NET is imported. Without it, all Steam calls compile to no-ops so you can
test locally without a Steam session.

---

## Scenes Required

### `MainMenu`
Persistent objects (DontDestroyOnLoad):
- **Managers** GameObject
  - `GameManager`
  - `ChatManager`
  - `SaloonNetworkManager`  ← set `playerPrefab` to the Cowboy prefab
  - `SteamLobbyManager`

UI Canvas:
- `MainMenuUI` (panels: main, lobbyName, lobbyList, connecting)

### `Saloon`
- **SaloonManager** GameObject with `NetworkIdentity`
- Spawn point Transforms (assign to SaloonManager.spawnPoints list)
- Bar stools — GameObject with `BarSeat`, `NetworkIdentity`, `Collider`
- **HUD Canvas** (set to Screen Space - Overlay)
  - `HUDManager`
  - `ChatUI` with scroll view + input field

---

## Cowboy Prefab Setup

```
Cowboy (root)
├─ NetworkIdentity       (required by Mirror)
├─ NetworkTransformReliable  (syncs position/rotation)
├─ SaloonNetworkPlayer
├─ CowboyController
│   └─ [CharacterController, Animator]
├─ CameraArm             (child, disabled by default — enabled for local player)
│   └─ Main Camera
├─ PlayerNameplate       (child, positioned above head)
│   └─ TMP_Text (world-space)
└─ Model
    └─ Hat Renderer      (assign to CowboyController.hatRenderer)
```

---

## Multiplayer Data Flow

```
Local player types a message
    │
    ▼
ChatUI.TrySend()
    │
    ▼
ChatManager.SendMessage(text)
    │
    ▼
SaloonNetworkPlayer.CmdSendChatMessage(text)   ← runs on SERVER
    │
    ▼
SaloonNetworkPlayer.RpcReceiveChatMessage(sender, text)  ← runs on ALL CLIENTS
    │
    ▼
ChatManager.ReceiveMessage(sender, text)
    │
    ▼
OnMessageReceived event → ChatUI.HandleNewMessage() → spawn row in scroll view
```

---

## Hotkeys (in-game)

| Key | Action |
|---|---|
| WASD | Move |
| Left Shift | Run |
| Mouse | Look |
| E | Interact (sit down, stand up, etc.) |
| T / Enter | Focus chat input |
| Escape | Toggle pause menu |

---

## Roadmap / Next Steps

- [ ] **Duel system** — challenge another player outside; draw timing mini-game
- [ ] **Poker table** — seated card game for up to 5 players (Mirror-synced game state)
- [ ] **Bartender NPC** — order drinks; simple emote animations
- [ ] **Steamworks Rich Presence** — show saloon name in Steam friend list
- [ ] **Voice chat** — integrate Vivox or Dissonance for proximity voice
- [ ] **Cosmetics screen** — hat colour picker, bandana, boots before spawning
- [ ] **Anti-cheat** — server-side position validation, rate-limit chat commands
