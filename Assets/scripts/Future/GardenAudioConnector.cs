using UnityEngine;

// Wired on GardenSystems for footsteps and tool audio clips under Assets/Audio/.
public class GardenAudioConnector : MonoBehaviour
{
    public enum GroundSurface { Gravel, Grass, Stone, Wood, Water }

    [SerializeField] private PlayerToolHolder toolHolder;
    [SerializeField] private CharacterController playerController;

    public PlayerToolHolder ToolHolder => toolHolder;
    public CharacterController PlayerController => playerController;

    private void OnEnable()
    {
        if (toolHolder == null) return;
        toolHolder.OnToolChanged += HandleToolEquipped;
        toolHolder.OnToolUseStarted += HandleToolUseStarted;
        toolHolder.OnToolUseCompleted += HandleToolUseCompleted;
        toolHolder.OnToolUseCancelled += HandleToolUseCancelled;
    }

    private void OnDisable()
    {
        if (toolHolder == null) return;
        toolHolder.OnToolChanged -= HandleToolEquipped;
        toolHolder.OnToolUseStarted -= HandleToolUseStarted;
        toolHolder.OnToolUseCompleted -= HandleToolUseCompleted;
        toolHolder.OnToolUseCancelled -= HandleToolUseCancelled;
    }

    private void HandleToolEquipped(ToolData tool) { }
    private void HandleToolUseStarted(ToolData tool) { }
    private void HandleToolUseCompleted(ToolData tool) { }
    private void HandleToolUseCancelled(ToolData tool) { }
}
