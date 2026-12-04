#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArnoldsGambit.Editor
{
    public static class PrototypeSetupTool
    {
        private const string UnitsFolder = "Assets/_Project/Data/Units";
        private const string LevelsFolder = "Assets/_Project/Data/Levels";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string InGameScenePath = "Assets/_Project/Scenes/InGame.unity";

        [MenuItem("Arnold's Gambit/1. Create InGame Scene & Default Assets")]
        public static void SetupPrototype()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolders();

            // 1. Create a brand new scene for InGame
            Scene inGameScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // 2. Create or load default UnitStatsSO (V1 Original Stats)
            UnitStatsSO spearman = CreateOrLoadUnit("Unit_Spearman", "Tombak", UnitType.Spearman, 120f, 20f, 1.2f, 1.2f, 1.8f, false);
            UnitStatsSO cavalry = CreateOrLoadUnit("Unit_Cavalry", "Kavaleri", UnitType.Cavalry, 90f, 25f, 1.25f, 1.0f, 3.5f, false);
            UnitStatsSO archer = CreateOrLoadUnit("Unit_Archer", "Pemanah", UnitType.Archer, 60f, 25f, 4.5f, 1.1f, 2.2f, true);
            UnitStatsSO commander = CreateOrLoadUnit("Unit_Commander", "Komandan", UnitType.Commander, 180f, 35f, 1.35f, 1.0f, 2.4f, false);

            // 3. Create or update all 6 balanced levels (40% Accidental Win / 30% Caught / 30% Lose to Win)
            List<LevelDataSO> allLevels = CreateOrUpdateAllSixLevels(spearman, cavalry, archer, commander);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 4. Setup Camera (Fixed High-Angle ~52 deg framed for 6x6 + Staging Slots)
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
            }
            cam.transform.position = new Vector3(0f, 11.2f, -9.2f);
            cam.transform.rotation = Quaternion.Euler(52f, 0f, 0f);
            cam.backgroundColor = new Color(0.14f, 0.12f, 0.10f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            // 5. Create simple wooden war table plane underneath the 6x6 board + staging
            GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "WarTable_Base";
            Object.DestroyImmediate(table.GetComponent<Collider>());
            table.transform.position = new Vector3(0f, -0.35f, -0.95f);
            table.transform.localScale = new Vector3(11.5f, 0.5f, 12.6f);
            Renderer tableRenderer = table.GetComponent<Renderer>();
            if (tableRenderer != null)
            {
                string matPath = "Assets/_Project/Materials/WarTable_Mat.mat";
                Material tableMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (tableMat == null)
                {
                    Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    tableMat = new Material(litShader);
                    tableMat.color = new Color(0.24f, 0.16f, 0.10f);
                    AssetDatabase.CreateAsset(tableMat, matPath);
                }
                tableRenderer.sharedMaterial = tableMat;
            }

            // 6. Create GameRoot with Managers & build visible 6x6 board in Edit Mode
            GameObject root = new GameObject("ArnoldsGambit_Root");

            BoardManager board = root.AddComponent<BoardManager>();
            board.columns = 6;
            board.rows = 6;
            board.RebuildBoardNow();

            GameManager gm = root.AddComponent<GameManager>();
            DragDropController drag = root.AddComponent<DragDropController>();
            root.AddComponent<PrototypeHUD>();

            gm.boardManager = board;
            gm.levels = allLevels;
            gm.currentLevelIndex = 0;

            drag.mainCamera = cam;
            drag.boardManager = board;

            // 7. Save scene as Assets/_Project/Scenes/InGame.unity & add to Build Settings
            EditorSceneManager.SaveScene(inGameScene, InGameScenePath);
            AddSceneToBuildSettings(InGameScenePath);

            Selection.activeGameObject = root;
            EditorUtility.SetDirty(root);

            Debug.Log($"[Arnold's Gambit] Scene baru tersimpan di {InGameScenePath} beserta Default Assets! Langsung klik PLAY untuk mencoba.");
        }

        [MenuItem("Arnold's Gambit/2. Restore V1 Original Stats")]
        public static void RestoreV1OriginalStats()
        {
            EnsureFolders();

            ApplyStats("Unit_Spearman", "Tombak", UnitType.Spearman, 120f, 20f, 1.2f, 1.2f, 1.8f, false);
            ApplyStats("Unit_Cavalry", "Kavaleri", UnitType.Cavalry, 90f, 25f, 1.25f, 1.0f, 3.5f, false);
            ApplyStats("Unit_Archer", "Pemanah", UnitType.Archer, 60f, 25f, 4.5f, 1.1f, 2.2f, true);
            ApplyStats("Unit_Commander", "Komandan", UnitType.Commander, 180f, 35f, 1.35f, 1.0f, 2.4f, false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Arnold's Gambit] Stat V1 Original berhasil dikembalikan ke 4 UnitStatsSO!");
        }

        [MenuItem("Arnold's Gambit/3. Generate All 6 Balanced Levels")]
        public static void GenerateAllSixLevelsMenu()
        {
            EnsureFolders();

            UnitStatsSO spearman = CreateOrLoadUnit("Unit_Spearman", "Tombak", UnitType.Spearman, 120f, 20f, 1.2f, 1.2f, 1.8f, false);
            UnitStatsSO cavalry = CreateOrLoadUnit("Unit_Cavalry", "Kavaleri", UnitType.Cavalry, 90f, 25f, 1.25f, 1.0f, 3.5f, false);
            UnitStatsSO archer = CreateOrLoadUnit("Unit_Archer", "Pemanah", UnitType.Archer, 60f, 25f, 4.5f, 1.1f, 2.2f, true);
            UnitStatsSO commander = CreateOrLoadUnit("Unit_Commander", "Komandan", UnitType.Commander, 180f, 35f, 1.35f, 1.0f, 2.4f, false);

            List<LevelDataSO> allLevels = CreateOrUpdateAllSixLevels(spearman, cavalry, archer, commander);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            GameManager gm = Object.FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                gm.levels = allLevels;
                gm.currentLevelIndex = 0;
                EditorUtility.SetDirty(gm);
            }

            Debug.Log("[Arnold's Gambit] Semua 6 Level Balanced (Equal-Count 40/30/30) selesai dibuat dan dipasang ke GameManager!");
        }

        private static List<LevelDataSO> CreateOrUpdateAllSixLevels(
            UnitStatsSO spearman, UnitStatsSO cavalry, UnitStatsSO archer, UnitStatsSO commander)
        {
            LevelDataSO lv1 = CreateOrUpdateLevel(
                "Level_01_FirstGambit",
                "Level 1: Trik Pertama",
                "Jika kamu main normal (lindungi Pemanah), kita malah MENANG! Korbankan sebagian pasukan agar kita kalah tapi tetap membunuh minimal 1 musuh.",
                KingConditionType.MinEnemyKills,
                1f,
                "Bunuh minimal 1 unit musuh sebelum pasukanmu habis.",
                new List<UnitPlacement>
                {
                    new UnitPlacement { unitStats = spearman, col = 1, row = 3 },
                    new UnitPlacement { unitStats = spearman, col = 3, row = 3 },
                    new UnitPlacement { unitStats = cavalry, col = 5, row = 3 }
                },
                new List<UnitStatsSO> { archer, spearman, cavalry }
            );

            LevelDataSO lv2 = CreateOrUpdateLevel(
                "Level_02_StallTheKing",
                "Level 2: Sandiwara 6 Detik",
                "Jika Kavaleri kita membunuh Pemanah musuh, kita bisa menang. Biarkan Pemanah musuh hidup, tapi ulur waktu minimal 6 detik!",
                KingConditionType.MinSurviveSeconds,
                6f,
                "Bertahan minimal 6 detik sebelum semua pasukanmu habis.",
                new List<UnitPlacement>
                {
                    new UnitPlacement { unitStats = spearman, col = 1, row = 4 },
                    new UnitPlacement { unitStats = archer, col = 3, row = 5 },
                    new UnitPlacement { unitStats = cavalry, col = 5, row = 4 }
                },
                new List<UnitStatsSO> { spearman, spearman, cavalry }
            );

            LevelDataSO lv3 = CreateOrUpdateLevel(
                "Level_03_TooStrong",
                "Level 3: Terlalu Kuat untuk Kalah",
                "Pasukanmu unggul di atas kertas! Pasang semua counter benar = Malah Menang. Sabotase sebagian agar bunuh minimal 2 musuh lalu kalah.",
                KingConditionType.MinEnemyKills,
                2f,
                "Bunuh minimal 2 unit musuh sebelum pasukanmu habis.",
                new List<UnitPlacement>
                {
                    new UnitPlacement { unitStats = cavalry, col = 1, row = 3 },
                    new UnitPlacement { unitStats = archer, col = 3, row = 4 },
                    new UnitPlacement { unitStats = cavalry, col = 5, row = 3 }
                },
                new List<UnitStatsSO> { spearman, spearman, cavalry }
            );

            LevelDataSO lv4 = CreateOrUpdateLevel(
                "Level_04_FalseFrontline",
                "Level 4: Garis Depan Palsu",
                "Dua Pemanah musuh mengintai di belakang. Tahan pertempuran minimal 7 detik tanpa membiarkan Kavaleri-mu menyapu bersih mereka!",
                KingConditionType.MinSurviveSeconds,
                7f,
                "Bertahan minimal 7 detik sebelum semua pasukanmu habis.",
                new List<UnitPlacement>
                {
                    new UnitPlacement { unitStats = spearman, col = 1, row = 4 },
                    new UnitPlacement { unitStats = spearman, col = 4, row = 4 },
                    new UnitPlacement { unitStats = archer, col = 2, row = 5 },
                    new UnitPlacement { unitStats = archer, col = 5, row = 5 }
                },
                new List<UnitStatsSO> { spearman, spearman, cavalry, cavalry }
            );

            LevelDataSO lv5 = CreateOrUpdateLevel(
                "Level_05_QueensHead",
                "Level 5: Kepala Sang Komandan",
                "Raja hanya akan percaya jika Komandan musuh tumbang! Fokuskan pasukan untuk membunuhnya, tapi pastikan kita tetap kalah jumlah di akhir.",
                KingConditionType.KillCommander,
                1f,
                "Wajib bunuh Komandan musuh (Mahkota Emas) sebelum pasukanmu habis.",
                new List<UnitPlacement>
                {
                    new UnitPlacement { unitStats = spearman, col = 0, row = 3 },
                    new UnitPlacement { unitStats = commander, col = 2, row = 4 },
                    new UnitPlacement { unitStats = spearman, col = 4, row = 3 },
                    new UnitPlacement { unitStats = archer, col = 5, row = 5 }
                },
                new List<UnitStatsSO> { cavalry, cavalry, archer, spearman }
            );

            LevelDataSO lv6 = CreateOrUpdateLevel(
                "Level_06_PerfectTreason",
                "Level 6: Pengkhianatan Sempurna",
                "Pertempuran terakhir! Pasukan kita sanggup menang jika diatur rapi — tugasmu adalah menjatuhkan Komandan musuh lalu kalah dengan terhormat.",
                KingConditionType.KillCommander,
                1f,
                "Wajib bunuh Komandan musuh (Mahkota Emas) sebelum pasukanmu habis.",
                new List<UnitPlacement>
                {
                    new UnitPlacement { unitStats = cavalry, col = 1, row = 3 },
                    new UnitPlacement { unitStats = spearman, col = 2, row = 3 },
                    new UnitPlacement { unitStats = commander, col = 3, row = 4 },
                    new UnitPlacement { unitStats = spearman, col = 4, row = 3 },
                    new UnitPlacement { unitStats = archer, col = 5, row = 5 }
                },
                new List<UnitStatsSO> { spearman, spearman, cavalry, cavalry, archer }
            );

            return new List<LevelDataSO> { lv1, lv2, lv3, lv4, lv5, lv6 };
        }

        private static void ApplyStats(
            string fileName, string displayName, UnitType type,
            float hp, float dmg, float range, float interval, float speed, bool ranged)
        {
            UnitStatsSO asset = CreateOrLoadUnit(fileName, displayName, type, hp, dmg, range, interval, speed, ranged);
            asset.unitName = displayName;
            asset.unitType = type;
            asset.maxHP = hp;
            asset.attackDamage = dmg;
            asset.attackRange = range;
            asset.attackInterval = interval;
            asset.moveSpeed = speed;
            asset.isRanged = ranged;
            asset.counterMultiplier = 2.0f;
            EditorUtility.SetDirty(asset);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == scenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets", "_Project");
            CreateFolderIfMissing("Assets/_Project", "Data");
            CreateFolderIfMissing("Assets/_Project/Data", "Units");
            CreateFolderIfMissing("Assets/_Project/Data", "Levels");
            CreateFolderIfMissing("Assets/_Project", "Scenes");
            CreateFolderIfMissing("Assets/_Project", "Materials");
        }

        private static void CreateFolderIfMissing(string parent, string folderName)
        {
            string full = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static UnitStatsSO CreateOrLoadUnit(
            string fileName, string displayName, UnitType type,
            float hp, float dmg, float range, float interval, float speed, bool ranged)
        {
            string path = $"{UnitsFolder}/{fileName}.asset";
            UnitStatsSO asset = AssetDatabase.LoadAssetAtPath<UnitStatsSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<UnitStatsSO>();
                asset.unitName = displayName;
                asset.unitType = type;
                asset.maxHP = hp;
                asset.attackDamage = dmg;
                asset.attackRange = range;
                asset.attackInterval = interval;
                asset.moveSpeed = speed;
                asset.isRanged = ranged;
                asset.counterMultiplier = 2.0f;
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static LevelDataSO CreateOrUpdateLevel(
            string fileName, string title, string briefing,
            KingConditionType condType, float condTarget, string condDesc,
            List<UnitPlacement> enemies, List<UnitStatsSO> players)
        {
            string path = $"{LevelsFolder}/{fileName}.asset";
            LevelDataSO asset = AssetDatabase.LoadAssetAtPath<LevelDataSO>(path);
            bool isNew = asset == null;
            if (isNew)
            {
                asset = ScriptableObject.CreateInstance<LevelDataSO>();
            }

            asset.levelTitle = title;
            asset.arnoldBriefing = briefing;
            asset.conditionType = condType;
            asset.conditionTargetValue = condTarget;
            asset.conditionDescription = condDesc;
            asset.enemyUnits = enemies;
            asset.playerUnits = players;

            if (isNew)
                AssetDatabase.CreateAsset(asset, path);
            else
                EditorUtility.SetDirty(asset);

            return asset;
        }
    }
}
#endif
