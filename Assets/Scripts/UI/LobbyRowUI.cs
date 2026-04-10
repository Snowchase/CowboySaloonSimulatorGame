using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using CowboySaloon.Steam;

namespace CowboySaloon.UI
{
    /// <summary>
    /// A single row in the lobby browser list.
    /// Instantiated by MainMenuUI and populated with SteamLobbyInfo data.
    ///
    /// Hierarchy:
    ///   LobbyRow (this script)
    ///   ├─ NameLabel  (TMP_Text)
    ///   ├─ SizeLabel  (TMP_Text)
    ///   └─ JoinButton (Button)
    /// </summary>
    public class LobbyRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text sizeLabel;
        [SerializeField] private Button   joinButton;

        private SteamLobbyInfo         _info;
        private Action<SteamLobbyInfo> _onJoin;

        private void Awake()
        {
            joinButton.onClick.AddListener(() => _onJoin?.Invoke(_info));
        }

        /// <summary>Fill in the row with lobby data and a join callback.</summary>
        public void Populate(SteamLobbyInfo info, Action<SteamLobbyInfo> onJoin)
        {
            _info   = info;
            _onJoin = onJoin;

            nameLabel.text = info.Name;
            sizeLabel.text = $"{info.CurrentSize}/{info.MaxSize}";

            bool full = info.CurrentSize >= info.MaxSize;
            joinButton.interactable = !full;
            joinButton.GetComponentInChildren<TMP_Text>().text = full ? "Full" : "Join";
        }
    }
}
