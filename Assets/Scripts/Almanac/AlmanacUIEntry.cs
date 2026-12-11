using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CosmicMeows.Almanac
{
    /// <summary>
    /// UI component for displaying a single almanac entry.
    /// Supports both locked and unlocked states.
    /// </summary>
    public class AlmanacUIEntry : MonoBehaviour
    {
        #region Serialized Fields
        [Header("UI References")]
        [Tooltip("Image component for displaying the entry icon")]
        [SerializeField] private Image iconImage;

        [Tooltip("Text component for displaying the entry name")]
        [SerializeField] private TextMeshProUGUI nameText;

        [Tooltip("Text component for displaying the entry description")]
        [SerializeField] private TextMeshProUGUI descriptionText;

        [Header("Locked State Settings")]
        [Tooltip("Placeholder sprite for locked entries (silhouette)")]
        [SerializeField] private Sprite lockedIconPlaceholder;

        [Tooltip("Color tint for locked entry icons")]
        [SerializeField] private Color lockedIconColor = Color.black; // Silhouette

        [Tooltip("Color for unlocked entry icons")]
        [SerializeField] private Color unlockedIconColor = Color.white;

        [Header("Optional Visual Elements")]
        [Tooltip("Optional lock icon overlay (disabled when unlocked)")]
        [SerializeField] private GameObject lockIconOverlay;
        #endregion

        #region Constants
        private const string LOCKED_NAME = "???";
        private const string LOCKED_DESCRIPTION = "Defeat this enemy to unlock";
        #endregion

        #region Private Fields
        private AlmanacEntryData currentEntry;
        private bool isUnlocked;
        #endregion

        #region Public Methods
        /// <summary>
        /// Sets up the UI entry with the given data and unlock state
        /// </summary>
        /// <param name="entry">The almanac entry data to display</param>
        /// <param name="unlocked">Whether this entry is unlocked</param>
        public void Setup(AlmanacEntryData entry, bool unlocked)
        {
            currentEntry = entry;
            isUnlocked = unlocked;

            UpdateDisplay();
        }

        /// <summary>
        /// Updates the unlock state and refreshes the display
        /// </summary>
        /// <param name="unlocked">New unlock state</param>
        public void SetUnlocked(bool unlocked)
        {
            if (isUnlocked != unlocked)
            {
                isUnlocked = unlocked;
                UpdateDisplay();
            }
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Updates all UI elements based on current state
        /// </summary>
        private void UpdateDisplay()
        {
            if (currentEntry == null)
            {
                Debug.LogWarning("AlmanacUIEntry: Attempted to update display with null entry data");
                return;
            }

            if (isUnlocked)
            {
                DisplayUnlockedState();
            }
            else
            {
                DisplayLockedState();
            }
        }

        /// <summary>
        /// Displays the entry in unlocked state
        /// </summary>
        private void DisplayUnlockedState()
        {
            // Set name
            if (nameText != null)
            {
                nameText.text = currentEntry.EntryName;
            }

            // Set description
            if (descriptionText != null)
            {
                descriptionText.text = currentEntry.Description;
            }

            // Set icon
            if (iconImage != null)
            {
                if (currentEntry.Icon != null)
                {
                    iconImage.sprite = currentEntry.Icon;
                    // FORCE UNIFORM SIZE: Disable aspect ratio preservation so it fills the square
                    iconImage.preserveAspect = false; 
                    
                    // FORCE FIX: Ensure the RectTransform fills the parent container exactly
                    // This prevents weird resizing if the user manually changed anchors
                    RectTransform rt = iconImage.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
                
                // Force White (Original Sprite Color) - ignoring inspector overrides
                iconImage.color = Color.white;
            }

            // Hide lock overlay
            if (lockIconOverlay != null)
            {
                lockIconOverlay.SetActive(false);
            }
        }

        /// <summary>
        /// Displays the entry in locked state
        /// </summary>
        private void DisplayLockedState()
        {
            // Set locked name
            if (nameText != null)
            {
                nameText.text = LOCKED_NAME;
            }

            // Set locked description
            if (descriptionText != null)
            {
                descriptionText.text = LOCKED_DESCRIPTION;
            }

            // Set locked icon (placeholder or silhouette)
            if (iconImage != null)
            {
                if (lockedIconPlaceholder != null)
                {
                    iconImage.sprite = lockedIconPlaceholder;
                }
                else if (currentEntry.Icon != null)
                {
                    // Use the actual icon but darkened
                    iconImage.sprite = currentEntry.Icon;
                }
                iconImage.color = lockedIconColor;
            }

            // Show lock overlay
            if (lockIconOverlay != null)
            {
                lockIconOverlay.SetActive(true);
            }
        }
        #endregion

        #region Validation
        private void OnValidate()
        {
            // Verify required references
            if (iconImage == null)
            {
                Debug.LogWarning($"AlmanacUIEntry on '{gameObject.name}' is missing Icon Image reference", this);
            }

            if (nameText == null)
            {
                Debug.LogWarning($"AlmanacUIEntry on '{gameObject.name}' is missing Name Text reference", this);
            }

            if (descriptionText == null)
            {
                Debug.LogWarning($"AlmanacUIEntry on '{gameObject.name}' is missing Description Text reference", this);
            }
        }
        #endregion
    }
}
