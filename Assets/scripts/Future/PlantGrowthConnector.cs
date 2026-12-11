using UnityEngine;

// Optional hook on a Plant for passive timed growth or seasonal bloom transitions.
public class PlantGrowthConnector : MonoBehaviour
{
    [SerializeField] private Plant plant;
    [SerializeField] private GameObject stage1Prefab;
    [SerializeField] private GameObject stage2Prefab;
    [SerializeField] private GameObject stage3Prefab;
    [SerializeField] private float secondsHealthyToGrow = 45f;

    public Plant Plant => plant;
    public GameObject Stage1Prefab => stage1Prefab;
    public GameObject Stage2Prefab => stage2Prefab;
    public GameObject Stage3Prefab => stage3Prefab;
    public float SecondsHealthyToGrow => secondsHealthyToGrow;
    public int CurrentStage => plant != null ? plant.CurrentStage : 1;

    private void OnEnable()
    {
        if (plant != null) plant.OnStateChanged += HandlePlantStateChanged;
    }

    private void OnDisable()
    {
        if (plant != null) plant.OnStateChanged -= HandlePlantStateChanged;
    }

    private void HandlePlantStateChanged(Plant target, PlantState newState) { }
}
