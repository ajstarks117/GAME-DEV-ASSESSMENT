using UnityEngine;

/// <summary>
/// Listens for the end of a specific NPC's dialogue to trigger the cinematic reveal.
/// Attach this to the SAME GameObject as the NPCPatrolAndLook (Merchant).
/// </summary>
public class CinematicTrigger : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("The ID of the NPC to listen for (must match NPCPatrolAndLook.almanacID)")]
    public string targetNPCId = "MerchantCinematic"; 

    [Header("Cinematic Reference")]
    public CinematicMapReveal cinematicScript;

    void OnEnable()
    {
        DialogueManager.OnDialogueEnded += HandleDialogueEnded;
    }

    void OnDisable()
    {
        DialogueManager.OnDialogueEnded -= HandleDialogueEnded;
    }

    void HandleDialogueEnded(bool gaveRewards)
    {
        // Check if we are close enough to THIS NPC to consider it "our" dialogue end
        // Since the DialogueManager event is global/generic, we need a way to filter.
        
        // Simple distance check: If the player is standing right next to THIS trigger when dialogue ends,
        // we assume this was the NPC they were talking to.
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            float dist = Vector2.Distance(transform.position, player.transform.position);
            if (dist < 3.0f) // Within interaction range
            {
                Debug.Log($"[CinematicTrigger] Dialogue ended near {name}. Triggering Cinematic!");
                if (cinematicScript != null)
                {
                    cinematicScript.StartCinematic();
                    
                    // Disable this trigger so it doesn't happen again
                    this.enabled = false; 
                }
            }
        }
    }
}
