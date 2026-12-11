using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Shakkei.EditorTools
{
    /// <summary>
    /// Editor utility that rebuilds Zone1_Courtyard, regenerates
    /// courtyard materials and held tool prefabs, and updates Build Settings.
    /// </summary>
    public static class ShakkeiWorldBuilder
    {
        private const string Zone1Path = "Assets/Scenes/Zone1_Courtyard.unity";
        private const string CourtyardArt = "Assets/Art/Courtyard";
        private const string CourtyardTex = "Assets/Art/Courtyard/Textures";
        private const string CourtyardMat = "Assets/Materials/Courtyard";
        private const string FontDir = "Assets/Art/Fonts";
        private const string PrefabDir = "Assets/Prefab";
        private const string ToolsDir = "Assets/Tools";

        private const string LayerInteractable = "Interactable";
        private const string LayerPlayer = "Player";

        private static TMP_FontAsset s_ShakkeiFont;

        [MenuItem("Shakkei/Rebuild Courtyard Scene")]
        public static void BuildAllLevels()
        {
            if (!EditorUtility.DisplayDialog(
                "Rebuild Courtyard Scene?",
                "This overwrites Zone1_Courtyard.unity and generated held prefabs. Continue?",
                "Rebuild", "Cancel"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            AssetDatabase.Refresh();

            EnsureDirectory("Assets/Art/Props");
            EnsureDirectory("Assets/Shaders");
            EnsureDirectory("Assets/VFX");
            EnsureDirectory("Assets/Audio");

            int interactableLayer = EnsureLayer(LayerInteractable, 6);
            int playerLayer = EnsureLayer(LayerPlayer, 7);

            s_ShakkeiFont = EnsureShakkeiFontAsset();
            Dictionary<string, Material> mats = CreateCourtyardMaterials();

            // Guarantee all 3 ToolData assets exist and are valid
            ToolData canAsset    = EnsureToolAsset("WateringCan", "Watering Can", ToolType.WateringCan, 1.0f);
            ToolData shearsAsset = EnsureToolAsset("Shears",      "Shears",       ToolType.Shears,      0.95f);
            ToolData broomAsset  = EnsureToolAsset("Broom",       "Broom",        ToolType.Broom,       1.10f);

            // Build clean grip-aligned held tool prefabs (shared arm sits on HoldPoint)
            GameObject canPrefab = BuildHeldToolPrefab("Assets/Art/09_watering_can.fbx",   $"{CourtyardArt}/Tool_WateringCan.obj", "Held_WateringCan", 0.34f,
                new Vector3(-0.02f, 0.03f, 0.14f), new Vector3(8f, -24f, 4f), 0, mats, mats["ToolCopper"], canAsset);
            GameObject shearsPrefab = BuildHeldToolPrefab("Assets/Art/11_pruning_shears.fbx", $"{CourtyardArt}/Tool_Shears.obj",      "Held_Shears",      0.34f,
                new Vector3(-0.02f, 0.02f, 0.12f), new Vector3(10f, -24f, -12f), 1, mats, mats["ToolSteel"],  shearsAsset);
            GameObject broomPrefab = BuildHeldToolPrefab("Assets/Art/12_bamboo_broom.fbx",   $"{CourtyardArt}/Tool_Broom.obj",       "Held_Broom",       0.54f,
                new Vector3(-0.03f, 0.08f, 0.16f), new Vector3(28f, -16f, 18f), 2, mats, mats["WarmWood"],  broomAsset);
            AssetDatabase.SaveAssets();

            // Build Kyoto Courtyard scene
            BuildZone1Courtyard(mats, interactableLayer, playerLayer, canAsset, shearsAsset, broomAsset, canPrefab, shearsPrefab, broomPrefab);

            SetBuildSettings(Zone1Path);
            AssetDatabase.SaveAssets();

            Debug.Log("[Shakkei] Rebuilt Zone1_Courtyard.");
            EditorUtility.DisplayDialog(
                "Shakkei Scene Rebuilt",
                "Rebuilt Zone1_Courtyard.unity and updated Build Settings.",
                "OK"
            );
        }

        // Level 1: Kyoto Courtyard
        private static void BuildZone1Courtyard(
            Dictionary<string, Material> mats,
            int interactableLayer,
            int playerLayer,
            ToolData can, ToolData shears, ToolData broom,
            GameObject canPrefab, GameObject shearsPrefab, GameObject broomPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Light sun = SetupLighting(isPondLevel: false);
            var lanterns = new List<GameObject>();

            Transform envRoot = new GameObject("--- ENVIRONMENT ---").transform;
            Transform tasksRoot = new GameObject("--- GARDEN TASKS ---").transform;

            // 28m x 34m courtyard perimeter
            BuildPerimeter(envRoot, mats, width: 28f, length: 34f, zOffset: 1f, openNorthGate: true, hasVerandaSouth: true);

            // 1. South veranda and entry ramp
            BuildVeranda(envRoot, mats);

            // 2. Central well plaza, paths, and leaf piles
            BuildCentralWellPlazaAndPaths(envRoot, tasksRoot, mats, interactableLayer, lanterns);

            // 3. West moss area and east zen alcove
            //    12 multi-stage plants and stone lanterns
            BuildSanctuaryWings(envRoot, tasksRoot, mats, interactableLayer, lanterns);

            // CareManager
            CareScoreManager careScore = new GameObject("CareManager").AddComponent<CareScoreManager>();

            // 4. North stone steps and torii gate
            BuildSeamlessToriiGateExit(envRoot, mats, careScore, interactableLayer, lanterns);

            // 5. Distant pagoda, mountains, and horizon trees
            BuildShakkeiHorizon(envRoot, mats, radiusX: 17.5f, zMax: 22f, includePagoda: true);

            // 6. Player rig and HUD
            GameObject player = BuildPlayerRig(new Vector3(0f, 1.48f, -14.2f), playerLayer, mats, can, shears, broom, canPrefab, shearsPrefab, broomPrefab);
            BuildGuidingHUD(player, careScore, "SHAKKEI · Kyoto Courtyard", "Courtyard Restored! Visit the Red Torii Gate.");

            // 7. Scene system hooks
            BuildGardenSystems(careScore, player, sun, lanterns);

            EnsureDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, Zone1Path);
        }

        private static void BuildCentralWellPlazaAndPaths(
            Transform envRoot, Transform tasksRoot, Dictionary<string, Material> mats,
            int interactableLayer, List<GameObject> lanterns)
        {
            Transform plazaRoot = new GameObject("Stage1_CentralWellPlaza").transform;
            plazaRoot.SetParent(envRoot, false);
            string slabObj = $"{CourtyardArt}/Courtyard_StoneSlab.obj";

            // Circular stone plaza around the Japanese Well at (0, 0, -2.5)
            Vector3 wellCenter = new Vector3(0f, 0f, -2.5f);
            SpawnGardenWell(plazaRoot, "Courtyard_GardenWell", wellCenter, 0f, mats, interactableLayer);

            // Radial stone slabs framing the Well Plaza
            for (int i = 0; i < 12; i++)
            {
                float a = (Mathf.PI * 2f * i) / 12f;
                Vector3 p = wellCenter + new Vector3(Mathf.Cos(a) * 2.55f, 0f, Mathf.Sin(a) * 2.55f);
                SpawnMesh(slabObj, $"PlazaRingSlab_{i}", plazaRoot, p, -a * Mathf.Rad2Deg, -1f, mats, addBoxCollider: false);
            }

            // South entry path from Veranda (-11.6) to Well Plaza (-5.5)
            int idx = 0;
            for (float z = -11.6f; z <= -5.6f; z += 1.15f)
            {
                SpawnMesh(slabObj, $"SouthPath_L_{idx}", plazaRoot, new Vector3(-0.65f, 0f, z), 2f, -1f, mats, addBoxCollider: false);
                SpawnMesh(slabObj, $"SouthPath_R_{idx}", plazaRoot, new Vector3( 0.65f, 0f, z + 0.25f), -2f, -1f, mats, addBoxCollider: false);
                idx++;
            }

            // North winding tobi-ishi path from Well Plaza (+0.6) to Torii Gate Steps (+13.6)
            for (float z = 0.6f; z <= 13.6f; z += 1.05f)
            {
                float t = Mathf.InverseLerp(0.6f, 13.6f, z);
                float curveX = Mathf.Sin(t * Mathf.PI * 1.3f) * 1.45f * Mathf.Sin(t * Mathf.PI);
                SpawnMesh(slabObj, $"NorthPath_L_{idx}", plazaRoot, new Vector3(curveX - 0.58f, 0f, z), 6f, -1f, mats, addBoxCollider: false);
                SpawnMesh(slabObj, $"NorthPath_R_{idx}", plazaRoot, new Vector3(curveX + 0.58f, 0f, z + 0.25f), -6f, -1f, mats, addBoxCollider: false);
                idx++;
            }

            // East & West stepping-stone branches radiating from the Well Plaza
            string stepFbx = "Assets/Art/06_stepping_stone.fbx";
            for (int s = 1; s <= 4; s++)
            {
                SpawnMesh(stepFbx, $"BranchWest_{s}", plazaRoot, wellCenter + new Vector3(-2.6f - s * 1.15f, 0f, Mathf.Sin(s) * 0.5f), s * 22f, 0.12f, null, addBoxCollider: false);
                SpawnMesh(stepFbx, $"BranchEast_{s}", plazaRoot, wellCenter + new Vector3( 2.6f + s * 1.15f, 0f, -Mathf.Sin(s) * 0.5f), -s * 22f, 0.12f, null, addBoxCollider: false);
            }

            // Framing entry bamboo fences, glowing post lanterns, and canopy trees (slim trunk colliders)
            string fenceFbx = "Assets/Art/08_wooden_fence.fbx";
            for (int i = 0; i < 3; i++)
            {
                float z = -11.5f + i * 2.4f;
                SpawnMesh(fenceFbx, $"EntryFence_W_{i}", plazaRoot, new Vector3(-11.8f, 0f, z), 90f, 1.05f);
                SpawnMesh(fenceFbx, $"EntryFence_E_{i}", plazaRoot, new Vector3( 11.8f, 0f, z), -90f, 1.05f);
            }

            SpawnGlowingLantern("Assets/Art/20_post_lantern.fbx", "Entry_PostLantern_L", plazaRoot, new Vector3(-3.6f, 0f, -11.4f), 0f, 2.25f, mats, lanterns, isStone: false, isKindleTask: true, interactableLayer: interactableLayer);
            SpawnGlowingLantern("Assets/Art/20_post_lantern.fbx", "Entry_PostLantern_R", plazaRoot, new Vector3( 3.6f, 0f, -11.4f), 180f, 2.25f, mats, lanterns, isStone: false);

            SpawnTreeWithTrunkCollider("Assets/Art/18_bamboo_grove_stage3_mature.fbx", "Entry_CornerBamboo_W", plazaRoot, new Vector3(-10.8f, 0f, -12.6f), 20f, 4.2f);
            SpawnTreeWithTrunkCollider("Assets/Art/21_sakura_tree_stage3_mature.fbx",  "Entry_CornerSakura_E", plazaRoot, new Vector3( 10.2f, 0f, -12.0f), -35f, 4.6f);

            // 8 walk-through leaf piles (trigger colliders)
            Transform leavesRoot = new GameObject("FallenLeaves_Piles").transform;
            leavesRoot.SetParent(tasksRoot, false);
            Vector3[] spots =
            {
                new Vector3(-1.4f, 0.00f, -10.4f),
                new Vector3( 1.5f, 0.00f, -8.8f),
                new Vector3(-2.4f, 0.00f, -5.8f),
                new Vector3( 2.8f, 0.00f, -4.6f),
                new Vector3(-3.2f, 0.00f, -1.2f),
                new Vector3( 3.4f, 0.00f,  0.4f),
                new Vector3(-1.2f, 0.00f,  5.2f),
                new Vector3( 1.4f, 0.00f, 10.2f),
            };
            for (int i = 0; i < spots.Length; i++)
                SpawnLeafPile(leavesRoot, $"FallenLeaves_{i + 1}", spots[i], i * 53f, mats, interactableLayer);
        }

        private static void BuildSanctuaryWings(
            Transform envRoot, Transform tasksRoot, Dictionary<string, Material> mats,
            int interactableLayer, List<GameObject> lanterns)
        {
            Transform wingRoot = new GameObject("Stage2_GardenSanctuaryWings").transform;
            wingRoot.SetParent(envRoot, false);

            // West wing
            AddMeshColliderToChildren(SpawnMesh($"{CourtyardArt}/Courtyard_MossMound.obj", "West_MossHill_S",   wingRoot, new Vector3(-8.4f, 0f, -6.2f),  20f, -1f, mats, addBoxCollider: false));
            AddMeshColliderToChildren(SpawnMesh($"{CourtyardArt}/Courtyard_MossMound.obj", "West_MossHill_Mid", wingRoot, new Vector3(-8.2f, 0f,  1.6f), 115f, -1f, mats, addBoxCollider: false));
            AddMeshColliderToChildren(SpawnMesh($"{CourtyardArt}/Courtyard_MossMound.obj", "West_MossHill_N",   wingRoot, new Vector3(-7.8f, 0f,  9.6f),  55f, -1f, mats, addBoxCollider: false));

            Vector3 westBedPos = new Vector3(-7.4f, 0f, -2.2f);
            GameObject westBed = SpawnMesh($"{CourtyardArt}/Courtyard_SoilBedFrame.obj", "West_BonsaiBed", wingRoot, westBedPos, 6f, -1f, mats, addBoxCollider: false);
            if (westBed != null) { BoxCollider wbCol = westBed.AddComponent<BoxCollider>(); wbCol.center = new Vector3(0f, 0.13f, 0f); wbCol.size = new Vector3(5.2f, 0.26f, 3.6f); }

            // Seated on West_MossHill_S
            GameObject entryTsukubai = SpawnMesh($"{CourtyardArt}/Courtyard_Tsukubai.obj", "Entry_Tsukubai", wingRoot, new Vector3(-9.2f, 0.34f, -6.8f), 45f, -1f, mats);
            AttachWaterSourceConnector(entryTsukubai, interactableLayer);

            SpawnGlowingLantern("Assets/Art/01_stone_lantern.fbx", "West_MossLantern", wingRoot, new Vector3(-4.4f, 0f, 2.2f), 75f, 1.95f, mats, lanterns, isStone: true, isKindleTask: true, interactableLayer: interactableLayer);
            // Grounded at Y = 0.00
            SpawnMesh("Assets/Art/03_large_moss_rock.fbx", "West_Boulder_1", wingRoot, new Vector3(-11.2f, 0.0f, 3.8f), 40f, 1.45f);
            SpawnMesh("Assets/Art/04_small_rock.fbx",      "West_Rock_2",    wingRoot, new Vector3(-10.0f, 0.0f, 5.2f), 110f, 0.65f);
            // Embedded into West_MossHill_N (mound height ~0.39m at dist 1.28m -> seat at 0.30m)
            SpawnTreeWithTrunkCollider("Assets/Art/21_sakura_tree_stage3_mature.fbx", "NW_FeatureSakura", wingRoot, new Vector3(-8.6f, 0.30f, 10.6f), 45f, 4.4f);

            // East wing
            Vector3 eastBedPos = new Vector3(7.6f, 0f, -2.8f);
            GameObject eastBed = SpawnMesh($"{CourtyardArt}/Courtyard_SoilBedFrame.obj", "East_SakuraBed", wingRoot, eastBedPos, -5f, -1f, mats, addBoxCollider: false);
            if (eastBed != null) { BoxCollider ebCol = eastBed.AddComponent<BoxCollider>(); ebCol.center = new Vector3(0f, 0.13f, 0f); ebCol.size = new Vector3(5.2f, 0.26f, 3.6f); }
            SpawnMesh($"{CourtyardArt}/Courtyard_SupplyBench.obj", "East_SupplyBench", wingRoot, new Vector3(11.8f, 0f, -2.8f), -90f, -1f, mats);

            GameObject zenSand = SpawnMesh($"{CourtyardArt}/Courtyard_SandFrame.obj", "East_ZenSandGarden", wingRoot, new Vector3(7.6f, 0f, 6.0f), 0f, -1f, mats, addBoxCollider: false);
            if (zenSand != null) { BoxCollider zsCol = zenSand.AddComponent<BoxCollider>(); zsCol.center = new Vector3(0f, 0.08f, 0f); zsCol.size = new Vector3(7.4f, 0.16f, 5.4f); SetLayerRecursively(zenSand, interactableLayer); }
            SpawnMesh("Assets/Art/03_large_moss_rock.fbx", "Zen_IslandRock_Big",   wingRoot, new Vector3(8.5f, 0.14f, 5.6f), 135f, 1.35f);
            SpawnMesh("Assets/Art/04_small_rock.fbx",      "Zen_IslandRock_Small", wingRoot, new Vector3(6.8f, 0.14f, 4.9f), 65f, 0.62f);
            SpawnTreeWithTrunkCollider("Assets/Art/02_bonsai_tree_stage3_mature.fbx", "Zen_FocalPine", wingRoot, new Vector3(6.1f, 0.14f, 7.2f), 25f, 3.1f);
            SpawnMesh("Assets/Art/17_wooden_shrine.fbx",   "East_GardenShrine",    wingRoot, new Vector3(10.2f, 0.14f, 8.2f), -135f, 2.4f);

            SpawnGlowingLantern("Assets/Art/01_stone_lantern.fbx", "East_ZenLantern", wingRoot, new Vector3(4.2f, 0f, 5.2f), -35f, 1.95f, mats, lanterns, isStone: true, isKindleTask: true, interactableLayer: interactableLayer);
            SpawnGlowingLantern("Assets/Art/01_stone_lantern.fbx", "NW_PathLantern",  wingRoot, new Vector3(-4.2f, 0f, 10.4f), 20f, 1.95f, mats, lanterns, isStone: true);

            // --- 12 multi-stage plants ---
            Transform plantsRoot = new GameObject("Courtyard_Plants").transform;
            plantsRoot.SetParent(tasksRoot, false);

            const string B1 = "Assets/Art/02_bonsai_tree_stage1_sapling.fbx";
            const string B2 = "Assets/Art/02_bonsai_tree_stage2_young.fbx";
            const string B3 = "Assets/Art/02_bonsai_tree_stage3_mature.fbx";
            const string S1 = "Assets/Art/21_sakura_tree_stage1_sapling.fbx";
            const string S2 = "Assets/Art/21_sakura_tree_stage2_budding.fbx";
            const string S3 = "Assets/Art/21_sakura_tree_stage3_mature.fbx";
            const string M1 = "Assets/Art/18_bamboo_grove_stage1_shoots.fbx";
            const string M2 = "Assets/Art/18_bamboo_grove_stage2_young.fbx";
            const string M3 = "Assets/Art/18_bamboo_grove_stage3_mature.fbx";
            const string G1 = "Assets/Art/07_grass_tuft_stage1_sprout.fbx";
            const string G2 = "Assets/Art/07_grass_tuft_stage2_medium.fbx";
            const string G3 = "Assets/Art/07_grass_tuft_stage3_mature.fbx";

            // West wing (6 plants)
            CreateMultiStagePlant("Plant_Bonsai_1",  B1, B2, B3, westBedPos + new Vector3( 1.2f, 0.24f,  0.5f), 1.65f, 1, PlantState.Thirsty,   plantsRoot, interactableLayer);
            CreateMultiStagePlant("Plant_Grass_2",   G1, G2, G3, westBedPos + new Vector3(-1.3f, 0.24f, -0.6f), 0.78f, 2, PlantState.Overgrown, plantsRoot, interactableLayer);
            CreateMultiStagePlant("Plant_Bonsai_3", B1, B2, B3, westBedPos + new Vector3(-0.1f, 0.24f, 0.7f), 1.55f, 2, PlantState.Thirsty, plantsRoot, interactableLayer);

            CreateMultiStagePlant("Plant_Bamboo_4",  M1, M2, M3, new Vector3(-7.4f, 0.22f, 2.2f), 2.65f, 1, PlantState.Thirsty,   plantsRoot, interactableLayer);
            CreateMultiStagePlant("Plant_Bamboo_5",  M1, M2, M3, new Vector3(-9.2f, 0.16f, 0.8f), 2.40f, 2, PlantState.Overgrown, plantsRoot, interactableLayer, twoStepCare: true);
            CreateMultiStagePlant("Plant_Sakura_6",  S1, S2, S3, new Vector3(-6.4f, 0.18f, 8.6f), 2.85f, 2, PlantState.Overgrown, plantsRoot, interactableLayer, twoStepCare: true);

            // East Sakura & Shrine Wing (6 plants)
            CreateMultiStagePlant("Plant_Sakura_7",  S1, S2, S3, eastBedPos + new Vector3( 1.2f, 0.24f, -0.5f), 2.75f, 1, PlantState.Thirsty,   plantsRoot, interactableLayer);
            CreateMultiStagePlant("Plant_Bonsai_8",  B1, B2, B3, eastBedPos + new Vector3(-1.2f, 0.24f,  0.4f), 1.60f, 2, PlantState.Overgrown, plantsRoot, interactableLayer, twoStepCare: true);
            CreateMultiStagePlant("Plant_Grass_9",   G1, G2, G3, eastBedPos + new Vector3( 0.0f, 0.24f,  0.8f), 0.72f, 2, PlantState.Overgrown, plantsRoot, interactableLayer);

            CreateMultiStagePlant("Plant_Bamboo_10", M1, M2, M3, new Vector3( 8.6f, 0.00f,  1.2f), 2.75f, 2, PlantState.Overgrown, plantsRoot, interactableLayer, twoStepCare: true);
            CreateMultiStagePlant("Plant_Bonsai_11", B1, B2, B3, new Vector3( 5.4f, 0.00f, 10.8f), 1.65f, 1, PlantState.Thirsty,   plantsRoot, interactableLayer);
            CreateMultiStagePlant("Plant_Sakura_12", S1, S2, S3, new Vector3( 7.6f, 0.00f, 11.4f), 2.95f, 2, PlantState.Thirsty,   plantsRoot, interactableLayer);
        }

        private static void SpawnGardenWell(
            Transform parent, string name, Vector3 pos, float yRot, Dictionary<string, Material> mats, int interactableLayer)
        {
            GameObject well = SpawnMesh($"{CourtyardArt}/Courtyard_Well.obj", name, parent, pos, yRot, -1f, mats, addBoxCollider: false);
            if (well == null) return;
            foreach (Collider c in well.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            // Solid stone barrel + 2 slim cedar post colliders (walk right up to rim, never clip through posts)
            CapsuleCollider trunkCol = well.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, 0.55f, 0f);
            trunkCol.radius = 0.96f;
            trunkCol.height = 1.10f;
            foreach (float px in new[] { -0.96f, 0.96f })
            {
                GameObject postColGo = new GameObject("WellPostCol");
                postColGo.transform.SetParent(well.transform, false);
                postColGo.transform.localPosition = new Vector3(px, 1.25f, 0f);
                CapsuleCollider pc = postColGo.AddComponent<CapsuleCollider>();
                pc.radius = 0.12f;
                pc.height = 2.30f;
            }

            GameObject badgeGo = new GameObject("WellBadge");
            badgeGo.transform.SetParent(well.transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, 3.60f, 0f);
            badgeGo.transform.localScale = Vector3.one * 0.055f;
            TextMeshPro badgeTmp = badgeGo.AddComponent<TextMeshPro>();
            if (s_ShakkeiFont != null) badgeTmp.font = s_ShakkeiFont;
            badgeTmp.fontSize = 32f;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.outlineWidth = 0.16f;
            badgeTmp.outlineColor = new Color(0.08f, 0.07f, 0.06f, 0.94f);
            badgeTmp.rectTransform.sizeDelta = new Vector2(54f, 14f);

            SetLayerRecursively(well, interactableLayer);

            GardenWell gw = well.AddComponent<GardenWell>();
            SerializedObject so = new SerializedObject(gw);
            so.FindProperty("interactDistance").floatValue = 4.2f;
            so.FindProperty("holdDuration").floatValue = 1.2f;
            so.FindProperty("wellBadgeText").objectReferenceValue = badgeTmp;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Plant CreateMultiStagePlant(
            string name, string stage1Path, string stage2Path, string stage3Path,
            Vector3 worldPos, float matureHeight, int startingStage, PlantState startingState,
            Transform parent, int interactableLayer, bool twoStepCare = false)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            GameObject visualHolder = new GameObject("VisualRoot");
            visualHolder.transform.SetParent(root.transform, false);
            visualHolder.transform.localPosition = Vector3.zero;

            float yaw = Random.Range(0f, 360f);
            GameObject s1 = SpawnMesh(stage1Path, "Stage1_Sapling", visualHolder.transform, worldPos, yaw, matureHeight * 0.45f, null, addBoxCollider: false);
            GameObject s2 = SpawnMesh(stage2Path, "Stage2_Young",   visualHolder.transform, worldPos, yaw, matureHeight * 0.72f, null, addBoxCollider: false);
            GameObject s3 = SpawnMesh(stage3Path, "Stage3_Mature",  visualHolder.transform, worldPos, yaw, matureHeight,         null, addBoxCollider: false);
            foreach (Collider c in visualHolder.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            // Trigger interaction collider (walkable)
            BoxCollider trig = root.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, Mathf.Max(0.65f, matureHeight * 0.42f), 0f);
            trig.size = new Vector3(1.35f, Mathf.Max(1.3f, matureHeight * 0.85f), 1.35f);

            // Slim trunk collider only for tall trees (>2.1m) so you can walk right under the canopy
            if (matureHeight > 2.1f)
            {
                CapsuleCollider trunk = root.AddComponent<CapsuleCollider>();
                trunk.center = new Vector3(0f, 0.9f, 0f);
                trunk.radius = 0.24f;
                trunk.height = 1.8f;
            }

            // World-space state badge
            GameObject badgeGo = new GameObject("StateBadge");
            badgeGo.transform.SetParent(root.transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, Mathf.Clamp(matureHeight * 0.78f + 0.55f, 1.35f, 2.85f), 0f);
            badgeGo.transform.localScale = Vector3.one * 0.06f;
            TextMeshPro badgeTmp = badgeGo.AddComponent<TextMeshPro>();
            if (s_ShakkeiFont != null) badgeTmp.font = s_ShakkeiFont;
            badgeTmp.fontSize = 34f;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.characterSpacing = 2f;
            badgeTmp.outlineWidth = 0.16f;
            badgeTmp.outlineColor = new Color(0.08f, 0.07f, 0.06f, 0.94f);
            badgeTmp.rectTransform.sizeDelta = new Vector2(56f, 9f);

            SetLayerRecursively(root, interactableLayer);

            Plant plant = root.AddComponent<Plant>();
            SerializedObject so = new SerializedObject(plant);
            so.FindProperty("interactDistance").floatValue = 4.0f;
            so.FindProperty("holdDuration").floatValue = 1.35f;
            so.FindProperty("startingState").enumValueIndex = (int)startingState;
            so.FindProperty("needsWaterAfterPrune").boolValue = twoStepCare;
            so.FindProperty("growFullCycle").boolValue = (startingStage == 1);
            so.FindProperty("startingStage").intValue = startingStage;
            so.FindProperty("stage1Visual").objectReferenceValue = s1;
            so.FindProperty("stage2Visual").objectReferenceValue = s2;
            so.FindProperty("stage3Visual").objectReferenceValue = s3;
            so.FindProperty("minSecondsUntilNeed").floatValue = 75f;
            so.FindProperty("maxSecondsUntilNeed").floatValue = 135f;
            so.FindProperty("visualRoot").objectReferenceValue = visualHolder.transform;
            so.FindProperty("stateBadgeText").objectReferenceValue = badgeTmp;
            so.FindProperty("healthyColor").colorValue = Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();

            AttachGrowthConnector(plant, stage1Path, stage2Path, stage3Path);
            return plant;
        }

        private static GameObject SpawnTreeWithTrunkCollider(
            string assetPath, string name, Transform parent, Vector3 pos, float yRot, float height)
        {
            // Unscaled (1,1,1) root guarantees trunk CapsuleCollider is 0.28m world-space trunk radius
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.identity;

            GameObject mesh = SpawnMesh(assetPath, "TreeMesh", root.transform, pos, yRot, height, null, addBoxCollider: false);
            if (mesh != null)
            {
                foreach (Collider c in mesh.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }

            CapsuleCollider trunk = root.AddComponent<CapsuleCollider>();
            trunk.center = new Vector3(0f, 1.0f, 0f);
            trunk.radius = 0.28f;
            trunk.height = 2.0f;
            return root;
        }

        // Lora TMP font asset
        private static TMP_FontAsset EnsureShakkeiFontAsset()
        {
            TMP_FontAsset regular = BuildCrispLoraSDF($"{FontDir}/Lora-Regular.ttf", $"{FontDir}/Shakkei_Lora_SDF.asset");
            TMP_FontAsset bold = BuildCrispLoraSDF($"{FontDir}/Lora-Bold.ttf", $"{FontDir}/Shakkei_Lora_Bold_SDF.asset");

            if (regular != null && bold != null && regular.fontWeightTable != null && regular.fontWeightTable.Length > 7)
            {
                regular.fontWeightTable[7].regularTypeface = bold;
                EditorUtility.SetDirty(regular);
                AssetDatabase.SaveAssets();
            }
            return regular != null ? regular : TMP_Settings.defaultFontAsset;
        }

        private static TMP_FontAsset BuildCrispLoraSDF(string ttfPath, string outputAssetPath)
        {
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null) return null;

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outputAssetPath) != null)
                AssetDatabase.DeleteAsset(outputAssetPath);

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (fontAsset == null) return null;

            const string preloadChars =
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !@#$%^&*()-_=+[]{}|;:',.<>/?\u00B7\u2014\u2013";
            fontAsset.TryAddCharacters(preloadChars, out _);

            Shader sdfShader = Shader.Find("TextMeshPro/Distance Field");
            if (sdfShader != null && fontAsset.material != null)
                fontAsset.material.shader = sdfShader;

            fontAsset.name = Path.GetFileNameWithoutExtension(outputAssetPath);
            AssetDatabase.CreateAsset(fontAsset, outputAssetPath);

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D tex = fontAsset.atlasTextures[i];
                    if (tex == null) continue;
                    tex.name = $"{fontAsset.name}_Atlas_{i}";
                    tex.filterMode = FilterMode.Bilinear;
                    tex.anisoLevel = 4;
                    if (!AssetDatabase.Contains(tex)) AssetDatabase.AddObjectToAsset(tex, fontAsset);
                }
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = $"{fontAsset.name}_Material";
                if (!AssetDatabase.Contains(fontAsset.material))
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        // Tool assets and held prefabs
        private static ToolData EnsureToolAsset(string assetName, string displayName, ToolType type, float bobMult)
        {
            EnsureDirectory(ToolsDir);
            string path = $"{ToolsDir}/{assetName}.asset";
            ToolData asset = AssetDatabase.LoadAssetAtPath<ToolData>(path);
            if (asset == null)
            {
                if (File.Exists(path))
                {
                    AssetDatabase.DeleteAsset(path);
                    AssetDatabase.Refresh();
                }
                asset = ScriptableObject.CreateInstance<ToolData>();
                asset.displayName = displayName;
                asset.type = type;
                asset.bobMultiplier = bobMult;
                asset.useAnimationTrigger = "Use";
                AssetDatabase.CreateAsset(asset, path);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(path);
            }
            else
            {
                asset.displayName = displayName;
                asset.type = type;
                asset.bobMultiplier = bobMult;
                EditorUtility.SetDirty(asset);
            }
            return asset;
        }

        private static Bounds CalculateExactMeshBounds(GameObject go, Transform relativeTo)
        {
            bool hasBounds = false;
            Bounds total = new Bounds(Vector3.zero, Vector3.zero);

            void EncapsulateMesh(Mesh m, Transform t)
            {
                if (m == null) return;
                Bounds mb = m.bounds;
                Matrix4x4 mat = relativeTo.worldToLocalMatrix * t.localToWorldMatrix;
                Vector3 min = mb.min;
                Vector3 max = mb.max;
                for (int xi = 0; xi < 2; xi++)
                for (int yi = 0; yi < 2; yi++)
                for (int zi = 0; zi < 2; zi++)
                {
                    Vector3 corner = new Vector3(xi == 0 ? min.x : max.x, yi == 0 ? min.y : max.y, zi == 0 ? min.z : max.z);
                    Vector3 p = mat.MultiplyPoint3x4(corner);
                    if (!hasBounds) { total = new Bounds(p, Vector3.zero); hasBounds = true; }
                    else { total.Encapsulate(p); }
                }
            }

            foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf != null) EncapsulateMesh(mf.sharedMesh, mf.transform);

            foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr != null) EncapsulateMesh(smr.sharedMesh, smr.transform);

            return hasBounds ? total : new Bounds(Vector3.zero, Vector3.one * 0.25f);
        }

        // axisAlignMode: 0 = WateringCan (horizontal spout -> +Z), 1 = Shears (blades -> +Z), 2 = Broom (handle -> +Y)
        private static GameObject BuildHeldToolPrefab(
            string fbxPath, string fallbackObjPath, string prefabName, float targetMajorSize,
            Vector3 localPos, Vector3 localEuler, int axisAlignMode,
            Dictionary<string, Material> mats, Material fallbackToolMat, ToolData toolAsset)
        {
            EnsureDirectory(PrefabDir);
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            bool usingFallback = false;
            if (src == null || src.GetComponentsInChildren<Renderer>(true).Length == 0)
            {
                src = AssetDatabase.LoadAssetAtPath<GameObject>(fallbackObjPath);
                usingFallback = true;
            }
            if (src == null) return null;

            GameObject root = new GameObject(prefabName);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            GameObject mesh = Object.Instantiate(src);
            mesh.name = "ToolMesh";
            mesh.transform.SetParent(root.transform, false);
            mesh.transform.localPosition = Vector3.zero;
            mesh.transform.localRotation = Quaternion.identity;
            mesh.transform.localScale = Vector3.one;

            // Strip Animator & legacy Animation components from FBX imports so they never override tool transforms
            foreach (Animator anim in mesh.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(anim);
            foreach (Animation legacyAnim in mesh.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(legacyAnim);

            Bounds checkBounds = CalculateExactMeshBounds(mesh, root.transform);
            float checkMag = checkBounds.size.magnitude;
            if (!usingFallback && (float.IsNaN(checkMag) || checkMag < 0.001f || checkMag > 10000f))
            {
                Object.DestroyImmediate(mesh);
                GameObject fbSrc = AssetDatabase.LoadAssetAtPath<GameObject>(fallbackObjPath);
                if (fbSrc != null)
                {
                    mesh = Object.Instantiate(fbSrc);
                    mesh.name = "ToolMesh";
                    mesh.transform.SetParent(root.transform, false);
                    mesh.transform.localPosition = Vector3.zero;
                    mesh.transform.localRotation = Quaternion.identity;
                    mesh.transform.localScale = Vector3.one;
                    usingFallback = true;
                }
            }

            if (usingFallback)
            {
                ApplyCourtyardMaterials(mesh, mats);
            }
            else
            {
                foreach (Renderer r in mesh.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] sm = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < sm.Length; i++)
                    {
                        bool badShader = sm[i] != null && sm[i].shader != null &&
                            !sm[i].shader.name.Contains("Universal Render Pipeline");
                        if (sm[i] == null || badShader || sm[i].name.Contains("Default-Material") || sm[i].name == "Lit")
                        {
                            sm[i] = fallbackToolMat;
                            changed = true;
                        }
                    }
                    if (changed) r.sharedMaterials = sm;
                }
            }

            // Auto-align arbitrary FBX axes so every tool points forward naturally in the player's hand
            Bounds preAlign = CalculateExactMeshBounds(mesh, root.transform);
            Vector3 s = preAlign.size;
            if (!usingFallback)
            {
                if (axisAlignMode == 0 && s.x > s.z * 1.15f)
                    mesh.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                else if (axisAlignMode == 1)
                {
                    if (s.x >= s.y && s.x >= s.z) mesh.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    else if (s.y >= s.x && s.y >= s.z) mesh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
                else if (axisAlignMode == 2)
                {
                    if (s.x >= s.y && s.x >= s.z) mesh.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    else if (s.z >= s.x && s.z >= s.y) mesh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }

            Bounds rawBounds = CalculateExactMeshBounds(mesh, root.transform);
            float major = Mathf.Max(rawBounds.size.x, Mathf.Max(rawBounds.size.y, rawBounds.size.z));
            float scaleFactor = major > 0.0001f ? (targetMajorSize / major) : 1f;
            mesh.transform.localScale = Vector3.one * scaleFactor;

            Bounds scaledBounds = CalculateExactMeshBounds(mesh, root.transform);
            mesh.transform.localPosition = -scaledBounds.center;

            foreach (Collider c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = true;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            SetLayerRecursively(root, 0);

            string prefabPath = $"{PrefabDir}/{prefabName}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            if (toolAsset != null)
            {
                SerializedObject tSo = new SerializedObject(toolAsset);
                tSo.FindProperty("heldPrefab").objectReferenceValue = saved;
                tSo.FindProperty("heldLocalPosition").vector3Value = localPos;
                tSo.FindProperty("heldLocalEulerAngles").vector3Value = localEuler;
                tSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(toolAsset);
            }

            return saved;
        }

        // Materials, lanterns, and scene helpers
        private static Dictionary<string, Material> CreateCourtyardMaterials()
        {
            EnsureDirectory(CourtyardMat);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var dict = new Dictionary<string, Material>();

            Material MakeMat(string name, Color color, string texName = null, float tiling = 1f, float smoothness = 0.06f, Color? emission = null)
            {
                string path = $"{CourtyardMat}/{name}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, path);
                }

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                else mat.color = color;
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);

                if (emission.HasValue)
                {
                    mat.EnableKeyword("_EMISSION");
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
                }

                if (!string.IsNullOrEmpty(texName))
                {
                    Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{CourtyardTex}/{texName}");
                    if (tex != null)
                    {
                        if (mat.HasProperty("_BaseMap"))
                        {
                            mat.SetTexture("_BaseMap", tex);
                            mat.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
                        }
                        else
                        {
                            mat.mainTexture = tex;
                            mat.mainTextureScale = new Vector2(tiling, tiling);
                        }
                    }
                }

                EditorUtility.SetDirty(mat);
                return mat;
            }

            dict["Ground"]       = MakeMat("Mat_CourtyardGround", Color.white, "Tex_CourtyardGround.png", 10f);
            dict["Plaster"]      = MakeMat("Mat_PlasterWall", Color.white, "Tex_PlasterWall.png", 2f);
            dict["ShojiPaper"]   = MakeMat("Mat_ShojiPaper", new Color(0.95f, 0.89f, 0.74f), smoothness: 0.02f);
            dict["RoofTile"]     = MakeMat("Mat_RoofTile", new Color(0.16f, 0.18f, 0.22f));
            dict["DarkTimber"]   = MakeMat("Mat_DarkTimber", new Color(0.21f, 0.13f, 0.08f));
            dict["WarmWood"]     = MakeMat("Mat_WarmWood", new Color(0.46f, 0.30f, 0.17f));
            dict["Vermilion"]    = MakeMat("Mat_Vermilion", new Color(0.76f, 0.20f, 0.13f));
            dict["StoneBase"]    = MakeMat("Mat_StoneBase", new Color(0.42f, 0.44f, 0.46f));
            dict["StoneSlab"]    = MakeMat("Mat_StoneSlab", new Color(0.37f, 0.40f, 0.43f));
            dict["StoneLantern"] = MakeMat("Mat_StoneLantern", new Color(0.47f, 0.49f, 0.45f), smoothness: 0.04f);
            dict["LanternFlame"] = MakeMat("Mat_LanternFlame", new Color(1.0f, 0.84f, 0.48f), smoothness: 0.1f, emission: new Color(1.0f, 0.68f, 0.24f) * 2.2f);
            dict["ToolCopper"]   = MakeMat("Mat_ToolCopper", new Color(0.27f, 0.56f, 0.49f), smoothness: 0.28f);
            dict["ToolSteel"]    = MakeMat("Mat_ToolSteel", new Color(0.32f, 0.34f, 0.38f), smoothness: 0.38f);
            dict["ZenSand"]      = MakeMat("Mat_ZenSand", Color.white, "Tex_SandFlat.png", 5f);
            dict["RichSoil"]     = MakeMat("Mat_RichSoil", Color.white, "Tex_Soil.png", 3f);
            Material pondMat = MakeMat("Mat_PondWater", new Color(0.75f, 0.90f, 0.96f, 0.58f), "Tex_PondWater.png", 4f, smoothness: 0.55f);
            pondMat.SetFloat("_Surface", 1f);
            pondMat.SetFloat("_Blend", 0f);
            pondMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            pondMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            pondMat.SetInt("_ZWrite", 0);
            pondMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            pondMat.renderQueue = 3000;
            dict["PondWater"] = pondMat;
            dict["BambooGreen"]  = MakeMat("Mat_BambooGreen", new Color(0.33f, 0.53f, 0.24f));
            dict["MossMound"]    = MakeMat("Mat_MossMound", new Color(0.28f, 0.44f, 0.22f));
            dict["MountainNear"] = MakeMat("Mat_MountainNear", new Color(0.28f, 0.37f, 0.36f), smoothness: 0.0f);
            dict["MountainFar"]  = MakeMat("Mat_MountainFar", new Color(0.42f, 0.48f, 0.56f), smoothness: 0.0f);
            dict["LeafOrange"]   = MakeMat("Mat_LeafOrange", new Color(0.79f, 0.32f, 0.12f));
            dict["LeafGold"]     = MakeMat("Mat_LeafGold", new Color(0.88f, 0.57f, 0.16f));
            dict["LeafBrown"]    = MakeMat("Mat_LeafBrown", new Color(0.54f, 0.24f, 0.11f));
            dict["IndigoSleeve"] = MakeMat("Mat_IndigoSleeve", new Color(0.14f, 0.19f, 0.32f));
            dict["SkinWarm"]     = MakeMat("Mat_SkinWarm", new Color(0.85f, 0.67f, 0.54f));

            return dict;
        }

        private static void ApplyCourtyardMaterials(GameObject root, Dictionary<string, Material> mats)
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] shared = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    string matName = shared[i] != null ? shared[i].name : r.gameObject.name;
                    foreach (var kv in mats)
                    {
                        if (matName.Contains(kv.Key))
                        {
                            shared[i] = kv.Value;
                            changed = true;
                            break;
                        }
                    }
                }
                if (changed) r.sharedMaterials = shared;
            }
        }

        private static GameObject SpawnGlowingLantern(
            string assetPath, string name, Transform parent, Vector3 pos, float yRot, float height,
            Dictionary<string, Material> mats, List<GameObject> lanterns,
            bool isStone = true, bool isKindleTask = false, int interactableLayer = 0)
        {
            // Unscaled (1,1,1) root guarantees collider, flame core, and badge are exact world-space sizes
            GameObject lantern = new GameObject(name);
            lantern.transform.SetParent(parent, false);
            lantern.transform.position = pos;
            lantern.transform.rotation = Quaternion.identity;

            GameObject mesh = SpawnMesh(assetPath, "LanternMesh", lantern.transform, pos, yRot, height, null, addBoxCollider: false);
            if (mesh == null) { Object.DestroyImmediate(lantern); return null; }
            foreach (Collider c in mesh.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            // Replace plain white FBX default material with weathered mossy stone or aged cedar
            Material bodyMat = isStone ? mats["StoneLantern"] : mats["DarkTimber"];
            foreach (Renderer r in mesh.GetComponentsInChildren<Renderer>(true))
            {
                Material[] sm = r.sharedMaterials;
                for (int i = 0; i < sm.Length; i++) sm[i] = bodyMat;
                r.sharedMaterials = sm;
            }

            // Slim post/pillar collider so players never snag on wide lantern roofs
            CapsuleCollider col = lantern.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.radius = 0.34f;
            col.height = height;

            // Emissive warm amber paper core inside the lantern head
            GameObject flameCore = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flameCore.name = "LanternFlameCore";
            Object.DestroyImmediate(flameCore.GetComponent<Collider>());
            flameCore.transform.SetParent(lantern.transform, false);
            flameCore.transform.localPosition = new Vector3(0f, height * 0.72f, 0f);
            flameCore.transform.localScale = new Vector3(0.24f, 0.28f, 0.24f);
            flameCore.GetComponent<Renderer>().sharedMaterial = mats["LanternFlame"];

            GameObject lightGo = new GameObject("LanternGlow");
            lightGo.transform.SetParent(lantern.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, height * 0.72f, 0f);
            Light pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1.0f, 0.72f, 0.36f);
            pt.intensity = 2.4f;
            pt.range = 8.5f;
            pt.shadows = LightShadows.None;

            if (isKindleTask)
            {
                GameObject badgeGo = new GameObject("LanternBadge");
                badgeGo.transform.SetParent(lantern.transform, false);
                badgeGo.transform.localPosition = new Vector3(0f, height + 0.38f, 0f);
                badgeGo.transform.localScale = Vector3.one * 0.06f;
                TextMeshPro badgeTmp = badgeGo.AddComponent<TextMeshPro>();
                if (s_ShakkeiFont != null) badgeTmp.font = s_ShakkeiFont;
                badgeTmp.fontSize = 34f;
                badgeTmp.alignment = TextAlignmentOptions.Center;
                badgeTmp.fontStyle = FontStyles.Bold;
                badgeTmp.outlineWidth = 0.16f;
                badgeTmp.outlineColor = new Color(0.08f, 0.07f, 0.06f, 0.94f);
                badgeTmp.rectTransform.sizeDelta = new Vector2(46f, 8f);

                SetLayerRecursively(lantern, interactableLayer);
                LanternTask lt = lantern.AddComponent<LanternTask>();
                SerializedObject ltSo = new SerializedObject(lt);
                ltSo.FindProperty("interactDistance").floatValue = 3.8f;
                ltSo.FindProperty("holdDuration").floatValue = 1.1f;
                ltSo.FindProperty("lanternLight").objectReferenceValue = pt;
                ltSo.FindProperty("flameCoreVisual").objectReferenceValue = flameCore;
                ltSo.FindProperty("badgeText").objectReferenceValue = badgeTmp;
                ltSo.FindProperty("startsLit").boolValue = false;
                ltSo.ApplyModifiedPropertiesWithoutUndo();
            }

            if (!isKindleTask) lanterns.Add(lantern);
            return lantern;
        }

        private static GameObject SpawnMesh(
            string assetPath, string instanceName, Transform parent,
            Vector3 position, float yRotation, float targetHeight = -1f,
            Dictionary<string, Material> courtyardMats = null, bool addBoxCollider = true)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = instanceName;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);

            if (courtyardMats != null) ApplyCourtyardMaterials(go, courtyardMats);

            if (targetHeight > 0f)
            {
                Bounds b = CalculateBounds(go);
                if (b.size.y > 0.001f)
                    go.transform.localScale *= (targetHeight / b.size.y);
            }

            Bounds finalBounds = CalculateBounds(go);
            go.transform.position += new Vector3(0f, position.y - finalBounds.min.y, 0f);

            if (addBoxCollider && go.GetComponentInChildren<Collider>() == null)
            {
                Bounds colBounds = CalculateBounds(go);
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.center = go.transform.InverseTransformPoint(colBounds.center);
                Vector3 lossy = go.transform.lossyScale;
                bc.size = new Vector3(
                    colBounds.size.x / Mathf.Max(0.001f, Mathf.Abs(lossy.x)),
                    colBounds.size.y / Mathf.Max(0.001f, Mathf.Abs(lossy.y)),
                    colBounds.size.z / Mathf.Max(0.001f, Mathf.Abs(lossy.z)));
            }
            return go;
        }

        private static void SpawnLeafPile(
            Transform parent, string name, Vector3 pos, float yRot, Dictionary<string, Material> mats, int interactableLayer)
        {
            GameObject pileRoot = new GameObject(name);
            pileRoot.transform.SetParent(parent, false);
            pileRoot.transform.position = pos;

            GameObject mesh = SpawnMesh($"{CourtyardArt}/Courtyard_LeafPile.obj", "LeafMesh", pileRoot.transform,
                pos, yRot, -1f, mats, addBoxCollider: false);

            BoxCollider bc = pileRoot.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, 0.18f, 0f);
            bc.size = new Vector3(1.55f, 0.42f, 1.55f);

            SetLayerRecursively(pileRoot, interactableLayer);

            FallenLeaves comp = pileRoot.AddComponent<FallenLeaves>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("interactDistance").floatValue = 4.0f;
            so.FindProperty("holdDuration").floatValue = 1.25f;
            so.FindProperty("visualRoot").objectReferenceValue = mesh != null ? mesh : pileRoot;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildPerimeter(
            Transform envRoot, Dictionary<string, Material> mats,
            float width, float length, float zOffset, bool openNorthGate, bool hasVerandaSouth)
        {
            float halfW = width * 0.5f;
            float zMin = zOffset - length * 0.5f;
            float zMax = zOffset + length * 0.5f;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Courtyard_Ground";
            ground.transform.SetParent(envRoot, false);
            ground.transform.position = new Vector3(0f, -0.5f, zOffset);
            ground.transform.localScale = new Vector3(width + 6f, 1f, length + 6f);
            ground.GetComponent<Renderer>().sharedMaterial = mats["Ground"];

            Transform wallsRoot = new GameObject("Perimeter_Walls").transform;
            wallsRoot.SetParent(envRoot, false);
            string wallObj = $"{CourtyardArt}/Courtyard_WallSection.obj";

            // Wide distant valley ground skirt so Distant Pagoda & Mountains never float in void
            GameObject valleyGround = GameObject.CreatePrimitive(PrimitiveType.Cube);
            valleyGround.name = "Outer_ValleyGround";
            valleyGround.transform.SetParent(envRoot, false);
            valleyGround.transform.position = new Vector3(0f, -0.65f, zOffset + 12f);
            valleyGround.transform.localScale = new Vector3(180f, 1f, 180f);
            valleyGround.GetComponent<Renderer>().sharedMaterial = mats["MossMound"];

            // Flush West/East perimeter walls from zMin (-16) to zMax-0.5 (+17.5) 
            float[] sideZs = { -14.0f, -10.0f, -6.0f, -2.0f, 2.0f, 6.0f, 10.0f, 14.0f, 15.6f };
            for (int i = 0; i < sideZs.Length; i++)
            {
                SpawnMesh(wallObj, $"Wall_West_{i}", wallsRoot, new Vector3(-halfW, 0f, sideZs[i]),  90f, -1f, mats, addBoxCollider: false);
                SpawnMesh(wallObj, $"Wall_East_{i}", wallsRoot, new Vector3( halfW, 0f, sideZs[i]), -90f, -1f, mats, addBoxCollider: false);
            }

            // South perimeter walls (cap east corner if needed)
            float lastSouthX = -halfW;
            for (float x = -halfW + 2f; x <= halfW - 2f + 0.01f; x += 4f)
            {
                lastSouthX = x;
                if (hasVerandaSouth && Mathf.Abs(x) < 2.2f) continue;
                SpawnMesh(wallObj, $"Wall_South_{x:F0}", wallsRoot, new Vector3(x, 0f, zMin), 0f, -1f, mats, addBoxCollider: false);
            }
            if (lastSouthX < halfW - 2.1f)
                SpawnMesh(wallObj, "Wall_South_EastCap", wallsRoot, new Vector3(halfW - 2f, 0f, zMin), 0f, -1f, mats, addBoxCollider: false);

            // North perimeter walls (overlap Gate_FlankPiers when north gate is open)
            if (openNorthGate)
            {
                float[] northXs = { -12.0f, -8.0f, -4.5f, 4.5f, 8.0f, 12.0f };
                for (int i = 0; i < northXs.Length; i++)
                    SpawnMesh(wallObj, $"Wall_North_{i}", wallsRoot, new Vector3(northXs[i], 0f, zMax - 0.5f), 180f, -1f, mats, addBoxCollider: false);
            }
            else
            {
                float lastNorthX = -halfW;
                for (float x = -halfW + 2f; x <= halfW - 2f + 0.01f; x += 4f)
                {
                    lastNorthX = x;
                    SpawnMesh(wallObj, $"Wall_North_{x:F0}", wallsRoot, new Vector3(x, 0f, zMax - 0.5f), 180f, -1f, mats, addBoxCollider: false);
                }
                if (lastNorthX < halfW - 2.1f)
                    SpawnMesh(wallObj, "Wall_North_EastCap", wallsRoot, new Vector3(halfW - 2f, 0f, zMax - 0.5f), 180f, -1f, mats, addBoxCollider: false);
            }

            Transform colRoot = new GameObject("Perimeter_SolidColliders").transform;
            colRoot.SetParent(envRoot, false);
            AddBoundaryBox(colRoot, "Bound_West",  new Vector3(-halfW + 0.15f, 2f, zOffset), new Vector3(0.8f, 5f, length + 2f));
            AddBoundaryBox(colRoot, "Bound_East",  new Vector3( halfW - 0.15f, 2f, zOffset), new Vector3(0.8f, 5f, length + 2f));
            AddBoundaryBox(colRoot, "Bound_South", new Vector3(0f, 2f, zMin - 0.2f), new Vector3(width + 2f, 5f, 0.8f));
            AddBoundaryBox(colRoot, "Bound_North", new Vector3(0f, 2f, zMax - 0.35f), new Vector3(width + 2f, 5f, 0.9f));
        }

        private static void BuildVeranda(Transform envRoot, Dictionary<string, Material> mats)
        {
            Transform verandaRoot = new GameObject("Stage0_VerandaSpawn").transform;
            verandaRoot.SetParent(envRoot, false);
            SpawnMesh($"{CourtyardArt}/Courtyard_Veranda.obj", "Engawa_Veranda", verandaRoot,
                new Vector3(0f, 0f, -15.0f), 0f, -1f, mats, addBoxCollider: false);

            AddBoundaryBox(verandaRoot, "Veranda_DeckCol", new Vector3(0f, 0.23f, -15.0f), new Vector3(6.4f, 0.46f, 3.2f));
            AddRampCollider(verandaRoot, "Veranda_StepRamp", new Vector3(0f, 0.18f, -12.95f), new Vector3(3.4f, 0.24f, 1.55f), 17f);
            AddBoundaryBox(verandaRoot, "Veranda_SideWallL", new Vector3(-2.9f, 1.8f, -15.0f), new Vector3(0.35f, 3.0f, 3.0f));
            AddBoundaryBox(verandaRoot, "Veranda_SideWallR", new Vector3( 2.9f, 1.8f, -15.0f), new Vector3(0.35f, 3.0f, 3.0f));
            AddBoundaryBox(verandaRoot, "Veranda_FrontL", new Vector3(-2.15f, 1.8f, -13.52f), new Vector3(1.5f, 3.0f, 0.3f));
            AddBoundaryBox(verandaRoot, "Veranda_FrontR", new Vector3( 2.15f, 1.8f, -13.52f), new Vector3(1.5f, 3.0f, 0.3f));
            AddBoundaryBox(verandaRoot, "Veranda_BackWall", new Vector3(0f, 1.8f, -16.45f), new Vector3(6.4f, 3.0f, 0.35f));
        }

        private static void BuildSeamlessToriiGateExit(
            Transform envRoot, Dictionary<string, Material> mats, CareScoreManager careScore,
            int interactableLayer, List<GameObject> lanterns)
        {
            Transform exitRoot = new GameObject("Stage3_RedToriiGate").transform;
            exitRoot.SetParent(envRoot, false);

            SpawnMesh($"{CourtyardArt}/Courtyard_StoneSteps.obj", "Gate_StoneSteps", exitRoot,
                new Vector3(0f, 0f, 15.2f), 0f, -1f, mats, addBoxCollider: false);
            AddRampCollider(exitRoot, "Gate_StepsRamp",     new Vector3(0f, 0.26f, 14.90f), new Vector3(4.6f, 0.24f, 2.55f), -16f);
            AddBoundaryBox(exitRoot,  "Gate_TopLandingCol", new Vector3(0f, 0.33f, 16.72f), new Vector3(4.6f, 0.66f, 2.20f));

            string pierObj = $"{CourtyardArt}/Courtyard_GatePier.obj";
            SpawnMesh(pierObj, "Gate_FlankPier_Left",  exitRoot, new Vector3(-2.65f, 0f, 17.5f), 180f, -1f, mats, addBoxCollider: true);
            SpawnMesh(pierObj, "Gate_FlankPier_Right", exitRoot, new Vector3( 2.65f, 0f, 17.5f), 180f, -1f, mats, addBoxCollider: true);

            // Stands solidly on top of extended Gate_StoneSteps terrace (Z=15.6..17.8, Y=0.66)
            GameObject gate = SpawnMesh("Assets/Art/05_torii_gate_with_doors.fbx", "Red_Torii_Gate", exitRoot,
                new Vector3(0f, 0.64f, 17.0f), 0f, 5.1f);
            if (gate != null)
            {
                SetLayerRecursively(gate, interactableLayer);
                ZoneGate zg = gate.AddComponent<ZoneGate>();
                SerializedObject so = new SerializedObject(zg);
                so.FindProperty("interactDistance").floatValue = 4.8f;
                so.FindProperty("holdDuration").floatValue = 0f;
                so.FindProperty("careManager").objectReferenceValue = careScore;
                so.FindProperty("nextSceneName").stringValue = "";
                so.ApplyModifiedPropertiesWithoutUndo();

                ZoneUnlockConnector unlockConn = gate.AddComponent<ZoneUnlockConnector>();
                SerializedObject uSo = new SerializedObject(unlockConn);
                uSo.FindProperty("careManager").objectReferenceValue = careScore;
                uSo.ApplyModifiedPropertiesWithoutUndo();
            }

            SpawnGlowingLantern("Assets/Art/01_stone_lantern.fbx", "Gate_Lantern_L", exitRoot, new Vector3(-3.1f, 0f, 14.2f), 15f, 2.05f, mats, lanterns, isStone: true, isKindleTask: true, interactableLayer: interactableLayer);
            SpawnGlowingLantern("Assets/Art/01_stone_lantern.fbx", "Gate_Lantern_R", exitRoot, new Vector3( 3.1f, 0f, 14.2f), -15f, 2.05f, mats, lanterns, isStone: true);
        }

        private static void BuildShakkeiHorizon(
            Transform envRoot, Dictionary<string, Material> mats,
            float radiusX, float zMax, bool includePagoda)
        {
            Transform bgRoot = new GameObject("BorrowedScenery_Shakkei").transform;
            bgRoot.SetParent(envRoot, false);

            SpawnMesh($"{CourtyardArt}/Courtyard_MountainRing.obj", "Shakkei_Mountains", bgRoot,
                new Vector3(0f, -1.0f, 4f), 0f, -1f, mats, addBoxCollider: false);

            if (includePagoda)
            {
                SpawnMesh($"{CourtyardArt}/Courtyard_DistantPagoda.obj", "Shakkei_DistantPagoda", bgRoot,
                    new Vector3(11.5f, -0.15f, 38.0f), -22f, 16.5f, mats, addBoxCollider: false);
            }

            string sakuraFbx = "Assets/Art/21_sakura_tree_stage3_mature.fbx";
            string bambooFbx = "Assets/Art/18_bamboo_grove_stage3_mature.fbx";

            Vector3[] sakuraSpots =
            {
                new Vector3(-11.0f, -0.20f, zMax + 0.5f),
                new Vector3( -1.5f, -0.20f, zMax + 5.2f),
                new Vector3(  9.5f, -0.20f, zMax + 1.0f),
                new Vector3(-radiusX, -0.20f, 9.0f),
                new Vector3( radiusX, -0.20f, 6.0f),
                new Vector3(-radiusX, -0.20f, -5.0f),
                new Vector3( radiusX, -0.20f, -7.0f),
            };
            for (int i = 0; i < sakuraSpots.Length; i++)
                SpawnMesh(sakuraFbx, $"Shakkei_Sakura_{i}", bgRoot, sakuraSpots[i], i * 67f, 6.8f + (i % 2) * 1.2f, null, addBoxCollider: false);

            Vector3[] bambooSpots =
            {
                new Vector3( radiusX, -0.20f, 13.0f),
                new Vector3(-radiusX, -0.20f, 14.5f),
                new Vector3( radiusX, -0.20f, -1.0f),
                new Vector3(-radiusX, -0.20f, 1.5f),
            };
            for (int i = 0; i < bambooSpots.Length; i++)
                SpawnMesh(bambooFbx, $"Shakkei_Bamboo_{i}", bgRoot, bambooSpots[i], i * 90f, 6.0f, null, addBoxCollider: false);
        }

        private static GameObject BuildPlayerRig(
            Vector3 spawnPos, int playerLayer, Dictionary<string, Material> mats,
            ToolData can, ToolData shears, ToolData broom,
            GameObject canPrefab, GameObject shearsPrefab, GameObject broomPrefab)
        {
            GameObject player = new GameObject("Player");
            player.transform.position = spawnPos;
            player.transform.rotation = Quaternion.identity;
            player.layer = playerLayer;
            player.tag = "Player";

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = Vector3.zero;
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 50f;

            GameObject cameraRoot = new GameObject("CameraHolder");
            cameraRoot.transform.SetParent(player.transform, false);
            cameraRoot.transform.localPosition = new Vector3(0f, 0.65f, 0f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(cameraRoot.transform, false);
            camGo.transform.localPosition = Vector3.zero;
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 64f;
            cam.cullingMask = ~0;
            camGo.AddComponent<AudioListener>();

            GameObject holdPoint = new GameObject("HoldPoint");
            holdPoint.transform.SetParent(camGo.transform, false);
            holdPoint.transform.localPosition = new Vector3(0.30f, -0.21f, 0.58f);

            // Single shared right arm & sleeve in HoldPoint local space
            GameObject handPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CourtyardArt}/Courtyard_HandArm.obj");
            if (handPrefab != null)
            {
                GameObject sharedHand = (GameObject)PrefabUtility.InstantiatePrefab(handPrefab);
                sharedHand.name = "HandAndSleeve";
                sharedHand.transform.SetParent(holdPoint.transform, false);
                sharedHand.transform.localPosition = Vector3.zero;
                sharedHand.transform.localRotation = Quaternion.identity;
                sharedHand.transform.localScale = Vector3.one;
                ApplyCourtyardMaterials(sharedHand, mats);
                foreach (Renderer r in sharedHand.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                SetLayerRecursively(sharedHand, 0);
            }

            FirstPersonController fpc = player.AddComponent<FirstPersonController>();
            SerializedObject fpcSo = new SerializedObject(fpc);
            fpcSo.FindProperty("cameraRoot").objectReferenceValue = cameraRoot.transform;
            fpcSo.FindProperty("playerCamera").objectReferenceValue = camGo.transform;
            fpcSo.ApplyModifiedPropertiesWithoutUndo();

            // Watering Can Tank (5 charges, starts at 3/5 -> refill at Garden Well)
            WateringCanTank tank = player.AddComponent<WateringCanTank>();
            SerializedObject tankSo = new SerializedObject(tank);
            tankSo.FindProperty("maxCharges").intValue = 5;
            tankSo.FindProperty("startingCharges").intValue = 3;
            tankSo.ApplyModifiedPropertiesWithoutUndo();

            // Pre-spawn held models directly under HoldPoint
            ToolData[] toolList = { can, shears, broom };
            GameObject[] prefabList = { canPrefab, shearsPrefab, broomPrefab };
            string[] heldNames = { "Held_WateringCan", "Held_Shears", "Held_Broom" };
            Vector3[] defaultPos = { new Vector3(-0.02f, 0.03f, 0.14f), new Vector3(-0.02f, 0.02f, 0.12f), new Vector3(-0.03f, 0.08f, 0.16f) };
            Vector3[] defaultRot = { new Vector3(8f, -24f, 4f), new Vector3(10f, -24f, -12f), new Vector3(28f, -16f, 18f) };

            var starterTools = new List<ToolData>();
            var spawnedModels = new List<GameObject>();
            for (int i = 0; i < 3; i++)
            {
                ToolData td = toolList[i];
                if (td != null) starterTools.Add(td);

                GameObject pfb = (td != null && td.heldPrefab != null) ? td.heldPrefab : prefabList[i];
                GameObject heldGo = null;
                if (pfb != null)
                {
                    heldGo = (GameObject)PrefabUtility.InstantiatePrefab(pfb);
                    heldGo.name = heldNames[i];
                    heldGo.transform.SetParent(holdPoint.transform, false);
                    heldGo.transform.localPosition = td != null ? td.heldLocalPosition : defaultPos[i];
                    heldGo.transform.localRotation = Quaternion.Euler(td != null ? td.heldLocalEulerAngles : defaultRot[i]);
                    heldGo.transform.localScale = Vector3.one;
                    SetLayerRecursively(heldGo, 0);
                    heldGo.SetActive(i == 0);
                }
                spawnedModels.Add(heldGo);
            }

            PlayerToolHolder holder = player.AddComponent<PlayerToolHolder>();
            SerializedObject holderSo = new SerializedObject(holder);
            SerializedProperty toolsProp = holderSo.FindProperty("tools");
            toolsProp.arraySize = starterTools.Count;
            for (int i = 0; i < starterTools.Count; i++)
                toolsProp.GetArrayElementAtIndex(i).objectReferenceValue = starterTools[i];

            SerializedProperty heldProp = holderSo.FindProperty("heldModels");
            heldProp.arraySize = spawnedModels.Count;
            for (int i = 0; i < spawnedModels.Count; i++)
                heldProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnedModels[i];

            holderSo.FindProperty("holdPoint").objectReferenceValue = holdPoint.transform;
            holderSo.ApplyModifiedPropertiesWithoutUndo();

            ToolHoldSway sway = holdPoint.AddComponent<ToolHoldSway>();
            SerializedObject swaySo = new SerializedObject(sway);
            swaySo.FindProperty("toolHolder").objectReferenceValue = holder;
            swaySo.ApplyModifiedPropertiesWithoutUndo();

            ToolAnimationConnector animConn = player.AddComponent<ToolAnimationConnector>();
            SerializedObject animSo = new SerializedObject(animConn);
            animSo.FindProperty("toolHolder").objectReferenceValue = holder;
            animSo.ApplyModifiedPropertiesWithoutUndo();

            ToolVFXConnector vfxConn = player.AddComponent<ToolVFXConnector>();
            SerializedObject vfxSo = new SerializedObject(vfxConn);
            vfxSo.FindProperty("toolHolder").objectReferenceValue = holder;
            vfxSo.FindProperty("vfxSpawnPoint").objectReferenceValue = holdPoint.transform;
            vfxSo.ApplyModifiedPropertiesWithoutUndo();

            PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
            SerializedObject interSo = new SerializedObject(interactor);
            interSo.FindProperty("playerCamera").objectReferenceValue = camGo.transform;
            interSo.FindProperty("hitMask").intValue = ~((1 << playerLayer) | (1 << 2));
            interSo.FindProperty("maxRayDistance").floatValue = 6f;
            interSo.ApplyModifiedPropertiesWithoutUndo();

            return player;
        }

        private static void BuildGuidingHUD(GameObject player, CareScoreManager careScore, string zoneTitle, string completionBanner)
        {
            GameObject canvasGo = new GameObject("HUD_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            Color panelBg = new Color(0.11f, 0.10f, 0.09f, 0.85f);

            GameObject dot = new GameObject("Crosshair");
            dot.transform.SetParent(canvasGo.transform, false);
            Image dotImg = dot.AddComponent<Image>();
            dotImg.color = new Color(0.98f, 0.96f, 0.92f, 0.92f);
            RectTransform dotRt = dot.GetComponent<RectTransform>();
            dotRt.anchorMin = dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.sizeDelta = new Vector2(5f, 5f);

            GameObject objPanel = CreatePanel(canvasGo.transform, "ObjectivePanel", panelBg,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -18f), new Vector2(375f, 196f));
            TMP_Text checklistText = CreateTMP(objPanel.transform, "ChecklistText",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-24f, -18f), 17, TextAlignmentOptions.TopLeft);

            GameObject promptPanel = CreatePanel(canvasGo.transform, "PromptPanel", panelBg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -54f), new Vector2(450f, 40f));
            TMP_Text promptText = CreateTMP(promptPanel.transform, "PromptText",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-20f, -6f), 18, TextAlignmentOptions.Center);

            GameObject barBg = CreatePanel(canvasGo.transform, "HoldProgressBar", new Color(0.12f, 0.11f, 0.10f, 0.90f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -84f), new Vector2(230f, 11f));
            GameObject fillTrack = new GameObject("FillTrack");
            fillTrack.transform.SetParent(barBg.transform, false);
            RectTransform trackRt = fillTrack.AddComponent<RectTransform>();
            trackRt.anchorMin = Vector2.zero;
            trackRt.anchorMax = Vector2.one;
            trackRt.offsetMin = new Vector2(2f, 2f);
            trackRt.offsetMax = new Vector2(-2f, -2f);

            GameObject barFillGo = new GameObject("Fill");
            barFillGo.transform.SetParent(fillTrack.transform, false);
            Image barFill = barFillGo.AddComponent<Image>();
            barFill.color = new Color(0.95f, 0.78f, 0.30f, 1f);
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            barFill.fillAmount = 0f;
            RectTransform fillRt = barFillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            GameObject toolPanel = CreatePanel(canvasGo.transform, "HotbarPanel", new Color(0.08f, 0.07f, 0.06f, 0.78f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(680f, 76f));
            Image[] slotBgs = new Image[3];
            TMP_Text[] slotTxts = new TMP_Text[3];
            float[] slotXs = { -222f, 0f, 222f };
            string[] initialSlotLabels =
            {
                "<color=#FFD166><b>[1] Watering Can <color=#7AD7F0>(3/5)</color></b></color>",
                "<color=#C7C0B3>[2] Shears</color>",
                "<color=#C7C0B3>[3] Broom</color>"
            };
            Color activeSlotBg = new Color(0.38f, 0.29f, 0.15f, 0.98f);
            for (int s = 0; s < 3; s++)
            {
                GameObject card = CreatePanel(toolPanel.transform, $"ToolSlot_{s + 1}", s == 0 ? activeSlotBg : panelBg,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(slotXs[s], -6f), new Vector2(214f, 38f));
                slotBgs[s] = card.GetComponent<Image>();
                slotTxts[s] = CreateTMP(card.transform, $"SlotLabel_{s + 1}",
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(-10f, -4f), 16, TextAlignmentOptions.Center);
                slotTxts[s].color = Color.white;
                slotTxts[s].enableAutoSizing = true;
                slotTxts[s].fontSizeMin = 10f;
                slotTxts[s].fontSizeMax = 16f;
                slotTxts[s].textWrappingMode = TextWrappingModes.NoWrap;
                slotTxts[s].overflowMode = TextOverflowModes.Ellipsis;
                slotTxts[s].text = initialSlotLabels[s];
            }
            TMP_Text controlsHint = CreateTMP(toolPanel.transform, "ControlsHint",
                new Vector2(0f, 0f), new Vector2(1f, 0.36f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-16f, -2f), 13, TextAlignmentOptions.Center);
            controlsHint.text = "<color=#C7C0B3>WASD Move  ·  1-3 / Q / Scroll Switch Tool  ·  Hold E to Care / Refill at Well</color>";

            CareScoreUI scoreUI = canvasGo.AddComponent<CareScoreUI>();
            SerializedObject scoreSo = new SerializedObject(scoreUI);
            scoreSo.FindProperty("manager").objectReferenceValue = careScore;
            scoreSo.FindProperty("checklistText").objectReferenceValue = checklistText;
            scoreSo.FindProperty("zoneTitle").stringValue = zoneTitle;
            scoreSo.FindProperty("completionBanner").stringValue = completionBanner;
            scoreSo.ApplyModifiedPropertiesWithoutUndo();

            ToolHUD toolHUD = canvasGo.AddComponent<ToolHUD>();
            SerializedObject toolSo = new SerializedObject(toolHUD);
            toolSo.FindProperty("holder").objectReferenceValue = player.GetComponent<PlayerToolHolder>();
            toolSo.FindProperty("waterTank").objectReferenceValue = player.GetComponent<WateringCanTank>();
            toolSo.FindProperty("controlsHintText").objectReferenceValue = controlsHint;
            SerializedProperty bgProp = toolSo.FindProperty("slotBackgrounds");
            SerializedProperty lblProp = toolSo.FindProperty("slotLabels");
            bgProp.arraySize = 3;
            lblProp.arraySize = 3;
            for (int s = 0; s < 3; s++)
            {
                bgProp.GetArrayElementAtIndex(s).objectReferenceValue = slotBgs[s];
                lblProp.GetArrayElementAtIndex(s).objectReferenceValue = slotTxts[s];
            }
            toolSo.ApplyModifiedPropertiesWithoutUndo();

            InteractionPromptUI promptUI = canvasGo.AddComponent<InteractionPromptUI>();
            SerializedObject promptSo = new SerializedObject(promptUI);
            promptSo.FindProperty("interactor").objectReferenceValue = player.GetComponent<PlayerInteractor>();
            promptSo.FindProperty("promptText").objectReferenceValue = promptText;
            promptSo.FindProperty("promptContainer").objectReferenceValue = promptPanel;
            promptSo.FindProperty("progressBarRoot").objectReferenceValue = barBg;
            promptSo.FindProperty("progressFillImage").objectReferenceValue = barFill;
            promptSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreatePanel(
            Transform parent, string name, Color bgColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Outline border = go.AddComponent<Outline>();
            border.effectColor = new Color(0.76f, 0.65f, 0.44f, 0.48f);
            border.effectDistance = new Vector2(1.2f, -1.2f);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        private static TMP_Text CreateTMP(
            Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta,
            float fontSize, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (s_ShakkeiFont != null) tmp.font = s_ShakkeiFont;
            tmp.fontSize = fontSize;
            tmp.lineSpacing = 4f;
            tmp.alignment = align;
            tmp.color = new Color(0.97f, 0.95f, 0.90f);
            RectTransform rt = tmp.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return tmp;
        }

        private static void AddBoundaryBox(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<BoxCollider>().size = size;
        }

        private static void AddRampCollider(Transform parent, string name, Vector3 pos, Vector3 size, float pitchDeg)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(pitchDeg, 0f, 0f);
            go.AddComponent<BoxCollider>().size = size;
        }

        private static Light SetupLighting(bool isPondLevel)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = isPondLevel ? new Color(0.46f, 0.56f, 0.66f) : new Color(0.50f, 0.54f, 0.64f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.41f, 0.35f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.20f, 0.15f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = isPondLevel ? new Color(0.75f, 0.80f, 0.83f) : new Color(0.84f, 0.77f, 0.69f);
            RenderSettings.fogDensity = 0.0085f;

            GameObject lightGo = new GameObject("Directional Light (Golden Sun)");
            Light sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = isPondLevel ? new Color(0.98f, 0.90f, 0.78f) : new Color(1.0f, 0.84f, 0.64f);
            sun.intensity = 1.22f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.74f;
            lightGo.transform.rotation = Quaternion.Euler(28f, -38f, 0f);
            return sun;
        }

        private static Bounds CalculateBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static void AddMeshColliderToChildren(GameObject root)
        {
            if (root == null) return;
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                if (mf.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }

        private static int EnsureLayer(string layerName, int preferredSlot)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0) return existing;

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return 0;

            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty layersProp = tagManager.FindProperty("layers");

            int targetSlot = -1;
            if (preferredSlot >= 6 && preferredSlot < layersProp.arraySize &&
                string.IsNullOrEmpty(layersProp.GetArrayElementAtIndex(preferredSlot).stringValue))
            {
                targetSlot = preferredSlot;
            }
            else
            {
                for (int i = 6; i < layersProp.arraySize; i++)
                {
                    if (string.IsNullOrEmpty(layersProp.GetArrayElementAtIndex(i).stringValue))
                    {
                        targetSlot = i;
                        break;
                    }
                }
            }

            if (targetSlot >= 0)
            {
                layersProp.GetArrayElementAtIndex(targetSlot).stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                return targetSlot;
            }
            return 0;
        }

        private static void EnsureDirectory(string assetFolder)
        {
            if (!AssetDatabase.IsValidFolder(assetFolder))
            {
                string parent = Path.GetDirectoryName(assetFolder)?.Replace("\\", "/") ?? "Assets";
                string folderName = Path.GetFileName(assetFolder);
                if (!AssetDatabase.IsValidFolder(parent)) EnsureDirectory(parent);
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static void AttachWaterSourceConnector(GameObject tsukubai, int interactableLayer)
        {
            if (tsukubai == null) return;
            SetLayerRecursively(tsukubai, interactableLayer);
            WaterSourceConnector ws = tsukubai.AddComponent<WaterSourceConnector>();
            SerializedObject so = new SerializedObject(ws);
            so.FindProperty("interactDistance").floatValue = 3.5f;
            so.FindProperty("holdDuration").floatValue = 1.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AttachGrowthConnector(Plant plant, string s1Path, string s2Path, string s3Path)
        {
            if (plant == null) return;
            PlantGrowthConnector gc = plant.gameObject.AddComponent<PlantGrowthConnector>();
            SerializedObject so = new SerializedObject(gc);
            so.FindProperty("plant").objectReferenceValue = plant;
            so.FindProperty("stage1Prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(s1Path);
            so.FindProperty("stage2Prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(s2Path);
            so.FindProperty("stage3Prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(s3Path);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildGardenSystems(
            CareScoreManager careScore, GameObject player, Light sun, List<GameObject> lanterns)
        {
            GameObject systems = new GameObject("GardenSystems");

            GardenAudioConnector audioConn = systems.AddComponent<GardenAudioConnector>();
            SerializedObject audioSo = new SerializedObject(audioConn);
            audioSo.FindProperty("toolHolder").objectReferenceValue = player.GetComponent<PlayerToolHolder>();
            audioSo.FindProperty("playerController").objectReferenceValue = player.GetComponent<CharacterController>();
            audioSo.ApplyModifiedPropertiesWithoutUndo();

            GardenSaveConnector saveConn = systems.AddComponent<GardenSaveConnector>();
            SerializedObject saveSo = new SerializedObject(saveConn);
            saveSo.FindProperty("careManager").objectReferenceValue = careScore;
            saveSo.ApplyModifiedPropertiesWithoutUndo();

            DayNightConnector dayConn = systems.AddComponent<DayNightConnector>();
            SerializedObject daySo = new SerializedObject(dayConn);
            daySo.FindProperty("sunLight").objectReferenceValue = sun;
            SerializedProperty lanternsProp = daySo.FindProperty("lanterns");
            lanternsProp.arraySize = lanterns.Count;
            for (int i = 0; i < lanterns.Count; i++)
                lanternsProp.GetArrayElementAtIndex(i).objectReferenceValue = lanterns[i];
            daySo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBuildSettings(params string[] requiredScenes)
        {
            var requiredSet = new HashSet<string>(requiredScenes);
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in requiredScenes)
                scenes.Add(new EditorBuildSettingsScene(path, true));
            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing == null || string.IsNullOrEmpty(existing.path) || requiredSet.Contains(existing.path))
                    continue;
                scenes.Add(existing);
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
