using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerReplayGhost : MonoBehaviour
{
    public GameObject movementCatPrefab;
    public GameObject attackCatPrefab;

    Rigidbody2D rb;

    SpriteRenderer movementSR;
    SpriteRenderer attackSR;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        movementSR = movementCatPrefab.GetComponent<SpriteRenderer>();
        attackSR = attackCatPrefab.GetComponent<SpriteRenderer>();
    }

    public void StartReplay(List<PlayerRecorder.Snapshot> history)
    {
        StartCoroutine(Replay(history));
    }

    IEnumerator Replay(List<PlayerRecorder.Snapshot> history)
    {
        foreach (var s in history)
        {
            transform.position = s.position;
            rb.linearVelocity = s.velocity;

            movementCatPrefab.SetActive(!s.isAttackMode);
            attackCatPrefab.SetActive(s.isAttackMode);

            Animator anim;
            SpriteRenderer sr;

            if (s.isAttackMode)
            {
                anim = attackCatPrefab.GetComponent<Animator>();
                sr = attackCatPrefab.GetComponent<SpriteRenderer>();
            }
            else
            {
                anim = movementCatPrefab.GetComponent<Animator>();
                sr = movementCatPrefab.GetComponent<SpriteRenderer>();
            }

            // Apply flip
            sr.flipX = s.flipX;

            // Apply animation state
            anim.SetBool("isRunning", s.isRunning);
            anim.SetBool("isGrounded", s.isGrounded);
            anim.SetFloat("yVelocity", s.yVelocity);
            anim.SetBool("isDashing", s.isDashing);
            anim.SetBool("isTouchingWall", s.isTouchingWall);

            yield return new WaitForFixedUpdate();

        }

        Destroy(gameObject);
    }

}
