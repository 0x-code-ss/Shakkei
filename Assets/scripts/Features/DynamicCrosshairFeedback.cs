using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class DynamicCrosshairFeedback : MonoBehaviour
{
    private static readonly Color Ready = new Color(1f, 0.79f, 0.32f);
    private static readonly Color Blocked = new Color(1f, 0.43f, 0.38f);
    private const float ShakeDuration = 0.2f;

    private PlayerInteractor player;
    private Image dot;
    private Color idle;
    private Vector3 baseScale;
    private Vector2 center;
    private float shakeTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        // Avoid duplicate callbacks when domain reload is disabled.
        SceneManager.sceneLoaded -= Bind;
        SceneManager.sceneLoaded += Bind;
    }

    private static void Bind(Scene scene, LoadSceneMode mode)
    {
        var crosshair = GameObject.Find("HUD_Canvas/Crosshair");
        if (crosshair == null || !crosshair.TryGetComponent<Image>(out _)) return;

        if (!crosshair.TryGetComponent<DynamicCrosshairFeedback>(out _))
            crosshair.AddComponent<DynamicCrosshairFeedback>();
    }

    private void Awake()
    {
        dot = GetComponent<Image>();
        idle = dot.color;
        baseScale = dot.rectTransform.localScale;
        center = dot.rectTransform.anchoredPosition;
    }

    private void OnEnable()
    {
        player = FindAnyObjectByType<PlayerInteractor>();
        if (player != null) player.OnBlockedInteractAttempt += Shake;
    }

    private void OnDisable()
    {
        if (player != null) player.OnBlockedInteractAttempt -= Shake;
        shakeTime = 0f;
        if (dot == null) return;
        dot.color = idle;
        dot.rectTransform.localScale = baseScale;
        dot.rectTransform.anchoredPosition = center;
    }

    private void Shake(IInteractable target) => shakeTime = ShakeDuration;

    // Read the state after PlayerInteractor has resolved the tool, target and hold.
    private void LateUpdate()
    {
        bool targeted = player != null && player.CurrentTarget != null;
        bool ready = targeted && player.CanInteractWithCurrent;
        Color tint = !targeted ? idle : ready ? Ready : Blocked;
        float size = !targeted ? 1f : ready ? 1.6f : 1.35f;
        if (ready && player.HoldProgress > 0f)
            size = 2f + 0.4f * Mathf.Sin(player.HoldProgress * 4f * Mathf.PI);

        float blend = 1f - Mathf.Exp(-18f * Time.deltaTime);
        dot.color = Color.Lerp(dot.color, tint, blend);
        var rect = dot.rectTransform;
        rect.localScale = Vector3.Lerp(rect.localScale, baseScale * size, blend);

        if (shakeTime <= 0f) return;
        shakeTime = Mathf.Max(0f, shakeTime - Time.deltaTime);
        float remaining = shakeTime / ShakeDuration;
        float offset = 7f * remaining * Mathf.Sin(remaining * 4f * Mathf.PI);
        rect.anchoredPosition = center + Vector2.right * offset;
    }
}
