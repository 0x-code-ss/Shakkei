using System;
using UnityEngine;

// Wired to the scene sun light and decorative lanterns on GardenSystems.
public class DayNightConnector : MonoBehaviour
{
    [SerializeField] private Light sunLight;
    [SerializeField] private GameObject[] lanterns;
    [SerializeField] private float dayLengthSeconds = 300f;

    [Range(0f, 1f)]
    [SerializeField] private float normalizedTimeOfDay = 0.35f;

    public event Action<float> OnTimeOfDayChanged;

    public Light SunLight => sunLight;
    public GameObject[] Lanterns => lanterns;
    public float DayLengthSeconds => dayLengthSeconds;
    public float NormalizedTimeOfDay => normalizedTimeOfDay;
    public bool IsNight => normalizedTimeOfDay < 0.22f || normalizedTimeOfDay > 0.78f;
    public float WeatherSunIntensityMultiplier { get; private set; } = 1f;
    public float WeatherFogDensityAdd { get; private set; }
    public Color WeatherFogTint { get; private set; } = Color.white;
    public float WeatherFogTintWeight { get; private set; }

    public void SetTimeOfDay(float t)
    {
        normalizedTimeOfDay = Mathf.Repeat(t, 1f);
        OnTimeOfDayChanged?.Invoke(normalizedTimeOfDay);
    }

    public void SetWeatherModifiers(float sunIntensityMult, float fogDensityAdd, Color fogTint, float fogTintWeight)
    {
        WeatherSunIntensityMultiplier = Mathf.Clamp(sunIntensityMult, 0.1f, 2f);
        WeatherFogDensityAdd = Mathf.Max(0f, fogDensityAdd);
        WeatherFogTint = fogTint;
        WeatherFogTintWeight = Mathf.Clamp01(fogTintWeight);
    }
}
