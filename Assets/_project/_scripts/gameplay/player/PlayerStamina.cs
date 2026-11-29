using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Player stamina pool: consumed by actions (dash, melee).
/// Regen delay requires Idle; once refill has started it continues while moving (Idle/Walk/Run).
/// Max and regen rate support future bonuses via AddMaxBonus / AddRegenBonus.
/// </summary>
public sealed class PlayerStamina : MonoBehaviour
{
    const string DefaultNoStaminaUiName = "ui_NoStamina";

    [Header("Pool")]
    [SerializeField, Min(0.01f)] float baseMaxStamina = 100f;
    [SerializeField, Min(0f)] float baseRegenPerSecond = 20f;
    [Tooltip("Seconds to wait while Idle before stamina starts regenerating.")]
    [SerializeField, Min(0f)] float regenDelaySeconds = 1f;

    [Header("Action costs")]
    [SerializeField, Min(0f)] float dashStaminaCost = 25f;

    [Header("Insufficient feedback")]
    [Tooltip("Shown briefly when an action fails due to insufficient stamina.")]
    [SerializeField] GameObject noStaminaUi;
    [Tooltip("Seconds to keep ui_NoStamina visible after an insufficient attempt.")]
    [SerializeField, Min(0.01f)] float noStaminaDisplayDuration = 1.25f;

    [Header("References")]
    [SerializeField] PlayerEntityState playerEntityState;

    [Header("Debug")]
    [SerializeField] bool logInsufficient = true;

    float _currentStamina;
    float _maxBonus;
    float _regenBonus;
    float _regenDelayRemaining;
    bool _regenActive;
    Coroutine _noStaminaHideRoutine;

    public float CurrentStamina => _currentStamina;
    public float MaxStamina => Mathf.Max(0.01f, baseMaxStamina + _maxBonus);
    public float Normalized => MaxStamina > 0f ? Mathf.Clamp01(_currentStamina / MaxStamina) : 0f;
    public float RegenPerSecond => Mathf.Max(0f, baseRegenPerSecond + _regenBonus);
    public float RegenDelaySeconds => regenDelaySeconds;
    public float DashStaminaCost => dashStaminaCost;

    /// <summary>Fired whenever current or max stamina changes.</summary>
    public event Action StaminaChanged;

    /// <summary>Fired when an action is denied due to insufficient stamina.</summary>
    public event Action StaminaInsufficient;

    void Awake()
    {
        if (playerEntityState == null)
            playerEntityState = GetComponent<PlayerEntityState>();

        ResolveNoStaminaUi();
        SetNoStaminaUiVisible(false);

        _currentStamina = MaxStamina;
        ResetRegenGate();
    }

    void OnDisable()
    {
        StopNoStaminaHideRoutine();
        SetNoStaminaUiVisible(false);
    }

    void Update()
    {
        if (_currentStamina >= MaxStamina)
        {
            ResetRegenGate();
            return;
        }

        PlayerEntityStateKind state = playerEntityState != null
            ? playerEntityState.Current
            : PlayerEntityStateKind.Idle;

        if (_regenActive)
        {
            if (!AllowsOngoingRegen(state))
            {
                ResetRegenGate();
                return;
            }

            ApplyRegen(Time.deltaTime);
            return;
        }

        // Delay only counts down while Idle; moving before start cancels progress.
        if (state != PlayerEntityStateKind.Idle)
        {
            _regenDelayRemaining = regenDelaySeconds;
            return;
        }

        if (_regenDelayRemaining > 0f)
        {
            _regenDelayRemaining -= Time.deltaTime;
            return;
        }

        _regenActive = true;
        ApplyRegen(Time.deltaTime);
    }

    public bool CanAfford(float amount) =>
        amount <= 0f || _currentStamina >= amount;

