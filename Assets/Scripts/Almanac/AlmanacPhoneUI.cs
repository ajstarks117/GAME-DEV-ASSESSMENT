using UnityEngine;
using Transform = UnityEngine.Transform;

namespace CosmicMeows.Almanac
{
    public class AlmanacPhoneUI : MonoBehaviour
    {
        public GameObject mainScreen;
        public GameObject detailScreen;

        public Transform iconGrid;
        public GameObject iconPrefab;

        public AlmanacDetailUI detailUI;

        void OnEnable()
        {
            ShowMain();
            GenerateIcons();
        }

        public void ShowMain()
        {
            mainScreen.SetActive(true);
            detailScreen.SetActive(false);
        }

        public void ShowDetail(AlmanacEntryData entry)
        {
            mainScreen.SetActive(false);
            detailScreen.SetActive(true);

            detailUI.Load(entry);
        }

        void GenerateIcons()
        {
            foreach (Transform child in iconGrid)
                Destroy(child.gameObject);

            var db = AlmanacDatabase.Instance;

            foreach (var entry in db.GetAllEntries())
            {
                if (!AlmanacManager.Instance.IsUnlocked(entry.id))
                    continue;

                GameObject icon = Instantiate(iconPrefab, iconGrid);

                // icon.GetComponent<AlmanacPhoneIcon>()
                    // .Setup(entry, this);
            }
        }

        public void ClosePhone()
        {
            gameObject.SetActive(false);
        }
    }
}
