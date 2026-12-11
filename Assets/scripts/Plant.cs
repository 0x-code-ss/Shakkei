using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

public class Plant : InteractableBase, IGardenTask
{
    [Header("Starting State & Growth Stage")]
    [SerializeField] private PlantState startingState = PlantState.Healthy;
    [SerializeField] private bool needsWaterAfterPrune = false;
    [SerializeField] private bool growFullCycle = false;
    [Range(1, 3)]
    [SerializeField] private int startingStage = 3;

    [Header("3-Stage Visual Models (Optional: Sapling -> Young -> Mature)")]
    [SerializeField] private GameObject stage1Visual;
    [SerializeField] private GameObject stage2Visual;
    [SerializeField] private GameObject stage3Visual;

    [Header("Neglect Timing (seconds, counts down only while Healthy)")]
    [SerializeField] private float minSecondsUntilNeed = 75f;
    [SerializeField] private float maxSecondsUntilNeed = 135f;
    [Range(0f, 1f)]
    [SerializeField] private float chanceThirsty = 0.6f;

    [Header("Tool Needed Per State")]
    [SerializeField] private ToolType toolForThirsty = ToolType.WateringCan;
    [SerializeField] private ToolType toolForOvergrown = ToolType.Shears;

    [Header("Prompts")]
    [SerializeField] private string promptHealthy = "Healthy";
    [SerializeField] private string promptThirsty = "Hold {key} to water";
    [SerializeField] private string promptOvergrown = "Hold {key} to prune";

    [Header("Visuals")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Renderer[] tintRenderers;
    [SerializeField] private Color healthyColor = Color.white;
    [SerializeField] private Color thirstyColor = new Color(0.76f, 0.64f, 0.36f);
    [SerializeField] private Color overgrownColor = new Color(0.55f, 0.82f, 0.48f);
    [SerializeField] private float overgrownScale = 1.20f;
    [SerializeField] private float thirstyLeanAngle = 6f;

    [Header("Floating State Badge")]
    [SerializeField] private TMP_Text stateBadgeText;

    public event Action<Plant, PlantState> OnStateChanged;
    public event Action<Plant, int> OnGrowthStageChanged;
    public event Action<IGardenTask> OnTaskStatusChanged;

    public PlantState State { get; private set; }
    public int GrowthStage { get; private set; } = 3;
    public int CurrentStage => GrowthStage;
    public bool PendingWaterStep => pendingWaterStep;
    public Transform VisualRoot => visualRoot;
    public bool IsNeglectPaused => neglectPaused;
    public float NeglectTimeRemaining => timer;
    public float NeglectRateMultiplier { get; set; } = 1f;
    public string PlantId => gameObject.name;
    public string TaskCategory => "Plants";
    public bool IsComplete => State == PlantState.Healthy;

    private float timer;
    private bool neglectPaused;
    private bool pendingWaterStep;
    private Vector3 baseScale;
    private Quaternion baseRotation;
    private Transform mainCam;
    private Coroutine bounceRoutine;
    private readonly Dictionary<Renderer, Color[]> originalColors = new Dictionary<Renderer, Color[]>();

    private const string BaseColorProperty = "_BaseColor";

    private void Awake()
    {
        if (visualRoot == null) visualRoot = transform;
        baseScale = visualRoot.localScale;
        baseRotation = visualRoot.localRotation;

        GrowthStage = Mathf.Clamp(startingStage, 1, 3);
        State = startingState;
        pendingWaterStep = needsWaterAfterPrune && startingState == PlantState.Overgrown;

        ApplyStageMesh();
        ApplyVisuals();
        StartTimer();
    }

    private void Start()
    {
        if (Camera.main != null) mainCam = Camera.main.transform;
    }

    private void LateUpdate()
    {
        if (stateBadgeText != null && stateBadgeText.gameObject.activeSelf)
        {
            if (mainCam == null && Camera.main != null) mainCam = Camera.main.transform;
        }
        if (stateBadgeText != null && stateBadgeText.gameObject.activeSelf && mainCam != null)
        {
            Vector3 toCam = stateBadgeText.transform.position - mainCam.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.001f)
            {
                stateBadgeText.transform.rotation = Quaternion.LookRotation(toCam);
            }
        }

    }

