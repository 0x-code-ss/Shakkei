using UnityEngine;

[CreateAssetMenu(fileName = "NewTool", menuName = "Shakkei/Tool")]
public class ToolData : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "Tool";
    public ToolType type;

    [Header("HUD")]
    public Sprite icon;

    [Header("Held Model")]
    public GameObject heldPrefab;
    public Vector3 heldLocalPosition;
    public Vector3 heldLocalEulerAngles;

    [Header("Feel & Animation")]
    public float bobMultiplier = 1f;
    public string useAnimationTrigger = "Use";
}
