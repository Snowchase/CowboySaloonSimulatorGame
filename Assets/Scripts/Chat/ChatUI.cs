using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CowboySaloon.Chat
{
    /// <summary>
    /// Drives the in-game chat panel.
    ///
    /// Hierarchy expected under the HUD Canvas:
    ///   ChatPanel (this script)
    ///   ├─ ScrollView
    ///   │   └─ Viewport / Content  ← messageContainer
    ///   ├─ InputField (TMP)         ← chatInput
    ///   └─ SendButton               ← sendButton
    ///
    /// A MessageRow prefab (TMP_Text) is instantiated per message.
    /// </summary>
    public class ChatUI : MonoBehaviour
    {
        // ──────────────────────────────────────────────
        // Inspector references
        // ──────────────────────────────────────────────

        [Header("References")]
        [SerializeField] private TMP_InputField chatInput;
        [SerializeField] private ScrollRect     scrollView;
        [SerializeField] private RectTransform  messageContainer;
        [SerializeField] private Button         sendButton;

        [Header("Prefabs")]
        [SerializeField] private TMP_Text       messageRowPrefab;

        [Header("Settings")]
        [Tooltip("Seconds of inactivity before the panel fades out.")]
        [SerializeField] private float          idleFadeDelay   = 6f;
        [SerializeField] private float          fadeOutDuration = 1f;
        [SerializeField] private CanvasGroup    canvasGroup;

        // ──────────────────────────────────────────────
        // State
        // ──────────────────────────────────────────────

        private bool  _inputActive = false;
        private float _lastActivityTime;

        // ──────────────────────────────────────────────
        // Unity lifecycle
        // ──────────────────────────────────────────────

        private void OnEnable()
        {
            ChatManager.Instance.OnMessageReceived += HandleNewMessage;
        }

        private void OnDisable()
        {
            if (ChatManager.Instance != null)
                ChatManager.Instance.OnMessageReceived -= HandleNewMessage;
        }

        private void Start()
        {
            sendButton.onClick.AddListener(TrySend);
            chatInput.onSubmit.AddListener(_ => TrySend());
            chatInput.onSelect.AddListener(_ => SetInputActive(true));
            chatInput.onDeselect.AddListener(_ => SetInputActive(false));

            // Replay history for players who join mid-session.
            foreach (var msg in ChatManager.Instance.History)
                SpawnMessageRow(msg);

            _lastActivityTime = Time.time;
        }

        private void Update()
        {
            HandleFade();
        }

        // ──────────────────────────────────────────────
        // Public API (called by CowboyController)
        // ──────────────────────────────────────────────

        /// <summary>Bring up the input field and unlock the cursor.</summary>
        public void FocusInput()
        {
            chatInput.ActivateInputField();
            Cursor.lockState = CursorLockMode.None;
            SetInputActive(true);
        }

        // ──────────────────────────────────────────────
        // Private helpers
        // ──────────────────────────────────────────────

        private void TrySend()
        {
            string text = chatInput.text;
            if (!string.IsNullOrWhiteSpace(text))
            {
                ChatManager.Instance.SendMessage(text);
                chatInput.text = string.Empty;
                _lastActivityTime = Time.time;
            }

            // Restore focus for quick follow-up messages.
            chatInput.ActivateInputField();
        }

        private void HandleNewMessage(ChatMessage msg)
        {
            SpawnMessageRow(msg);
            _lastActivityTime = Time.time;

            // Make panel opaque whenever a new message arrives.
            if (canvasGroup != null)
                canvasGroup.alpha = 1f;

            // Scroll to bottom after layout rebuild.
            StartCoroutine(ScrollToBottom());
        }

        private void SpawnMessageRow(ChatMessage msg)
        {
            TMP_Text row = Instantiate(messageRowPrefab, messageContainer);
            row.text = msg.Formatted;

            // Different tint for system messages.
            if (msg.Sender == "★ Saloon")
                row.color = new Color(1f, 0.85f, 0.3f);   // warm yellow
        }

        private IEnumerator ScrollToBottom()
        {
            // Wait one frame for the layout group to recalculate.
            yield return null;
            scrollView.verticalNormalizedPosition = 0f;
        }

        private void SetInputActive(bool active)
        {
            _inputActive = active;
            _lastActivityTime = Time.time;
        }

        private void HandleFade()
        {
            if (canvasGroup == null || _inputActive) return;

            float idle = Time.time - _lastActivityTime;
            if (idle > idleFadeDelay)
            {
                float t = Mathf.Clamp01((idle - idleFadeDelay) / fadeOutDuration);
                canvasGroup.alpha = Mathf.Lerp(1f, 0.15f, t);   // fade to 15%, never fully hidden
            }
            else
            {
                canvasGroup.alpha = 1f;
            }
        }
    }
}