    private void Update()
    {
        if (neglectPaused || State != PlantState.Healthy) return;

        timer -= Time.deltaTime * Mathf.Max(0f, NeglectRateMultiplier);
        if (timer <= 0f)
        {
            SetState(Random.value < chanceThirsty ? PlantState.Thirsty : PlantState.Overgrown);
        }
    }

    public void SetState(PlantState newState)
    {
        if (newState == State) return;

        State = newState;
        ApplyVisuals();

        if (State == PlantState.Healthy) StartTimer();

        OnStateChanged?.Invoke(this, State);
        OnTaskStatusChanged?.Invoke(this);
    }

    public void AdvanceGrowthStage()
    {
        if (GrowthStage >= 3) return;
        GrowthStage++;
        ApplyStageMesh();
        ApplyVisuals();
        OnGrowthStageChanged?.Invoke(this, GrowthStage);
    }

    protected override bool IsActionAvailable() => State != PlantState.Healthy;

    protected override ToolType GetRequiredTool()
    {
        switch (State)
        {
            case PlantState.Thirsty:   return toolForThirsty;
            case PlantState.Overgrown: return toolForOvergrown;
            default:                   return ToolType.None;
        }
    }

    protected override string GetPromptText()
    {
        switch (State)
        {
            case PlantState.Thirsty:   return promptThirsty;
            case PlantState.Overgrown: return pendingWaterStep ? "Hold {key} to prune (Step 1/2)" : promptOvergrown;
            default:                   return promptHealthy;
        }
    }

    public override bool CanInteract(PlayerInteractor interactor)
    {
        if (!base.CanInteract(interactor)) return false;
        if (State == PlantState.Thirsty)
        {
            WateringCanTank tank = interactor.GetComponent<WateringCanTank>();
            if (tank != null && !tank.HasWater) return false;
        }
        return true;
    }

    public override string GetPrompt(PlayerInteractor interactor)
    {
        if (State == PlantState.Thirsty && interactor.ToolHolder != null &&
            interactor.ToolHolder.CurrentType == ToolType.WateringCan)
        {
            WateringCanTank tank = interactor.GetComponent<WateringCanTank>();
            if (tank != null && !tank.HasWater)
            {
                return "Watering Can empty. Refill at the Garden Well!";
            }
        }
        return base.GetPrompt(interactor);
    }

    protected override bool OnInteract(PlayerInteractor interactor)
    {
        if (State == PlantState.Healthy) return false;

        if (State == PlantState.Thirsty)
        {
            WateringCanTank tank = interactor.GetComponent<WateringCanTank>();
            if (tank != null && !tank.ConsumeOne()) return false;

            if (GrowthStage < 3) AdvanceGrowthStage();

            // Advance through growth stages 1 -> 2 -> 3 as the plant is cared for.
            if (growFullCycle && GrowthStage < 3)
            {
                SetState(PlantState.Overgrown);
            }
            else
            {
                SetState(PlantState.Healthy);
            }
            PlayBounce();
            return true;
        }

        if (State == PlantState.Overgrown && pendingWaterStep)
        {
            pendingWaterStep = false;
            SetState(PlantState.Thirsty);
            PlayBounce();
            return true;
        }

        if (GrowthStage < 3) AdvanceGrowthStage();
        SetState(PlantState.Healthy);
        PlayBounce();
        return true;
    }

    private void ApplyStageMesh()
    {
        if (stage1Visual == null && stage2Visual == null && stage3Visual == null) return;

        if (stage1Visual != null) stage1Visual.SetActive(GrowthStage == 1);
        if (stage2Visual != null) stage2Visual.SetActive(GrowthStage == 2);
        if (stage3Visual != null) stage3Visual.SetActive(GrowthStage == 3);

        GameObject active = GrowthStage == 1 ? stage1Visual : (GrowthStage == 2 ? stage2Visual : stage3Visual);
        if (active != null)
        {
            tintRenderers = active.GetComponentsInChildren<Renderer>(true);
        }
    }

    private void PlayBounce()
    {
        if (visualRoot == null || !isActiveAndEnabled) return;
        if (bounceRoutine != null) StopCoroutine(bounceRoutine);
        bounceRoutine = StartCoroutine(BounceScaleCoroutine());
    }

