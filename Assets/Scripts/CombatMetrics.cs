using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;

public class CombatMetrics : MonoBehaviour
{
    private static CombatMetrics instance;

    [Header("Overlay")]
    public bool showOverlay = false;
    public KeyCode toggleOverlayKey = KeyCode.F8;
    public KeyCode resetMetricsKey = KeyCode.F9;
    public KeyCode exportMetricsKey = KeyCode.F10;
    public KeyCode addSplitMarkerKey = KeyCode.F11;

    [Header("Run Metadata")]
    public string runTag = "sample_default";

    private float sessionStartRealtime;
    private int playerDamageDealt;
    private int playerDamageTaken;
    private int meleeAttackCount;
    private int comboAttackCount;
    private int rangedAttackCount;
    private int enemyKills;
    private int playerDeaths;
    private int hitstopCount;
    private float hitstopTotalDuration;
    private string lastExportFile = "none";
    private int splitMarkerCounter;

    [Serializable]
    private class SplitMarker
    {
        public string name;
        public float atSeconds;
    }

    private SplitMarker[] splitMarkers = Array.Empty<SplitMarker>();

    [Serializable]
    private class CombatMetricsSnapshot
    {
        public string timestampUtc;
        public string sceneName;
        public float sessionSeconds;
        public int playerDamageDealt;
        public int playerDamageTaken;
        public float playerDps;
        public float damageTakenPerMinute;
        public int meleeAttackCount;
        public int comboAttackCount;
        public int rangedAttackCount;
        public int enemyKills;
        public int playerDeaths;
        public int hitstopCount;
        public float hitstopTotalDuration;
        public string runTag;
        public int splitCount;
        public SplitMarker[] splitMarkers;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    private static CombatMetrics EnsureInstance()
    {
        if (instance != null)
            return instance;

        instance = FindFirstObjectByType<CombatMetrics>();
        if (instance != null)
        {
            DontDestroyOnLoad(instance.gameObject);
            instance.ResetMetrics();
            return instance;
        }

        GameObject go = new GameObject("CombatMetrics");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CombatMetrics>();
        instance.ResetMetrics();
        return instance;
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleOverlayKey))
            showOverlay = !showOverlay;

        if (Input.GetKeyDown(resetMetricsKey))
            ResetMetrics();

        if (Input.GetKeyDown(exportMetricsKey))
            ExportSnapshot();

