using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Trigger zone that shows world-space exit UI and <c>btnInteract</c> while the player overlaps.
/// Pressing interact loads the Unity scene named by <see cref="levelId"/>.
/// </summary>
[RequireComponent(typeof(Collider))]
public sealed class LevelExitArea : MonoBehaviour
{
    static int s_playerLayer = -1;
    static int s_exitProximityCount;
    static LevelExitArea s_currentExit;

    [Header("Destination")]
    [Tooltip("Unity scene name to load (must be in Build Settings), e.g. level_0.")]
    [SerializeField] string levelId;

    [Header("UI")]
    [Tooltip("World-space exit UI root. Shown only while the player is in the trigger.")]
    [SerializeField] GameObject uiRoot;

    Collider _triggerCollider;
    int _playerOverlapCount;
    bool _reportedExitInteract;

    public string LevelId => levelId;
    public static LevelExitArea CurrentExit => s_currentExit;

    void Awake()
    {
        _triggerCollider = GetComponent<Collider>();
        EnsureTriggerCollider();
        ResolveUiRoot();
        SetUiVisible(false);
    }

    void OnDisable()
    {
        _playerOverlapCount = 0;
        UpdateExitInteract(false);
        SetUiVisible(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsPlayerCollider(other))
            return;

        _playerOverlapCount++;
        RefreshPrompt();
    }

    void OnTriggerExit(Collider other)
    {
        if (!IsPlayerCollider(other))
            return;

        if (_playerOverlapCount > 0)
            _playerOverlapCount--;

        RefreshPrompt();
    }

    /// <summary>
    /// Loads the scene named by <see cref="levelId"/> while the player is overlapping.
    /// </summary>
    public bool TryExit()
    {
        if (!isActiveAndEnabled)
            return false;

        if (_playerOverlapCount <= 0)
            return false;

        if (string.IsNullOrEmpty(levelId))
        {
            Debug.LogWarning($"[{nameof(LevelExitArea)}] No levelId configured on '{name}'.", this);
            return false;
        }

        SceneManager.LoadScene(levelId);
        return true;
    }

    void RefreshPrompt()
    {
        bool inRange = isActiveAndEnabled && _playerOverlapCount > 0;
        SetUiVisible(inRange);
        UpdateExitInteract(inRange);
    }

    void SetUiVisible(bool visible)
    {
        ResolveUiRoot();
        if (uiRoot != null && uiRoot.activeSelf != visible)
            uiRoot.SetActive(visible);
    }

    void ResolveUiRoot()
    {
        if (uiRoot != null)
            return;

        Transform ui = transform.Find("ui");
        if (ui != null)
            uiRoot = ui.gameObject;
    }

    void UpdateExitInteract(bool canExit)
    {
        if (_reportedExitInteract == canExit)
        {
            if (canExit)
                s_currentExit = this;
            return;
        }

        if (_reportedExitInteract)
        {
            if (s_exitProximityCount > 0)
                s_exitProximityCount--;

            if (s_currentExit == this)
                s_currentExit = null;
        }

        if (canExit)
        {
            s_exitProximityCount++;
            s_currentExit = this;
        }

        _reportedExitInteract = canExit;
        PlayerInteractButton.SetLevelExitAvailable(s_exitProximityCount > 0);
    }

    void EnsureTriggerCollider()
    {
        if (_triggerCollider == null)
            _triggerCollider = GetComponent<Collider>();

        if (_triggerCollider != null && !_triggerCollider.isTrigger)
            Debug.LogWarning($"[{nameof(LevelExitArea)}] Collider on '{name}' should be a trigger.", this);
    }

    static bool IsPlayerCollider(Collider other)
    {
        if (other == null)
            return false;

        if (s_playerLayer < 0)
            s_playerLayer = LayerMask.NameToLayer("Player");

        return s_playerLayer >= 0 && other.gameObject.layer == s_playerLayer;
    }
}
