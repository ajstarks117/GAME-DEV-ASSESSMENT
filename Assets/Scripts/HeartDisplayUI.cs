using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays 9 heart images in the pause menu corresponding to the cat's remaining lives.
/// Each death (PlayerProgress.totalDeathCount) disables one heart from right to left.
/// At 9 deaths the world resets and all hearts refill.
///
/// Setup: Attach to the HeartDisplay parent object. Assign the 9 heart Image children
/// in order (heart 1 = leftmost, heart 9 = rightmost) to the hearts array.
/// </summary>
public class HeartDisplayUI : MonoBehaviour
{
    [Tooltip("Assign the 9 heart Image children in order (left to right).")]
    public Image[] hearts = new Image[9];

    [Header("Colors")]
    public Color aliveColor = Color.white;
    public Color deadColor = new Color(0.2f, 0.2f, 0.2f, 0.4f);

    private int lastDeathCount = -1;

    void Update()
    {
        int deaths = PlayerProgress.totalDeathCount;

        // Only refresh when death count changes
        if (deaths == lastDeathCount) return;
        lastDeathCount = deaths;

        RefreshHearts(deaths);
    }

    void OnEnable()
    {
        // Force refresh when pause menu opens
        lastDeathCount = -1;
    }

    void RefreshHearts(int deaths)
    {
        int livesLeft = Mathf.Max(0, 9 - deaths);

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;

            if (i < livesLeft)
            {
                hearts[i].color = aliveColor;
                hearts[i].enabled = true;
            }
            else
            {
                hearts[i].color = deadColor;
            }
        }
    }
}
