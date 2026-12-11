using UnityEngine.InputSystem;

public interface IInteractable
{
    Key InteractKey { get; }
    float InteractDistance { get; }
    float HoldDuration { get; }
    ToolType RequiredTool { get; }

    bool CanInteract(PlayerInteractor interactor);
    string GetPrompt(PlayerInteractor interactor);
    bool Interact(PlayerInteractor interactor);
}
