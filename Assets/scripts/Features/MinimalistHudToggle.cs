using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Press H to fade the HUD out and back in. Creates itself at runtime.</summary>
public sealed class MinimalistHudToggle : MonoBehaviour
{
    private const string HudName = "HUD_Canvas";
    private const float FadeSeconds = 0.35f;
    private const float HintFadeSeconds = 0.4f;
    private const float HintHoldSeconds = 2f;

    private static MinimalistHudToggle instance;

    private CanvasGroup hud;
    private float originalAlpha;
    private bool originalInteractable;
    private bool originalBlocksRaycasts;

    private CanvasGroup hint;
    private float hintTime = float.MaxValue;
    private bool hidden;
    private float fade; // 0 = visible, 1 = hidden

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(MinimalistHudToggle));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<MinimalistHudToggle>();
    }

    private void Awake() => BuildHint();

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.hKey.wasPressedThisFrame && !IsBlocked() && TryBindHud())
        {
            hidden = !hidden;
            hintTime = hidden ? 0f : float.MaxValue;
        }
    }

    // LateUpdate so the fade wins over HUD scripts that write during Update.
    private void LateUpdate()
    {
        // After a scene load, pick up the new HUD and keep it hidden.
        if (hidden && TryBindHud() && fade >= 1f) Apply();

        // Show the HUD while paused, in case the pause menu lives under it.
        float target = hidden && !IsPaused() ? 1f : 0f;

        if (hud != null && !Mathf.Approximately(fade, target))
        {
            fade = Mathf.MoveTowards(fade, target, Time.unscaledDeltaTime / FadeSeconds);
            Apply();
        }

        UpdateHint();
    }

    private bool TryBindHud()
    {
        if (hud != null) return true;

        var canvas = GameObject.Find(HudName);
        if (canvas == null) return false;

        if (!canvas.TryGetComponent(out hud)) hud = canvas.AddComponent<CanvasGroup>();
        originalAlpha = hud.alpha;
        originalInteractable = hud.interactable;
        originalBlocksRaycasts = hud.blocksRaycasts;

        fade = hidden ? 1f : 0f;
        if (hidden) Apply();
        return true;
    }

    private void Apply()
    {
        bool visible = fade <= 0f;
        hud.alpha = Mathf.Lerp(originalAlpha, 0f, Mathf.SmoothStep(0f, 1f, fade));
        hud.interactable = visible && originalInteractable;
        hud.blocksRaycasts = visible && originalBlocksRaycasts;
    }

    private static bool IsPaused() => Time.timeScale <= 0.0001f;

    private static bool IsBlocked()
{
    if (IsPaused()) return true;

    // Check whether player input is blocked by the game.
    var player = FindFirstObjectByType<FirstPersonController>();
    if (player != null && player.IsInputBlocked)
        return true;

    // Don't toggle while typing in a text field.
    var events = EventSystem.current;
    var selected = events != null ? events.currentSelectedGameObject : null;

    if (selected != null &&
        (selected.GetComponent<InputField>() != null ||
         selected.GetComponent("TMP_InputField") != null))
        return true;

    return false;
}

    private void UpdateHint()
    {
        if (hint == null) return;

        if (!hidden || hud == null || IsPaused())
        {
            hint.alpha = Mathf.MoveTowards(hint.alpha, 0f, Time.unscaledDeltaTime / HintFadeSeconds);
            return;
        }

        if (hintTime < float.MaxValue) hintTime += Time.unscaledDeltaTime;

        float fadeIn = hintTime / HintFadeSeconds;
        float fadeOut = (HintFadeSeconds * 2f + HintHoldSeconds - hintTime) / HintFadeSeconds;
        hint.alpha = Mathf.Clamp01(Mathf.Min(fadeIn, fadeOut));
    }

    private void BuildHint()
    {
        var root = new GameObject("HudHint_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        root.transform.SetParent(transform, false);

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        hint = root.GetComponent<CanvasGroup>();
        hint.alpha = 0f;
        hint.interactable = false;
        hint.blocksRaycasts = false;

        var label = new GameObject("Label", typeof(Text), typeof(Shadow));
        label.transform.SetParent(root.transform, false);

        var text = label.GetComponent<Text>();
        text.text = "HUD Hidden — Press H to restore";
        text.font = Font.CreateDynamicFontFromOSFont("Arial", 28)
            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 28;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 0.96f, 0.88f, 0.85f);
        text.raycastTarget = false;

        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 80f);
        rect.sizeDelta = new Vector2(900f, 60f);
    }
}
