using System.Collections.Generic;
using UnityEngine;

public class PlayerRecorder : MonoBehaviour
{
    public float recordDuration = 3f;
    public float recordRate = 0.02f; // 50 snapshots/sec

    public struct Snapshot
    {
        public Vector3 position;
        public Vector2 velocity;
        public bool flipX;
        public bool isAttackMode;
        public float time;
        public bool isRunning;
        public bool isGrounded;
        public float yVelocity;
        public bool isDashing;
        public bool isTouchingWall;

    }

    public List<Snapshot> history = new List<Snapshot>();

    Rigidbody2D rb;
    SpriteRenderer sr;
    PlayerController player;

    float timer;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        player = GetComponent<PlayerController>();
    }

    void Update()
    {
        timer += Time.deltaTime;

        if (timer >= recordRate)
        {
            timer = 0;
            Record();
        }

        Cleanup();
    }

    void Record()
    {
        if (player == null) return;

        Animator anim;

        if (player.isAttackMode)
            anim = player.attackCatPrefab.GetComponent<Animator>();
        else
            anim = player.movementCatPrefab.GetComponent<Animator>();

        Snapshot s = new Snapshot
        {
            position = transform.position,
            velocity = rb.linearVelocity,
            flipX = sr.flipX,
            isAttackMode = player.isAttackMode,
            time = Time.time,

            // Animation recording
            isRunning = anim.GetBool("isRunning"),
            isGrounded = anim.GetBool("isGrounded"),
            yVelocity = anim.GetFloat("yVelocity"),
            isDashing = anim.GetBool("isDashing"),
            isTouchingWall = anim.GetBool("isTouchingWall")
        };

        history.Add(s);
    }


    void Cleanup()
    {
        float cutoff = Time.time - recordDuration;

        history.RemoveAll(s => s.time < cutoff);
    }
}
