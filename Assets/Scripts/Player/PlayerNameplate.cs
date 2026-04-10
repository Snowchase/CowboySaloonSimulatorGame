using UnityEngine;
using TMPro;

namespace CowboySaloon.Player
{
    /// <summary>
    /// Floating name tag displayed above each cowboy's head.
    ///
    /// Place this on a child GameObject of the player prefab.
    /// The nameplate always faces the local camera (billboard effect).
    ///
    /// Requires:
    ///   - TextMeshPro - Text (UI) component  OR  TextMeshPro (world-space) component
    /// </summary>
    public class PlayerNameplate : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private float    verticalOffset = 2.2f;

        // Hide nameplate when player is closer than this distance (avoid overlap with own tag).
        [SerializeField] private float hideWithinDistance = 3f;

        private Transform _cameraTransform;
        private Transform _ownerTransform;

        private void Start()
        {
            _ownerTransform  = transform.parent;
            _cameraTransform = Camera.main?.transform;

            // Position above the player's root.
            transform.localPosition = new Vector3(0f, verticalOffset, 0f);
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null) return;

            // Billboard: face the camera.
            transform.rotation = Quaternion.LookRotation(
                transform.position - _cameraTransform.position);

            // Hide own nameplate when the camera is close enough.
            float dist = Vector3.Distance(transform.position, _cameraTransform.position);
            nameText.enabled = dist > hideWithinDistance;
        }

        /// <summary>Set the displayed cowboy name.</summary>
        public void SetName(string displayName)
        {
            if (nameText != null)
                nameText.text = displayName;
        }
    }
}
