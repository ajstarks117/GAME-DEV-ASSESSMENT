using UnityEngine;

[RequireComponent(typeof(Animator))]
public class AutoDestroyVFX : MonoBehaviour
{
    void Start()
    {
        Animator anim = GetComponent<Animator>();
        if (anim != null)
        {
            // Destroy the game object after the current animation finishes playing
            Destroy(gameObject, anim.GetCurrentAnimatorStateInfo(0).length);
        }
        else
        {
            // Fallback just in case
            Destroy(gameObject, 1f);
        }
    }
}
