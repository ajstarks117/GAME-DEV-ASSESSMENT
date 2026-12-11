using System.Collections;
using UnityEngine;

public class Portal : MonoBehaviour
{
    [Tooltip("The other portal this one connects to")]
    public Portal linkedPortal;

    [Tooltip("Offset above the linked portal's center where the player exits")]
    public Vector2 exitOffset = new Vector2(0f, 0.5f);

    [Tooltip("Brief cooldown so player doesn't instantly teleport back")]
    public float teleportCooldown = 0.8f;

    [Header("Audio")]
    public AudioClip teleportClip;
    [Range(0f, 1f)] public float volume = 1f;

    bool onCooldown = false;
    AudioSource audioSource;

    void Awake()
    {
        if (transform.parent != null)
            transform.SetParent(null, true);

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0f; // 2D — no distance falloff
        audioSource.playOnAwake = false;
    }

    void OnTriggerEnter2D(Collider2D col)
    {
        if (onCooldown) return;
        if (!col.CompareTag("Player")) return;
        if (linkedPortal == null) return;
        if (linkedPortal.onCooldown) return;

        // Set both cooldowns immediately before any position change
        onCooldown = true;
        linkedPortal.onCooldown = true;

        StartCoroutine(Teleport(col.transform));
    }

    IEnumerator Teleport(Transform player)
    {
        // Disable player collider briefly so OnTriggerEnter2D on the destination doesn't fire
        var playerCol = player.GetComponent<Collider2D>();
        if (playerCol != null) playerCol.enabled = false;

        if (teleportClip != null)
            audioSource.PlayOneShot(teleportClip, volume);

        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        player.position = (Vector2)linkedPortal.transform.position + exitOffset;

        // Snap camera instantly
        var cam = FindObjectOfType<CameraFollow>();
        if (cam != null) cam.SnapToTarget();

        // Re-enable collider next frame so physics settles at new position
        yield return null;
        if (playerCol != null) playerCol.enabled = true;

        yield return new WaitForSeconds(teleportCooldown);

        onCooldown = false;
        linkedPortal.onCooldown = false;
    }
}
