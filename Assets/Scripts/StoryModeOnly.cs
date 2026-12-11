using UnityEngine;

/// Drop this on any GameObject that should only be visible when the player
/// picked Story Mode from the main menu. Designed for cosmetic signposts
/// and other non-interactive hints the hardcore player shouldn't see.
///
/// "Visual only" by default: disables SpriteRenderers (and any child
/// SpriteRenderers) so the object keeps existing in the scene but draws
/// nothing. Colliders and other components are left alone.
public class StoryModeOnly : MonoBehaviour
{
    void Awake()
    {
        if (PlayerProgress.storyMode) return;

        // Hide every SpriteRenderer on this object and its children.
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = false;
    }
}
