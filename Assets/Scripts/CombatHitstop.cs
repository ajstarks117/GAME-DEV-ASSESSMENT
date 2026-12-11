using System.Collections;
using UnityEngine;

/// <summary>
/// Global combat hitstop gate.
/// - Prevents overlapping hitstop coroutines from fighting over Time.timeScale.
/// - Extends active hitstop when additional requests arrive.
/// </summary>
public static class CombatHitstop
{
    private class CombatHitstopRunner : MonoBehaviour { }

    private static CombatHitstopRunner runner;
    private static bool isActive;
    private static float endRealtime;
    private static float savedTimeScale = 1f;

    // Gate: while something else (e.g. BossImpactFrame) owns Time.timeScale,
    // ignore incoming hitstop requests so the two systems don't collide.
    public static bool Suppressed;

    public static void Request(float duration)
    {
        if (duration <= 0f)
            return;

        if (Suppressed)
            return;

        CombatMetrics.RecordHitstop(duration);

        EnsureRunner();

        float requestedEnd = Time.realtimeSinceStartup + duration;

        if (!isActive)
        {
            isActive = true;
            endRealtime = requestedEnd;

            // Capture current scale to restore once hitstop ends.
            savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            runner.StartCoroutine(HitstopRoutine());
            return;
        }

        // If already active, extend end time only.
        if (requestedEnd > endRealtime)
            endRealtime = requestedEnd;
    }

    private static IEnumerator HitstopRoutine()
    {
        while (Time.realtimeSinceStartup < endRealtime)
        {
            // If another system (e.g. BossImpactFrame) takes ownership of
            // Time.timeScale mid-hitstop, yield control immediately — don't
            // fight it for control of the global scale.
            if (Suppressed) break;
            yield return null;
        }

        // Do not resume game time if another system intentionally paused the
        // game, or if an impact frame owns the timescale right now.
        if (!PauseManager.IsPaused && !Suppressed)
            Time.timeScale = savedTimeScale;

        isActive = false;
    }

    private static void EnsureRunner()
    {
        if (runner != null)
            return;

        GameObject go = new GameObject("CombatHitstopRunner");
        Object.DontDestroyOnLoad(go);
        runner = go.AddComponent<CombatHitstopRunner>();
    }
}