using UnityEngine;

namespace CosmicMeows.Almanac
{
    /// <summary>
    /// ScriptableObject representing a single entry in the Almanac.
    /// Create instances via: Assets > Create > CosmicMeows > Almanac Entry
    /// </summary>
    [CreateAssetMenu(fileName = "New Almanac Entry", menuName = "CosmicMeows/Almanac Entry", order = 1)]
    public class AlmanacEntryData : ScriptableObject
    {
        [Header("Entry Identification")]
        [Tooltip("Unique identifier for this almanac entry")]
        public string id;

        [Header("Entry Details")]
        [Tooltip("Display name of the almanac entry")]
        [SerializeField] private string entryName;

        [Tooltip("Icon representing this entry")]
        [SerializeField] private Sprite icon;

        [Tooltip("Detailed description of the entry")]
        [TextArea(3, 10)]
        [SerializeField] private string description;

        #region Properties
        /// <summary>
        /// Unique identifier for this almanac entry
        /// </summary>
        public string Id => id;

        /// <summary>
        /// Display name of the almanac entry
        /// </summary>
        public string EntryName => entryName;

        /// <summary>
        /// Icon representing this entry
        /// </summary>
        public Sprite Icon => icon;

        /// <summary>
        /// Detailed description of the entry
        /// </summary>
        public string Description => description;
        #endregion

        #region Validation
        private void OnValidate()
        {
            // Ensure ID is not empty
            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogWarning($"Almanac Entry '{name}' has an empty ID. Please assign a unique identifier.", this);
            }
        }
        #endregion
    }
}
