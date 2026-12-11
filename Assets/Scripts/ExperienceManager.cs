using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Collections;

/// <summary>
/// Singleton managing player experience points and level ups.
/// Spawns diagonal effect AND popup effect.
/// </summary>
public class ExperienceManager : MonoBehaviour
{
    public static ExperienceManager Instance { get; private set; }

    [Header("XP Settings")]
    public int xpPerLevel = 20;
    public int skillPointsPerLevel = 1;
    public int earlyBonusLevelCount = 1;
    public int earlyBonusSkillPoints = 1;

    [Header("Current State")]
    public int currentXP = 0;
    public int totalXPEarned = 0;

    [Header("Diagonal Effect")]
    public GameObject levelUpEffectPrefab;
    public Transform effectSpawnPoint;
    public Transform effectTargetPoint;
    public float effectMoveSpeed = 8f;

    [Header("Popup Effect (Mario style)")]
    public GameObject popupEffectPrefab;
    public float popupMoveSpeed = 4f;
    public float popupHeight = 2f;
    public float popupLifetime = 1f;

    public event Action<int, int> OnXPChanged;
    public event Action<int> OnLevelUp;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this); // Destroy component only, not the parent Canvases prefab
            return;
        }

        Instance = this;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Effect spawn/target points are scene-specific — clear stale refs
        effectSpawnPoint = null;
        effectTargetPoint = null;
    }

    void Start()
    {
        currentXP = PlayerProgress.currentXP;
        totalXPEarned = PlayerProgress.totalXPEarned;
        PlayerProgress.totalLevelUps = totalXPEarned / xpPerLevel;

        Debug.Log($"[XP] Loaded Persistence | XP: {currentXP}, Total: {totalXPEarned}");

        OnXPChanged?.Invoke(currentXP, xpPerLevel);
    }

    public void GainXP(int amount)
    {
        currentXP += amount;
        totalXPEarned += amount;

        PlayerProgress.currentXP = currentXP;
        PlayerProgress.totalXPEarned = totalXPEarned;

        Debug.Log($"[XP] Gained {amount} XP. Progress: {currentXP}/{xpPerLevel}");

        while (currentXP >= xpPerLevel)
        {
            currentXP -= xpPerLevel;
            PlayerProgress.currentXP = currentXP;

            LevelUp();
        }

        OnXPChanged?.Invoke(currentXP, xpPerLevel);
    }

    void LevelUp()
    {
        PlayerProgress.totalLevelUps++;

        int awardedSkillPoints = skillPointsPerLevel;
        if (PlayerProgress.totalLevelUps <= earlyBonusLevelCount)
            awardedSkillPoints += earlyBonusSkillPoints;

        if (SkillTreeManager.Instance != null)
        {
            SkillTreeManager.Instance.GivePoints(awardedSkillPoints);
            Debug.Log($"[XP] LEVEL UP! Awarded {awardedSkillPoints} skill point(s)");
        }

        SpawnDiagonalEffect();
        SpawnPopupEffect();

        OnLevelUp?.Invoke(awardedSkillPoints);
    }

    // =========================
    // DIAGONAL EFFECT
    // =========================

    void SpawnDiagonalEffect()
    {
        if (levelUpEffectPrefab == null || effectTargetPoint == null)
            return;

        Vector3 spawnPos =
            effectSpawnPoint != null
            ? effectSpawnPoint.position
            : transform.position;

        GameObject effect =
            Instantiate(levelUpEffectPrefab, spawnPos, Quaternion.identity);

        StartCoroutine(MoveEffectToTarget(effect));
    }

    IEnumerator MoveEffectToTarget(GameObject effect)
    {
        Transform t = effect.transform;

        while (t != null && effectTargetPoint != null)
        {
            t.position = Vector3.MoveTowards(
                t.position,
                effectTargetPoint.position,
                effectMoveSpeed * Time.deltaTime
            );

            if (Vector3.Distance(t.position, effectTargetPoint.position) < 0.05f)
            {
                Destroy(effect);
                yield break;
            }

            yield return null;
        }
    }

    // =========================
    // POPUP EFFECT (Mario style)
    // =========================

    void SpawnPopupEffect()
    {
        if (popupEffectPrefab == null)
            return;

        Vector3 spawnPos =
            effectSpawnPoint != null
            ? effectSpawnPoint.position
            : transform.position;

        GameObject popup =
            Instantiate(popupEffectPrefab, spawnPos, Quaternion.identity);

        StartCoroutine(PopupAnimation(popup));
    }

    IEnumerator PopupAnimation(GameObject popup)
    {
        Transform t = popup.transform;

        Vector3 startPos = t.position;
        Vector3 endPos = startPos + Vector3.up * popupHeight;

        float timer = 0f;

        while (timer < popupLifetime)
        {
            timer += Time.deltaTime;

            float progress = timer / popupLifetime;

            // move upward
            t.position = Vector3.Lerp(startPos, endPos, progress);

            yield return null;
        }

        Destroy(popup);
    }

    public float GetXPProgress()
    {
        return (float)currentXP / xpPerLevel;
    }
}
