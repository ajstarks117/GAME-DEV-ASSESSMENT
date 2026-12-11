using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CosmicMeows.Almanac
{
    /// <summary>
    /// Singleton manager for Almanac system.
    /// Handles unlocking, persistence, and UI control.
    /// </summary>
    public class AlmanacManager : MonoBehaviour
    {
        #region Singleton

        private static AlmanacManager instance;

        public static AlmanacManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<AlmanacManager>();

                    if (instance == null)
                    {
                        GameObject obj = new GameObject("AlmanacManager");
                        instance = obj.AddComponent<AlmanacManager>();
                        Debug.Log("AlmanacManager: Created new instance");
                    }
                }

                return instance;
            }
        }

        #endregion

        #region Constants

        private const string SAVE_KEY = "AlmanacUnlockedEntries";
        private const char SEPARATOR = '|';

        #endregion

        #region Inspector References

        [Header("UI Reference (Phone UI Root)")]
        [SerializeField] private GameObject almanacUI;

        #endregion

        #region Private State

        private readonly HashSet<string> unlockedEntries = new HashSet<string>();

        private bool isOpen;

        #endregion

        #region Events

        public event Action<string> OnEntryUnlocked;

        public event Action OnDataLoaded;

        public event Action OnUIOpened;

        public event Action OnUIClosed;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this); // Destroy component only, not the parent Canvases prefab
                return;
            }

            instance = this;

            transform.SetParent(null); // must be root before DontDestroyOnLoad
            DontDestroyOnLoad(gameObject);

            LoadUnlockedEntries();

            AutoFindUI();
        }

        private void OnApplicationQuit()
        {
            SaveUnlockedEntries();
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause)
                SaveUnlockedEntries();
        }

        #endregion

        #region Unlock System

        public bool UnlockEntry(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            if (AlmanacDatabase.Instance != null &&
                !AlmanacDatabase.Instance.HasEntry(id))
            {
                Debug.LogWarning($"AlmanacManager: Entry not in database: {id}");
                return false;
            }

            if (!unlockedEntries.Add(id))
                return false;

            SaveUnlockedEntries();

            OnEntryUnlocked?.Invoke(id);

            Debug.Log($"Almanac unlocked: {id}");

            return true;
        }

        public bool IsUnlocked(string id)
        {
            // FORCE UNLOCK ALL for tutorial/demo purposes as requested
            return true; 
            // return unlockedEntries.Contains(id);
        }

        public IReadOnlyCollection<string> GetUnlockedEntryIds()
        {
            return unlockedEntries.ToList().AsReadOnly();
        }

        public int GetUnlockedCount()
        {
            return unlockedEntries.Count;
        }

        public bool LockEntry(string id)
        {
            if (!unlockedEntries.Remove(id))
                return false;

            SaveUnlockedEntries();

            return true;
        }

        public void ClearAllEntries()
        {
            unlockedEntries.Clear();

            PlayerPrefs.DeleteKey(SAVE_KEY);

            PlayerPrefs.Save();
        }

        #endregion

        #region Save / Load

        public void SaveUnlockedEntries()
        {
            string data = string.Join(SEPARATOR.ToString(), unlockedEntries);

            PlayerPrefs.SetString(SAVE_KEY, data);

            PlayerPrefs.Save();
        }

        public void LoadUnlockedEntries()
        {
            unlockedEntries.Clear();

            if (!PlayerPrefs.HasKey(SAVE_KEY))
            {
                OnDataLoaded?.Invoke();
                return;
            }

            string data = PlayerPrefs.GetString(SAVE_KEY);

            if (!string.IsNullOrEmpty(data))
            {
                var split = data.Split(SEPARATOR);

                foreach (var id in split)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        unlockedEntries.Add(id);
                }
            }

            OnDataLoaded?.Invoke();
        }

        #endregion

        #region UI System

        private void AutoFindUI()
        {
            if (almanacUI != null)
                return;

            var ui = FindObjectOfType<AlmanacUI>(true);

            if (ui != null)
            {
                almanacUI = ui.gameObject;
            }
        }

        public void ToggleUI()
        {
            if (isOpen)
                CloseUI();
            else
                OpenUI();
        }

        public void OpenUI()
        {
            AutoFindUI();

            if (almanacUI == null)
            {
                Debug.LogWarning("AlmanacManager: UI not assigned");
                return;
            }

            if (isOpen)
                return;

            almanacUI.SetActive(true);

            isOpen = true;

            OnUIOpened?.Invoke();
        }

        public void CloseUI()
        {
            if (almanacUI == null)
                return;

            if (!isOpen)
                return;

            almanacUI.SetActive(false);

            isOpen = false;

            OnUIClosed?.Invoke();
        }

        public bool IsOpen => isOpen;

        #endregion

#if UNITY_EDITOR

        [ContextMenu("DEBUG Unlock All")]
        private void DebugUnlockAll()
        {
            var entries = AlmanacDatabase.Instance.GetAllEntries();

            foreach (var e in entries)
                UnlockEntry(e.Id);
        }

        [ContextMenu("DEBUG Clear")]
        private void DebugClear()
        {
            ClearAllEntries();
        }

#endif

    }
}
