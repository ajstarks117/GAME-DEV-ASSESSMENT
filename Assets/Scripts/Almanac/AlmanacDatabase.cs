using System.Collections.Generic;
using UnityEngine;

namespace CosmicMeows.Almanac
{
    /// <summary>
    /// Scriptable Object singleton that holds all almanac entries.
    /// Place this asset in a Resources folder to enable automatic loading.
    /// </summary>
    [CreateAssetMenu(fileName = "AlmanacDatabase", menuName = "CosmicMeows/Almanac Database", order = 0)]
    public class AlmanacDatabase : ScriptableObject
    {
        #region Constants
        private const string RESOURCE_PATH = "AlmanacDatabase";
        #endregion

        #region Singleton
        private static AlmanacDatabase instance;

        /// <summary>
        /// Singleton instance of the AlmanacDatabase.
        /// Automatically loads from Resources folder.
        /// </summary>
        public static AlmanacDatabase Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = Resources.Load<AlmanacDatabase>(RESOURCE_PATH);

                    if (instance == null)
                    {
                        Debug.LogError($"AlmanacDatabase not found in Resources folder! " +
                                     $"Please create one at Assets/Resources/{RESOURCE_PATH}.asset");
                    }
                    else
                    {
                        Debug.Log($"AlmanacDatabase loaded successfully with {instance.entries.Count} entries");
                    }
                }
                return instance;
            }
        }
        #endregion

        #region Fields
        [Header("Almanac Entries")]
        [Tooltip("List of all almanac entries in the game")]
        [SerializeField] private List<AlmanacEntryData> entries = new List<AlmanacEntryData>();
        #endregion

        #region Properties
        /// <summary>
        /// Read-only list of all almanac entries
        /// </summary>
        public IReadOnlyList<AlmanacEntryData> Entries => entries;
        #endregion

        #region Public Methods
        /// <summary>
        /// Gets an almanac entry by its ID
        /// </summary>
        /// <param name="id">Unique identifier of the entry</param>
        /// <returns>The almanac entry if found, null otherwise</returns>
        public AlmanacEntryData GetEntryById(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            return entries.Find(entry => entry.Id == id);
        }

        /// <summary>
        /// Checks if an entry exists in the database
        /// </summary>
        /// <param name="id">Unique identifier of the entry</param>
        /// <returns>True if the entry exists, false otherwise</returns>
        public bool HasEntry(string id)
        {
            return GetEntryById(id) != null;
        }

        /// <summary>
        /// Gets all entries of a specific category (if you add categories later)
        /// </summary>
        /// <returns>List of all entries</returns>
        public List<AlmanacEntryData> GetAllEntries()
        {
            return new List<AlmanacEntryData>(entries);
        }

        /// <summary>
        /// Gets the total number of entries in the database
        /// </summary>
        /// <returns>Total entry count</returns>
        public int GetTotalEntryCount()
        {
            return entries.Count;
        }
        #endregion

        #region Validation
        private void OnValidate()
        {
            // Check for duplicate IDs
            HashSet<string> uniqueIds = new HashSet<string>();
            List<string> duplicates = new List<string>();

            foreach (var entry in entries)
            {
                if (entry == null)
                {
                    Debug.LogWarning("AlmanacDatabase contains a null entry reference!", this);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.Id))
                {
                    Debug.LogWarning($"Entry '{entry.name}' has an empty ID!", this);
                    continue;
                }

                if (!uniqueIds.Add(entry.Id))
                {
                    duplicates.Add(entry.Id);
                }
            }

            if (duplicates.Count > 0)
            {
                Debug.LogError($"AlmanacDatabase has duplicate IDs: {string.Join(", ", duplicates)}", this);
            }
        }
        #endregion

        #region Editor Methods
#if UNITY_EDITOR
        /// <summary>
        /// Adds an entry to the database (Editor only)
        /// </summary>
        public void AddEntry(AlmanacEntryData entry)
        {
            if (entry != null && !entries.Contains(entry))
            {
                entries.Add(entry);
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }

        /// <summary>
        /// Removes an entry from the database (Editor only)
        /// </summary>
        public void RemoveEntry(AlmanacEntryData entry)
        {
            if (entries.Remove(entry))
            {
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }

        /// <summary>
        /// Clears all entries (Editor only)
        /// </summary>
        [ContextMenu("Debug: Clear All Entries")]
        public void ClearAllEntries()
        {
            entries.Clear();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
        #endregion
    }
}
