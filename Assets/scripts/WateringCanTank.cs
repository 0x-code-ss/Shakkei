using System;
using UnityEngine;

public class WateringCanTank : MonoBehaviour
{
    [SerializeField] private int maxCharges = 5;
    [SerializeField] private int startingCharges = 3;

    public event Action<int, int> OnWaterChanged;
    public event Action OnRefilled;

    public int CurrentCharges { get; private set; }
    public int MaxCharges => maxCharges;
    public bool HasWater => CurrentCharges > 0;
    public bool IsFull => CurrentCharges >= maxCharges;
    public float FillRatio => maxCharges > 0 ? (float)CurrentCharges / maxCharges : 0f;

    private void Awake()
    {
        maxCharges = Mathf.Max(1, maxCharges);
        CurrentCharges = Mathf.Clamp(startingCharges, 0, maxCharges);
    }

    private void OnValidate()
    {
        maxCharges = Mathf.Max(1, maxCharges);
        startingCharges = Mathf.Clamp(startingCharges, 0, maxCharges);
    }

    private void Start()
    {
        OnWaterChanged?.Invoke(CurrentCharges, maxCharges);
    }

    public bool ConsumeOne()
    {
        if (CurrentCharges <= 0) return false;
        CurrentCharges--;
        OnWaterChanged?.Invoke(CurrentCharges, maxCharges);
        return true;
    }

    public void RefillFull()
    {
        if (CurrentCharges >= maxCharges) return;
        CurrentCharges = maxCharges;
        OnWaterChanged?.Invoke(CurrentCharges, maxCharges);
        OnRefilled?.Invoke();
    }

    public void SetCharges(int charges)
    {
        CurrentCharges = Mathf.Clamp(charges, 0, maxCharges);
        OnWaterChanged?.Invoke(CurrentCharges, maxCharges);
    }
}
