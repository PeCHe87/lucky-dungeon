using UnityEngine;

/// <summary>
/// Executes a directed burst dash when the UI dash button registers dash intent.
/// </summary>
[RequireComponent(typeof(TopDownCharacterMovement))]
[RequireComponent(typeof(CharacterController))]
public sealed class DashJoystickDoubleTapController : MonoBehaviour
{
    [Header("Dash")]
    [SerializeField] float dashCooldown = 2f;
    [SerializeField] float dashDuration = 0.2f;
    [SerializeField] float dashSpeed = 18f;
    [SerializeField] bool requireGroundedToStartDash = true;

    [Header("References")]
    [SerializeField] FeneraxJoystickMoveIntentProvider joystickProvider;
    [SerializeField] TopDownCharacterMovement movement;
    [SerializeField] DamageInvulnerability invulnerability;
    [SerializeField] DashMotionTrailEffect trailEffect;
    [SerializeField] DashCooldownRingView cooldownRing;
    [SerializeField] PlayerEntityState playerEntityState;
    [SerializeField] PlayerStamina playerStamina;

    CharacterController _characterController;
    IDashIntentProvider _dashProvider;
    float _cooldownRemaining;

    public float DashDistance => dashSpeed * dashDuration;

    public bool IsDashAvailable =>
        (playerEntityState == null || !playerEntityState.IsInputBlocked)
        && CanAcceptDashInput()
        && IsGroundedForDash();

    void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        if (movement == null)
            movement = GetComponent<TopDownCharacterMovement>();
        if (joystickProvider == null)
            joystickProvider = GetComponent<FeneraxJoystickMoveIntentProvider>();
        if (joystickProvider != null)
            _dashProvider = joystickProvider;
        if (_dashProvider == null)
            _dashProvider = GetComponent<IDashIntentProvider>();
        if (invulnerability == null)
            invulnerability = GetComponent<DamageInvulnerability>();
        if (trailEffect == null)
            trailEffect = GetComponent<DashMotionTrailEffect>();
        if (cooldownRing == null)
            cooldownRing = GetComponent<DashCooldownRingView>();
        if (playerEntityState == null)
            playerEntityState = GetComponent<PlayerEntityState>();
        if (playerStamina == null)
            playerStamina = GetComponent<PlayerStamina>();
    }

    void Update()
    {
        if (_cooldownRemaining > 0f)
        {
            _cooldownRemaining -= Time.deltaTime;
            if (cooldownRing != null && dashCooldown > 0f)
            {
                float fill = 1f - (_cooldownRemaining / dashCooldown);
                cooldownRing.SetFill01(fill);
            }
        }
        else if (cooldownRing != null)
        {
            cooldownRing.SetFill01(1f);
        }

        if (_dashProvider != null && _dashProvider.WasDashPressedThisFrame())
            TryStartDash();
    }

    bool CanAcceptDashInput() =>
        _cooldownRemaining <= 0f && movement != null && !movement.IsDashing;

    bool IsGroundedForDash() =>
        !requireGroundedToStartDash
        || _characterController == null
        || _characterController.isGrounded;

    void TryStartDash()
    {
        if (!IsDashAvailable)
            return;

        if (playerStamina == null)
            playerStamina = GetComponent<PlayerStamina>();
        if (playerStamina != null && !playerStamina.TryConsume(playerStamina.DashStaminaCost))
            return;

        Vector3 dashDir = ResolveDashDirection();
        if (!movement.TryStartDirectedDash(dashDir, dashDuration, dashSpeed))
            return;

        _cooldownRemaining = dashCooldown;
        if (invulnerability != null)
            invulnerability.Grant(dashDuration);
        if (trailEffect != null)
            trailEffect.Play(dashDir, dashDuration);
        if (cooldownRing != null)
            cooldownRing.SetFill01(0f);
    }

    Vector3 ResolveDashDirection()
    {
        if (joystickProvider != null)
        {
            Vector2 stick = joystickProvider.GetMoveIntent();
            if (stick.sqrMagnitude > 1e-4f)
            {
                Vector3 fromStick = movement.GetHorizontalMoveDirectionFromStick(stick);
                if (fromStick.sqrMagnitude > 1e-6f)
                    return fromStick;
            }
        }

        return movement.GetFacingHorizontalDirection();
    }
}