        if (Input.GetKeyDown(addSplitMarkerKey))
            AddSplitMarker($"split_{splitMarkerCounter + 1}");
    }

    private void OnGUI()
    {
        if (!showOverlay)
            return;

        GUI.Box(new Rect(12f, 12f, 520f, 250f), "Combat Metrics (F8 Toggle / F9 Reset / F10 Export / F11 Split)");

        float elapsed = Mathf.Max(1f, Time.realtimeSinceStartup - sessionStartRealtime);
        float dps = playerDamageDealt / elapsed;
        float dtpm = (playerDamageTaken / elapsed) * 60f;

        GUI.Label(new Rect(24f, 40f, 340f, 20f), $"Session Time: {elapsed:F1}s");
        GUI.Label(new Rect(24f, 60f, 340f, 20f), $"Player Damage Dealt: {playerDamageDealt} ({dps:F1} DPS)");
        GUI.Label(new Rect(24f, 80f, 340f, 20f), $"Player Damage Taken: {playerDamageTaken} ({dtpm:F1}/min)");
        GUI.Label(new Rect(24f, 100f, 340f, 20f), $"Enemy Kills: {enemyKills}");
        GUI.Label(new Rect(24f, 120f, 340f, 20f), $"Player Deaths: {playerDeaths}");
        GUI.Label(new Rect(24f, 140f, 340f, 20f), $"Attacks Used: Melee={meleeAttackCount} Combo={comboAttackCount} Ranged={rangedAttackCount}");
        GUI.Label(new Rect(24f, 160f, 340f, 20f), $"Hitstop: {hitstopCount} calls, {hitstopTotalDuration:F2}s total");
        GUI.Label(new Rect(24f, 180f, 490f, 20f), $"Run Tag: {runTag} | Splits: {splitMarkers.Length}");
        GUI.Label(new Rect(24f, 200f, 490f, 20f), $"Last Export: {lastExportFile}");
    }

    public static void RecordPlayerDamageDealt(int amount)
    {
        if (amount <= 0)
            return;
        EnsureInstance().playerDamageDealt += amount;
    }

    public static void RecordPlayerDamageTaken(int amount)
    {
        if (amount <= 0)
            return;
        EnsureInstance().playerDamageTaken += amount;
    }

    public static void RecordEnemyKill()
    {
        EnsureInstance().enemyKills += 1;
    }

    public static void RecordPlayerDeath()
    {
        EnsureInstance().playerDeaths += 1;
    }

    public static void RecordMeleeAttack()
    {
        EnsureInstance().meleeAttackCount += 1;
    }

    public static void RecordComboAttack()
    {
        EnsureInstance().comboAttackCount += 1;
    }

    public static void RecordRangedAttack()
    {
        EnsureInstance().rangedAttackCount += 1;
    }

    public static void RecordHitstop(float duration)
    {
        if (duration <= 0f)
            return;

        CombatMetrics m = EnsureInstance();
        m.hitstopCount += 1;
        m.hitstopTotalDuration += duration;
    }

    public void ResetMetrics()
    {
        sessionStartRealtime = Time.realtimeSinceStartup;
        playerDamageDealt = 0;
        playerDamageTaken = 0;
        meleeAttackCount = 0;
        comboAttackCount = 0;
        rangedAttackCount = 0;
        enemyKills = 0;
        playerDeaths = 0;
        hitstopCount = 0;
        hitstopTotalDuration = 0f;
        splitMarkerCounter = 0;
        splitMarkers = Array.Empty<SplitMarker>();
    }

    private void ExportSnapshot()
    {
        float elapsed = Mathf.Max(1f, Time.realtimeSinceStartup - sessionStartRealtime);
        CombatMetricsSnapshot snapshot = new CombatMetricsSnapshot
        {
            timestampUtc = DateTime.UtcNow.ToString("o"),
            sceneName = SceneManager.GetActiveScene().name,
            sessionSeconds = elapsed,
            playerDamageDealt = playerDamageDealt,
            playerDamageTaken = playerDamageTaken,
            playerDps = playerDamageDealt / elapsed,
            damageTakenPerMinute = (playerDamageTaken / elapsed) * 60f,
            meleeAttackCount = meleeAttackCount,
            comboAttackCount = comboAttackCount,
            rangedAttackCount = rangedAttackCount,
            enemyKills = enemyKills,
            playerDeaths = playerDeaths,
            hitstopCount = hitstopCount,
            hitstopTotalDuration = hitstopTotalDuration,
            runTag = runTag,
            splitCount = splitMarkers.Length,
            splitMarkers = splitMarkers,
        };

        string folder = Path.Combine(Application.persistentDataPath, "combat-metrics");
        Directory.CreateDirectory(folder);

        string safeScene = string.IsNullOrEmpty(snapshot.sceneName) ? "UnknownScene" : snapshot.sceneName.Replace(' ', '_');
        string safeTag = string.IsNullOrWhiteSpace(runTag) ? "untagged" : runTag.Replace(' ', '_');
        string fileName = $"metrics_{safeScene}_{safeTag}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
        string fullPath = Path.Combine(folder, fileName);

        string json = JsonUtility.ToJson(snapshot, true);
        File.WriteAllText(fullPath, json);

        lastExportFile = fileName;
        Debug.Log($"[CombatMetrics] Exported snapshot to: {fullPath}");
    }

    private void AddSplitMarker(string markerName)
    {
        float elapsed = Mathf.Max(0f, Time.realtimeSinceStartup - sessionStartRealtime);
        SplitMarker marker = new SplitMarker
        {
            name = markerName,
            atSeconds = elapsed,
        };

        int oldLength = splitMarkers.Length;
        SplitMarker[] next = new SplitMarker[oldLength + 1];
        for (int i = 0; i < oldLength; i++)
            next[i] = splitMarkers[i];
        next[oldLength] = marker;
        splitMarkers = next;
        splitMarkerCounter++;

        Debug.Log($"[CombatMetrics] Added split marker '{markerName}' at {elapsed:F2}s");
    }
}