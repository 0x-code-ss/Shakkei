using System;
using UnityEngine;

// Base interactable for shearable garden weeds (tracked by CareScoreManager under "Weeds").
public class WeedConnector : InteractableBase, IGardenTask
{
    [SerializeField] private float regrowthSeconds = 180f;

    public event Action<IGardenTask> OnTaskStatusChanged;

    private bool isCut;

    public string WeedId => gameObject.name;
    public string TaskCategory => "Weeds";
    public bool IsComplete => isCut;
    public float RegrowthSeconds => regrowthSeconds;

    protected override bool IsActionAvailable() => !isCut;
    protected override ToolType GetRequiredTool() => ToolType.Shears;
    protected override string GetPromptText() => "Hold {key} to cut weed";

    public void SetCut(bool cut, bool notify = true)
    {
        isCut = cut;
        foreach (Collider col in GetComponentsInChildren<Collider>(true)) col.enabled = !cut;
        foreach (Renderer rend in GetComponentsInChildren<Renderer>(true)) rend.enabled = !cut;
        if (notify) OnTaskStatusChanged?.Invoke(this);
    }

    protected override bool OnInteract(PlayerInteractor interactor)
    {
        SetCut(true, notify: true);
        return true;
    }
}
