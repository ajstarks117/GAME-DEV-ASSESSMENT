using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class Checkpoint : MonoBehaviour
{
    // ── Static Registry ──────────────────────────────────────────────────────
    private static readonly List<Checkpoint> _all = new List<Checkpoint>();

    public static Checkpoint GetNearestUnlocked(Vector3 position)
    {
        Checkpoint best = null;
        float bestDist = float.MaxValue;
        foreach (Checkpoint cp in _all)
        {
            if (cp == null || !cp.isUnlocked) continue;
            float d = Vector3.SqrMagnitude(cp.transform.position - position);
            if (d < bestDist) { bestDist = d; best = cp; }
        }
        return best;
    }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("State")]
    public bool isUnlocked = false;

    [Header("Colors")]
    public Color lockedColor   = Color.red;
    public Color unlockedColor = Color.white;

    [Header("Animator Trigger Names")]
    public string activateTrigger = "Activate";
    public string revivalTrigger  = "Revival";

    [Header("Unlock Prompt")]
    public string promptText    = "Press Z to Unlock";
    public float  textHeight    = 1.6f;
    public TMP_FontAsset fontAsset;

    [Header("Spawn Point")]
    public Transform spawnPoint; // assign a child empty GameObject — player teleports here

    [Header("Bounce Effect")]
    public float bounceAmplitude = 0.1f;
    public float bounceSpeed     = 3f;

    public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;

    // ── Internals ─────────────────────────────────────────────────────────────
    private Animator       anim;
    private SpriteRenderer sr;
    private bool           playerInRange = false;
    private Transform      player;
    private TextMeshPro    promptTMP;
    private Transform      promptTransform;
    private Vector3        promptBaseLocalPos;

    // ── Lifecycle ─────────────────────────────────────────────────────────────
    void Awake()
    {
        anim = GetComponent<Animator>();
        sr   = GetComponent<SpriteRenderer>();
        _all.Add(this);
        CreatePrompt();
    }

    void OnDestroy()
    {
        _all.Remove(this);
    }

    void Start()
    {
        sr.color = isUnlocked ? unlockedColor : lockedColor;
        if (isUnlocked)
        {
            anim.SetTrigger(activateTrigger);
            if (promptTransform != null) promptTransform.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (!playerInRange || player == null || isUnlocked) return;

        HandlePromptBounce();

        if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Return))
            Unlock();
    }

    // ── Trigger ───────────────────────────────────────────────────────────────
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        player = other.transform;
        playerInRange = true;
        if (!isUnlocked && promptTransform != null)
            promptTransform.gameObject.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        player = null;
        playerInRange = false;
        if (promptTransform != null)
            promptTransform.gameObject.SetActive(false);
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public static void LockAll()
    {
        foreach (Checkpoint cp in _all)
        {
            if (cp == null || !cp.isUnlocked) continue;
            cp.isUnlocked = false;
            cp.sr.color = cp.lockedColor;
            cp.anim.Rebind();   // resets animator to default (Idle/red) state
            cp.anim.Update(0f);
        }
        Debug.Log("[Checkpoint] All checkpoints locked.");
    }

    public void Unlock()
    {
        if (isUnlocked) return;
        isUnlocked = true;
        sr.color = unlockedColor;
        anim.SetTrigger(activateTrigger);
        if (promptTransform != null) promptTransform.gameObject.SetActive(false);
        Debug.Log($"[Checkpoint] '{gameObject.name}' unlocked.");
    }

    public void PlayRevivalAnimation()
    {
        anim.SetTrigger(revivalTrigger);
    }

    // ── Prompt ────────────────────────────────────────────────────────────────
    void CreatePrompt()
    {
        GameObject go = new GameObject("UnlockPrompt");
        go.transform.SetParent(transform);
        go.transform.localPosition = Vector3.up * textHeight;

        promptTMP           = go.AddComponent<TextMeshPro>();
        promptTMP.text      = promptText;
        promptTMP.fontSize  = 3.5f;
        promptTMP.alignment = TextAlignmentOptions.Center;
        promptTMP.color     = Color.white;

        var r = go.GetComponent<Renderer>();
        if (r != null) r.sortingOrder = 10;

        if (fontAsset != null)
            promptTMP.font = fontAsset;

        promptTransform    = go.transform;
        promptBaseLocalPos = promptTransform.localPosition;
        go.SetActive(false);
    }

    void HandlePromptBounce()
    {
        float yOffset = Mathf.Sin(Time.time * bounceSpeed) * bounceAmplitude;
        promptTransform.localPosition = promptBaseLocalPos + Vector3.up * yOffset;
    }

    // ── Gizmo ─────────────────────────────────────────────────────────────────
    void OnDrawGizmos()
    {
        Gizmos.color = isUnlocked ? Color.white : Color.red;
        Gizmos.DrawWireSphere(transform.position, 0.4f);

        // Show spawn point in cyan
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(SpawnPosition, 0.3f);
        Gizmos.DrawLine(transform.position, SpawnPosition);
    }
}
