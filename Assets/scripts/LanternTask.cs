using System;
using TMPro;
using UnityEngine;

public class LanternTask : InteractableBase, IGardenTask
{
    [SerializeField] private GameObject flameCoreVisual;
    [SerializeField] private Light lanternLight;
    [SerializeField] private TMP_Text badgeText;
    [SerializeField] private bool startsLit;
    [SerializeField] private string lightPrompt = "Hold {key} to light stone lantern";

    public event Action<IGardenTask> OnTaskStatusChanged;

    public string LanternId => gameObject.name;
    public string TaskCategory => "Lanterns";
    public bool IsLit => isLit;
    public bool IsComplete => isLit;
    public Light LanternLight => lanternLight;
    public GameObject FlameCore => flameCoreVisual;

    private bool isLit;
    private Transform mainCam;

    private void Awake()
    {
        isLit = startsLit;
        ApplyVisuals();
    }

    private void Start()
    {
        if (Camera.main != null) mainCam = Camera.main.transform;
    }

    private void LateUpdate()
    {
        if (badgeText == null || !badgeText.gameObject.activeSelf) return;
        if (mainCam == null && Camera.main != null) mainCam = Camera.main.transform;
        if (mainCam == null) return;

        Vector3 toCam = badgeText.transform.position - mainCam.position;
        toCam.y = 0f;
        if (toCam.sqrMagnitude > 0.001f)
            badgeText.transform.rotation = Quaternion.LookRotation(toCam);
    }

    protected override bool IsActionAvailable() => !isLit;
    protected override ToolType GetRequiredTool() => ToolType.None;
    protected override string GetPromptText() => lightPrompt;

    protected override bool OnInteract(PlayerInteractor interactor)
    {
        SetLit(true, notify: true);
        return true;
    }

    public void SetLit(bool lit, bool notify = true)
    {
        isLit = lit;
        ApplyVisuals();
        if (notify) OnTaskStatusChanged?.Invoke(this);
    }

    private void ApplyVisuals()
    {
        if (flameCoreVisual != null) flameCoreVisual.SetActive(isLit);
        if (lanternLight != null) lanternLight.enabled = isLit;
        if (badgeText != null)
        {
            badgeText.gameObject.SetActive(!isLit);
            badgeText.text = isLit ? "" : "UNLIT LANTERN";
            badgeText.color = new Color(1.0f, 0.86f, 0.45f);
        }
    }
}
