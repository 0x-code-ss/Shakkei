using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraRoot;
    [SerializeField] private Transform playerCamera;

    [Header("Look Settings")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float lookSmoothTime = 0.01f;
    [SerializeField] private float maxLookAngle = 85f;

    [Header("Movement & Momentum")]
    [SerializeField] private float walkSpeed = 6f;
    [SerializeField] private float sprintSpeed = 10f;
    [SerializeField] private float groundAcceleration = 45f;
    [SerializeField] private float groundDeceleration = 35f;
    [SerializeField] private float airAcceleration = 12f;
    [SerializeField] private float airDrag = 2f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 1.6f;
    [SerializeField] private float timetoJumpApex = 0.4f;
    [SerializeField] private float fallGravityMultiplier = 1.6f;

    [Header("View Bobbing & Landing Spring")]
    [SerializeField] private float strideLength = 2.4f;
    [SerializeField] private float bobHorizontalAmplitude = 0.04f;
    [SerializeField] private float bobVerticalAmplitude = 0.045f;
    [SerializeField] private float bobSmoothSpeed = 10f;
    [SerializeField] private float landDipMultiplier = 0.02f;
    [SerializeField] private float maxLandDip = 0.25f;
    [SerializeField] private float landSpringRecovery = 8f;

    private CharacterController controller;
    private readonly HashSet<string> inputLocks = new HashSet<string>();

    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction jumpAction;
    private InputAction sprintAction;

    private Vector2 moveInput;
    private Vector2 lookInput;
    private bool isSprinting;
    private bool jumpPressed;

    private float targetYaw;
    private float targetPitch;
    private float currentYaw;
    private float currentPitch;
    private float yawVelocity;
    private float pitchVelocity;

    private Vector3 defaultCameraLocalPos;
    private float bobTimer;
    private float currentLandOffset;
    private float landOffsetVelocity;
    private bool wasGroundedLastFrame;
    private float lastAirborneVerticalVelocity;

    private Vector3 velocity;
    private float gravity;
    private float initialJumpVelocity;

    public float MouseSensitivity
    {
        get => mouseSensitivity;
        set => mouseSensitivity = Mathf.Clamp(value, 0.01f, 2f);
    }

    public bool IsMoving => controller != null && new Vector2(velocity.x, velocity.z).sqrMagnitude > 0.04f;
    public bool IsSprinting => isSprinting && IsMoving;
    public bool IsGrounded => controller != null && controller.isGrounded;
    public float CurrentHorizontalSpeed => new Vector2(velocity.x, velocity.z).magnitude;
    public Camera PlayerCamera => playerCamera != null ? playerCamera.GetComponent<Camera>() : Camera.main;
    public bool InvertY { get; set; }
    public float SpeedMultiplier { get; set; } = 1f;
    public float CameraHeightOffset { get; set; } = 0f;
    public bool IsInputBlocked => inputLocks.Count > 0;

    public void SetMouseSensitivity(float value) => MouseSensitivity = value;

    public void SetInputBlocked(string source, bool blocked)
    {
        if (string.IsNullOrEmpty(source)) source = "default";
        if (blocked) inputLocks.Add(source);
        else inputLocks.Remove(source);
    }

    public void SetCursorLocked(bool locked, bool force = false)
    {
        if (locked && !force && IsInputBlocked) return;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void TeleportTo(Vector3 position, float yawDegrees)
    {
        if (controller != null) controller.enabled = false;
        transform.position = position;
        targetYaw = currentYaw = yawDegrees;
        yawVelocity = 0f;
        velocity = Vector3.zero;
        lastAirborneVerticalVelocity = 0f;
        currentLandOffset = 0f;
        landOffsetVelocity = 0f;
        transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);
        if (controller != null) controller.enabled = true;
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        SetCursorLocked(true);

        targetYaw = currentYaw = transform.eulerAngles.y;

        if (playerCamera != null)
            defaultCameraLocalPos = playerCamera.localPosition;

        moveAction = InputSystem.actions?.FindAction("Move");
        lookAction = InputSystem.actions?.FindAction("Look");
        jumpAction = InputSystem.actions?.FindAction("Jump");
        sprintAction = InputSystem.actions?.FindAction("Sprint");

        RecalculateJumpPhysics();
    }

    private void OnValidate()
    {
        RecalculateJumpPhysics();
    }

    private void RecalculateJumpPhysics()
    {
        float safeHeight = Mathf.Max(0.1f, jumpHeight);
        float safeApex = Mathf.Max(0.05f, timetoJumpApex);
        gravity = -(2f * safeHeight) / (safeApex * safeApex);
        initialJumpVelocity = Mathf.Sqrt(-2f * gravity * safeHeight);
    }

    private void Update()
    {
        if (Time.timeScale > 0f && !IsInputBlocked && Cursor.lockState != CursorLockMode.Locked)
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                (UnityEngine.EventSystems.EventSystem.current == null ||
                 !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
            {
                SetCursorLocked(true);
            }
        }

        if (Time.timeScale <= 0f || IsInputBlocked || Cursor.lockState != CursorLockMode.Locked)
        {
            moveInput = Vector2.zero;
            lookInput = Vector2.zero;
            isSprinting = false;
            jumpPressed = false;
            velocity = Vector3.zero;
            yawVelocity = 0f;
            pitchVelocity = 0f;
            return;
        }

        ReadInput();
        HandleCameraLook();
        HandleMovement();
        HandleViewBobbing();
    }

    private void ReadInput()
    {
        moveInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        lookInput = lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;
        isSprinting = sprintAction != null && sprintAction.IsPressed();

        if (jumpAction != null && jumpAction.WasPressedThisFrame())
            jumpPressed = true;
    }

    private void HandleCameraLook()
    {
        targetYaw += lookInput.x * mouseSensitivity;
        targetPitch += (InvertY ? lookInput.y : -lookInput.y) * mouseSensitivity;
        targetPitch = Mathf.Clamp(targetPitch, -maxLookAngle, maxLookAngle);

        currentYaw = Mathf.SmoothDamp(currentYaw, targetYaw, ref yawVelocity, lookSmoothTime);
        currentPitch = Mathf.SmoothDamp(currentPitch, targetPitch, ref pitchVelocity, lookSmoothTime);

        transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);
        if (cameraRoot != null)
            cameraRoot.localRotation = Quaternion.Euler(currentPitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        bool isGrounded = controller.isGrounded;

        Vector3 wishdir = transform.right * moveInput.x + transform.forward * moveInput.y;
        if (wishdir.sqrMagnitude > 1f) wishdir.Normalize();
        float targetSpeed = (isSprinting ? sprintSpeed : walkSpeed) * Mathf.Clamp(SpeedMultiplier, 0.25f, 2f);

        Vector3 targetHorizontalVelocity = wishdir * targetSpeed;
        Vector3 currentHorizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);

        float accelRate = isGrounded
            ? (moveInput.sqrMagnitude > 0.01f ? groundAcceleration : groundDeceleration)
            : (moveInput.sqrMagnitude > 0.01f ? airAcceleration : airDrag);

        currentHorizontalVelocity = Vector3.MoveTowards(
            currentHorizontalVelocity,
            targetHorizontalVelocity,
            accelRate * Time.deltaTime
        );

        velocity.x = currentHorizontalVelocity.x;
        velocity.z = currentHorizontalVelocity.z;

        if (isGrounded && velocity.y < 0f)
            velocity.y = -2f;

        if (jumpPressed && isGrounded)
        {
            velocity.y = initialJumpVelocity;
            jumpPressed = false;
        }
        else if (isGrounded)
        {
            jumpPressed = false;
        }

        float currentGravity = velocity.y < 0f ? gravity * fallGravityMultiplier : gravity;
        velocity.y += currentGravity * Time.deltaTime;

        controller.Move(velocity * Time.deltaTime);

        if ((controller.collisionFlags & CollisionFlags.Above) != 0 && velocity.y > 0f)
            velocity.y = 0f;
    }

    private void HandleViewBobbing()
    {
        if (playerCamera == null) return;

        bool isGrounded = controller.isGrounded;
        float horizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;

        if (!wasGroundedLastFrame && isGrounded && lastAirborneVerticalVelocity < -3f)
        {
            float impactDip = Mathf.Clamp(Mathf.Abs(lastAirborneVerticalVelocity) * landDipMultiplier, 0f, maxLandDip);
            currentLandOffset = -impactDip;
        }

        currentLandOffset = Mathf.SmoothDamp(currentLandOffset, 0f, ref landOffsetVelocity, 1f / landSpringRecovery);

        if (!isGrounded)
            lastAirborneVerticalVelocity = velocity.y;
        wasGroundedLastFrame = isGrounded;

        Vector3 targetBobOffset = Vector3.zero;

        if (isGrounded && horizontalSpeed > 0.1f)
        {
            float distanceTraveledThisFrame = horizontalSpeed * Time.deltaTime;
            bobTimer += (distanceTraveledThisFrame / strideLength) * Mathf.PI * 2f;

            float speedRatio = horizontalSpeed / walkSpeed;
            targetBobOffset.x = Mathf.Cos(bobTimer) * bobHorizontalAmplitude * speedRatio;
            targetBobOffset.y = Mathf.Sin(bobTimer * 2f) * bobVerticalAmplitude * speedRatio;
        }
        else
        {
            bobTimer = 0f;
        }

        Vector3 finalTargetPos = defaultCameraLocalPos + targetBobOffset + new Vector3(0f, currentLandOffset + CameraHeightOffset, 0f);
        playerCamera.localPosition = Vector3.Lerp(playerCamera.localPosition, finalTargetPos, bobSmoothSpeed * Time.deltaTime);
    }
}
