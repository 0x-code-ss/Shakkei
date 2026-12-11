using System;
using System.Collections.Generic;
using UnityEngine;

public class CareScoreManager : MonoBehaviour
{
    public event Action<CareScoreManager> OnScoreChanged;
    public event Action<IGardenTask> OnAnyTaskChanged;
    public event Action OnZoneComplete;

    public int ScorePercent { get; private set; }
    public int CompletedTaskCount { get; private set; }
    public int TotalTaskCount { get; private set; }
    public bool IsZoneComplete { get; private set; }
    public IReadOnlyList<IGardenTask> Tasks => tasks;

    private readonly List<IGardenTask> tasks = new List<IGardenTask>();
    private bool announcedComplete;

    private void Start()
    {
        MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        foreach (MonoBehaviour mb in all)
        {
            if (mb is IGardenTask task) RegisterTask(task, recalculateNow: false);
        }
        Recalculate();
    }

    private void OnDestroy()
    {
        foreach (IGardenTask task in tasks)
        {
            if (task != null) task.OnTaskStatusChanged -= HandleTaskChanged;
        }
    }

    public void RegisterTask(IGardenTask task, bool recalculateNow = true)
    {
        if (task == null || tasks.Contains(task)) return;
        tasks.Add(task);
        task.OnTaskStatusChanged += HandleTaskChanged;
        if (recalculateNow) Recalculate();
    }

    public void UnregisterTask(IGardenTask task, bool recalculateNow = true)
    {
        if (task == null || !tasks.Remove(task)) return;
        task.OnTaskStatusChanged -= HandleTaskChanged;
        if (recalculateNow) Recalculate();
    }

    public void ForceRecalculate() => Recalculate();

    private static bool IsAlive(IGardenTask task) =>
        task != null && !(task is UnityEngine.Object uo && uo == null);

    public (int done, int total) GetCategoryCounts(string category)
    {
        int done = 0, total = 0;
        foreach (IGardenTask task in tasks)
        {
            if (!IsAlive(task) || task.TaskCategory != category) continue;
            total++;
            if (task.IsComplete) done++;
        }
        return (done, total);
    }

    [ContextMenu("Debug: Complete All Tasks")]
    private void DebugCompleteAllTasks()
    {
        foreach (FallenLeaves pile in FindObjectsByType<FallenLeaves>(FindObjectsSortMode.None))
            pile.SetSwept(true, notify: false);
        foreach (LanternTask lantern in FindObjectsByType<LanternTask>(FindObjectsSortMode.None))
            lantern.SetLit(true, notify: false);
        foreach (Plant plant in FindObjectsByType<Plant>(FindObjectsSortMode.None))
            plant.SetStateFromSave(PlantState.Healthy, 3, false, notify: false);
        foreach (WeedConnector weed in FindObjectsByType<WeedConnector>(FindObjectsSortMode.None))
            weed.SetCut(true, notify: false);

        ForceRecalculate();
    }

    private void HandleTaskChanged(IGardenTask task)
    {
        OnAnyTaskChanged?.Invoke(task);
        Recalculate();
    }

    private void Recalculate()
    {
        int done = 0, total = 0;
        for (int i = tasks.Count - 1; i >= 0; i--)
        {
            if (!IsAlive(tasks[i]))
            {
                tasks.RemoveAt(i);
                continue;
            }
            total++;
            if (tasks[i].IsComplete) done++;
        }

        CompletedTaskCount = done;
        TotalTaskCount = total;
        ScorePercent = total > 0 ? Mathf.RoundToInt(100f * done / total) : 100;
        IsZoneComplete = total > 0 && done == total;

        OnScoreChanged?.Invoke(this);

        if (IsZoneComplete && !announcedComplete)
        {
            announcedComplete = true;
            foreach (Plant p in FindObjectsByType<Plant>(FindObjectsSortMode.None))
                p.SetNeglectPaused(true);
            OnZoneComplete?.Invoke();
        }
        else if (!IsZoneComplete && announcedComplete)
        {
            announcedComplete = false;
            foreach (Plant p in FindObjectsByType<Plant>(FindObjectsSortMode.None))
                p.SetNeglectPaused(false);
        }
    }
}
