using UnityEngine;
using System.Collections;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public string playerTag = "Player";

    [Header("Horizontal Follow")]
    public float horizontalSmoothTime = 0.12f;

    [Header("Look Ahead")]
    public float lookAheadDistance = 1.2f;
    public float lookAheadSpeed = 4f;
    public float moveThreshold = 0.1f;

    [Header("Vertical Follow")]
    [Tooltip("Camera offset above player — positive pushes player toward bottom of screen")]
    public float playerVerticalOffset = 2f;
    [Tooltip("How fast camera follows upward (jumping). Lower = snappier.")]
    public float upSmoothTime = 0.1f;
    [Tooltip("How fast camera follows downward (falling). Slightly slower feels natural.")]
    public float downSmoothTime = 0.2f;

    [Header("Camera X Locks")]
    public Transform cameraLeftLock;
    public Transform cameraRightLock;

    [Header("Dialogue Cinematic")]
    public float dialogueZoomSize = 3.5f;
    public float dialogueZoomSpeed = 2.5f;
    public float dialoguePanSpeed = 4f;
    public float dialogueVerticalOffset = 0.5f;

    private Transform target;
    private Rigidbody2D targetRb;

    private float currentLookAhead = 0f;
    private float targetLookAhead = 0f;
    private Vector3 lastTargetPos;

    private float yVelocity = 0f;
    private float xVelocity = 0f;

    private Camera cam;
    private float originalZoomSize;
    private bool isInDialogueCinematic = false;
    private Transform dialogueFocusTarget;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam != null) originalZoomSize = cam.orthographicSize;
        FindTarget();

        // Snap camera to correct position immediately on start
        if (target != null)
            transform.position = new Vector3(target.position.x, target.position.y + playerVerticalOffset, transform.position.z);
    }

    void LateUpdate()
    {
        if (target == null) { FindTarget(); return; }

        // -------------------------
        // DIALOGUE CINEMATIC MODE
        // -------------------------
        if (isInDialogueCinematic && dialogueFocusTarget != null)
        {
            Vector3 desired = new Vector3(
                dialogueFocusTarget.position.x,
                dialogueFocusTarget.position.y + dialogueVerticalOffset,
                transform.position.z);
            transform.position = Vector3.Lerp(transform.position, desired, dialoguePanSpeed * Time.deltaTime);

            if (cam != null)
                cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, dialogueZoomSize, dialogueZoomSpeed * Time.deltaTime);

            lastTargetPos = target.position;
            return;
        }

        // -------------------------
        // HORIZONTAL — SmoothDamp
        // -------------------------
        float horizontalVelocity = targetRb != null
            ? targetRb.linearVelocity.x
            : (target.position.x - lastTargetPos.x) / Time.deltaTime;

        targetLookAhead = Mathf.Abs(horizontalVelocity) > moveThreshold
            ? Mathf.Sign(horizontalVelocity) * lookAheadDistance
            : 0f;

        currentLookAhead = Mathf.Lerp(currentLookAhead, targetLookAhead, lookAheadSpeed * Time.deltaTime);

        float desiredX = target.position.x + currentLookAhead;

        // X locks
        if (cam != null)
        {
            float halfWidth = cam.orthographicSize * cam.aspect;
            if (cameraLeftLock != null)  desiredX = Mathf.Max(desiredX, cameraLeftLock.position.x  + halfWidth);
            if (cameraRightLock != null) desiredX = Mathf.Min(desiredX, cameraRightLock.position.x - halfWidth);
        }

        float newX = Mathf.SmoothDamp(transform.position.x, desiredX, ref xVelocity, horizontalSmoothTime);

        // -------------------------
        // VERTICAL — SmoothDamp with separate up/down speeds
        // -------------------------
        float desiredY = target.position.y + playerVerticalOffset;
        bool movingUp = targetRb != null && targetRb.linearVelocity.y > 0.1f;
        float smoothTime = movingUp ? upSmoothTime : downSmoothTime;

        float newY = Mathf.SmoothDamp(transform.position.y, desiredY, ref yVelocity, smoothTime);

        transform.position = new Vector3(newX, newY, transform.position.z);
        lastTargetPos = target.position;
    }

    void FindTarget()
    {
        GameObject p = GameObject.FindGameObjectWithTag(playerTag);
        if (p != null)
        {
            target = p.transform;
            targetRb = p.GetComponent<Rigidbody2D>();
            lastTargetPos = target.position;
        }
    }

    public void SnapToTarget()
    {
        if (target == null) return;

        float x = target.position.x;
        if (cameraLeftLock != null)  x = Mathf.Max(x, cameraLeftLock.position.x);
        if (cameraRightLock != null) x = Mathf.Min(x, cameraRightLock.position.x);

        transform.position = new Vector3(x, target.position.y + playerVerticalOffset, transform.position.z);
        xVelocity = 0f;
        yVelocity = 0f;
        currentLookAhead = 0f;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target != null)
            lastTargetPos = target.position;
    }

    // -------------------------
    // DIALOGUE CINEMATIC API
    // -------------------------
    public void StartDialogueCinematic(Transform npcTransform)
    {
        if (cam == null) { cam = GetComponent<Camera>(); if (cam == null) cam = Camera.main; }
        if (cam != null) originalZoomSize = cam.orthographicSize;
        dialogueFocusTarget = npcTransform;
        isInDialogueCinematic = true;
        StopAllCoroutines();
    }

    public void EndDialogueCinematic()
    {
        isInDialogueCinematic = false;
        dialogueFocusTarget = null;
        StopAllCoroutines();
        StartCoroutine(RestoreZoom());
    }

    IEnumerator RestoreZoom()
    {
        if (cam == null) yield break;
        while (Mathf.Abs(cam.orthographicSize - originalZoomSize) > 0.02f)
        {
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, originalZoomSize, dialogueZoomSpeed * Time.deltaTime);
            yield return null;
        }
        cam.orthographicSize = originalZoomSize;
    }
}
