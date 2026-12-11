using UnityEngine;

// Attached to the stone Tsukubai basins in both scenes as an optional water refill hook.
public class WaterSourceConnector : InteractableBase
{
    [SerializeField] private string refillPrompt = "Hold {key} to draw water";

    protected override bool IsActionAvailable() => false;
    protected override ToolType GetRequiredTool() => ToolType.WateringCan;
    protected override string GetPromptText() => IsActionAvailable() ? refillPrompt : string.Empty;
    protected override bool OnInteract(PlayerInteractor interactor) => false;
}
