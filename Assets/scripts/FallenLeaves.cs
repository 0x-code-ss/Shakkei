using System;
using UnityEngine;

public class FallenLeaves : InteractableBase, IGardenTask
{
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private string sweepPrompt = "Hold {key} to sweep leaves";

    public event Action<IGardenTask> OnTaskStatusChanged;

    public string PileId => gameObject.name;
    public string TaskCategory => "Leaves";
    public bool IsSwept => isSwept;
    public bool IsComplete => isSwept;

    private bool isSwept;
    private Collider cachedCollider;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
    }

    protected override bool IsActionAvailable() => !isSwept;
    protected override ToolType GetRequiredTool() => ToolType.Broom;
    protected override string GetPromptText() => sweepPrompt;

    protected override bool OnInteract(PlayerInteractor interactor)
    {
        SetSwept(true, notify: true);
        return true;
    }

    public void SetSwept(bool swept, bool notify = true)
    {
        isSwept = swept;
        if (cachedCollider != null) cachedCollider.enabled = !swept;

        if (visualRoot != null && visualRoot != gameObject)
            visualRoot.SetActive(!swept);
        else
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                r.enabled = !swept;

        if (notify) OnTaskStatusChanged?.Invoke(this);
    }
}
