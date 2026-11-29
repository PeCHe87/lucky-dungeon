using UnityEngine;

[DisallowMultipleComponent]
public sealed class ThirdPersonFollowCamera : MonoBehaviour
{
    [Tooltip("World-space target whose position the camera follows.")]
    public Transform FollowTarget;

    [Min(0f)]
    [Tooltip("Length of the trailing offset before applying Pitch.")]
    public float Distance = 7f;

    [Tooltip("Additional world-space height above the Follow Target.")]
    public float Height = 4f;

    [Range(-80f, 80f)]
    [Tooltip("Raises or lowers the trailing offset around the world X axis. The camera does not orbit with target rotation.")]
    public float Pitch = 25f;

    [Min(0f)]
    [Tooltip("Camera response rate. Higher values follow more quickly; zero snaps to the target.")]
    public float FollowSmoothness = 5f;

    [Tooltip("World-space offset from the Follow Target position that the camera looks at.")]
    public Vector3 LookAtOffset = new Vector3(0f, 1.4f, 0f);

    private bool initialized;

    private void LateUpdate()
    {
        if (FollowTarget == null)
        {
            return;
        }

        Vector3 targetPosition = FollowTarget.position;
        Vector3 trailingOffset = Quaternion.Euler(Pitch, 0f, 0f) * (Vector3.back * Distance);
        Vector3 desiredPosition = targetPosition + trailingOffset + Vector3.up * Height;
        Vector3 lookAtPosition = targetPosition + LookAtOffset;
        Vector3 lookDirection = lookAtPosition - desiredPosition;

        if (lookDirection.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Quaternion desiredRotation = Quaternion.LookRotation(lookDirection, Vector3.up);

        if (!initialized || FollowSmoothness <= 0f)
        {
            transform.position = desiredPosition;
            transform.rotation = desiredRotation;
            initialized = true;
            return;
        }

        float blend = 1f - Mathf.Exp(-FollowSmoothness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, blend);
    }
}
