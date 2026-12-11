using UnityEngine;

/// <summary>
/// Ensures all persistent managers exist exactly once across every scene.
///
/// SETUP:
/// 1. In ONE scene, build a "PersistentManagers" root with children:
///       MusicManager, LevelLoader, PauseMenuManager (+canvas),
///       DialogueManager (+canvas), ExperienceManager
/// 2. Add PersistAcrossScenes to that root (set a unique persistenceId).
/// 3. Drag the root into Project panel to create a prefab.
/// 4. In EVERY scene, add an empty GameObject with this script
///    and assign the prefab.
///
/// Now you never copy-paste managers again — the prefab spawns once
/// and survives every scene load.
/// </summary>
[DefaultExecutionOrder(-300)] // Before PersistAcrossScenes (-100) and manager Awakes
public class GameBootstrapper : MonoBehaviour
{
    [Tooltip("Drag your PersistentManagers prefab here.")]
    public GameObject persistentManagersPrefab;

    private static bool _initialized;

    void Awake()
    {
        if (_initialized) return;

        if (persistentManagersPrefab != null)
        {
            Instantiate(persistentManagersPrefab);
            _initialized = true;
            Debug.Log("[GameBootstrapper] Spawned PersistentManagers.");
        }
        else
        {
            Debug.LogError("[GameBootstrapper] No prefab assigned!");
        }
    }

    // Reset on domain reload (entering Play mode again in editor)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() => _initialized = false;
}
