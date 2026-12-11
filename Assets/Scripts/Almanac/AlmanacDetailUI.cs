using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CosmicMeows.Almanac
{
    public class AlmanacDetailUI : MonoBehaviour
    {
        public Image icon;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI descriptionText;

        public AlmanacPhoneUI phoneUI;

        public void Load(AlmanacEntryData entry)
        {
            icon.sprite = entry.Icon;
            icon.preserveAspect = true; // Fix: Prevent stretching
            nameText.text = entry.EntryName;
            descriptionText.text = entry.Description;
        }

        public void CloseDetail()
        {
            phoneUI.ShowMain();
        }
    }
}
