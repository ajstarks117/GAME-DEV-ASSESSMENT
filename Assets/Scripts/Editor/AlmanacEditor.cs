#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CosmicMeows.Almanac.Editor
{
    /// <summary>
    /// Unity Editor automation script for managing the Almanac system.
    /// Provides menu tools for refreshing and validating the AlmanacDatabase.
    /// </summary>
    public static class AlmanacEditor
    {
        #region Constants
        private const string MENU_ROOT = "Tools/Almanac/";
        private const string REFRESH_MENU = MENU_ROOT + "Refresh Database";
        private const string VALIDATE_MENU = MENU_ROOT + "Validate Database";
        private const string DATABASE_RESOURCE_PATH = "AlmanacDatabase";
        #endregion

        #region Menu Items
        /// <summary>
        /// Refreshes the AlmanacDatabase by automatically finding and adding all AlmanacEntryData assets.
        /// </summary>
        [MenuItem(REFRESH_MENU, priority = 1)]
        public static void RefreshDatabase()
        {
            Debug.Log("=== Almanac: Refreshing Database ===");

            // Load the database from Resources
            AlmanacDatabase database = Resources.Load<AlmanacDatabase>(DATABASE_RESOURCE_PATH);

            if (database == null)
            {
                Debug.LogError($"AlmanacDatabase not found in Resources folder! " +
                             $"Please create one at Assets/Resources/{DATABASE_RESOURCE_PATH}.asset");
                return;
            }

            // Find all AlmanacEntryData assets in the project
            string[] guids = AssetDatabase.FindAssets("t:AlmanacEntryData");
            
            if (guids.Length == 0)
            {
                Debug.LogWarning("No AlmanacEntryData assets found in the project.");
                return;
            }

            // Load all found entries
            List<AlmanacEntryData> allEntries = new List<AlmanacEntryData>();
            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                AlmanacEntryData entry = AssetDatabase.LoadAssetAtPath<AlmanacEntryData>(assetPath);

                if (entry != null)
                {
                    allEntries.Add(entry);
                }
                else
                {
                    Debug.LogWarning($"Failed to load AlmanacEntryData at path: {assetPath}");
                }
            }

            // Remove duplicates based on ID
            Dictionary<string, AlmanacEntryData> uniqueEntries = new Dictionary<string, AlmanacEntryData>();
            int duplicateCount = 0;

            foreach (var entry in allEntries)
            {
                if (string.IsNullOrWhiteSpace(entry.Id))
                {
                    Debug.LogWarning($"Entry '{entry.name}' has an empty ID and will be skipped.", entry);
                    continue;
                }

                if (!uniqueEntries.ContainsKey(entry.Id))
                {
                    uniqueEntries[entry.Id] = entry;
                }
                else
                {
                    duplicateCount++;
                    Debug.LogWarning($"Duplicate ID '{entry.Id}' found in entry '{entry.name}'. " +
                                   $"Keeping first occurrence, skipping duplicate.", entry);
                }
            }

            // Sort alphabetically by entry name
            List<AlmanacEntryData> sortedEntries = uniqueEntries.Values
                .OrderBy(entry => entry.EntryName)
                .ToList();

            // Use reflection to set the private entries field
            var entriesField = typeof(AlmanacDatabase).GetField("entries", 
                System.Reflection.BindingFlags.NonPublic | 
                System.Reflection.BindingFlags.Instance);

            if (entriesField != null)
            {
                entriesField.SetValue(database, sortedEntries);
            }
            else
            {
                Debug.LogError("Failed to access 'entries' field in AlmanacDatabase via reflection.");
                return;
            }

            // Mark database as dirty for saving
            EditorUtility.SetDirty(database);

            // Save all assets
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Log results
            Debug.Log($"<color=green>✓ AlmanacDatabase refreshed successfully!</color>");
            Debug.Log($"  - Total entries found: {allEntries.Count}");
            Debug.Log($"  - Duplicates removed: {duplicateCount}");
            Debug.Log($"  - Final entries in database: {sortedEntries.Count}");
            Debug.Log($"  - Sorted alphabetically by name");
        }

        /// <summary>
        /// Validates the AlmanacDatabase for common issues like duplicate or empty IDs.
        /// </summary>
        [MenuItem(VALIDATE_MENU, priority = 2)]
        public static void ValidateDatabase()
        {
            Debug.Log("=== Almanac: Validating Database ===");

            // Load the database from Resources
            AlmanacDatabase database = Resources.Load<AlmanacDatabase>(DATABASE_RESOURCE_PATH);

            if (database == null)
            {
                Debug.LogError($"AlmanacDatabase not found in Resources folder! " +
                             $"Please create one at Assets/Resources/{DATABASE_RESOURCE_PATH}.asset");
                return;
            }

            var entries = database.Entries;

            if (entries == null || entries.Count == 0)
            {
                Debug.LogWarning("AlmanacDatabase is empty. Use 'Refresh Database' to populate it.");
                return;
            }

            int errorCount = 0;
            int warningCount = 0;

            // Track IDs for duplicate detection
            Dictionary<string, List<AlmanacEntryData>> idMap = new Dictionary<string, List<AlmanacEntryData>>();

            foreach (var entry in entries)
            {
                if (entry == null)
                {
                    Debug.LogWarning("Database contains a null entry reference.");
                    warningCount++;
                    continue;
                }

                // Check for empty IDs
                if (string.IsNullOrWhiteSpace(entry.Id))
                {
                    Debug.LogError($"Entry '{entry.name}' has an empty or null ID!", entry);
                    errorCount++;
                    continue;
                }

                // Check for empty names
                if (string.IsNullOrWhiteSpace(entry.EntryName))
                {
                    Debug.LogWarning($"Entry '{entry.name}' (ID: {entry.Id}) has an empty name.", entry);
                    warningCount++;
                }

                // Check for missing icons
                if (entry.Icon == null)
                {
                    Debug.LogWarning($"Entry '{entry.name}' (ID: {entry.Id}) is missing an icon.", entry);
                    warningCount++;
                }

                // Check for empty descriptions
                if (string.IsNullOrWhiteSpace(entry.Description))
                {
                    Debug.LogWarning($"Entry '{entry.name}' (ID: {entry.Id}) has an empty description.", entry);
                    warningCount++;
                }

                // Track for duplicate ID detection
                if (!idMap.ContainsKey(entry.Id))
                {
                    idMap[entry.Id] = new List<AlmanacEntryData>();
                }
                idMap[entry.Id].Add(entry);
            }

            // Check for duplicate IDs
            foreach (var kvp in idMap)
            {
                if (kvp.Value.Count > 1)
                {
                    Debug.LogError($"Duplicate ID '{kvp.Key}' found in {kvp.Value.Count} entries:");
                    foreach (var entry in kvp.Value)
                    {
                        Debug.LogError($"  - {entry.name}", entry);
                    }
                    errorCount++;
                }
            }

            // Summary
            Debug.Log("=== Validation Complete ===");
            Debug.Log($"Total entries: {entries.Count}");
            
            if (errorCount == 0 && warningCount == 0)
            {
                Debug.Log("<color=green>✓ All entries are valid! No errors or warnings found.</color>");
            }
            else
            {
                if (errorCount > 0)
                {
                    Debug.LogError($"<color=red>✗ Found {errorCount} error(s)</color>");
                }
                if (warningCount > 0)
                {
                    Debug.LogWarning($"<color=yellow>⚠ Found {warningCount} warning(s)</color>");
                }
            }
        }
        #endregion

        #region Additional Utilities
        /// <summary>
        /// Opens the AlmanacDatabase asset in the Inspector.
        /// </summary>
        [MenuItem(MENU_ROOT + "Open Database", priority = 20)]
        public static void OpenDatabase()
        {
            AlmanacDatabase database = Resources.Load<AlmanacDatabase>(DATABASE_RESOURCE_PATH);

            if (database == null)
            {
                Debug.LogError($"AlmanacDatabase not found in Resources folder!");
                return;
            }

            Selection.activeObject = database;
            EditorGUIUtility.PingObject(database);
        }

        /// <summary>
        /// Creates a new AlmanacEntryData asset in the selected folder.
        /// </summary>
        [MenuItem(MENU_ROOT + "Create New Entry", priority = 21)]
        public static void CreateNewEntry()
        {
            // Get selected folder path
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (string.IsNullOrEmpty(path))
            {
                path = "Assets";
            }
            else if (!System.IO.Directory.Exists(path))
            {
                path = System.IO.Path.GetDirectoryName(path);
            }

            // Create new entry
            AlmanacEntryData newEntry = ScriptableObject.CreateInstance<AlmanacEntryData>();
            
            // Generate unique asset path
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{path}/New Almanac Entry.asset");
            
            // Create asset
            AssetDatabase.CreateAsset(newEntry, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Select new asset
            Selection.activeObject = newEntry;
            EditorGUIUtility.PingObject(newEntry);

            Debug.Log($"Created new AlmanacEntryData at: {assetPath}");
        }

        /// <summary>
        /// Prints statistics about the current Almanac system.
        /// </summary>
        [MenuItem(MENU_ROOT + "Print Statistics", priority = 40)]
        public static void PrintStatistics()
        {
            Debug.Log("=== Almanac Statistics ===");

            // Find all AlmanacEntryData assets
            string[] guids = AssetDatabase.FindAssets("t:AlmanacEntryData");
            Debug.Log($"Total AlmanacEntryData assets in project: {guids.Length}");

            // Check database
            AlmanacDatabase database = Resources.Load<AlmanacDatabase>(DATABASE_RESOURCE_PATH);
            if (database != null)
            {
                Debug.Log($"Entries in AlmanacDatabase: {database.Entries.Count}");
                
                if (guids.Length != database.Entries.Count)
                {
                    Debug.LogWarning($"Mismatch detected! {guids.Length} assets found but {database.Entries.Count} in database. " +
                                   "Consider running 'Refresh Database'.");
                }
            }
            else
            {
                Debug.LogError("AlmanacDatabase not found in Resources folder!");
            }

            // Runtime statistics (only in play mode)
            if (Application.isPlaying && AlmanacManager.Instance != null)
            {
                int unlockedCount = AlmanacManager.Instance.GetUnlockedCount();
                Debug.Log($"Currently unlocked entries: {unlockedCount}");
            }
        }
        #endregion
    }
}
#endif
