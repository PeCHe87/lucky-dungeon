using UnityEngine;

/// <summary>
/// Scene-owned <c>btnInteract</c> registration. Keep this GameObject active in the scene so
/// <see cref="Awake"/> runs; visibility is then driven by <see cref="SetVisible"/>.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerInteractButtonView : MonoBehaviour
{
    public static PlayerInteractButtonView Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                $"[{nameof(PlayerInteractButtonView)}] Duplicate on '{name}'. Destroying this instance.",
                this);
            Destroy(this);
            return;
        }

        Instance = this;
        EnsureCompanions();
        // Start hidden without clearing Instance (cleared only in OnDestroy).
        gameObject.SetActive(false);
        PlayerInteractButton.NotifyViewReady();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SetVisible(bool visible)
    {
        if (gameObject.activeSelf != visible)
            gameObject.SetActive(visible);
    }

    void EnsureCompanions()
    {
        if (GetComponent<LootInteractButtonBinder>() == null)
            gameObject.AddComponent<LootInteractButtonBinder>();

        if (GetComponent<UiBounceLoopAnimation>() == null)
            gameObject.AddComponent<UiBounceLoopAnimation>();
    }
}
