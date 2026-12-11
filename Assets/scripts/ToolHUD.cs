using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ToolHUD : MonoBehaviour
{
    [SerializeField] private PlayerToolHolder holder;
    [SerializeField] private WateringCanTank waterTank;
    [SerializeField] private Image[] slotBackgrounds;
    [SerializeField] private TMP_Text[] slotLabels;
    [SerializeField] private TMP_Text controlsHintText;

    public Canvas RootCanvas => GetComponent<Canvas>();

    private static readonly Color ActiveBg = new Color(0.38f, 0.29f, 0.15f, 0.98f);
    private static readonly Color InactiveBg = new Color(0.11f, 0.10f, 0.09f, 0.85f);

    private void Awake()
    {
        if (holder == null) holder = FindFirstObjectByType<PlayerToolHolder>();
        if (waterTank == null) waterTank = FindFirstObjectByType<WateringCanTank>();
    }

    private void OnEnable()
    {
        if (holder != null) holder.OnToolChanged += HandleToolChanged;
        if (waterTank != null) waterTank.OnWaterChanged += HandleWaterChanged;
    }

    private void OnDisable()
    {
        if (holder != null) holder.OnToolChanged -= HandleToolChanged;
        if (waterTank != null) waterTank.OnWaterChanged -= HandleWaterChanged;
    }

    private void Start() => Refresh();

    private void HandleToolChanged(ToolData _) => Refresh();
    private void HandleWaterChanged(int _, int __) => Refresh();

    private void EnsureSlotCount(int needed)
    {
        if (slotBackgrounds == null || slotLabels == null || slotBackgrounds.Length == 0 || needed <= slotLabels.Length)
            return;

        Image templateBg = slotBackgrounds[slotBackgrounds.Length - 1];
        if (templateBg == null) return;
        Transform parent = templateBg.transform.parent;

        var bgs = new List<Image>(slotBackgrounds);
        var txts = new List<TMP_Text>(slotLabels);

        while (bgs.Count < needed)
        {
            GameObject clone = Instantiate(templateBg.gameObject, parent);
            clone.name = $"ToolSlot_{bgs.Count + 1}";
            bgs.Add(clone.GetComponent<Image>());
            txts.Add(clone.GetComponentInChildren<TMP_Text>());
        }

        slotBackgrounds = bgs.ToArray();
        slotLabels = txts.ToArray();

        RectTransform panelRt = parent as RectTransform;
        float panelW = (panelRt != null && panelRt.rect.width > 1f) ? panelRt.rect.width : (panelRt != null ? panelRt.sizeDelta.x : 680f);
        float margin = 14f;
        float gap = 8f;
        float usableW = Mathf.Max(200f, panelW - margin * 2f - gap * (needed - 1));
        float slotW = Mathf.Min(212f, usableW / needed);
        float totalRowW = slotW * needed + gap * (needed - 1);
        float startX = -totalRowW * 0.5f + slotW * 0.5f;

        for (int i = 0; i < slotBackgrounds.Length; i++)
        {
            if (slotBackgrounds[i] == null) continue;
            RectTransform rt = slotBackgrounds[i].rectTransform;
            rt.sizeDelta = new Vector2(slotW, rt.sizeDelta.y);
            rt.anchoredPosition = new Vector2(startX + i * (slotW + gap), rt.anchoredPosition.y);
        }
    }

    private void Refresh()
    {
        if (holder == null || holder.Tools == null || slotLabels == null) return;

        EnsureSlotCount(holder.Tools.Count);

        for (int i = 0; i < slotLabels.Length; i++)
        {
            bool valid = i < holder.Tools.Count && holder.Tools[i] != null;
            if (slotBackgrounds != null && i < slotBackgrounds.Length && slotBackgrounds[i] != null)
                slotBackgrounds[i].gameObject.SetActive(valid);
            if (!valid) continue;

            ToolData t = holder.Tools[i];
            bool isActive = (i == holder.CurrentIndex);
            string label = t.displayName;
            if (t.type == ToolType.WateringCan && waterTank != null)
            {
                string waterCol = waterTank.HasWater ? "#7AD7F0" : "#FF7B7B";
                label = $"{t.displayName} <color={waterCol}>({waterTank.CurrentCharges}/{waterTank.MaxCharges})</color>";
            }

            if (slotLabels[i] != null)
            {
                slotLabels[i].color = Color.white;
                slotLabels[i].text = isActive
                    ? $"<color=#FFD166><b>[{i + 1}] {label}</b></color>"
                    : $"<color=#C7C0B3>[{i + 1}] {label}</color>";
            }
            if (slotBackgrounds != null && i < slotBackgrounds.Length && slotBackgrounds[i] != null)
                slotBackgrounds[i].color = isActive ? ActiveBg : InactiveBg;
        }

        if (controlsHintText != null && holder.Tools.Count > 0)
            controlsHintText.text = $"<color=#C7C0B3>WASD Move  ·  1-{holder.Tools.Count} / Q / Scroll Switch Tool  ·  Hold E to Care / Refill at Well</color>";
    }
}
