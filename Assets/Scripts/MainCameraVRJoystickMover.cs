using UnityEngine;
using UnityEngine.XR;

[DisallowMultipleComponent]
public class MainCameraVRJoystickMover : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float sprintMultiplier = 1.8f;
    [SerializeField] private float deadZone = 0.15f;

    [Header("Smoothing")]
    [SerializeField] private float moveSmoothTime = 0.12f;
    [SerializeField] private float lookSmoothTime = 0.08f;

    [Header("Jump")]
    [SerializeField] private KeyCode desktopJumpKey = KeyCode.Space;
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float groundedStickForce = -2f;

    [Header("Desktop Look")]
    [SerializeField] private float mouseSensitivity = 2.0f;
    [SerializeField] private float minPitch = -75f;
    [SerializeField] private float maxPitch = 75f;

    [Header("VR Turn")]
    [SerializeField] private float vrTurnSpeed = 90f;
    [SerializeField] private bool allowDesktopLookFallbackInVr = true;

    [Header("Turn Assist")]
    [SerializeField] private KeyCode turnLeftKey = KeyCode.Q;
    [SerializeField] private KeyCode turnRightKey = KeyCode.E;
    [SerializeField] private KeyCode quickTurnBackKey = KeyCode.V;
    [SerializeField] private float keyboardTurnMultiplier = 1.5f;

    [Header("Optional Overrides")]
    [SerializeField] private Transform moveRoot;
    [SerializeField] private Transform turnRoot;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private bool autoUseXrOriginRoot = true;

    [Header("Collision")]
    [SerializeField] private bool autoCreateCharacterController = true;
    [SerializeField] private float fallbackControllerHeight = 1.8f;
    [SerializeField] private float fallbackControllerRadius = 0.25f;

    private InputDevice leftHand;
    private InputDevice rightHand;
    private float desktopPitch;
    private float verticalVelocity;
    private Vector2 smoothedMoveInput;
    private Vector2 smoothedMoveInputVelocity;
    private Vector2 smoothedLookInput;
    private Vector2 smoothedLookInputVelocity;

    private void Awake()
    {
        Transform recommendedRoot = autoUseXrOriginRoot ? FindRecommendedRigRoot() : null;

        if (turnRoot == null)
        {
            turnRoot = recommendedRoot != null ? recommendedRoot : transform;
        }
        else if (recommendedRoot != null && turnRoot == transform)
        {
            turnRoot = recommendedRoot;
        }

        if (moveRoot == null)
        {
            moveRoot = recommendedRoot != null ? recommendedRoot : transform;
        }
        else if (recommendedRoot != null && moveRoot == transform)
        {
            moveRoot = recommendedRoot;
        }

        if (characterController == null && moveRoot != null)
        {
            characterController = moveRoot.GetComponent<CharacterController>();
        }

        if (characterController == null && moveRoot != null && autoCreateCharacterController)
        {
            characterController = moveRoot.gameObject.AddComponent<CharacterController>();
            ConfigureCharacterController(characterController);
        }
    }

    private Transform FindRecommendedRigRoot()
    {
        Transform parent = transform.parent;
        if (parent == null)
        {
            return null;
        }

        string parentName = parent.name.ToLowerInvariant();
        if (parentName.Contains("camera offset") && parent.parent != null)
        {
            return parent.parent;
        }

        if (parentName.Contains("xr origin"))
        {
            return parent;
        }

        return null;
    }

    private void ConfigureCharacterController(CharacterController controller)
    {
        float height = fallbackControllerHeight;
        if (transform != null && moveRoot != null)
        {
            float relativeCameraHeight = transform.position.y - moveRoot.position.y;
            if (relativeCameraHeight > 0.5f)
            {
                height = Mathf.Max(relativeCameraHeight, 1.0f);
            }
        }

        controller.height = height;
        controller.radius = fallbackControllerRadius;
        controller.center = new Vector3(0f, controller.height * 0.5f, 0f);
        controller.skinWidth = Mathf.Max(0.02f, controller.radius * 0.1f);
        controller.minMoveDistance = 0f;
        controller.slopeLimit = 60f;
        controller.stepOffset = Mathf.Min(0.35f, controller.height * 0.25f);
    }

    private void Update()
    {
        bool vrActive = XRSettings.isDeviceActive;
        EnsureDevices(vrActive);

        Vector2 desktopLookInput = GetDesktopLookInput();
        Vector2 moveInput = vrActive ? GetVRMoveInput() : GetDesktopMoveInput();
        Vector2 lookInput = vrActive ? GetVRLookInput() : desktopLookInput;

        if (vrActive && allowDesktopLookFallbackInVr && lookInput.sqrMagnitude < 0.0001f)
        {
            lookInput += desktopLookInput;
        }

        float keyboardTurnInput = GetKeyboardTurnInput();
        lookInput.x += keyboardTurnInput;

        moveInput = Vector2.SmoothDamp(smoothedMoveInput, moveInput, ref smoothedMoveInputVelocity, moveSmoothTime);
        smoothedMoveInput = moveInput;

        lookInput = Vector2.SmoothDamp(smoothedLookInput, lookInput, ref smoothedLookInputVelocity, lookSmoothTime);
        smoothedLookInput = lookInput;

        if (Input.GetKeyDown(quickTurnBackKey))
        {
            QuickTurnBack();
        }

        bool useVrTurn = vrActive && (!allowDesktopLookFallbackInVr || rightHand.isValid);

        if (useVrTurn)
        {
            ApplyVRTurn(lookInput.x);
        }
        else
        {
            ApplyDesktopLook(lookInput);
        }

        bool jumpPressed = !vrActive && Input.GetKeyDown(desktopJumpKey);
        ApplyMovement(moveInput, vrActive, jumpPressed);
    }

    private float GetKeyboardTurnInput()
    {
        float value = 0f;
        if (Input.GetKey(turnLeftKey) || Input.GetKey(KeyCode.LeftArrow))
        {
            value -= 1f;
        }

        if (Input.GetKey(turnRightKey) || Input.GetKey(KeyCode.RightArrow))
        {
            value += 1f;
        }

        return value * keyboardTurnMultiplier;
    }

    private void QuickTurnBack()
    {
        if (turnRoot == null)
        {
            return;
        }

        turnRoot.Rotate(Vector3.up * 180f, Space.World);
    }

    private void EnsureDevices(bool vrActive)
    {
        if (!vrActive)
        {
            return;
        }

        if (!leftHand.isValid)
        {
            leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        }

        if (!rightHand.isValid)
        {
            rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        }
    }

    private Vector2 GetDesktopMoveInput()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
    }

    private Vector2 GetDesktopLookInput()
    {
        float x = Input.GetAxis("Mouse X") * mouseSensitivity;
        float y = Input.GetAxis("Mouse Y") * mouseSensitivity;
        return new Vector2(x, y);
    }

    private Vector2 GetVRMoveInput()
    {
        if (leftHand.isValid && leftHand.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 leftAxis))
        {
            return ApplyDeadZone(leftAxis, deadZone);
        }

        if (rightHand.isValid && rightHand.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 rightAxis))
        {
            return ApplyDeadZone(rightAxis, deadZone);
        }

        return Vector2.zero;
    }

    private Vector2 GetVRLookInput()
    {
        if (rightHand.isValid && rightHand.TryGetFeatureValue(CommonUsages.secondary2DAxis, out Vector2 lookAxis))
        {
            return ApplyDeadZone(lookAxis, deadZone);
        }

        if (rightHand.isValid && rightHand.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 fallbackAxis))
        {
            return ApplyDeadZone(fallbackAxis, deadZone);
        }

        return Vector2.zero;
    }

    private static Vector2 ApplyDeadZone(Vector2 value, float threshold)
    {
        return value.magnitude < threshold ? Vector2.zero : value;
    }

    private void ApplyDesktopLook(Vector2 lookInput)
    {
        if (turnRoot == null)
        {
            return;
        }

        turnRoot.Rotate(Vector3.up * lookInput.x, Space.World);

        desktopPitch -= lookInput.y;
        desktopPitch = Mathf.Clamp(desktopPitch, minPitch, maxPitch);

        if (turnRoot == transform)
        {
            Vector3 current = transform.eulerAngles;
            transform.rotation = Quaternion.Euler(desktopPitch, current.y, current.z);
            return;
        }

        transform.localRotation = Quaternion.Euler(desktopPitch, 0f, 0f);
    }

    private void ApplyVRTurn(float turnX)
    {
        if (turnRoot == null || Mathf.Abs(turnX) < deadZone)
        {
            return;
        }

        float yaw = turnX * vrTurnSpeed * Time.deltaTime;
        turnRoot.Rotate(Vector3.up * yaw, Space.World);
    }

    private void ApplyMovement(Vector2 moveInput, bool vrActive, bool jumpPressed)
    {
        if (moveRoot == null)
        {
            return;
        }

        Transform basis = turnRoot != null ? turnRoot : transform;
        Vector3 forward = Vector3.ProjectOnPlane(basis.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(basis.right, Vector3.up).normalized;
        Vector3 direction = (right * moveInput.x) + (forward * moveInput.y);
        direction = Vector3.ClampMagnitude(direction, 1f);

        float speed = moveSpeed;
        if (!vrActive && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
        {
            speed *= sprintMultiplier;
        }

        Vector3 delta = direction * speed * Time.deltaTime;
        if (characterController != null && characterController.enabled)
        {
            bool isGrounded = characterController.isGrounded;
            if (isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundedStickForce;
            }

            if (jumpPressed && isGrounded)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalVelocity += gravity * Time.deltaTime;
            delta.y = verticalVelocity * Time.deltaTime;

            CollisionFlags flags = characterController.Move(delta);
            if ((flags & CollisionFlags.Below) != 0 && verticalVelocity < 0f)
            {
                verticalVelocity = groundedStickForce;
            }

            return;
        }

        if (jumpPressed)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;
        delta.y = verticalVelocity * Time.deltaTime;
        moveRoot.position += delta;
    }
}