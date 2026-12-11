using System.Text;
using TMPro;
using UnityEngine;

public class CareScoreUI : MonoBehaviour
{
    [SerializeField] private CareScoreManager manager;
    [SerializeField] private TMP_Text checklistText;
    [SerializeField] private string zoneTitle = "SHAKKEI · Courtyard";
    [SerializeField] private string completionBanner = "Courtyard Restored! Head to the Red Torii Gate.";

    public string ZoneTitle => zoneTitle;

    private void OnEnable()
    {
        if (manager != null) manager.OnScoreChanged += Refresh;
    }

    private void OnDisable()
    {
        if (manager != null) manager.OnScoreChanged -= Refresh;
    }

    private void Start()
    {
        if (manager != null) Refresh(manager);
    }

    private void Refresh(CareScoreManager mgr)
    {
        if (checklistText == null) return;

        var (leavesDone, leavesTotal) = mgr.GetCategoryCounts("Leaves");
        var (plantsDone, plantsTotal) = mgr.GetCategoryCounts("Plants");
        var (lanternsDone, lanternsTotal) = mgr.GetCategoryCounts("Lanterns");
        var (weedsDone, weedsTotal) = mgr.GetCategoryCounts("Weeds");
        var (sandDone, sandTotal) = mgr.GetCategoryCounts("Sand");

        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"<b>{zoneTitle}</b>");

        if (leavesTotal > 0) AppendLine(sb, "Sweep Fallen Leaves", leavesDone, leavesTotal);
        if (plantsTotal > 0) AppendLine(sb, "Care for Plants", plantsDone, plantsTotal);
        if (lanternsTotal > 0) AppendLine(sb, "Light Stone Lanterns", lanternsDone, lanternsTotal);
        if (weedsTotal > 0) AppendLine(sb, "Clear Weeds", weedsDone, weedsTotal);
        if (sandTotal > 0) AppendLine(sb, "Rake Zen Sand", sandDone, sandTotal);

        sb.Append($"Garden Care: <b>{mgr.ScorePercent}%</b>");
        if (mgr.IsZoneComplete && !string.IsNullOrEmpty(completionBanner))
            sb.Append($"\n<color=#FFE082>{completionBanner}</color>");

        checklistText.text = sb.ToString();
    }

    private static void AppendLine(StringBuilder sb, string label, int done, int total)
    {
        string mark = done >= total ? "<color=#9EE37D>[x]</color>" : "[ ]";
        sb.AppendLine($"{mark} {label}: {done} / {total}");
    }
}
