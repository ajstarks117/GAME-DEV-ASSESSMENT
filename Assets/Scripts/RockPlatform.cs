using System.Collections;
using UnityEngine;

public class RockPlatform : MonoBehaviour
{
    [Tooltip("Seconds the platform stays active after spawn animation finishes")]
    public float lifetime = 5f;

    Animator anim;
    Collider2D col;

    void Start()
    {
        anim = GetComponent<Animator>();
        col  = GetComponent<Collider2D>();

        Debug.Log($"[RockPlatform] Spawned. anim={anim}, col={col}");

        StartCoroutine(LifetimeRoutine());
    }

    IEnumerator LifetimeRoutine()
    {
        // Wait one frame for animator to initialize
        yield return null;

        float spawnLength = GetClipLength("Spawn");
        Debug.Log($"[RockPlatform] Spawn clip length: {spawnLength}");
        if (spawnLength > 0f)
            yield return new WaitForSeconds(spawnLength);

        Debug.Log($"[RockPlatform] Spawn done, waiting {lifetime}s lifetime");
        yield return new WaitForSeconds(lifetime);

        Debug.Log("[RockPlatform] Lifetime over, calling Despawn");
        Despawn();
    }

    void Despawn()
    {
        if (col != null) col.enabled = false;

        float despawnLength = GetClipLength("Despawn");
        Debug.Log($"[RockPlatform] Despawn clip length: {despawnLength}");

        if (anim != null)
        {
            Debug.Log("[RockPlatform] Setting Despawn trigger");
            anim.SetTrigger("Despawn");
        }
        else
        {
            Debug.LogWarning("[RockPlatform] No Animator found!");
        }

        float destroyDelay = despawnLength > 0f ? despawnLength : 1f;
        Debug.Log($"[RockPlatform] Destroying in {destroyDelay}s");
        Destroy(gameObject, destroyDelay);
    }

    float GetClipLength(string clipName)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return 0f;
        foreach (var clip in anim.runtimeAnimatorController.animationClips)
        {
            if (clip.name == clipName)
            {
                Debug.Log($"[RockPlatform] Found clip '{clipName}' length={clip.length}");
                return clip.length;
            }
        }
        Debug.LogWarning($"[RockPlatform] Clip '{clipName}' NOT FOUND in animator controller");
        return 0f;
    }
}
