using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ZoneGate : InteractableBase
{
    [SerializeField] private CareScoreManager careManager;
    [SerializeField] private string nextSceneName = "";
    [SerializeField] private string lockedPrompt = "Restore Courtyard to 100% to unlock the Torii Gate";
    [SerializeField] private string enterPrompt = "Courtyard Restored — Torii Gate Unlocked";

    public event Action<string> OnSceneTransitioning;

    private bool isUnlocked;
    private bool isTransitioning;

    public bool IsUnlocked => IsActionAvailable();
    public string NextSceneName => nextSceneName;

    public void SetUnlocked(bool unlocked) => isUnlocked = unlocked;

    private void OnEnable()
    {
        if (careManager != null) careManager.OnZoneComplete += HandleZoneComplete;
    }

    private void OnDisable()
    {
        if (careManager != null) careManager.OnZoneComplete -= HandleZoneComplete;
    }

    private void HandleZoneComplete() => isUnlocked = true;

    protected override bool IsActionAvailable() => isUnlocked || (careManager != null && careManager.IsZoneComplete);
    protected override ToolType GetRequiredTool() => ToolType.None;
    protected override string GetPromptText() => enterPrompt;

    public override string GetPrompt(PlayerInteractor interactor)
    {
        if (!IsActionAvailable()) return lockedPrompt;
        return enterPrompt.Replace("{key}", InteractKey.ToString());
    }

    protected override bool OnInteract(PlayerInteractor interactor)
    {
        if (isTransitioning) return false;
        if (string.IsNullOrEmpty(nextSceneName))
        {
            OnSceneTransitioning?.Invoke(string.Empty);
            return true;
        }

        if (Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            isTransitioning = true;
            Time.timeScale = 1f;
            OnSceneTransitioning?.Invoke(nextSceneName);
            SceneManager.LoadScene(nextSceneName);
            return true;
        }

        Debug.LogWarning($"[Shakkei] Scene '{nextSceneName}' is not in Build Settings.");
        return false;
    }
}
