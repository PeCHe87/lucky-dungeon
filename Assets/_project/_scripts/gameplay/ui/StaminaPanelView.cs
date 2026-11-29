using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD stamina bar bound to the player's <see cref="PlayerStamina"/>.
/// Updates the nested <c>fillProgress</c> Slider when stamina is consumed or regenerated.
/// </summary>
public sealed class StaminaPanelView : MonoBehaviour
{
    const string FillProgressChildName = "fillProgress";

    [SerializeField] PlayerStamina playerStamina;
    [SerializeField] Slider fillProgress;

    void Awake()
    {
        ResolveReferences();
    }

    void OnEnable()
    {
        ResolveReferences();
        if (playerStamina != null)
            playerStamina.StaminaChanged += OnStaminaChanged;

        Refresh();
    }

    void OnDisable()
    {
        if (playerStamina != null)
            playerStamina.StaminaChanged -= OnStaminaChanged;
    }

    void Start()
    {
        ResolveReferences();
        if (playerStamina != null)
        {
            playerStamina.StaminaChanged -= OnStaminaChanged;
            playerStamina.StaminaChanged += OnStaminaChanged;
        }

        Refresh();
    }

    void OnStaminaChanged() => Refresh();

    void Refresh()
    {
        if (fillProgress == null)
            return;

        float ratio = playerStamina != null ? playerStamina.Normalized : 0f;
        fillProgress.SetValueWithoutNotify(ratio);
    }

    void ResolveReferences()
    {
        if (playerStamina == null)
        {
            PlayerEntityState playerState = FindFirstObjectByType<PlayerEntityState>();
            if (playerState != null)
                playerStamina = playerState.GetComponent<PlayerStamina>();
        }

        if (fillProgress == null)
        {
            Transform fillTransform = transform.Find(FillProgressChildName);
            if (fillTransform != null)
                fillProgress = fillTransform.GetComponent<Slider>();
        }

        if (fillProgress == null)
            fillProgress = GetComponentInChildren<Slider>(true);

        if (fillProgress != null)
        {
            fillProgress.minValue = 0f;
            fillProgress.maxValue = 1f;
            fillProgress.interactable = false;
        }
    }
}
