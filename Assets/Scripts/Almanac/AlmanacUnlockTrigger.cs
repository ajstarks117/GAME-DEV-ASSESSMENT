using UnityEngine;

namespace CosmicMeows.Almanac
{
    /// <summary>
    /// Trigger-based unlocking system for almanac entries.
    /// Can unlock entries on Start or when entering a trigger zone.
    /// </summary>
    public class AlmanacUnlockTrigger : MonoBehaviour
    {
        #region Serialized Fields
        [Header("Entry Settings")]
        [Tooltip("ID of the almanac entry to unlock")]
        [SerializeField] private string entryID;

        [Header("Unlock Conditions")]
        [Tooltip("Unlock this entry automatically on Start")]
        [SerializeField] private bool unlockOnStart = false;

        [Tooltip("Unlock this entry when player enters the trigger")]
        [SerializeField] private bool unlockOnTriggerEnter = true;

        [Header("Trigger Settings")]
        [Tooltip("Tag required for object to trigger unlock (leave empty for any)")]
        [SerializeField] private string requiredTag = "Player";

        [Tooltip("Destroy this GameObject after unlocking")]
        [SerializeField] private bool destroyAfterUnlock = false;

        [Header("Optional Callbacks")]
        [Tooltip("Object to notify when entry is unlocked (must have method: OnAlmanacUnlock)")]
        [SerializeField] private GameObject notifyObject;
        #endregion

        #region Private Fields
        private bool hasUnlocked = false;
        #endregion

        #region Unity Lifecycle
        private void Start()
        {
            if (unlockOnStart)
            {
                TryUnlockEntry();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!unlockOnTriggerEnter || hasUnlocked)
            {
                return;
            }

            // Check if the collider has the required tag
            if (!string.IsNullOrWhiteSpace(requiredTag) && !other.CompareTag(requiredTag))
            {
                return;
            }

            TryUnlockEntry();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!unlockOnTriggerEnter || hasUnlocked)
            {
                return;
            }

            // Check if the collider has the required tag
            if (!string.IsNullOrWhiteSpace(requiredTag) && !other.CompareTag(requiredTag))
            {
                return;
            }

            TryUnlockEntry();
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Manually triggers the unlock (can be called from other scripts)
        /// </summary>
        public void TriggerUnlock()
        {
            TryUnlockEntry();
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Attempts to unlock the almanac entry
        /// </summary>
        private void TryUnlockEntry()
        {
            if (hasUnlocked)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(entryID))
            {
                Debug.LogWarning("AlmanacUnlockTrigger: Cannot unlock - entryID is empty!", this);
                return;
            }

            if (AlmanacManager.Instance == null)
            {
                Debug.LogWarning("AlmanacUnlockTrigger: AlmanacManager instance not found!", this);
                return;
            }

            // Attempt to unlock the entry
            bool unlocked = AlmanacManager.Instance.UnlockEntry(entryID);

            if (unlocked)
            {
                hasUnlocked = true;
                Debug.Log($"AlmanacUnlockTrigger: Successfully unlocked entry '{entryID}'", this);

                // Notify external object if specified
                if (notifyObject != null)
                {
                    notifyObject.SendMessage("OnAlmanacUnlock", entryID, SendMessageOptions.DontRequireReceiver);
                }

                // Destroy this GameObject if configured
                if (destroyAfterUnlock)
                {
                    Destroy(gameObject);
                }
            }
            else
            {
                // Entry was already unlocked or invalid
                hasUnlocked = true; // Mark as processed to prevent repeated attempts
            }
        }
        #endregion

        #region Validation
        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(entryID))
            {
                Debug.LogWarning("AlmanacUnlockTrigger: Entry ID is not set!", this);
            }

            if (!unlockOnStart && !unlockOnTriggerEnter)
            {
                Debug.LogWarning("AlmanacUnlockTrigger: Neither unlockOnStart nor unlockOnTriggerEnter is enabled. This trigger will never fire!", this);
            }

            // Ensure trigger collider exists if using trigger enter
            if (unlockOnTriggerEnter)
            {
                Collider col = GetComponent<Collider>();
                Collider2D col2D = GetComponent<Collider2D>();

                if (col == null && col2D == null)
                {
                    Debug.LogWarning("AlmanacUnlockTrigger: unlockOnTriggerEnter is enabled but no Collider/Collider2D found!", this);
                }
                else if (col != null && !col.isTrigger)
                {
                    Debug.LogWarning("AlmanacUnlockTrigger: Collider exists but isTrigger is not enabled!", this);
                }
                else if (col2D != null && !col2D.isTrigger)
                {
                    Debug.LogWarning("AlmanacUnlockTrigger: Collider2D exists but isTrigger is not enabled!", this);
                }
            }
        }
        #endregion
    }
}
