using UnityEngine;

namespace CosmicMeows.Almanac
{
    /// <summary>
    /// Handles keyboard input for toggling the Almanac UI.
    /// Supports state validation and optional game pausing.
    /// </summary>
    public class AlmanacInputController : MonoBehaviour
    {
        #region Serialized Fields
        [Header("Input Settings")]
        [Tooltip("Key to toggle the Almanac UI")]
        [SerializeField] private KeyCode toggleKey = KeyCode.Tab;

        [Header("State Validation")]
        [Tooltip("Check if player is alive before allowing UI toggle")]
        [SerializeField] private bool checkPlayerAlive = true;

        [Tooltip("Reference to player health/alive check (optional)")]
        [SerializeField] private MonoBehaviour playerController;

        [Tooltip("Name of the boolean property/field to check if player is alive")]
        [SerializeField] private string isAlivePropertyName = "isAlive";

        [Header("Game Pause Settings")]
        [Tooltip("Pause the game when Almanac is open")]
        [SerializeField] private bool pauseGameWhenOpen = true;

        [Tooltip("Allow input to be processed when game is paused")]
        [SerializeField] private bool allowInputWhenPaused = false;
        #endregion

        #region Private Fields
        private bool inputLocked = false;
        private float originalTimeScale = 1f;
        #endregion

        #region Unity Lifecycle
        private void Update()
        {
            // Check if input is allowed
            if (!CanProcessInput())
            {
                return;
            }

            // Check for toggle key press
            if (Input.GetKeyDown(toggleKey))
            {
                ToggleAlmanac();
            }
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Toggles the Almanac UI
        /// </summary>
        public void ToggleAlmanac()
        {
            if (AlmanacManager.Instance == null)
            {
                Debug.LogWarning("AlmanacInputController: AlmanacManager instance not found!");
                return;
            }

            if (!CanToggleAlmanac())
            {
                return;
            }

            // Toggle UI
            AlmanacManager.Instance.ToggleUI();

            // Handle pause state
            if (pauseGameWhenOpen)
            {
                HandlePauseState();
            }
        }

        /// <summary>
        /// Locks input processing
        /// </summary>
        public void LockInput()
        {
            inputLocked = true;
        }

        /// <summary>
        /// Unlocks input processing
        /// </summary>
        public void UnlockInput()
        {
            inputLocked = false;
        }

        /// <summary>
        /// Sets whether input is locked
        /// </summary>
        public void SetInputLocked(bool locked)
        {
            inputLocked = locked;
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Checks if input can be processed
        /// </summary>
        private bool CanProcessInput()
        {
            // Don't process if input is locked
            if (inputLocked)
            {
                return false;
            }

            // Check if paused and input not allowed when paused
            if (Time.timeScale == 0f && !allowInputWhenPaused)
            {
                // Still allow if Almanac is open (to allow closing)
                if (AlmanacManager.Instance != null && AlmanacManager.Instance.IsOpen)
                {
                    return true;
                }
                return false;
            }

            return true;
        }

        /// <summary>
        /// Checks if the Almanac can be toggled based on game state
        /// </summary>
        private bool CanToggleAlmanac()
        {
            // Check player alive state
            if (checkPlayerAlive && playerController != null)
            {
                if (!IsPlayerAlive())
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Checks if the player is alive using reflection
        /// </summary>
        private bool IsPlayerAlive()
        {
            if (playerController == null || string.IsNullOrWhiteSpace(isAlivePropertyName))
            {
                return true; // Default to true if not configured
            }

            // Try to get property
            var property = playerController.GetType().GetProperty(isAlivePropertyName);
            if (property != null && property.PropertyType == typeof(bool))
            {
                return (bool)property.GetValue(playerController);
            }

            // Try to get field
            var field = playerController.GetType().GetField(isAlivePropertyName);
            if (field != null && field.FieldType == typeof(bool))
            {
                return (bool)field.GetValue(playerController);
            }

            Debug.LogWarning($"AlmanacInputController: Could not find boolean property/field '{isAlivePropertyName}' on {playerController.GetType().Name}");
            return true; // Default to true if property not found
        }

        /// <summary>
        /// Handles game pause/unpause based on Almanac state
        /// </summary>
        private void HandlePauseState()
        {
            if (AlmanacManager.Instance.IsOpen)
            {
                // Store original time scale and pause
                originalTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                // Restore time scale
                Time.timeScale = originalTimeScale;
            }
        }
        #endregion

        #region Validation
        private void OnValidate()
        {
            if (checkPlayerAlive && playerController == null)
            {
                Debug.LogWarning("AlmanacInputController: 'Check Player Alive' is enabled but no Player Controller is assigned.", this);
            }
        }
        #endregion
    }
}
