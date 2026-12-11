using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Attach to any GameObject that must survive scene loads (e.g. MusicManager, LevelLoader).
///
/// Set a unique persistenceId in the Inspector. When a new scene loads and a duplicate
/// object with the same id is created, the duplicate is immediately destroyed so the
/// original persisted object is the only one running.
///
/// persistInScenes semantics:
///   - Empty list  → persist in ALL scenes (DontDestroyOnLoad forever).
///   - Non-empty   → persist only while the active scene's name is in the list.
///                   When a scene outside the list loads, the object self-destroys.
///
/// Runs at execution order -100 so it fires before all normal Awake() calls, letting
/// other components on the same GameObject bail out early via their own Instance checks.
/// </summary>
[DefaultExecutionOrder(-100)]
public class PersistAcrossScenes : MonoBehaviour
{
    [Tooltip("Unique string ID for this persistent object. Must not match any other persistent object's ID.")]
    public string persistenceId;

    [Tooltip("Leave empty to persist in ALL scenes. If populated, the object only lives while the active scene is one of these — it self-destroys on any other scene load.")]
    public List<string> persistInScenes = new List<string>();

    private static readonly Dictionary<string, PersistAcrossScenes> _registry =
        new Dictionary<string, PersistAcrossScenes>();

    private bool subscribedToSceneLoaded;

    void Awake()
    {
        if (string.IsNullOrEmpty(persistenceId))
        {
            persistenceId = gameObject.name;
            Debug.LogWarning($"[PersistAcrossScenes] No persistenceId set on '{gameObject.name}'. Defaulting to object name — make sure it's unique.");
        }

        string currentScene = SceneManager.GetActiveScene().name;
        bool shouldPersist = persistInScenes.Count == 0 || persistInScenes.Contains(currentScene);

        if (!shouldPersist)
        {
            // Spawned in a scene that isn't in the allow-list — live as a
            // normal per-scene object (no registration, no DontDestroyOnLoad).
            return;
        }

        if (_registry.TryGetValue(persistenceId, out PersistAcrossScenes existing))
        {
            if (existing != null && existing != this)
            {
                // A live instance from a previous scene already exists — destroy this duplicate.
                Destroy(gameObject);
                return;
            }

            // Stored reference is stale (destroyed externally); reclaim the slot.
            _registry.Remove(persistenceId);
        }

        _registry[persistenceId] = this;
        DontDestroyOnLoad(gameObject);

        // Only subscribe to scene-load events when this instance has a scoped
        // allow-list. Global persisters (empty list) have nothing to check.
        if (persistInScenes.Count > 0)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            subscribedToSceneLoaded = true;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Only react to single-scene loads, not additive ones — additive loads
        // don't change the active scene and shouldn't unload a persister.
        if (mode != LoadSceneMode.Single) return;

        if (!persistInScenes.Contains(scene.name))
        {
            // New scene is outside this persister's allow-list — tear down.
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        if (subscribedToSceneLoaded)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            subscribedToSceneLoaded = false;
        }

        // Unregister only if we are the registered owner.
        if (_registry.TryGetValue(persistenceId, out PersistAcrossScenes registered) && registered == this)
            _registry.Remove(persistenceId);
    }
}
