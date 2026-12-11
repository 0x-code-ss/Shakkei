using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerToolHolder : MonoBehaviour
{
    [Header("Tools")]
    [SerializeField] private ToolData[] tools;

    [Header("Held Anchor & Models")]
    [SerializeField] private Transform holdPoint;
    [SerializeField] private GameObject[] heldModels;

    public event Action<ToolData> OnToolChanged;
    public event Action<ToolData> OnToolUseStarted;
    public event Action<ToolData, float> OnToolUseProgress;
    public event Action<ToolData> OnToolUseCompleted;
    public event Action<ToolData> OnToolUseCancelled;

    private readonly HashSet<string> inputLocks = new HashSet<string>();
    private int index;
    private bool isUsing;
    private float lastScrollTime;

    public IReadOnlyList<ToolData> Tools => tools;
    public int CurrentIndex => index;
    public bool IsUsingTool => isUsing;
    public bool IsInputBlocked => inputLocks.Count > 0;
    public Transform HoldPoint => holdPoint;
    public ToolData Current => (tools != null && index >= 0 && index < tools.Length) ? tools[index] : null;
    public ToolType CurrentType => Current != null ? Current.type : ToolType.None;
    public float CurrentBobMultiplier => Current != null ? Current.bobMultiplier : 1f;
    public GameObject CurrentHeldInstance =>
        (heldModels != null && index >= 0 && index < heldModels.Length) ? heldModels[index] : null;

    public void SetInputBlocked(string source, bool blocked)
    {
        if (string.IsNullOrEmpty(source)) source = "default";
        if (blocked) inputLocks.Add(source);
        else inputLocks.Remove(source);
    }

    public bool AddTool(ToolData newTool, GameObject heldModel = null)
    {
        if (newTool == null) return false;

        var toolList = new List<ToolData>(tools ?? Array.Empty<ToolData>());
        for (int i = 0; i < toolList.Count; i++)
        {
            if (toolList[i] != null && toolList[i].type == newTool.type) return false;
        }
        toolList.Add(newTool);
        tools = toolList.ToArray();

        var modelList = new List<GameObject>(heldModels ?? Array.Empty<GameObject>());
        while (modelList.Count < tools.Length - 1) modelList.Add(null);

        if (heldModel == null && newTool.heldPrefab != null && holdPoint != null)
        {
            heldModel = Instantiate(newTool.heldPrefab, holdPoint);
            heldModel.transform.localPosition = newTool.heldLocalPosition;
            heldModel.transform.localRotation = Quaternion.Euler(newTool.heldLocalEulerAngles);
            heldModel.transform.localScale = Vector3.one;
        }
        if (heldModel != null) PrepareHeldModel(heldModel);
        modelList.Add(heldModel);
        heldModels = modelList.ToArray();

        RefreshHeldModels();
        OnToolChanged?.Invoke(Current);
        return true;
    }

    private void Awake()
    {
        if (tools == null || tools.Length == 0 || tools[0] == null)
        {
            tools = new[]
            {
                CreateDefaultTool("Watering Can", ToolType.WateringCan, 1.00f),
                CreateDefaultTool("Shears",       ToolType.Shears,      0.95f),
                CreateDefaultTool("Broom",        ToolType.Broom,       1.10f)
            };
        }

        if ((heldModels == null || heldModels.Length == 0) && holdPoint != null)
        {
            var found = new List<GameObject>();
            for (int i = 0; i < holdPoint.childCount; i++)
            {
                GameObject child = holdPoint.GetChild(i).gameObject;
                if (child.name.StartsWith("Held_")) found.Add(child);
            }
            if (found.Count > 0) heldModels = found.ToArray();
        }

        if (heldModels != null)
        {
            for (int i = 0; i < heldModels.Length; i++)
                PrepareHeldModel(heldModels[i]);
        }

        RefreshHeldModels();
    }

    private void Start()
    {
        RefreshHeldModels();
        OnToolChanged?.Invoke(Current);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || IsInputBlocked || Cursor.lockState != CursorLockMode.Locked) return;
        if (tools == null || tools.Length == 0) return;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            int maxSlots = Mathf.Min(tools.Length, 9);
            for (int i = 0; i < maxSlots; i++)
            {
                if (kb[Key.Digit1 + i].wasPressedThisFrame || kb[Key.Numpad1 + i].wasPressedThisFrame)
                {
                    Select(i);
                    return;
                }
            }

            if (kb.qKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                CycleTool(1);
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && Time.unscaledTime - lastScrollTime >= 0.10f)
        {
            float sy = mouse.scroll.ReadValue().y;
            if (sy > 0.1f) { lastScrollTime = Time.unscaledTime; CycleTool(-1); }
            else if (sy < -0.1f) { lastScrollTime = Time.unscaledTime; CycleTool(1); }
        }
    }

    public void CycleTool(int delta)
    {
        if (tools == null || tools.Length == 0) return;
        Select(((index + delta) % tools.Length + tools.Length) % tools.Length);
    }

    public void Select(int newIndex)
    {
        if (tools == null || newIndex < 0 || newIndex >= tools.Length || newIndex == index) return;
        if (isUsing) NotifyToolUseCancelled();

        index = newIndex;
        RefreshHeldModels();
        OnToolChanged?.Invoke(Current);
    }

    public string GetToolHint(ToolType needed)
    {
        if (tools != null)
        {
            for (int i = 0; i < tools.Length; i++)
            {
                if (tools[i] != null && tools[i].type == needed)
                    return $"Press [{i + 1}] for {tools[i].displayName}";
            }
        }
        return $"Need {needed}";
    }

    public void NotifyToolUseStarted()
    {
        isUsing = true;
        OnToolUseStarted?.Invoke(Current);
    }

    public void NotifyToolUseProgress(float normalizedProgress)
    {
        OnToolUseProgress?.Invoke(Current, Mathf.Clamp01(normalizedProgress));
    }

    public void NotifyToolUseCompleted()
    {
        isUsing = false;
        OnToolUseCompleted?.Invoke(Current);
    }

    public void NotifyToolUseCancelled()
    {
        if (!isUsing) return;
        isUsing = false;
        OnToolUseCancelled?.Invoke(Current);
    }

    private static void PrepareHeldModel(GameObject m)
    {
        if (m == null) return;
        foreach (Collider c in m.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (Animator a in m.GetComponentsInChildren<Animator>(true)) a.enabled = false;
        foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = true;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private void RefreshHeldModels()
    {
        if (heldModels == null) return;
        for (int i = 0; i < heldModels.Length; i++)
        {
            if (heldModels[i] != null) heldModels[i].SetActive(i == index);
        }
    }

    private static ToolData CreateDefaultTool(string displayName, ToolType type, float bobMult)
    {
        ToolData td = ScriptableObject.CreateInstance<ToolData>();
        td.name = displayName.Replace(" ", "");
        td.displayName = displayName;
        td.type = type;
        td.bobMultiplier = bobMult;
        td.useAnimationTrigger = "Use";
        return td;
    }
}
