using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Camera yaw pivot around the follow target (player stays centered).
/// Inspector <see cref="sliderEnabled"/> switches between a centered slider and
/// left/right hold buttons (<see cref="UiLevelRotateHoldButton"/>).
/// Slider mode rotates only while the handle is dragged; release snaps to center and stops.
/// </summary>
public sealed class UiLevelRotator : MonoBehaviour
{
    const string SliderChildName = "slider";
    const string LeftButtonChildName = "btn_rotateLeft";
    const string RightButtonChildName = "btn_rotateRight";
    const float SliderDeadzone = 0.02f;
    const float SliderCenterValue = 0.5f;

    [SerializeField] ArcheroStyleCameraFollow cameraFollow;
    [Tooltip("Degrees per second at full deflection (hold button or slider at end).")]
    [SerializeField] float rotationSpeedDegreesPerSecond = 90f;

    [Header("Control mode")]
    [Tooltip("When enabled, shows the slider and hides the left/right hold buttons.")]
    [SerializeField] bool sliderEnabled = true;
    [SerializeField] Slider rotationSlider;
    [SerializeField] GameObject rotateLeftButton;
    [SerializeField] GameObject rotateRightButton;

    float _holdDirection;
    float _sliderDirection;
    bool _sliderDragging;

    void Awake()
    {
        if (cameraFollow == null)
            cameraFollow = FindFirstObjectByType<ArcheroStyleCameraFollow>();

        ResolveReferences();
        EnsureSliderDragRelay();
        ApplyControlMode();
    }

    void OnEnable()
    {
        ResolveReferences();
        EnsureSliderDragRelay();
        if (rotationSlider != null)
            rotationSlider.onValueChanged.AddListener(OnSliderValueChanged);

        StopSliderRotation(resetHandle: false);
    }

    void OnDisable()
    {
        if (rotationSlider != null)
            rotationSlider.onValueChanged.RemoveListener(OnSliderValueChanged);

        StopSliderRotation(resetHandle: false);
    }

    void OnValidate()
    {
        ResolveReferences();
        ApplyControlMode();
    }

    void Update()
    {
        if (cameraFollow == null)
            return;

        float direction = sliderEnabled ? _sliderDirection : _holdDirection;
        if (Mathf.Approximately(direction, 0f))
            return;

        cameraFollow.AddYawDegrees(direction * rotationSpeedDegreesPerSecond * Time.deltaTime);
    }

    public void BeginHold(float direction)
    {
        if (sliderEnabled || Mathf.Approximately(direction, 0f))
            return;
        _holdDirection = Mathf.Sign(direction);
    }

    public void EndHold(float direction)
    {
        if (sliderEnabled || Mathf.Approximately(direction, 0f))
            return;

        // Only clear if this release matches the active hold direction.
        if (Mathf.Sign(direction) == Mathf.Sign(_holdDirection))
            _holdDirection = 0f;
    }

    internal void BeginSliderDrag()
    {
        if (!sliderEnabled)
            return;

        _sliderDragging = true;
        if (rotationSlider != null)
            _sliderDirection = DirectionFromSliderValue(rotationSlider.value);
    }

    internal void EndSliderDrag()
    {
        if (!_sliderDragging)
            return;

        StopSliderRotation(resetHandle: true);
    }

    void OnSliderValueChanged(float value)
    {
        if (!sliderEnabled || !_sliderDragging)
            return;

        _sliderDirection = DirectionFromSliderValue(value);
    }

    void ApplyControlMode()
    {
        if (rotationSlider != null)
            rotationSlider.gameObject.SetActive(sliderEnabled);

        if (rotateLeftButton != null)
            rotateLeftButton.SetActive(!sliderEnabled);

        if (rotateRightButton != null)
            rotateRightButton.SetActive(!sliderEnabled);

        if (sliderEnabled)
        {
            _holdDirection = 0f;
            StopSliderRotation(resetHandle: true);
        }
        else
        {
            StopSliderRotation(resetHandle: true);
        }
    }

    void StopSliderRotation(bool resetHandle)
    {
        _sliderDragging = false;
        _sliderDirection = 0f;

        if (resetHandle && rotationSlider != null)
            rotationSlider.SetValueWithoutNotify(SliderCenterValue);
    }

    static float DirectionFromSliderValue(float value)
    {
        float direction = (value - SliderCenterValue) * 2f;
        return Mathf.Abs(direction) <= SliderDeadzone ? 0f : Mathf.Clamp(direction, -1f, 1f);
    }

    void EnsureSliderDragRelay()
    {
        if (rotationSlider == null)
            return;

        SliderDragRelay relay = rotationSlider.GetComponent<SliderDragRelay>();
        if (relay == null)
            relay = rotationSlider.gameObject.AddComponent<SliderDragRelay>();

        relay.Bind(this);
    }

    void ResolveReferences()
    {
        if (rotationSlider == null)
        {
            Transform sliderTransform = transform.Find(SliderChildName);
            if (sliderTransform != null)
                rotationSlider = sliderTransform.GetComponent<Slider>();
        }

        if (rotateLeftButton == null)
        {
            Transform left = transform.Find(LeftButtonChildName);
            if (left != null)
                rotateLeftButton = left.gameObject;
        }

        if (rotateRightButton == null)
        {
            Transform right = transform.Find(RightButtonChildName);
            if (right != null)
                rotateRightButton = right.gameObject;
        }
    }

    /// <summary>
    /// Forwards slider pointer drag lifecycle to <see cref="UiLevelRotator"/>.
    /// </summary>
    sealed class SliderDragRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IEndDragHandler
    {
        UiLevelRotator _owner;

        public void Bind(UiLevelRotator owner)
        {
            _owner = owner;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_owner != null)
                _owner.BeginSliderDrag();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_owner != null)
                _owner.EndSliderDrag();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_owner != null)
                _owner.EndSliderDrag();
        }
    }
}
