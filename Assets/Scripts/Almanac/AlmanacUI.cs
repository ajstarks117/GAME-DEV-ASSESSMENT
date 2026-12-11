
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CosmicMeows.Almanac
{
    public class AlmanacUI : MonoBehaviour
    {
        #region Serialized References

        [Header("ROOT")]
        [SerializeField] private GameObject phoneRoot;

        [Header("Screens")]
        [SerializeField] private GameObject mainScreen;
        [SerializeField] private GameObject detailScreen;

        [Header("Main Screen")]
        [SerializeField] private Transform iconGrid;
        [SerializeField] private GameObject iconPrefab;

        [Header("Detail Screen")]
        [SerializeField] private Image detailIcon;
        [SerializeField] private TextMeshProUGUI detailName;
        [SerializeField] private TextMeshProUGUI detailDescription;

        [Header("Buttons")]
        [SerializeField] private Button openPhoneButton;
        [SerializeField] private Button closePhoneButton;
        [SerializeField] private Button closeDetailButton;
        [SerializeField] private Button eraseDataButton;   // ✅ NEW

        [Header("Settings")]
        [SerializeField] private bool pauseGameWhenOpen = true;
        [SerializeField] private bool showLockedEntries = false;

        #endregion

        #region Private State

        private readonly Dictionary<string, AlmanacEntryData> entryLookup =
            new Dictionary<string, AlmanacEntryData>();

        private bool initialized;
        private bool isOpen;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            BindButtons();

            // Ensure game starts unpaused
            Time.timeScale = 1f;

            if (phoneRoot != null)
                phoneRoot.SetActive(false);
        }

        private void OnEnable()
        {
            Initialize();

            if (AlmanacManager.Instance != null)
                AlmanacManager.Instance.OnEntryUnlocked += OnEntryUnlocked;
        }

        private void OnDisable()
        {
            if (AlmanacManager.Instance != null)
                AlmanacManager.Instance.OnEntryUnlocked -= OnEntryUnlocked;
        }

        #endregion

        #region Button Binding

        private void BindButtons()
        {
            if (openPhoneButton != null)
                openPhoneButton.onClick.AddListener(OpenPhone);

            if (closePhoneButton != null)
                closePhoneButton.onClick.AddListener(ClosePhone);

            if (closeDetailButton != null)
                closeDetailButton.onClick.AddListener(ShowMainScreen);

            if (eraseDataButton != null)
                eraseDataButton.onClick.AddListener(EraseAlmanacData); // ✅ NEW
        }

        #endregion

        #region Initialization

        private void Initialize()
        {
            if (initialized) return;

            if (iconGrid == null || iconPrefab == null)
            {
                Debug.LogError("AlmanacUI missing references");
                return;
            }

            GenerateIcons();

            initialized = true;
        }

        #endregion

        #region Icon Generation

        private void GenerateIcons()
        {
            entryLookup.Clear();

            foreach (Transform child in iconGrid)
                Destroy(child.gameObject);

            var entries = AlmanacDatabase.Instance.GetAllEntries();

            foreach (var entry in entries)
            {
                bool unlocked =
                    AlmanacManager.Instance.IsUnlocked(entry.Id);

                if (!unlocked && !showLockedEntries)
                    continue;

                GameObject iconGO =
                    Instantiate(iconPrefab, iconGrid);

                var icon =
                    iconGO.GetComponent<AlmanacPhoneIcon>();

                icon.Setup(entry, unlocked, this);

                entryLookup[entry.Id] = entry;
            }
        }

        #endregion

        #region Screen Control

        public void OpenPhone()
        {
            if (isOpen) return;

            phoneRoot.SetActive(true);

            ShowMainScreen();

            if (pauseGameWhenOpen)
            {
                PauseManager.Pause();

            }

            isOpen = true;
        }

        public void ClosePhone()
        {
            if (!isOpen) return;

            phoneRoot.SetActive(false);

            if (pauseGameWhenOpen)
            {
                PauseManager.Resume();

            }

            isOpen = false;
        }

        public void ShowMainScreen()
        {
            mainScreen.SetActive(true);
            detailScreen.SetActive(false);
        }

        public void ShowDetailScreen(AlmanacEntryData entry)
        {
            mainScreen.SetActive(false);
            detailScreen.SetActive(true);

            detailIcon.sprite = entry.Icon;
            detailName.text = entry.EntryName;
            detailDescription.text = entry.Description;
        }

        #endregion

        #region ERASE DATA FEATURE (NEW)

        public void EraseAlmanacData()
        {
            if (AlmanacManager.Instance != null)
            {
                AlmanacManager.Instance.ClearAllEntries();
            }

            GenerateIcons();

            Debug.Log("Almanac data erased");
        }

        #endregion

        #region Event Handling

        private void OnEntryUnlocked(string id)
        {
            GenerateIcons();
        }

        #endregion
    }
}
