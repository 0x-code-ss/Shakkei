using System;
using TMPro;
using UnityEngine;

public class GardenWell : InteractableBase
{
    [SerializeField] private TMP_Text wellBadgeText;
    [SerializeField] private string refillPrompt = "Hold {key} to draw water from Well";
    [SerializeField] private string fullPrompt = "Watering Can is full";

    public event Action OnWaterDrawn;

    private Transform mainCam;

    private void Start()
    {
        if (Camera.main != null) mainCam = Camera.main.transform;
        if (wellBadgeText != null) wellBadgeText.text = "GARDEN WELL";
    }

    private void LateUpdate()
    {
        if (wellBadgeText == null) return;
        if (mainCam == null && Camera.main != null) mainCam = Camera.main.transform;
        if (mainCam == null) return;

        Vector3 toCam = wellBadgeText.transform.position - mainCam.position;
        toCam.y = 0f;
        if (toCam.sqrMagnitude > 0.001f)
            wellBadgeText.transform.rotation = Quaternion.LookRotation(toCam);
    }

    protected override bool IsActionAvailable() => true;
    protected override ToolType GetRequiredTool() => ToolType.WateringCan;

    public override bool CanInteract(PlayerInteractor interactor)
    {
        if (!base.CanInteract(interactor)) return false;
        WateringCanTank tank = interactor.GetComponent<WateringCanTank>();
        return tank != null && !tank.IsFull;
    }

    public override string GetPrompt(PlayerInteractor interactor)
    {
        if (interactor.ToolHolder == null || interactor.ToolHolder.CurrentType != ToolType.WateringCan)
            return interactor.ToolHolder != null
                ? interactor.ToolHolder.GetToolHint(ToolType.WateringCan)
                : "Equip Watering Can";

        WateringCanTank tank = interactor.GetComponent<WateringCanTank>();
        if (tank != null && tank.IsFull) return fullPrompt;

        return refillPrompt.Replace("{key}", InteractKey.ToString());
    }

    protected override string GetPromptText() => refillPrompt;

    protected override bool OnInteract(PlayerInteractor interactor)
    {
        WateringCanTank tank = interactor.GetComponent<WateringCanTank>();
        if (tank == null || tank.IsFull) return false;

        tank.RefillFull();
        OnWaterDrawn?.Invoke();
        return true;
    }
}
