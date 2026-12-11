using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI; 

namespace CosmicMeows.Almanac
{
    /// <summary>
    /// Notification popup that appears when a new almanac entry is unlocked.
    /// Displays the entry icon and name with automatic fade animation.
    /// </summary>
    public class AlmanacUnlockPopup : MonoBehaviour
    {
        #region Serialized Fields
        [Header("UI References")]
        [Tooltip("Icon image component")]
        [SerializeField] private Image iconImage;

        [Tooltip("Entry name text component")]
        [SerializeField] private TextMeshProUGUI nameText;

        [Tooltip("Optional title text (e.g., 'New Discovery!')")]
        [SerializeField] private TextMeshProUGUI titleText;

        [Header("Animation Settings")]
        [Tooltip("How long the popup stays visible (seconds)")]
        [SerializeField] private float displayDuration = 3f;

        [Tooltip("Fade in duration (seconds)")]
        [SerializeField] private float fadeInDuration = 0.5f;

        [Tooltip("Fade out duration (seconds)")]
        [SerializeField] private float fadeOutDuration = 0.5f;

        [Header("Audio Settings")]
        [Tooltip("Optional sound effect to play on unlock")]
        [SerializeField] private AudioClip unlockSound;

        [Tooltip("Optional AudioSource (uses default if not assigned)")]
        [SerializeField] private AudioSource audioSource;

        [Header("Optional Settings")]
        [Tooltip("Root Canvas Group for fade animation")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("Show placeholder icon if entry icon is null")]
        [SerializeField] private Sprite placeholderIcon;
        #endregion

        #region Private Fields
        private Coroutine currentPopupCoroutine;
        private Queue<string> pendingUnlocks = new Queue<string>();
        private bool isShowingPopup = false;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            // Ensure canvas group exists
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }

            // Start hidden
            canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            // Subscribe to unlock event
            if (AlmanacManager.Instance != null)
            {
                AlmanacManager.Instance.OnEntryUnlocked += OnEntryUnlocked;
            }
        }

        private void OnDisable()
        {
            // Unsubscribe from unlock event
            if (AlmanacManager.Instance != null)
            {
                AlmanacManager.Instance.OnEntryUnlocked -= OnEntryUnlocked;
            }
        }
        #endregion

        #region Event Handlers
        /// <summary>
        /// Called when an entry is unlocked
        /// </summary>
        private void OnEntryUnlocked(string entryID)
        {
            // Add to queue
            pendingUnlocks.Enqueue(entryID);

            // Start showing popups if not already showing
            if (!isShowingPopup)
            {
                ProcessNextPopup();
            }
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Manually shows a popup for a specific entry
        /// </summary>
        public void ShowPopup(string entryID)
        {
            if (string.IsNullOrWhiteSpace(entryID))
            {
                Debug.LogWarning("AlmanacUnlockPopup: Cannot show popup for empty entry ID");
                return;
            }

            // Add to queue
            pendingUnlocks.Enqueue(entryID);

            // Start processing if not already showing
            if (!isShowingPopup)
            {
                ProcessNextPopup();
            }
        }

        /// <summary>
        /// Immediately hides the current popup
        /// </summary>
        public void HidePopup()
        {
            if (currentPopupCoroutine != null)
            {
                StopCoroutine(currentPopupCoroutine);
                currentPopupCoroutine = null;
            }

            canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
            isShowingPopup = false;

            // Process next popup in queue if any
            if (pendingUnlocks.Count > 0)
            {
                ProcessNextPopup();
            }
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Processes the next popup in the queue
        /// </summary>
        private void ProcessNextPopup()
        {
            if (pendingUnlocks.Count == 0)
            {
                isShowingPopup = false;
                return;
            }

            string entryID = pendingUnlocks.Dequeue();
            isShowingPopup = true;

            // Get entry data
            if (AlmanacDatabase.Instance == null)
            {
                Debug.LogError("AlmanacUnlockPopup: AlmanacDatabase not found!");
                isShowingPopup = false;
                return;
            }

            AlmanacEntryData entry = AlmanacDatabase.Instance.GetEntryById(entryID);
            if (entry == null)
            {
                Debug.LogWarning($"AlmanacUnlockPopup: Entry '{entryID}' not found in database");
                isShowingPopup = false;
                ProcessNextPopup(); // Try next in queue
                return;
            }

            // Start popup animation
            if (currentPopupCoroutine != null)
            {
                StopCoroutine(currentPopupCoroutine);
            }
            currentPopupCoroutine = StartCoroutine(ShowPopupCoroutine(entry));
        }

        /// <summary>
        /// Coroutine to show and animate the popup
        /// </summary>
        private IEnumerator ShowPopupCoroutine(AlmanacEntryData entry)
        {
            // Update UI elements
            if (iconImage != null)
            {
                iconImage.sprite = entry.Icon != null ? entry.Icon : placeholderIcon;
            }

            if (nameText != null)
            {
                nameText.text = entry.EntryName;
            }

            if (titleText != null)
            {
                titleText.text = "New Discovery!";
            }

            // Play sound effect
            if (unlockSound != null)
            {
                if (audioSource != null)
                {
                    audioSource.PlayOneShot(unlockSound);
                }
                else
                {
                    AudioSource.PlayClipAtPoint(unlockSound, Camera.main.transform.position);
                }
            }

            // Activate GameObject
            gameObject.SetActive(true);

            // Fade in
            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.unscaledDeltaTime; // Use unscaled time for UI
                canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
                yield return null;
            }
            canvasGroup.alpha = 1f;

            // Display duration
            yield return new WaitForSecondsRealtime(displayDuration);

            // Fade out
            elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOutDuration);
                yield return null;
            }
            canvasGroup.alpha = 0f;

            // Deactivate
            gameObject.SetActive(false);
            isShowingPopup = false;

            // Process next popup in queue if any
            if (pendingUnlocks.Count > 0)
            {
                ProcessNextPopup();
            }
        }
        #endregion

        #region Validation
        private void OnValidate()
        {
            if (iconImage == null)
            {
                Debug.LogWarning("AlmanacUnlockPopup: Icon Image is not assigned!", this);
            }

            if (nameText == null)
            {
                Debug.LogWarning("AlmanacUnlockPopup: Name Text is not assigned!", this);
            }

            if (displayDuration <= 0f)
            {
                displayDuration = 3f;
            }

            if (fadeInDuration <= 0f)
            {
                fadeInDuration = 0.5f;
            }

            if (fadeOutDuration <= 0f)
            {
                fadeOutDuration = 0.5f;
            }
        }
        #endregion
    }
}
