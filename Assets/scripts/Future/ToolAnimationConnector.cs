using UnityEngine;

// Subscribes to PlayerToolHolder events for custom held-tool animations.
public class ToolAnimationConnector : MonoBehaviour
{
    [SerializeField] private PlayerToolHolder toolHolder;

    public PlayerToolHolder ToolHolder => toolHolder;

    private void OnEnable()
    {
        if (toolHolder == null) return;
        toolHolder.OnToolChanged += OnEquipped;
        toolHolder.OnToolUseStarted += OnWorkStarted;
        toolHolder.OnToolUseProgress += OnWorkProgress;
        toolHolder.OnToolUseCompleted += OnWorkCompleted;
        toolHolder.OnToolUseCancelled += OnWorkCancelled;
    }

    private void OnDisable()
    {
        if (toolHolder == null) return;
        toolHolder.OnToolChanged -= OnEquipped;
        toolHolder.OnToolUseStarted -= OnWorkStarted;
        toolHolder.OnToolUseProgress -= OnWorkProgress;
        toolHolder.OnToolUseCompleted -= OnWorkCompleted;
        toolHolder.OnToolUseCancelled -= OnWorkCancelled;
    }

    private void OnEquipped(ToolData tool) { }
    private void OnWorkStarted(ToolData tool) { }
    private void OnWorkProgress(ToolData tool, float normalizedProgress) { }
    private void OnWorkCompleted(ToolData tool) { }
    private void OnWorkCancelled(ToolData tool) { }
}
