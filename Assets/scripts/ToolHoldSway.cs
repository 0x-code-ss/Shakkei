using UnityEngine;

public class ToolHoldSway : MonoBehaviour
{
    [SerializeField] private PlayerToolHolder toolHolder;
    [SerializeField] private float idleBobAmount = 0.008f;
    [SerializeField] private float idleBobSpeed = 2.0f;
    [SerializeField] private float workMotionSpeed = 9.0f;

    private Vector3 restLocalPos;
    private Quaternion restLocalRot;
    private bool isWorking;
    private ToolType activeType;
    private float workTimer;

    public bool ExternalWorkAnimationActive { get; set; }

    private void Awake()
    {
        restLocalPos = transform.localPosition;
        restLocalRot = transform.localRotation;
    }

    private void OnEnable()
    {
        if (toolHolder == null) return;
        toolHolder.OnToolUseStarted += HandleStart;
        toolHolder.OnToolUseCompleted += HandleStop;
        toolHolder.OnToolUseCancelled += HandleStop;
        toolHolder.OnToolChanged += HandleToolChanged;
    }

    private void OnDisable()
    {
        if (toolHolder == null) return;
        toolHolder.OnToolUseStarted -= HandleStart;
        toolHolder.OnToolUseCompleted -= HandleStop;
        toolHolder.OnToolUseCancelled -= HandleStop;
        toolHolder.OnToolChanged -= HandleToolChanged;
    }

    private void HandleStart(ToolData tool)
    {
        isWorking = true;
        activeType = tool != null ? tool.type : ToolType.None;
        workTimer = 0f;
    }

    private void HandleStop(ToolData _) => isWorking = false;

    private void HandleToolChanged(ToolData _)
    {
        isWorking = false;
        if (Time.timeScale <= 0f) return;
        transform.localPosition = restLocalPos + new Vector3(0f, -0.09f, -0.04f);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || ExternalWorkAnimationActive) return;

        Vector3 targetPos = restLocalPos;
        Quaternion targetRot = restLocalRot;

        if (isWorking && !ExternalWorkAnimationActive)
        {
            workTimer += Time.deltaTime * workMotionSpeed;
            float wave = Mathf.Sin(workTimer);

            if (activeType == ToolType.Broom || activeType == ToolType.Rake)
            {
                targetPos += new Vector3(wave * 0.07f, -0.02f, 0.04f);
                targetRot *= Quaternion.Euler(10f, wave * 14f, -wave * 8f);
            }
            else if (activeType == ToolType.WateringCan)
            {
                targetPos += new Vector3(-0.02f, -0.03f, 0.06f);
                targetRot *= Quaternion.Euler(26f + wave * 4f, -8f, 12f);
            }
            else
            {
                targetPos += new Vector3(0f, wave * 0.025f, 0.05f);
                targetRot *= Quaternion.Euler(12f + wave * 10f, 0f, 0f);
            }
        }
        else
        {
            float bob = Mathf.Sin(Time.time * idleBobSpeed) * idleBobAmount;
            targetPos += new Vector3(0f, bob, 0f);
        }

        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * 12f);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, Time.deltaTime * 12f);
    }
}
