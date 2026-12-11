using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private Transform playerCamera;
    [SerializeField] private LayerMask hitMask;
    [SerializeField] private float maxRayDistance = 6f;

    public event Action<string> OnPromptChanged;
    public event Action<float> OnHoldProgressChanged;
    public event Action<IInteractable, bool> OnTargetChanged;
    public event Action<IInteractable> OnInteractionCompleted;
    public event Action<IInteractable> OnBlockedInteractAttempt;

    public PlayerToolHolder ToolHolder { get; private set; }
    public IInteractable CurrentTarget => currentTarget;
    public bool CanInteractWithCurrent => currentCanInteract;
    public string CurrentPrompt => currentPrompt;
    public float HoldProgress { get; private set; }
    public bool IsInputBlocked => inputLocks.Count > 0;

    private readonly HashSet<string> inputLocks = new HashSet<string>();
    private IInteractable currentTarget;
    private bool currentCanInteract;
    private string currentPrompt;
    private float holdTimer;
    private bool isHolding;
    private bool waitForKeyRelease;
    private readonly RaycastHit[] rayHits = new RaycastHit[16];

    public void SetInputBlocked(string source, bool blocked)
    {
        if (string.IsNullOrEmpty(source)) source = "default";
        if (blocked) inputLocks.Add(source);
        else inputLocks.Remove(source);
    }

    private void Awake()
    {
        ToolHolder = GetComponent<PlayerToolHolder>();
    }

    private void OnEnable()
    {
        if (ToolHolder != null) ToolHolder.OnToolChanged += HandleToolChanged;
    }

    private void OnDisable()
    {
        if (ToolHolder != null) ToolHolder.OnToolChanged -= HandleToolChanged;
    }

    private void HandleToolChanged(ToolData _) => CancelHold();

    private void Update()
    {
        if (Time.timeScale <= 0f || IsInputBlocked || Cursor.lockState != CursorLockMode.Locked)
        {
            CancelHold();
            if (currentTarget != null)
            {
                currentTarget = null;
                currentCanInteract = false;
                OnTargetChanged?.Invoke(null, false);
            }
            if (!string.IsNullOrEmpty(currentPrompt))
            {
                currentPrompt = string.Empty;
                OnPromptChanged?.Invoke(string.Empty);
            }
            return;
        }

        IInteractable previousTarget = currentTarget;
        FindTarget();

        if (currentTarget != previousTarget)
            CancelHold();

        Keyboard keyboard = Keyboard.current;
        if (currentTarget == null || keyboard == null || currentTarget.InteractKey == Key.None)
        {
            waitForKeyRelease = false;
            CancelHold();
            return;
        }

        var keyControl = keyboard[currentTarget.InteractKey];
        if (!keyControl.isPressed) waitForKeyRelease = false;

        if (!currentTarget.CanInteract(this))
        {
            if (keyControl.wasPressedThisFrame)
                OnBlockedInteractAttempt?.Invoke(currentTarget);
            CancelHold();
            return;
        }

        if (waitForKeyRelease) return;

        bool usesTool = currentTarget.RequiredTool != ToolType.None;

        if (currentTarget.HoldDuration <= 0.01f)
        {
            if (keyControl.wasPressedThisFrame)
            {
                IInteractable target = currentTarget;
                if (target.Interact(this))
                    OnInteractionCompleted?.Invoke(target);
            }
            return;
        }

        if (keyControl.isPressed)
        {
            if (!isHolding)
            {
                isHolding = true;
                holdTimer = 0f;
                if (usesTool) ToolHolder?.NotifyToolUseStarted();
            }

            holdTimer += Time.deltaTime;
            HoldProgress = Mathf.Clamp01(holdTimer / currentTarget.HoldDuration);
            OnHoldProgressChanged?.Invoke(HoldProgress);
            if (usesTool) ToolHolder?.NotifyToolUseProgress(HoldProgress);

            if (HoldProgress >= 1f)
            {
                isHolding = false;
                holdTimer = 0f;
                HoldProgress = 0f;
                waitForKeyRelease = true;
                OnHoldProgressChanged?.Invoke(0f);

                IInteractable target = currentTarget;
                if (target.Interact(this))
                    OnInteractionCompleted?.Invoke(target);
            }
        }
        else if (isHolding)
        {
            CancelHold();
        }
    }

    private void CancelHold()
    {
        if (!isHolding && holdTimer <= 0f) return;
        isHolding = false;
        holdTimer = 0f;
        HoldProgress = 0f;
        OnHoldProgressChanged?.Invoke(0f);
        ToolHolder?.NotifyToolUseCancelled();
    }

    private void FindTarget()
    {
        IInteractable found = null;

        if (playerCamera != null)
        {
            int count = Physics.RaycastNonAlloc(playerCamera.position, playerCamera.forward,
                rayHits, maxRayDistance, hitMask, QueryTriggerInteraction.Collide);
            if (count > 1)
            {
                System.Array.Sort(rayHits, 0, count,
                    System.Collections.Generic.Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance)));
            }

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = rayHits[i];
                if (hit.collider == null) continue;

                IInteractable candidate = hit.collider.GetComponentInParent<IInteractable>();
                if (candidate == null)
                {
                    if (!hit.collider.isTrigger) break;
                    continue;
                }

                bool hasPrompt = candidate.CanInteract(this) || !string.IsNullOrEmpty(candidate.GetPrompt(this));
                if (hasPrompt)
                {
                    if (hit.distance <= candidate.InteractDistance) found = candidate;
                    break;
                }

                if (!hit.collider.isTrigger) break;
            }
        }

        bool canInteractNow = found != null && found.CanInteract(this);
        if (found != currentTarget || canInteractNow != currentCanInteract)
        {
            currentTarget = found;
            currentCanInteract = canInteractNow;
            OnTargetChanged?.Invoke(currentTarget, currentCanInteract);
        }

        string prompt = found != null ? found.GetPrompt(this) : string.Empty;
        if (prompt != currentPrompt)
        {
            currentPrompt = prompt;
            OnPromptChanged?.Invoke(prompt);
        }
    }
}