    private IEnumerator BounceScaleCoroutine()
    {
        Vector3 rest = baseScale * (State == PlantState.Overgrown ? overgrownScale : 1f);
        visualRoot.localScale = rest;
        float t = 0f;
        const float duration = 0.30f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float s = 1f + Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI) * 0.16f;
            visualRoot.localScale = rest * s;
            yield return null;
        }
        visualRoot.localScale = rest;
        bounceRoutine = null;
    }


    public void SetNeglectPaused(bool paused)
    {
        neglectPaused = paused;
    }

    public void SetGrowthStage(int stage)
    {
        GrowthStage = Mathf.Clamp(stage, 1, 3);
        ApplyStageMesh();
        ApplyVisuals();
        OnGrowthStageChanged?.Invoke(this, GrowthStage);
    }

    public void SetStateFromSave(PlantState savedState, int savedStage, bool savedPendingWater = false, bool notify = true)
    {
        GrowthStage = Mathf.Clamp(savedStage, 1, 3);
        State = savedState;
        pendingWaterStep = savedPendingWater;
        ApplyStageMesh();
        ApplyVisuals();
        if (State == PlantState.Healthy) StartTimer();
        if (notify)
        {
            OnStateChanged?.Invoke(this, State);
            OnGrowthStageChanged?.Invoke(this, GrowthStage);
            OnTaskStatusChanged?.Invoke(this);
        }
    }

    private void StartTimer()
    {
        timer = Random.Range(minSecondsUntilNeed, maxSecondsUntilNeed);
    }

    private void OnDisable()
    {
        if (bounceRoutine != null) { StopCoroutine(bounceRoutine); bounceRoutine = null; }
        if (visualRoot != null) visualRoot.localScale = baseScale * (State == PlantState.Overgrown ? overgrownScale : 1f);
    }

    private void ApplyVisuals()
    {
        if (bounceRoutine != null) { StopCoroutine(bounceRoutine); bounceRoutine = null; }
        Color color = healthyColor;
        float scale = 1f;
        float lean = 0f;

        if (State == PlantState.Thirsty)
        {
            color = thirstyColor;
            lean = thirstyLeanAngle;
        }
        else if (State == PlantState.Overgrown)
        {
            color = overgrownColor;
            scale = overgrownScale;
        }

        if (visualRoot != null)
        {
            visualRoot.localScale = baseScale * scale;
            visualRoot.localRotation = baseRotation * Quaternion.Euler(lean, 0f, 0f);
        }

        if (tintRenderers != null)
        {
            foreach (Renderer r in tintRenderers)
            {
                if (r == null) continue;
                Material[] mats = r.materials;
                if (!originalColors.TryGetValue(r, out Color[] orig) || orig.Length != mats.Length)
                {
                    orig = new Color[mats.Length];
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material m = mats[i];
                        if (m == null) { orig[i] = Color.white; continue; }
                        orig[i] = m.HasProperty(BaseColorProperty) ? m.GetColor(BaseColorProperty) : m.color;
                    }
                    originalColors[r] = orig;
                }
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null) continue;
                    Color tinted = orig[i] * color;
                    if (m.HasProperty(BaseColorProperty)) m.SetColor(BaseColorProperty, tinted);
                    else m.color = tinted;
                }
            }
        }

        if (stateBadgeText != null)
        {
            if (State == PlantState.Healthy)
            {
                stateBadgeText.gameObject.SetActive(false);
            }
            else if (State == PlantState.Thirsty)
            {
                stateBadgeText.gameObject.SetActive(true);
                stateBadgeText.text = GrowthStage < 3 ? $"WATER TO GROW (Stage {GrowthStage}/3)" : "NEEDS WATER";
                stateBadgeText.color = new Color(0.45f, 0.86f, 1.0f);
            }
            else if (State == PlantState.Overgrown)
            {
                stateBadgeText.gameObject.SetActive(true);
                stateBadgeText.text = pendingWaterStep
                    ? "PRUNE & WATER"
                    : (GrowthStage < 3 ? $"PRUNE TO BLOOM (Stage {GrowthStage}/3)" : "OVERGROWN");
                stateBadgeText.color = new Color(1.0f, 0.78f, 0.30f);
            }
        }
    }

    [ContextMenu("Force Thirsty")]
    private void ForceThirsty() => SetState(PlantState.Thirsty);

    [ContextMenu("Force Overgrown")]
    private void ForceOvergrown() => SetState(PlantState.Overgrown);

    [ContextMenu("Force Healthy")]
    private void ForceHealthy() => SetState(PlantState.Healthy);
}
