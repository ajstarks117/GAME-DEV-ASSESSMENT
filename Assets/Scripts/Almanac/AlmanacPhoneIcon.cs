using UnityEngine;
using UnityEngine.UI;

namespace CosmicMeows.Almanac
{
    public class AlmanacPhoneIcon : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private GameObject lockOverlay;

        private AlmanacEntryData entry;
        private AlmanacUI ui;
        private bool unlocked;

        public void Setup(AlmanacEntryData entryData, bool isUnlocked, AlmanacUI phoneUI)
        {
            entry = entryData;
            ui = phoneUI;
            unlocked = isUnlocked;

            iconImage.sprite = entry.Icon;

            if (lockOverlay != null)
                lockOverlay.SetActive(!unlocked);
        }

        public void OnClick()
        {
            if (!unlocked)
                return;

            ui.ShowDetailScreen(entry);
        }
    }
}
