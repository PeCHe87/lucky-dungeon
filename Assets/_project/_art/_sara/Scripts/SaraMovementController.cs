using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Camera-relative third-person movement controller driving Sara's locomotion Animator parameters.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class SaraMovementController : MonoBehaviour
{
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
    private static readonly int WalkAnimSpeedHash = Animator.StringToHash("WalkAnimSpeed");
    private static readonly int RunAnimSpeedHash = Animator.StringToHash("RunAnimSpeed");

    public InputActionAsset InputActions;
    [Min(0f)] public float WalkSpeed = 1.8f;
    [Min(0f)] public float RunSpeed = 5.0f;
    [Min(0f)] public float RotationSpeed = 540f;
    [Min(0f)] public float RunRotationSpeed = 720f;
    [Min(0f)] public float Acceleration = 12f;
    [Min(0f)] public float Deceleration = 14f;
    [Min(0f)] public float AnimatorSpeedDampTime = 0.05f;

    [Header("Turn & Anti-Slide Tuning")]
    [Min(0f)] public float SharpTurnRotationSpeed = 1080f;
    [Min(0f)] public float TurnDeceleration = 34f;
    [Range(0f, 180f)] public float SharpTurnMinAngle = 50f;
    [Range(0f, 180f)] public float SharpTurnMaxAngle = 130f;
    [Range(0.1f, 1f)] public float MinWalkAnimSpeed = 0.55f;
    [Range(1f, 2f)] public float MaxWalkAnimSpeed = 1.35f;
    [Range(0.1f, 1f)] public float MinRunAnimSpeed = 0.45f;
    [Range(1f, 2f)] public float MaxRunAnimSpeed = 1.15f;

    private CharacterController characterController;
    private Animator animator;
    private InputAction moveAction;
    private InputAction sprintAction;
    private float currentSpeed;
    private float verticalVelocity;
    private bool hasWalkAnimSpeedParam;
    private bool hasRunAnimSpeedParam;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            DetectOptionalAnimatorParameters();
        }

        CacheInputActions();
    }

    private void DetectOptionalAnimatorParameters()
    {
        hasWalkAnimSpeedParam = false;
        hasRunAnimSpeedParam = false;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.type != AnimatorControllerParameterType.Float)
            {
                continue;
            }

            if (param.nameHash == WalkAnimSpeedHash)
            {
                hasWalkAnimSpeedParam = true;
            }
            else if (param.nameHash == RunAnimSpeedHash)
            {
                hasRunAnimSpeedParam = true;
            }
        }
    }

    private void OnEnable()
    {
        CacheInputActions();
        moveAction?.Enable();
        sprintAction?.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        sprintAction?.Disable();
        currentSpeed = 0f;
    }

    private void CacheInputActions()
    {
        if (InputActions == null)
        {
            return;
        }

        moveAction = InputActions.FindAction("Player/Move");
        sprintAction = InputActions.FindAction("Player/Sprint");
    }

    private void Update()
    {
        Vector2 input = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        Camera activeCamera = Camera.main;
        Vector3 forward = activeCamera != null ? activeCamera.transform.forward : Vector3.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.forward;
        }
        else
        {
            forward.Normalize();
        }

        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 moveDirection = forward * input.y + right * input.x;

        if (moveDirection.sqrMagnitude > 1f)
        {
            moveDirection.Normalize();
        }

        float moveAmount = moveDirection.magnitude;
        bool isMoving = moveAmount > 0.01f;
        bool isRunning = isMoving && sprintAction != null && sprintAction.IsPressed();

        if (isMoving)
        {
            float turnAngle = Vector3.Angle(transform.forward, moveDirection);
            float turnFactor = Mathf.InverseLerp(SharpTurnMinAngle, SharpTurnMaxAngle, turnAngle);
            float baseRotSpeed = isRunning ? RunRotationSpeed : RotationSpeed;
            float rotSpeed = Mathf.Lerp(baseRotSpeed, Mathf.Max(baseRotSpeed, SharpTurnRotationSpeed), turnFactor);

            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotSpeed * Time.deltaTime);

            float postTurnAngle = Vector3.Angle(transform.forward, moveDirection);
            float postTurnFactor = Mathf.InverseLerp(SharpTurnMinAngle, SharpTurnMaxAngle, postTurnAngle);
            float alignmentSpeedScale = 1f - postTurnFactor;
            float targetSpeed = (isRunning ? RunSpeed : WalkSpeed) * moveAmount * alignmentSpeedScale;
            float rate = targetSpeed < currentSpeed
                ? Mathf.Max(Deceleration, Mathf.Lerp(Deceleration, TurnDeceleration, postTurnFactor))
                : Acceleration;

            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.deltaTime);
        }
        else
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, Deceleration * Time.deltaTime);
        }

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        else
        {
            verticalVelocity += Physics.gravity.y * Time.deltaTime;
        }

        Vector3 horizontalVelocity = transform.forward * currentSpeed;
        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);

        if (animator != null)
        {
            float targetAnimSpeed = isMoving ? moveAmount : 0f;
            if (AnimatorSpeedDampTime > 0f)
            {
                animator.SetFloat(SpeedHash, targetAnimSpeed, AnimatorSpeedDampTime, Time.deltaTime);
                if (!isMoving && animator.GetFloat(SpeedHash) < 0.005f)
                {
                    animator.SetFloat(SpeedHash, 0f);
                }
            }
            else
            {
                animator.SetFloat(SpeedHash, targetAnimSpeed);
            }

            if (isMoving)
            {
                // Keep IsRunning intact when stopping so Run blends directly to Idle instead of detouring via Walk.
                animator.SetBool(IsRunningHash, isRunning);
            }

            if (hasWalkAnimSpeedParam)
            {
                float walkRate = WalkSpeed > 0.01f
                    ? Mathf.Clamp(currentSpeed / WalkSpeed, MinWalkAnimSpeed, MaxWalkAnimSpeed)
                    : 1f;
                animator.SetFloat(WalkAnimSpeedHash, walkRate);
            }

            if (hasRunAnimSpeedParam)
            {
                float runRate = RunSpeed > 0.01f
                    ? Mathf.Clamp(currentSpeed / RunSpeed, MinRunAnimSpeed, MaxRunAnimSpeed)
                    : 1f;
                animator.SetFloat(RunAnimSpeedHash, runRate);
            }
        }
    }
}
