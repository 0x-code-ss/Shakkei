using UnityEngine;

// Attached to Red_Torii_Gate in Zone1_Courtyard; fires when the courtyard reaches 100%.
public class ZoneUnlockConnector : MonoBehaviour
{
    [SerializeField] private CareScoreManager careManager;

    public CareScoreManager CareManager => careManager;
    public bool SuppressNextCelebration { get; set; }

    private void OnEnable()
    {
        if (careManager != null) careManager.OnZoneComplete += OnCourtyardRestored;
    }

    private void OnDisable()
    {
        if (careManager != null) careManager.OnZoneComplete -= OnCourtyardRestored;
    }

    private void OnCourtyardRestored() { }
}
