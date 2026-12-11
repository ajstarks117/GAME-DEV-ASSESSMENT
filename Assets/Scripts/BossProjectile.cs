using UnityEngine;

public class BossProjectile : MonoBehaviour
{
    public int damage = 20;
    public float speed = 8f;
    public float lifeTime = 5f;
    public float groundDestroyDelay = 0.3f;

    private bool groundDestroyScheduled = false;

    void Start()
    {
        Destroy(gameObject, lifeTime);
        
        // Initial velocity might be set by spawner, but ensure it moves if logic is self-contained
        // Rigidbody2D rb = GetComponent<Rigidbody2D>();
        // if (rb != null && rb.linearVelocity == Vector2.zero) 
        //    rb.linearVelocity = transform.right * speed;
    }

    void OnTriggerEnter2D(Collider2D hit)
    {
        
        if (hit.CompareTag("Player"))
        {
            PlayerController player = hit.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(damage, transform.position);
            }
            Destroy(gameObject);
        }
        else if (hit.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            groundDestroyScheduled = true;

            // Schedule destroy only; do not freeze projectile on ground.
            Destroy(gameObject, groundDestroyDelay);
        }
    }
}
