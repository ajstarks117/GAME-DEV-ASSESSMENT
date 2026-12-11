using UnityEngine;

public class PowerupPanelSlide : MonoBehaviour
{
    public RectTransform panel;

    [Header("Widths")]
    public float collapsedWidth = 48f;
    public float expandedWidth = 160f;

    [Header("Speed")]
    public float resizeSpeed = 600f;

    [Header("Contents")]
    public GameObject[] contents; // HealSlot, ShieldSlot

    int hoverCount = 0;
    bool isForcedOpen = false;

    void Start()
    {
        SetWidth(collapsedWidth);
        SetContents(false);
    }

    void Update()
    {
        // Keep open if hovering OR forced by tutorial
        bool shouldBeOpen = hoverCount > 0 || isForcedOpen;
        float targetWidth = shouldBeOpen ? expandedWidth : collapsedWidth;

        float newWidth = Mathf.MoveTowards(
            panel.sizeDelta.x,
            targetWidth,
            resizeSpeed * Time.deltaTime
        );

        panel.sizeDelta = new Vector2(newWidth, panel.sizeDelta.y);
        
        // Ensure contents state matches (in case force open changed)
        SetContents(shouldBeOpen);
    }

    public void HoverEnter()
    {
        hoverCount++;
        // SetContents is handled in Update now to cover all cases
    }

    public void HoverExit()
    {
        hoverCount = Mathf.Max(0, hoverCount - 1);
    }

    public void SetForceOpen(bool force)
    {
        isForcedOpen = force;
        // Apply immediately so other scripts (like TutorialManager) can find the children immediately
        if (isForcedOpen) SetContents(true);
    }

    void SetWidth(float w)
    {
        panel.sizeDelta = new Vector2(w, panel.sizeDelta.y);
    }

    void SetContents(bool state)
    {
        foreach (var obj in contents)
        {
            if (obj.activeSelf != state)
                obj.SetActive(state);
        }
    }
}
