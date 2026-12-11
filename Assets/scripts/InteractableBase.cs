using System;
using UnityEngine;
using UnityEngine.InputSystem;

public abstract class InteractableBase : MonoBehaviour, IInteractable
{
    [Header("Interaction")]
    [SerializeField] private Key interactKey = Key.E;
    [SerializeField] private float interactDistance = 3.5f;
    [SerializeField] private float holdDuration = 0.85f;

    public event Action<InteractableBase> OnInteracted;
    public static event Action<InteractableBase> OnAnyInteracted;

    public Key InteractKey => interactKey;
    public float InteractDistance => interactDistance;
    public float HoldDuration => holdDuration;
    public ToolType RequiredTool => GetRequiredTool();

    public virtual bool CanInteract(PlayerInteractor interactor)
    {
        if (!IsActionAvailable()) return false;

        ToolType needed = GetRequiredTool();
        if (needed == ToolType.None) return true;

        return interactor.ToolHolder != null && interactor.ToolHolder.CurrentType == needed;
    }

    public virtual string GetPrompt(PlayerInteractor interactor)
    {
        if (!IsActionAvailable()) return string.Empty;

        ToolType needed = GetRequiredTool();
        if (needed != ToolType.None &&
            (interactor.ToolHolder == null || interactor.ToolHolder.CurrentType != needed))
        {
            return interactor.ToolHolder != null
                ? interactor.ToolHolder.GetToolHint(needed)
                : $"Need {needed}";
        }

        string raw = GetPromptText();
        return string.IsNullOrEmpty(raw) ? string.Empty : raw.Replace("{key}", interactKey.ToString());
    }

    public bool Interact(PlayerInteractor interactor)
    {
        if (!CanInteract(interactor)) return false;

        if (OnInteract(interactor))
        {
            if (GetRequiredTool() != ToolType.None)
                interactor.ToolHolder?.NotifyToolUseCompleted();

            OnInteracted?.Invoke(this);
            OnAnyInteracted?.Invoke(this);
            return true;
        }

        if (GetRequiredTool() != ToolType.None)
            interactor.ToolHolder?.NotifyToolUseCancelled();
        return false;
    }

    protected abstract bool IsActionAvailable();
    protected abstract ToolType GetRequiredTool();
    protected abstract string GetPromptText();
    protected abstract bool OnInteract(PlayerInteractor interactor);
}
