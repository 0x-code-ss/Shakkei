using UnityEngine;

// Attached to Player for spawning URP particle effects under Assets/VFX/.
public class ToolVFXConnector : MonoBehaviour
{
    [SerializeField] private PlayerToolHolder toolHolder;
    [SerializeField] private Transform vfxSpawnPoint;

    public PlayerToolHolder ToolHolder => toolHolder;
    public Transform VfxSpawnPoint => vfxSpawnPoint;

    private void OnEnable()
    {
        if (toolHolder == null) return;
        toolHolder.OnToolUseStarted += OnToolUseStarted;
        toolHolder.OnToolUseCompleted += OnToolUseCompleted;
        toolHolder.OnToolUseCancelled += OnToolUseCancelled;
    }

    private void OnDisable()
    {
        if (toolHolder == null) return;
        toolHolder.OnToolUseStarted -= OnToolUseStarted;
        toolHolder.OnToolUseCompleted -= OnToolUseCompleted;
        toolHolder.OnToolUseCancelled -= OnToolUseCancelled;
    }

    private void OnToolUseStarted(ToolData tool) { }
    private void OnToolUseCompleted(ToolData tool) { }
    private void OnToolUseCancelled(ToolData tool) { }
}
