using System;
using System.Collections.Generic;
using UnityEngine;

// Wired on GardenSystems for saving/loading garden progress to persistentDataPath.
public class GardenSaveConnector : MonoBehaviour
{
    [Serializable]
    public class PlantRecord
    {
        public string plantId;
        public PlantState state;
        public int growthStage;
        public bool pendingWaterStep;
    }

    [Serializable]
    public class GardenSaveData
    {
        public string sceneName;
        public Vector3 playerPosition;
        public float playerYaw;
        public float normalizedTimeOfDay = 0.35f;
        public List<PlantRecord> plants = new List<PlantRecord>();
        public List<string> sweptLeafPileIds = new List<string>();
        public List<string> litLanternIds = new List<string>();
        public List<string> cutWeedIds = new List<string>();
        public int wateringCanCharges = 3;
        public bool toriiGateUnlocked;
        public bool sandGardenRaked;
    }

    [SerializeField] private CareScoreManager careManager;

    public CareScoreManager CareManager => careManager;

    public void SaveGarden() { }
    public void LoadGarden() { }
}
