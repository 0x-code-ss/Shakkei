using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractionPromptUI : MonoBehaviour
{
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private GameObject promptContainer;
    [SerializeField] private GameObject progressBarRoot;
    [SerializeField] private Image progressFillImage;

    public TMP_Text PromptText => promptText;
    public RectTransform PromptContainer => promptContainer != null ? promptContainer.GetComponent<RectTransform>() : null;

    private void OnEnable()
    {
        if (interactor == null) return;
        interactor.OnPromptChanged += ShowPrompt;
        interactor.OnHoldProgressChanged += UpdateProgress;
    }

    private void OnDisable()
    {
        if (interactor == null) return;
        interactor.OnPromptChanged -= ShowPrompt;
        interactor.OnHoldProgressChanged -= UpdateProgress;
    }

    private void Start()
    {
        ShowPrompt(string.Empty);
        UpdateProgress(0f);
    }

    private void ShowPrompt(string message)
    {
        bool visible = !string.IsNullOrEmpty(message);
        if (promptContainer != null) promptContainer.SetActive(visible);
        if (promptText != null) promptText.text = message;
    }

    private void UpdateProgress(float progress)
    {
        bool active = progress > 0.001f;
        if (progressBarRoot != null) progressBarRoot.SetActive(active);
        if (progressFillImage != null)
        {
            float clamped = Mathf.Clamp01(progress);
            if (progressFillImage.sprite != null)
            {
                progressFillImage.rectTransform.anchorMax = Vector2.one;
                progressFillImage.fillAmount = clamped;
            }
            else
            {
                progressFillImage.rectTransform.anchorMax = new Vector2(clamped, 1f);
            }
        }
    }
}