    /// <summary>
    /// Attempts to spend stamina. On failure raises <see cref="StaminaInsufficient"/> and leaves the pool unchanged.
    /// </summary>
    public bool TryConsume(float amount)
    {
        if (amount <= 0f)
            return true;

        if (_currentStamina < amount)
        {
            RaiseInsufficient();
            return false;
        }

        _currentStamina -= amount;
        ResetRegenGate();
        StaminaChanged?.Invoke();
        return true;
    }

    public void AddMaxBonus(float amount)
    {
        if (Mathf.Approximately(amount, 0f))
            return;

        _maxBonus += amount;
        _currentStamina = Mathf.Clamp(_currentStamina, 0f, MaxStamina);
        if (amount > 0f)
            _currentStamina = Mathf.Min(_currentStamina + amount, MaxStamina);
        StaminaChanged?.Invoke();
    }

    public void AddRegenBonus(float amount)
    {
        if (Mathf.Approximately(amount, 0f))
            return;

        _regenBonus += amount;
    }

    public void ClearBonuses()
    {
        _maxBonus = 0f;
        _regenBonus = 0f;
        _currentStamina = Mathf.Clamp(_currentStamina, 0f, MaxStamina);
        StaminaChanged?.Invoke();
    }

    public void SetCurrentStamina(float value)
    {
        float clamped = Mathf.Clamp(value, 0f, MaxStamina);
        if (Mathf.Approximately(clamped, _currentStamina))
            return;

        _currentStamina = clamped;
        StaminaChanged?.Invoke();
    }

    void ApplyRegen(float deltaTime)
    {
        float regen = RegenPerSecond * deltaTime;
        if (regen <= 0f)
            return;

        float before = _currentStamina;
        _currentStamina = Mathf.Min(_currentStamina + regen, MaxStamina);
        if (!Mathf.Approximately(before, _currentStamina))
            StaminaChanged?.Invoke();
    }

    void ResetRegenGate()
    {
        _regenActive = false;
        _regenDelayRemaining = regenDelaySeconds;
    }

    static bool AllowsOngoingRegen(PlayerEntityStateKind state) =>
        state == PlayerEntityStateKind.Idle
        || state == PlayerEntityStateKind.Walking
        || state == PlayerEntityStateKind.Running;

    void RaiseInsufficient()
    {
        if (logInsufficient)
            Debug.Log($"[PlayerStamina] Not enough stamina (current={_currentStamina:0.#} / max={MaxStamina:0.#}).", this);

        ShowNoStaminaUi();
        StaminaInsufficient?.Invoke();
    }

    void ShowNoStaminaUi()
    {
        ResolveNoStaminaUi();
        if (noStaminaUi == null)
            return;

        SetNoStaminaUiVisible(true);
        StopNoStaminaHideRoutine();
        _noStaminaHideRoutine = StartCoroutine(HideNoStaminaAfterDelay());
    }

    IEnumerator HideNoStaminaAfterDelay()
    {
        yield return new WaitForSeconds(noStaminaDisplayDuration);
        _noStaminaHideRoutine = null;
        SetNoStaminaUiVisible(false);
    }

    void StopNoStaminaHideRoutine()
    {
        if (_noStaminaHideRoutine == null)
            return;

        StopCoroutine(_noStaminaHideRoutine);
        _noStaminaHideRoutine = null;
    }

    void SetNoStaminaUiVisible(bool visible)
    {
        if (noStaminaUi != null && noStaminaUi.activeSelf != visible)
            noStaminaUi.SetActive(visible);
    }

    void ResolveNoStaminaUi()
    {
        if (noStaminaUi != null)
            return;

        Transform found = transform.Find(DefaultNoStaminaUiName);
        if (found == null)
            found = FindChildByName(transform, DefaultNoStaminaUiName);
        if (found != null)
            noStaminaUi = found.gameObject;
    }

    static Transform FindChildByName(Transform root, string childName)
    {
        if (root == null || string.IsNullOrEmpty(childName))
            return null;
        if (root.name == childName)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildByName(root.GetChild(i), childName);
            if (found != null)
                return found;
        }
        return null;
    }
}
