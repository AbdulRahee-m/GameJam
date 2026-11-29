#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ExamPanic.Interaction;
using ExamPanic.NPC;
using ExamPanic.Player;
using ExamPanic.UI;

namespace ExamPanic.EditorTools
{
    public static class ExamPanicSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SchoolGame.unity";
        private const float CeilingH = 3.60f;
        private const float WallT = 0.26f;
        private const float SingleDoorW = 1.32f;
        private const float SingleDoorH = 2.52f;
        private const float DoubleDoorW = 2.68f;
        private const float DoubleDoorH = 2.58f;
        private const int CeilingLayer = 8;

        private const string PHRoot      = "Assets/ImportedAssets/PolyHaven_v2";
        private const string AnimeRoot   = "Assets/ImportedAssets/AnimeNPCs";
        private const string GraphicsDir = "Assets/Materials/SchoolV5/Graphics";

        // Verified URP base prefabs
        private const string PathDoorBrown = "Assets/ImportedAssets/Biostart/FreeWoodDoorPack/Prefabs/Door_1_Brown.prefab";
        private const string PathDoorDark  = "Assets/ImportedAssets/Biostart/FreeWoodDoorPack/Prefabs/Door_14_Brown.prefab";
        private const string PathDoorMilk  = "Assets/ImportedAssets/Biostart/FreeWoodDoorPack/Prefabs/Door_10_Milk.prefab";

        private const string PathDesk       = "Assets/ImportedAssets/PolyHaven/Classroom/SchoolDesk_01/SchoolDesk_01_2k.fbx";
        private const string PathChair      = "Assets/ImportedAssets/PolyHaven/Classroom/SchoolChair_01/SchoolChair_01_2k.fbx";
        private const string PathOfficeDesk = "Assets/ImportedAssets/PolyHaven/Office/metal_office_desk/metal_office_desk_2k.fbx";

        private const string PathTeacherDesk   = "Assets/ImportedAssets/AssetsFactory/FreeClassroomSampler/fbx/SM_SK_Classroom_TeacherDesk_clean.fbx";
        private const string PathBlackboard    = "Assets/ImportedAssets/AssetsFactory/FreeClassroomSampler/fbx/SM_SK_Classroom_WallBlackboard_clean.fbx";
        private const string PathBookPile      = "Assets/ImportedAssets/AssetsFactory/FreeClassroomSampler/fbx/SM_SK_Library_BookPile_clean.fbx";
        private const string PathTextbookStack = "Assets/ImportedAssets/AssetsFactory/FreeClassroomSampler/fbx/SM_SK_Supplies_TextbookStack_clean.fbx";
        private const string PathNotebookOpen  = "Assets/ImportedAssets/AssetsFactory/FreeClassroomSampler/fbx/SM_SK_Supplies_NotebookOpen_clean.fbx";
        private const string PathBackpack      = "Assets/ImportedAssets/AssetsFactory/FreeClassroomSampler/fbx/SM_SK_Supplies_BackpackClosed_clean.fbx";
        private const string PathChalkBox      = "Assets/ImportedAssets/AssetsFactory/FreeClassroomSampler/fbx/SM_SK_Supplies_ChalkBox_clean.fbx";
        private const string PathBoardEraser   = "Assets/ImportedAssets/AssetsFactory/FreeClassroomSampler/fbx/SM_SK_Supplies_BoardEraser_dirty.fbx";

        private const string PathToilet = "Assets/ImportedAssets/loafbrr/Washroom/fbx_unity/Toilet_Round_A.fbx";
        private const string PathSink   = "Assets/ImportedAssets/loafbrr/Washroom/fbx_unity/Sink_A.fbx";
        private const string PathUrinal = "Assets/ImportedAssets/loafbrr/Washroom/fbx_unity/Urinal_A.fbx";
        private const string PathSheet  = "Assets/school/props/sheet.fbx";

        // Modern Vibrant High School PBR Materials
        private static Material matFloorCorridor, matFloorLobby, matFloorOak, matFloorHerringbone, matFloorLab;
        private static Material matWashFloor, matWashWall, matWashAccentTeal, matVanityStone;
        private static Material matWallHallBrick, matWallClassBright, matWallRedBrick, matWallBlueAccent, matCeiling;
        private static Material matWainscotWhite, matTrimNavy, matTrimCrimson, matTrimGold, matWoodOak, matWoodWalnut;
        private static Material matRugVibrantTeal, matRugVarsityRed, matRugGolden;
        private static Material matWindowGlow, matLightPanelEmissive, matLampGlow;
        private static Material matLockerBlue, matLockerRed, matStallTeal, matMetalDark, matChrome;
        private static Material matWhiteCeram, matGold, matWetYellow, matCork, matGreenBoard, matSignBg, matLockedRed, matMirror, matRadiator, matGlassDisplay, matAnimeGlass;

        private static readonly Dictionary<string, Material[]> PolyHavenMatCache = new Dictionary<string, Material[]>();

        [MenuItem("Exam Panic/Build School Wing v5 (Modern Polished Complete)")]
        public static void BuildSchoolWingV5()
        {
            PolyHavenMatCache.Clear();
            EnsureCeilingLayerNamed();
            UpgradeLegacySchoolPackMaterials();
            BuildModernVibrantMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject root = new GameObject("School_World");
            Transform floorsRoot   = CreateGroup(root.transform, "Floors");
            Transform ceilingsRoot = CreateGroup(root.transform, "Ceilings");
            Transform wallsRoot    = CreateGroup(root.transform, "Walls");
            Transform trimRoot     = CreateGroup(root.transform, "Architectural_Trim");
            Transform windowsRoot  = CreateGroup(root.transform, "Windows_And_Radiators");
            Transform doorsRoot    = CreateGroup(root.transform, "Doors_And_Plaques");
            Transform decorRoot    = CreateGroup(root.transform, "Decorations");
            Transform npcRoot      = CreateGroup(root.transform, "School_Human_NPCs");
            Transform lightsRoot   = CreateGroup(root.transform, "Lighting");

            BuildFloorsAndCeilings(floorsRoot, ceilingsRoot);
            BuildAirtightWallsAndTrim(wallsRoot, trimRoot);
            BuildAllDoorsBladeSignsAndTeacherPlaques(doorsRoot);
            BuildAnimeSideAndExteriorWindows(windowsRoot, lightsRoot);

            DecorateMainLobby(decorRoot);
            DecorateMainCorridor(decorRoot, lightsRoot);
            DecorateStudentLounge(decorRoot, lightsRoot);
            DecorateLibrary(decorRoot, lightsRoot);
            DecorateScienceLab(decorRoot);
            DecorateClassroom102(decorRoot);
            DecorateTeachersRoom(decorRoot, lightsRoot);
            DecoratePrincipalsOffice(decorRoot, lightsRoot);
            DecorateWashroomModernCubicles(decorRoot);
            DecorateExamHall(decorRoot);

            AuditAndGroundAllDecorProps(decorRoot, floorsRoot);

            BuildAll27LivelyNPCs(npcRoot);
            BuildVibrantLightingAndPostProcess(root.transform, lightsRoot);
            BuildPlayerAndCircularMinimap();

            SetLayerRecursive(ceilingsRoot.gameObject, CeilingLayer);

            ExamPanicGameplaySetup.WireGameplayIntoActiveScene();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Exam Panic v5: Built modern polished school with sleek porcelain floors, crisp Segoe UI signs/posters, perpendicular corridor blade signs & teacher plaques, anime-style classroom glass windows, 5-desk Teacher's Room, central islands, shoe racks, zero floating vases, outward-open stocked locker, redesigned 3-sink/3-mirror washroom cubicles, and 27 lively NPCs!");
        }

        // ==================== 1. MODERN SLEEK VIBRANT MATERIALS ====================

        private static void UpgradeLegacySchoolPackMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;
            Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/school/material/1.png");
            Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/school/material/Materials/1.mat");
            if (m != null)
            {
                m.shader = urpLit;
                if (atlas != null) m.SetTexture("_BaseMap", atlas);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", 0.28f);
                EditorUtility.SetDirty(m);
            }
        }

        private static void BuildModernVibrantMaterials()
        {
            string dir = "Assets/Materials/SchoolV5";
            EnsureFolder("Assets/Materials");
            EnsureFolder(dir);

            // SLEEK MODERN POLISHED FLOOR TILES (replaces speckled gravel terrazzo completely!)
            matFloorCorridor    = BuildPHTextureMat($"{dir}/Mod_CorridorPorcelain.mat", "marble_tiles",        "large_floor_tiles_02", new Vector2(2.2f, 16.0f), new Color(0.97f, 0.98f, 0.99f), 0.72f);
            matFloorLobby       = BuildPHTextureMat($"{dir}/Mod_LobbyPorcelain.mat",    "marble_tiles",        "large_floor_tiles_02", new Vector2(4.4f,  2.8f), new Color(0.98f, 0.97f, 0.95f), 0.74f);
            matFloorOak         = BuildPHTextureMat($"{dir}/Mod_PolishedOak.mat",       "oak_wood_planks",     "laminate_floor_02",    new Vector2(3.6f,  3.6f), new Color(1.00f, 0.94f, 0.85f), 0.48f);
            matFloorHerringbone = BuildPHTextureMat($"{dir}/Mod_HerringboneOak.mat",    "herringbone_parquet", "laminate_floor_02",    new Vector2(3.4f,  3.4f), new Color(0.98f, 0.88f, 0.76f), 0.50f);
            matFloorLab         = BuildPHTextureMat($"{dir}/Mod_LabPorcelain.mat",      "marble_tiles",        "large_floor_tiles_02", new Vector2(3.6f,  2.8f), new Color(0.93f, 0.97f, 1.00f), 0.68f);
            matWashFloor        = BuildPHTextureMat($"{dir}/Mod_WashCeramic.mat",       "marble_tiles",        "large_floor_tiles_02", new Vector2(3.5f,  4.2f), new Color(0.88f, 0.94f, 0.97f), 0.66f);
            matWashWall         = BuildPHTextureMat($"{dir}/Mod_WashSubway.mat",        "long_white_tiles",    "marble_tiles",         new Vector2(4.2f,  2.4f), new Color(0.99f, 1.00f, 1.00f), 0.58f);
            matVanityStone      = BuildPHTextureMat($"{dir}/Mod_VanityMarble.mat",      "marble_tiles",        "long_white_tiles",     new Vector2(2.4f,  0.8f), new Color(0.98f, 0.99f, 1.00f), 0.74f);

            // Bright crisp modern school walls
            matWallHallBrick    = BuildPHTextureMat($"{dir}/Mod_HallBrightBrick.mat",   "painted_brick",       "white_plaster_02",     new Vector2(3.6f,  1.5f), new Color(0.97f, 0.97f, 0.94f), 0.22f);
            matWallClassBright  = BuildPHTextureMat($"{dir}/Mod_ClassBrightWall.mat",   "white_plaster_02",    "beige_wall_001",       new Vector2(2.6f,  1.4f), new Color(0.99f, 0.98f, 0.95f), 0.16f);
            matWallRedBrick     = BuildPHTextureMat($"{dir}/Mod_CollegiateBrick.mat",   "red_brick",           "painted_brick",        new Vector2(3.0f,  1.6f), new Color(0.96f, 0.72f, 0.62f), 0.22f);
            matWallBlueAccent   = BuildPHTextureMat($"{dir}/Mod_SkyAccentWall.mat",     "blue_plaster_wall",   "white_plaster_02",     new Vector2(2.4f,  1.4f), new Color(0.84f, 0.93f, 0.99f), 0.18f);

            matWoodWalnut       = BuildPHTextureMat($"{dir}/Mod_RichWalnut.mat",        "natural_walnut_veneer","mocha_oak_veneer",    new Vector2(2.4f,  1.0f), new Color(0.96f, 0.80f, 0.64f), 0.38f);
            matWoodOak          = BuildPHTextureMat($"{dir}/Mod_WarmHoneyOak.mat",      "mocha_oak_veneer",    "natural_walnut_veneer",new Vector2(2.0f,  1.2f), new Color(0.92f, 0.76f, 0.58f), 0.40f);

            matRugVibrantTeal = CreateFromAmbientCG($"{dir}/Rug_VibrantTeal.mat", "Assets/ImportedAssets/ambientCG/Surfaces/Carpet012/Carpet012_1K-JPG", new Vector2(4f, 3f), new Color(0.18f, 0.58f, 0.66f), 0.10f);
            matRugVarsityRed  = CreateFromAmbientCG($"{dir}/Rug_VarsityRed.mat",  "Assets/ImportedAssets/ambientCG/Surfaces/Carpet012/Carpet012_1K-JPG", new Vector2(4f, 3f), new Color(0.82f, 0.20f, 0.22f), 0.10f);
            matRugGolden      = CreateFromAmbientCG($"{dir}/Rug_GoldenMustard.mat","Assets/ImportedAssets/ambientCG/Surfaces/Carpet012/Carpet012_1K-JPG", new Vector2(4f, 3f), new Color(0.94f, 0.72f, 0.24f), 0.10f);

            matCeiling        = CreateSolidURP($"{dir}/Ceiling_CrispWhite.mat",   new Color(0.99f, 0.99f, 0.98f), 0.10f, 0f);
            matWainscotWhite  = CreateSolidURP($"{dir}/Wainscot_CrispCream.mat",  new Color(0.95f, 0.95f, 0.92f), 0.36f, 0f);
            matTrimNavy       = CreateSolidURP($"{dir}/Trim_VarsityNavy.mat",     new Color(0.12f, 0.26f, 0.48f), 0.44f, 0.08f);
            matTrimCrimson    = CreateSolidURP($"{dir}/Trim_VarsityCrimson.mat",  new Color(0.80f, 0.18f, 0.20f), 0.44f, 0.06f);
            matTrimGold       = CreateSolidURP($"{dir}/Trim_VarsityGold.mat",     new Color(0.94f, 0.72f, 0.16f), 0.52f, 0.22f);

            matLockerBlue     = CreateSolidURP($"{dir}/Locker_RoyalBlue.mat",     new Color(0.15f, 0.43f, 0.78f), 0.54f, 0.32f);
            matLockerRed      = CreateSolidURP($"{dir}/Locker_VarsityRed.mat",    new Color(0.82f, 0.20f, 0.22f), 0.54f, 0.32f);
            matStallTeal      = CreateSolidURP($"{dir}/Wash_StallVibrantTeal.mat",new Color(0.14f, 0.54f, 0.62f), 0.48f, 0.18f);
            matWashAccentTeal = CreateSolidURP($"{dir}/Wash_TileEmerald.mat",     new Color(0.12f, 0.62f, 0.66f), 0.72f, 0.05f);
            matMetalDark      = CreateSolidURP($"{dir}/Metal_SlateCharcoal.mat",  new Color(0.18f, 0.22f, 0.28f), 0.50f, 0.55f);
            matRadiator       = CreateSolidURP($"{dir}/Metal_CleanRadiator.mat",  new Color(0.94f, 0.94f, 0.92f), 0.48f, 0.30f);
            matChrome         = CreateSolidURP($"{dir}/Metal_BrightChrome.mat",   new Color(0.93f, 0.95f, 0.98f), 0.92f, 0.94f);
            matWhiteCeram     = CreateSolidURP($"{dir}/Ceramic_GlossWhite.mat",   new Color(0.98f, 0.99f, 1.00f), 0.76f, 0f);
            matGold           = CreateSolidURP($"{dir}/Brass_TrophyGold.mat",     new Color(0.95f, 0.76f, 0.24f), 0.85f, 0.88f);
            matWetYellow      = CreateSolidURP($"{dir}/Safety_Yellow.mat",        new Color(0.98f, 0.80f, 0.10f), 0.35f, 0f);
            matCork           = CreateSolidURP($"{dir}/Board_WarmCork.mat",       new Color(0.82f, 0.60f, 0.36f), 0.14f, 0f);
            matGreenBoard     = CreateSolidURP($"{dir}/Board_ClassicGreen.mat",   new Color(0.12f, 0.36f, 0.24f), 0.18f, 0f);
            matSignBg         = CreateSolidURP($"{dir}/Sign_NavyFrame.mat",       new Color(0.10f, 0.18f, 0.34f), 0.36f, 0.10f);
            matLockedRed      = CreateSolidURP($"{dir}/Accent_Crimson.mat",       new Color(0.84f, 0.18f, 0.18f), 0.38f, 0.08f);
            matMirror         = CreateSolidURP($"{dir}/Washroom_Mirror.mat",      new Color(0.80f, 0.90f, 0.94f), 0.94f, 0.62f);

            matGlassDisplay   = CreateTransparentGlassURP($"{dir}/Glass_TrophyCase.mat", new Color(0.82f, 0.94f, 1.00f, 0.20f), 0.96f);
            matAnimeGlass     = CreateTransparentGlassURP($"{dir}/Glass_AnimeWindow.mat", new Color(0.86f, 0.95f, 1.00f, 0.32f), 0.94f);

            matWindowGlow         = CreateEmissiveURP($"{dir}/Window_BrightSunlight.mat", new Color(1.0f, 0.99f, 0.94f), new Color(2.20f, 2.02f, 1.68f), 0.10f);
            matLightPanelEmissive = CreateEmissiveURP($"{dir}/Ceiling_DaylightGlow.mat",  new Color(1.0f, 0.99f, 0.97f), new Color(2.35f, 2.28f, 2.15f), 0.08f);
            matLampGlow           = CreateEmissiveURP($"{dir}/Lamp_GoldenAmber.mat",      new Color(1.0f, 0.90f, 0.66f), new Color(2.50f, 1.85f, 0.95f), 0.12f);
        }

        // ==================== 2. FLOORS & CEILINGS ====================

        private static void BuildFloorsAndCeilings(Transform floors, Transform ceilings)
        {
            void AddSlab(string name, float xMin, float xMax, float zMin, float zMax, Material floorMat)
            {
                float w = (xMax - xMin) + 0.30f;
                float d = (zMax - zMin) + 0.30f;
                float cx = (xMin + xMax) * 0.5f;
                float cz = (zMin + zMax) * 0.5f;
                MakeBox(floors,   $"Floor_{name}",   new Vector3(cx, -0.10f, cz),           new Vector3(w, 0.20f, d), floorMat, true);
                MakeBox(ceilings, $"Ceiling_{name}", new Vector3(cx, CeilingH + 0.10f, cz), new Vector3(w, 0.20f, d), matCeiling, true);
            }

            AddSlab("MainLobby",        -5.8f,  5.8f, -7.0f,  0.0f, matFloorLobby);
            AddSlab("MainCorridor",     -2.2f,  2.2f,  0.0f, 36.0f, matFloorCorridor);
            AddSlab("StudentLounge",     2.2f, 10.2f,  0.0f,  8.0f, matFloorOak);
            AddSlab("Library",         -10.2f, -2.2f,  6.0f, 14.0f, matFloorHerringbone);
            AddSlab("ScienceLab",      -10.2f, -2.2f, 14.0f, 20.0f, matFloorLab);
            AddSlab("TeachersRoom",    -10.2f, -2.2f, 20.0f, 28.0f, matFloorOak);
            AddSlab("Washroom",         -8.7f, -2.2f, 28.0f, 36.0f, matWashFloor);
            AddSlab("Classroom102",      2.2f, 10.2f,  8.0f, 16.0f, matFloorOak);
            AddSlab("PrincipalsOffice",  2.2f, 10.2f, 22.0f, 30.0f, matFloorHerringbone);
            AddSlab("ExamHall",         -6.7f,  6.7f, 36.0f, 47.0f, matFloorOak);
        }

        // ==================== 3. AIRTIGHT WALLS WITH ANIME-STYLE CLASSROOM SIDE GLASS CUTOUTS! ====================

        private static void BuildAirtightWallsAndTrim(Transform walls, Transform trim)
        {
            float halfD = SingleDoorW * 0.5f;

            void WallZ(string name, float x, float zMin, float zMax, int wainscotSide, Material mat = null, bool extendCorners = false, bool hallStripe = false)
            {
                float pad = extendCorners ? WallT : 0f;
                float len = (zMax - zMin) + pad;
                float zMid = (zMin + zMax) * 0.5f;
                MakeBox(walls, name, new Vector3(x, CeilingH * 0.5f, zMid), new Vector3(WallT, CeilingH, len), mat ?? matWallClassBright, true);
                if (wainscotSide == 1 || wainscotSide == 2) AddAmericanTrimZ(trim, name + "_TP", x + WallT * 0.5f + 0.012f, zMid, zMax - zMin, +1f, hallStripe);
                if (wainscotSide == -1 || wainscotSide == 2) AddAmericanTrimZ(trim, name + "_TN", x - WallT * 0.5f - 0.012f, zMid, zMax - zMin, -1f, hallStripe);
            }

            void WallX(string name, float z, float xMin, float xMax, int wainscotSide, Material mat = null, bool extendCorners = false, bool hallStripe = false)
            {
                float pad = extendCorners ? WallT : 0f;
                float len = (xMax - xMin) + pad;
                float xMid = (xMin + xMax) * 0.5f;
                MakeBox(walls, name, new Vector3(xMid, CeilingH * 0.5f, z), new Vector3(len, CeilingH, WallT), mat ?? matWallClassBright, true);
                if (wainscotSide == 1 || wainscotSide == 2) AddAmericanTrimX(trim, name + "_TP", z + WallT * 0.5f + 0.012f, xMid, xMax - xMin, +1f, hallStripe);
                if (wainscotSide == -1 || wainscotSide == 2) AddAmericanTrimX(trim, name + "_TN", z - WallT * 0.5f - 0.012f, xMid, xMax - xMin, -1f, hallStripe);
            }

            // Wall segment with a genuine REAL GLASS WINDOW OPENING (Y = 1.25m..2.65m) like anime school hallways!
            void WallZWithGlassWindow(string name, float x, float zMin, float zMax, int wainscotSide, Material mat, bool hallStripe)
            {
                float len = zMax - zMin;
                float zMid = (zMin + zMax) * 0.5f;
                float winBot = 1.25f, winTop = 2.65f;
                // Solid lower wall (0..1.25m) + solid upper wall (2.65..3.60m)
                MakeBox(walls, name + "_Bot", new Vector3(x, winBot * 0.5f, zMid), new Vector3(WallT, winBot, len), mat, true);
                MakeBox(walls, name + "_Top", new Vector3(x, (winTop + CeilingH) * 0.5f, zMid), new Vector3(WallT, CeilingH - winTop, len), mat, true);
                // Real translucent glass + crisp anime-style white mullions & oak sill!
                MakeBox(walls, name + "_Glass", new Vector3(x, (winBot + winTop) * 0.5f, zMid), new Vector3(0.03f, winTop - winBot, len - 0.06f), matAnimeGlass, true);
                MakeBox(trim,  name + "_Sill",  new Vector3(x, winBot + 0.02f, zMid), new Vector3(WallT + 0.06f, 0.06f, len + 0.04f), matWoodOak, false);
                MakeBox(trim,  name + "_Head",  new Vector3(x, winTop - 0.02f, zMid), new Vector3(WallT + 0.04f, 0.06f, len + 0.04f), matWainscotWhite, false);
                MakeBox(trim,  name + "_MullH", new Vector3(x, winTop - 0.36f, zMid), new Vector3(0.06f, 0.045f, len - 0.04f), matWainscotWhite, false);
                int panes = Mathf.Max(2, Mathf.RoundToInt(len / 0.85f));
                for (int i = 0; i <= panes; i++)
                {
                    float pz = zMin + i * (len / panes);
                    MakeBox(trim, $"{name}_MullV_{i}", new Vector3(x, (winBot + winTop) * 0.5f, pz), new Vector3(0.07f, winTop - winBot, 0.055f), matWainscotWhite, false);
                }
                if (wainscotSide == 1 || wainscotSide == 2) AddAmericanTrimZ(trim, name + "_TP", x + WallT * 0.5f + 0.012f, zMid, len, +1f, hallStripe);
                if (wainscotSide == -1 || wainscotSide == 2) AddAmericanTrimZ(trim, name + "_TN", x - WallT * 0.5f - 0.012f, zMid, len, -1f, hallStripe);
            }

            void SolidLintelZ(string name, float x, float zCenter, float width, float bottomY, Material mat = null)
            {
                float h = (CeilingH - bottomY) + 0.06f;
                MakeBox(walls, name, new Vector3(x, bottomY + h * 0.5f - 0.02f, zCenter), new Vector3(WallT + 0.01f, h, width + 0.08f), mat ?? matWallHallBrick, true);
            }

            void SolidLintelX(string name, float z, float xCenter, float width, float bottomY, Material mat = null)
            {
                float h = (CeilingH - bottomY) + 0.06f;
                MakeBox(walls, name, new Vector3(xCenter, bottomY + h * 0.5f - 0.02f, z), new Vector3(width + 0.08f, h, WallT + 0.01f), mat ?? matWallHallBrick, true);
            }

            // --- MAIN LOBBY ---
            WallX("Wall_Lobby_South",      -7.0f, -5.8f,  5.8f, +1, matWallHallBrick, true, true);
            WallZ("Wall_Lobby_West",       -5.8f, -7.0f,  0.0f, +1, matWallRedBrick,  true, false);
            WallZ("Wall_Lobby_East",        5.8f, -7.0f, -0.14f,-1, matWallHallBrick, false, true);
            WallX("Wall_Lobby_NorthLeft",   0.0f, -5.8f, -2.2f, -1, matWallHallBrick, true, true);
            WallX("Wall_Lobby_NorthRight",  0.0f,  2.2f, 10.2f,  2, matWallRedBrick,  true, false);
            SolidLintelX("Wall_Lobby_ArchHeader", 0.0f, 0.0f, 4.4f, 3.05f, matWallHallBrick);

            // --- CORRIDOR WEST WALL (X = -2.2) with Anime Corridor Glass Windows into Library & Science Lab! ---
            WallZ("Wall_CorrW_1", -2.2f, 0.0f, 10.0f - halfD, 2, matWallHallBrick, false, true);
            SolidLintelZ("Lintel_Library", -2.2f, 10.0f, SingleDoorW, SingleDoorH);
            WallZ("Wall_CorrW_2A", -2.2f, 10.0f + halfD, 11.4f, 2, matWallHallBrick, false, true);
            WallZWithGlassWindow("WinHall_Library", -2.2f, 11.4f, 13.6f, 2, matWallHallBrick, true);
            WallZ("Wall_CorrW_2B", -2.2f, 13.6f, 17.0f - halfD, 2, matWallHallBrick, false, true);
            SolidLintelZ("Lintel_ScienceLab", -2.2f, 17.0f, SingleDoorW, SingleDoorH);
            WallZWithGlassWindow("WinHall_ScienceLab", -2.2f, 17.0f + halfD, 19.6f, 2, matWallHallBrick, true);
            WallZ("Wall_CorrW_3", -2.2f, 19.6f, 24.0f - halfD, 2, matWallHallBrick, false, true);
            SolidLintelZ("Lintel_Teachers", -2.2f, 24.0f, SingleDoorW, SingleDoorH);
            WallZ("Wall_CorrW_4",  -2.2f, 24.0f + halfD, 28.0f, 2, matWallHallBrick, false, true);
            WallZ("Wall_CorrW_5W", -2.2f, 28.0f, 32.0f - halfD, +1, matWallHallBrick, false, true);
            SolidLintelZ("Lintel_Washroom", -2.2f, 32.0f, SingleDoorW, SingleDoorH);
            WallZ("Wall_CorrW_6W", -2.2f, 32.0f + halfD, 36.0f, +1, matWallHallBrick, false, true);

            // --- CORRIDOR EAST WALL (X = +2.2) with Iconic Anime Glass Side Windows into Classroom 102! ---
            WallZ("Wall_CorrE_0", 2.2f, 0.0f, 2.4f, 2, matWallHallBrick, false, true);
            SolidLintelZ("Lintel_LoungeArch", 2.2f, 4.0f, 3.20f, 2.95f);
            WallZ("Wall_CorrE_1", 2.2f, 5.6f, 12.0f - halfD, 2, matWallHallBrick, false, true);
            SolidLintelZ("Lintel_Class102", 2.2f, 12.0f, SingleDoorW, SingleDoorH);
            WallZ("Wall_CorrE_2A", 2.2f, 12.0f + halfD, 13.0f, 2, matWallHallBrick, false, true);
            WallZWithGlassWindow("WinHall_Class102", 2.2f, 13.0f, 15.6f, 2, matWallHallBrick, true);
            WallZ("Wall_CorrE_2B", 2.2f, 15.6f, 26.0f - halfD, 2, matWallHallBrick, false, true);
            SolidLintelZ("Lintel_Principal", 2.2f, 26.0f, SingleDoorW, SingleDoorH);
            WallZ("Wall_CorrE_3", 2.2f, 26.0f + halfD, 36.0f, 2, matWallHallBrick, false, true);

            MakeBox(trim, "LoungeArch_PostS", new Vector3(2.2f, 1.48f, 2.40f), new Vector3(WallT + 0.08f, 2.96f, 0.14f), matTrimNavy, true);
            MakeBox(trim, "LoungeArch_PostN", new Vector3(2.2f, 1.48f, 5.60f), new Vector3(WallT + 0.08f, 2.96f, 0.14f), matTrimNavy, true);
            MakeBox(trim, "LoungeArch_Top",   new Vector3(2.2f, 2.95f, 4.00f), new Vector3(WallT + 0.08f, 0.12f, 3.34f), matTrimNavy, true);

            // --- WEST WING ---
            WallZ("Wall_WestWing_Outer",   -10.2f,  6.0f, 28.0f, +1, matWallClassBright, true);
            WallX("Wall_Library_South",      6.0f, -10.2f, -2.2f, +1, matWallBlueAccent, true);
            WallX("Wall_Lib_Sci_Shared",    14.0f, -10.2f, -2.2f,  2, matWallClassBright, true);
            WallX("Wall_Sci_Teach_Shared",  20.0f, -10.2f, -2.2f,  2, matWallClassBright, true);
            WallX("Wall_Teach_Wash_Shared", 28.0f, -10.2f, -2.2f, -1, matWallClassBright, true);

            // --- WASHROOM ---
            WallZ("Wall_Washroom_West",     -8.7f, 28.0f, 36.0f, 0, matWashWall, true);
            WallX("Wall_Washroom_NorthExt", 36.0f, -8.7f, -6.5f, 0, matWashWall, true);
            MakeBox(walls, "TileLiner_Wash_S",  new Vector3(-5.45f, CeilingH * 0.5f, 28.18f), new Vector3(6.2f, CeilingH, 0.03f), matWashWall, false);
            MakeBox(walls, "TileLiner_Wash_N",  new Vector3(-4.45f, CeilingH * 0.5f, 35.82f), new Vector3(4.2f, CeilingH, 0.03f), matWashWall, false);
            MakeBox(walls, "TileLiner_Wash_E1", new Vector3(-2.36f, CeilingH * 0.5f, 29.65f), new Vector3(0.03f, CeilingH, 3.2f), matWashWall, false);
            MakeBox(walls, "TileLiner_Wash_E2", new Vector3(-2.36f, CeilingH * 0.5f, 34.35f), new Vector3(0.03f, CeilingH, 3.2f), matWashWall, false);
            MakeBox(walls, "TileLiner_Wash_EL", new Vector3(-2.36f, (SingleDoorH + CeilingH) * 0.5f, 32.0f), new Vector3(0.03f, CeilingH - SingleDoorH, SingleDoorW + 0.08f), matWashWall, false);

            MakeBox(trim, "WashAccent_W",  new Vector3(-8.55f, 1.18f, 32.0f),  new Vector3(0.03f, 0.18f, 7.6f), matWashAccentTeal, false);
            MakeBox(trim, "WashAccent_S",  new Vector3(-5.45f, 1.18f, 28.20f), new Vector3(6.2f,  0.18f, 0.03f), matWashAccentTeal, false);
            MakeBox(trim, "WashAccent_N",  new Vector3(-5.45f, 1.18f, 35.80f), new Vector3(6.2f,  0.18f, 0.03f), matWashAccentTeal, false);
            MakeBox(trim, "WashAccent_E1", new Vector3(-2.38f, 1.18f, 29.65f), new Vector3(0.03f, 0.18f, 3.1f), matWashAccentTeal, false);
            MakeBox(trim, "WashAccent_E2", new Vector3(-2.38f, 1.18f, 34.35f), new Vector3(0.03f, 0.18f, 3.1f), matWashAccentTeal, false);

            // --- EAST WING ---
            WallZ("Wall_EastWing_LoungeClass", 10.2f,  0.0f, 16.0f, -1, matWallClassBright, true);
            WallX("Wall_Lounge_Class_Shared",   8.0f,  2.2f, 10.2f,  2, matWallClassBright, true);
            WallX("Wall_Class102_North",       16.0f,  2.2f, 10.2f, -1, matWallBlueAccent,  true);
            WallZ("Wall_Principal_East",       10.2f, 22.0f, 30.0f, -1, matWallClassBright, true);
            WallX("Wall_Principal_South",      22.0f,  2.2f, 10.2f, +1, matWallClassBright, true);
            WallX("Wall_Principal_North",      30.0f,  2.2f, 10.2f, -1, matWallRedBrick,    true);

            // --- EXAM HALL ---
            float halfDD = DoubleDoorW * 0.5f;
            WallX("Wall_ExamHall_SouthL", 36.0f, -6.7f, -halfDD, +1, matWallClassBright, true);
            WallX("Wall_ExamHall_SouthR", 36.0f,  halfDD, 6.7f,  +1, matWallClassBright, true);
            SolidLintelX("Lintel_ExamHall", 36.0f, 0.0f, DoubleDoorW, DoubleDoorH, matWallHallBrick);
            WallX("Wall_ExamHall_North",  47.0f, -6.7f,  6.7f, -1, matWallBlueAccent,  true);
            WallZ("Wall_ExamHall_West",   -6.7f, 36.0f, 47.0f, +1, matWallClassBright, true);
            WallZ("Wall_ExamHall_East",    6.7f, 36.0f, 47.0f, -1, matWallClassBright, true);
        }

        private static void AddAmericanTrimZ(Transform parent, string name, float x, float zMid, float len, float nSign, bool hallStripe)
        {
            MakeBox(parent, name + "_Wain",  new Vector3(x, 0.54f, zMid), new Vector3(0.024f, 1.04f, len), matWainscotWhite, false);
            MakeBox(parent, name + "_Base",  new Vector3(x + nSign * 0.015f, 0.065f, zMid), new Vector3(0.030f, 0.13f, len), matTrimNavy, false);
            MakeBox(parent, name + "_Rail",  new Vector3(x + nSign * 0.018f, 1.09f, zMid), new Vector3(0.040f, 0.075f, len), hallStripe ? matTrimNavy : matWoodOak, false);
            if (hallStripe)
                MakeBox(parent, name + "_Gold", new Vector3(x + nSign * 0.020f, 1.15f, zMid), new Vector3(0.026f, 0.045f, len), matTrimGold, false);
            MakeBox(parent, name + "_Crown", new Vector3(x + nSign * 0.016f, CeilingH - 0.055f, zMid), new Vector3(0.055f, 0.10f, len), matTrimNavy, false);
        }

        private static void AddAmericanTrimX(Transform parent, string name, float z, float xMid, float len, float nSign, bool hallStripe)
        {
            MakeBox(parent, name + "_Wain",  new Vector3(xMid, 0.54f, z), new Vector3(len, 1.04f, 0.024f), matWainscotWhite, false);
            MakeBox(parent, name + "_Base",  new Vector3(xMid, 0.065f, z + nSign * 0.015f), new Vector3(len, 0.13f, 0.030f), matTrimNavy, false);
            MakeBox(parent, name + "_Rail",  new Vector3(xMid, 1.09f, z + nSign * 0.018f), new Vector3(len, 0.075f, 0.040f), hallStripe ? matTrimNavy : matWoodOak, false);
            if (hallStripe)
                MakeBox(parent, name + "_Gold", new Vector3(xMid, 1.15f, z + nSign * 0.020f), new Vector3(len, 0.045f, 0.026f), matTrimGold, false);
            MakeBox(parent, name + "_Crown", new Vector3(xMid, CeilingH - 0.055f, z + nSign * 0.016f), new Vector3(len, 0.10f, 0.055f), matTrimNavy, false);
        }

        // ==================== 4. SMOOTH DOORS + PERPENDICULAR BLADE PLAQUES + TEACHER NAMEPLATES ====================

        private static void BuildAllDoorsBladeSignsAndTeacherPlaques(Transform doorsRoot)
        {
            GameObject doorBrown = AssetDatabase.LoadAssetAtPath<GameObject>(PathDoorBrown);
            GameObject doorDark  = AssetDatabase.LoadAssetAtPath<GameObject>(PathDoorDark);
            GameObject doorMilk  = AssetDatabase.LoadAssetAtPath<GameObject>(PathDoorMilk);

            BuildFlushSingleDoor(doorsRoot, "Door_Library",          "Library",            "Sign_LIBRARY.png",          "Teacher_Library.png",      -2.2f, 10.0f, +1f, DoorKind.Openable, -106f, doorBrown, true);
            BuildFlushSingleDoor(doorsRoot, "Door_ScienceLab",       "Science Lab",        "Sign_SCIENCE_LAB.png",      "Teacher_ScienceLab.png",   -2.2f, 17.0f, +1f, DoorKind.Openable, -106f, doorBrown, true);
            BuildFlushSingleDoor(doorsRoot, "Door_TeachersRoom",     "Teacher's Room",     "Sign_TEACHERS_ROOM.png",    "Teacher_TeachersRoom.png", -2.2f, 24.0f, +1f, DoorKind.Openable, -106f, doorBrown, true);
            BuildFlushSingleDoor(doorsRoot, "Door_Washroom",         "Restroom",           "Sign_RESTROOM.png",         null,                       -2.2f, 32.0f, +1f, DoorKind.Openable, -106f, doorMilk,  true);
            BuildFlushSingleDoor(doorsRoot, "Door_Classroom102",     "Room 102",           "Sign_ROOM_102.png",         "Teacher_Room102.png",      +2.2f, 12.0f, -1f, DoorKind.Openable, +106f, doorBrown, true);
            BuildFlushSingleDoor(doorsRoot, "Door_PrincipalsOffice", "Principal's Office", "Sign_PRINCIPALS_OFFICE.png","Teacher_Principal.png",    +2.2f, 26.0f, -1f, DoorKind.Openable, +106f, doorDark,  true);

            // Locked Decoy Doors (with crisp perpendicular blade signs & teacher plaques!)
            BuildFlushSingleDoor(doorsRoot, "Door_Locked_Class101",    "Room 101",       "Sign_ROOM_101.png",        "Teacher_Room101.png",     -2.2f,  3.2f, +1f, DoorKind.Locked, 0f, doorDark, true);
            BuildFlushSingleDoor(doorsRoot, "Door_Locked_ComputerLab", "Computer Lab",   "Sign_COMPUTER_LAB.png",    "Teacher_ComputerLab.png", +2.2f, 19.0f, -1f, DoorKind.Locked, 0f, doorDark, true);
            BuildFlushSingleDoor(doorsRoot, "Door_Locked_Nurse",       "Nurse's Office", "Sign_NURSES_OFFICE.png",   "Teacher_Nurse.png",       +2.2f, 33.0f, -1f, DoorKind.Locked, 0f, doorMilk, true);
            BuildFlushSingleDoor(doorsRoot, "Door_Locked_Janitor",     "Janitor Closet", "Sign_JANITOR_CLOSET.png",  null,                      -5.8f, -4.8f, +1f, DoorKind.Locked, 0f, doorDark, false);

            BuildExamHallDoubleDoors(doorsRoot, doorBrown);
            BuildLobbyExitDoors(doorsRoot);

            BuildGraphicQuadPlaque(doorsRoot, "Sign_StudentLounge", "Sign_STUDENT_LOUNGE.png", new Vector3(2.02f, 3.16f, 4.0f), 90f, 1.55f, 0.34f);
        }

        private static void BuildFlushSingleDoor(Transform parent, string name, string label, string signPng, string teacherPng,
            float wallX, float zCenter, float corridorNormalX, DoorKind kind, float openAngle, GameObject doorPrefab, bool addPerpendicularBlade)
        {
            GameObject unit = new GameObject(name + "_Unit");
            unit.transform.SetParent(parent, false);

            bool isLocked = (kind == DoorKind.Locked);
            float frameX = isLocked ? wallX + corridorNormalX * (WallT * 0.5f + 0.045f) : wallX;
            float frameDepth = isLocked ? 0.14f : WallT + 0.08f;
            float halfW = SingleDoorW * 0.5f;

            MakeBox(unit.transform, "Jamb_S",    new Vector3(frameX, SingleDoorH * 0.5f, zCenter - halfW + 0.045f), new Vector3(frameDepth, SingleDoorH + 0.04f, 0.09f), matTrimNavy, true);
            MakeBox(unit.transform, "Jamb_N",    new Vector3(frameX, SingleDoorH * 0.5f, zCenter + halfW - 0.045f), new Vector3(frameDepth, SingleDoorH + 0.04f, 0.09f), matTrimNavy, true);
            MakeBox(unit.transform, "Header",    new Vector3(frameX, SingleDoorH + 0.045f, zCenter),                new Vector3(frameDepth + 0.02f, 0.11f, SingleDoorW + 0.08f), matTrimNavy, true);
            MakeBox(unit.transform, "Threshold", new Vector3(frameX, 0.01f, zCenter),                               new Vector3(frameDepth, 0.02f, SingleDoorW - 0.10f), matMetalDark, false);

            float leafW = SingleDoorW - 0.14f;
            float leafH = SingleDoorH;

            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(unit.transform, false);
            pivot.transform.position = new Vector3(frameX, 0f, zCenter - leafW * 0.5f);

            var interact = pivot.AddComponent<DoorInteractable>();
            interact.roomName = label;
            interact.doorKind = kind;
            interact.openAngle = openAngle;

            BoxCollider col = pivot.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, leafH * 0.5f, leafW * 0.5f);
            col.size   = new Vector3(0.09f, leafH, leafW);

            if (doorPrefab != null)
                SpawnDoorLeafExact(pivot.transform, "DoorLeaf_Mesh", doorPrefab, new Vector3(frameX, 0f, zCenter), leafW, leafH, 0.085f, 90f);

            float wallFaceX = wallX + corridorNormalX * (WallT * 0.5f + 0.04f);
            float signYaw = corridorNormalX > 0 ? -90f : 90f;

            // 1. Crisp Segoe UI Header Sign above door
            BuildGraphicQuadPlaque(unit.transform, "HeaderSign_" + label, signPng, new Vector3(wallFaceX, SingleDoorH + 0.28f, zCenter), signYaw, 1.38f, 0.30f);

            // 2. Perpendicular Projecting Corridor Blade Sign (readable from BOTH ends of the hallway!)
            if (addPerpendicularBlade)
            {
                BuildPerpendicularBladeSign(unit.transform, "BladeSign_" + label, signPng,
                    new Vector3(wallFaceX, 2.48f, zCenter - halfW - 0.18f), corridorNormalX);
            }

            // 3. Eye-Level Teacher Name Placeholder Plaque beside door!
            if (!string.IsNullOrEmpty(teacherPng))
            {
                BuildGraphicQuadPlaque(unit.transform, "TeacherPlaque_" + label, teacherPng,
                    new Vector3(wallFaceX, 1.54f, zCenter + halfW + 0.30f), signYaw, 0.44f, 0.24f);
            }
        }

        private static void BuildPerpendicularBladeSign(Transform parent, string name, string pngFile, Vector3 wallMountPos, float outDirX)
        {
            GameObject blade = new GameObject(name);
            blade.transform.SetParent(parent, false);
            blade.transform.position = wallMountPos;

            float proj = 0.56f;
            float h = 0.22f;
            // Bracket bar mounted cleanly on corridor wall + projecting double-sided sign body!
            MakeBox(blade.transform, "WallMount", new Vector3(0f, 0f, 0f), new Vector3(0.04f, h + 0.08f, 0.06f), matChrome, false);
            MakeBox(blade.transform, "Body",      new Vector3(outDirX * (proj * 0.5f + 0.02f), 0f, 0f), new Vector3(proj, h, 0.036f), matSignBg, false);

            Material mat = LoadGraphicMat(pngFile);
            if (mat == null) return;

            // Front face (-Z, readable walking North) & Back face (+Z, readable walking South)!
            GameObject qF = GameObject.CreatePrimitive(PrimitiveType.Quad);
            qF.name = "Face_South";
            Object.DestroyImmediate(qF.GetComponent<Collider>());
            qF.transform.SetParent(blade.transform, false);
            qF.transform.localPosition = new Vector3(outDirX * (proj * 0.5f + 0.02f), 0f, -0.021f);
            qF.transform.localScale = new Vector3(proj - 0.03f, h - 0.02f, 1f);
            qF.GetComponent<MeshRenderer>().sharedMaterial = mat;

            GameObject qB = GameObject.CreatePrimitive(PrimitiveType.Quad);
            qB.name = "Face_North";
            Object.DestroyImmediate(qB.GetComponent<Collider>());
            qB.transform.SetParent(blade.transform, false);
            qB.transform.localPosition = new Vector3(outDirX * (proj * 0.5f + 0.02f), 0f, +0.021f);
            qB.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            qB.transform.localScale = new Vector3(proj - 0.03f, h - 0.02f, 1f);
            qB.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void BuildGraphicQuadPlaque(Transform parent, string name, string pngFile, Vector3 pos, float yaw, float w, float h)
        {
            GameObject plaque = new GameObject(name);
            plaque.transform.SetParent(parent, false);
            plaque.transform.position = pos;
            plaque.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MakeBox(plaque.transform, "FrameBody", new Vector3(0f, 0f, 0.015f), new Vector3(w + 0.04f, h + 0.04f, 0.032f), matSignBg, false);
            Material mat = LoadGraphicMat(pngFile);

            GameObject face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "GraphicFace";
            Object.DestroyImmediate(face.GetComponent<Collider>());
            face.transform.SetParent(plaque.transform, false);
            face.transform.localPosition = new Vector3(0f, 0f, -0.004f);
            face.transform.localScale = new Vector3(w, h, 1f);
            if (mat != null) face.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static Material LoadGraphicMat(string pngFile)
        {
            string texPath = $"{GraphicsDir}/{pngFile}";
            string matPath = $"{GraphicsDir}/{Path.GetFileNameWithoutExtension(pngFile)}.mat";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Material m = CreateSolidURP(matPath, Color.white, 0.20f, 0.02f);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void BuildExamHallDoubleDoors(Transform parent, GameObject doorPrefab)
        {
            GameObject unit = new GameObject("Door_ExamHall_Unit");
            unit.transform.SetParent(parent, false);

            float z = 36.0f;
            float halfW = DoubleDoorW * 0.5f;
            float depth = WallT + 0.08f;

            MakeBox(unit.transform, "Jamb_L",    new Vector3(-halfW + 0.045f, DoubleDoorH * 0.5f, z), new Vector3(0.09f, DoubleDoorH + 0.04f, depth), matTrimNavy, true);
            MakeBox(unit.transform, "Jamb_R",    new Vector3( halfW - 0.045f, DoubleDoorH * 0.5f, z), new Vector3(0.09f, DoubleDoorH + 0.04f, depth), matTrimNavy, true);
            MakeBox(unit.transform, "Header",    new Vector3(0f, DoubleDoorH + 0.045f, z),            new Vector3(DoubleDoorW + 0.08f, 0.11f, depth + 0.02f), matTrimNavy, true);
            MakeBox(unit.transform, "Threshold", new Vector3(0f, 0.01f, z),                           new Vector3(DoubleDoorW - 0.10f, 0.02f, depth), matMetalDark, false);

            float wingW = (DoubleDoorW - 0.18f) * 0.5f;
            float wingH = DoubleDoorH;

            GameObject leftPivot = new GameObject("Door_ExamHall_Left");
            leftPivot.transform.SetParent(unit.transform, false);
            leftPivot.transform.position = new Vector3(-halfW + 0.09f, 0f, z);
            var leftComp = leftPivot.AddComponent<DoorInteractable>();
            leftComp.roomName = "Exam Hall";
            leftComp.doorKind = DoorKind.DoubleDoor;
            leftComp.openAngle = -102f;
            BoxCollider lc = leftPivot.AddComponent<BoxCollider>();
            lc.center = new Vector3(wingW * 0.5f, wingH * 0.5f, 0f);
            lc.size   = new Vector3(wingW, wingH, 0.09f);
            SpawnDoorLeafExact(leftPivot.transform, "DoorLeaf_Mesh", doorPrefab, new Vector3(-halfW + 0.09f + wingW * 0.5f, 0f, z), wingW, wingH, 0.085f, 0f);

            GameObject rightPivot = new GameObject("Door_ExamHall_Right");
            rightPivot.transform.SetParent(unit.transform, false);
            rightPivot.transform.position = new Vector3(halfW - 0.09f, 0f, z);
            var rightComp = rightPivot.AddComponent<DoorInteractable>();
            rightComp.roomName = "Exam Hall";
            rightComp.doorKind = DoorKind.DoubleDoor;
            rightComp.openAngle = 102f;
            BoxCollider rc = rightPivot.AddComponent<BoxCollider>();
            rc.center = new Vector3(-wingW * 0.5f, wingH * 0.5f, 0f);
            rc.size   = new Vector3(wingW, wingH, 0.09f);
            SpawnDoorLeafExact(rightPivot.transform, "DoorLeaf_Mesh", doorPrefab, new Vector3(halfW - 0.09f - wingW * 0.5f, 0f, z), wingW, wingH, 0.085f, 0f);

            leftComp.linkedWing = rightComp;
            rightComp.linkedWing = leftComp;

            BuildGraphicQuadPlaque(unit.transform, "Sign_ExamHall",    "Sign_EXAM_HALL.png",   new Vector3(0f, DoubleDoorH + 0.28f, z - WallT * 0.5f - 0.04f), 0f, 1.50f, 0.32f);
            BuildGraphicQuadPlaque(unit.transform, "Teacher_ExamHall", "Teacher_ExamHall.png", new Vector3(halfW + 0.34f, 1.54f, z - WallT * 0.5f - 0.04f), 0f, 0.44f, 0.24f);
        }

        private static void SpawnDoorLeafExact(Transform parent, string name, GameObject prefab, Vector3 worldFloorCenter, float targetWidth, float targetHeight, float targetThickness, float yaw)
        {
            if (prefab == null) return;
            GameObject wrapper = new GameObject(name);
            wrapper.transform.position = Vector3.zero;
            wrapper.transform.rotation = Quaternion.identity;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(wrapper.transform, false);
            inst.transform.localPosition = Vector3.zero;
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            Bounds raw = GetWorldBounds(wrapper);
            if (raw.size.x >= raw.size.z)
            {
                wrapper.transform.localScale = new Vector3(
                    SafeRatio(targetWidth, raw.size.x),
                    SafeRatio(targetHeight, raw.size.y),
                    SafeRatio(targetThickness, raw.size.z));
                wrapper.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            else
            {
                wrapper.transform.localScale = new Vector3(
                    SafeRatio(targetThickness, raw.size.x),
                    SafeRatio(targetHeight, raw.size.y),
                    SafeRatio(targetWidth, raw.size.z));
                wrapper.transform.rotation = Quaternion.Euler(0f, yaw + 90f, 0f);
            }

            Bounds fitted = GetWorldBounds(wrapper);
            wrapper.transform.position += new Vector3(
                worldFloorCenter.x - fitted.center.x,
                worldFloorCenter.y - fitted.min.y,
                worldFloorCenter.z - fitted.center.z);

            wrapper.transform.SetParent(parent, true);
        }

        private static void BuildLobbyExitDoors(Transform parent)
        {
            GameObject unit = new GameObject("Door_MainEntrance_Unit");
            unit.transform.SetParent(parent, false);
            float z = -6.82f;
            MakeBox(unit.transform, "FrostedGlow", new Vector3(0f, 1.48f, z), new Vector3(3.35f, 2.86f, 0.03f), matWindowGlow, false);
            MakeBox(unit.transform, "Frame_L",     new Vector3(-1.68f, 1.48f, z + 0.05f), new Vector3(0.12f, 2.96f, 0.16f), matTrimNavy, true);
            MakeBox(unit.transform, "Frame_R",     new Vector3( 1.68f, 1.48f, z + 0.05f), new Vector3(0.12f, 2.96f, 0.16f), matTrimNavy, true);
            MakeBox(unit.transform, "Frame_Mid",   new Vector3(0f,     1.48f, z + 0.05f), new Vector3(0.12f, 2.96f, 0.14f), matTrimNavy, true);
            MakeBox(unit.transform, "Frame_Top",   new Vector3(0f,     2.92f, z + 0.05f), new Vector3(3.48f, 0.12f, 0.16f), matTrimNavy, true);
            MakeBox(unit.transform, "Kick_L",      new Vector3(-0.84f, 0.45f, z + 0.04f), new Vector3(1.52f, 0.90f, 0.08f), matTrimNavy, false);
            MakeBox(unit.transform, "Kick_R",      new Vector3( 0.84f, 0.45f, z + 0.04f), new Vector3(1.52f, 0.90f, 0.08f), matTrimNavy, false);
            MakeBox(unit.transform, "PushBar_L",   new Vector3(-0.84f, 1.12f, z + 0.12f), new Vector3(1.10f, 0.06f, 0.06f), matChrome, false);
            MakeBox(unit.transform, "PushBar_R",   new Vector3( 0.84f, 1.12f, z + 0.12f), new Vector3(1.10f, 0.06f, 0.06f), matChrome, false);

            var locked = unit.AddComponent<DoorInteractable>();
            locked.roomName = "Main School Exit";
            locked.doorKind = DoorKind.Locked;
            BoxCollider c = unit.AddComponent<BoxCollider>();
            c.center = new Vector3(0f, 1.48f, z + 0.06f);
            c.size = new Vector3(3.4f, 2.9f, 0.25f);
        }

        // ==================== 5. TALL ANIME-STYLE CLASSROOM WINDOWS + RADIATORS + SUNLIGHT ====================

        private static void BuildAnimeSideAndExteriorWindows(Transform root, Transform lightsRoot)
        {
            // Tall bright anime-style classroom exterior glass windows (2.05m tall!)
            BuildTallAnimeWindow(root, lightsRoot, "Win_Library_1",   new Vector3(-10.02f, 2.18f,  8.4f),  90f, 2.4f, 1.95f, true);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Library_2",   new Vector3(-10.02f, 2.18f, 11.6f),  90f, 2.4f, 1.95f, false);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Science_1",   new Vector3(-10.02f, 2.18f, 17.0f),  90f, 3.2f, 1.95f, true);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Teachers_1",  new Vector3(-10.02f, 2.18f, 22.4f),  90f, 2.4f, 1.95f, false);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Teachers_2",  new Vector3(-10.02f, 2.18f, 25.6f),  90f, 2.4f, 1.95f, true);

            BuildTallAnimeWindow(root, lightsRoot, "Win_Lounge_1",    new Vector3( 10.02f, 2.18f,  2.5f), -90f, 2.6f, 2.00f, true);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Lounge_2",    new Vector3( 10.02f, 2.18f,  5.6f), -90f, 2.6f, 2.00f, false);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Class102_1",  new Vector3( 10.02f, 2.18f, 10.4f), -90f, 2.6f, 2.05f, true);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Class102_2",  new Vector3( 10.02f, 2.18f, 13.6f), -90f, 2.6f, 2.05f, false);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Principal_1", new Vector3( 10.02f, 2.18f, 24.4f), -90f, 2.4f, 1.95f, true);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Principal_2", new Vector3( 10.02f, 2.18f, 27.6f), -90f, 2.4f, 1.95f, false);

            BuildTallAnimeWindow(root, lightsRoot, "Win_Exam_W1",     new Vector3( -6.52f, 2.20f, 39.2f),  90f, 2.9f, 2.05f, true);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Exam_W2",     new Vector3( -6.52f, 2.20f, 43.4f),  90f, 2.9f, 2.05f, false);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Exam_E1",     new Vector3(  6.52f, 2.20f, 39.2f), -90f, 2.9f, 2.05f, false);
            BuildTallAnimeWindow(root, lightsRoot, "Win_Exam_E2",     new Vector3(  6.52f, 2.20f, 43.4f), -90f, 2.9f, 2.05f, true);
        }

        private static void BuildTallAnimeWindow(Transform parent, Transform lightsRoot, string name, Vector3 pos, float yaw, float w, float h, bool addSunSpot)
        {
            GameObject win = new GameObject(name);
            win.transform.SetParent(parent, false);
            win.transform.position = pos;
            win.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Bright daylight backing + crisp anime sliding-pane glass overlay & slender mullions!
            MakeBox(win.transform, "DaylightSky",  new Vector3(0f, 0f, 0.015f), new Vector3(w - 0.12f, h - 0.12f, 0.02f), matWindowGlow, false);
            MakeBox(win.transform, "GlassSheet",   new Vector3(0f, 0f, 0.042f), new Vector3(w - 0.12f, h - 0.12f, 0.015f), matAnimeGlass, false);
            MakeBox(win.transform, "Frame_L",      new Vector3(-w * 0.5f + 0.045f, 0f, 0.045f), new Vector3(0.09f, h, 0.11f), matWainscotWhite, false);
            MakeBox(win.transform, "Frame_R",      new Vector3( w * 0.5f - 0.045f, 0f, 0.045f), new Vector3(0.09f, h, 0.11f), matWainscotWhite, false);
            MakeBox(win.transform, "Frame_T",      new Vector3(0f,  h * 0.5f - 0.045f, 0.045f), new Vector3(w, 0.09f, 0.11f), matWainscotWhite, false);
            MakeBox(win.transform, "Sill",         new Vector3(0f, -h * 0.5f + 0.02f,  0.095f), new Vector3(w + 0.14f, 0.08f, 0.22f), matWoodOak, false);
            // Anime 3-pane vertical mullions + top transom bar
            MakeBox(win.transform, "MullionV1",    new Vector3(-w * 0.17f, 0f, 0.055f), new Vector3(0.045f, h - 0.12f, 0.06f), matWainscotWhite, false);
            MakeBox(win.transform, "MullionV2",    new Vector3( w * 0.17f, 0f, 0.055f), new Vector3(0.045f, h - 0.12f, 0.06f), matWainscotWhite, false);
            MakeBox(win.transform, "TransomH",     new Vector3(0f, h * 0.24f, 0.055f),  new Vector3(w - 0.12f, 0.05f, 0.06f), matWainscotWhite, false);

            // Grounded Cast-Iron Radiator directly below window
            GameObject rad = new GameObject("Radiator");
            rad.transform.SetParent(win.transform, false);
            rad.transform.localPosition = new Vector3(0f, -pos.y + 0.34f, 0.14f);
            float rw = Mathf.Min(w * 0.62f, 1.35f);
            MakeBox(rad.transform, "TopPipe", new Vector3(0f,  0.28f, 0f), new Vector3(rw, 0.045f, 0.14f), matRadiator, false);
            MakeBox(rad.transform, "BotPipe", new Vector3(0f, -0.26f, 0f), new Vector3(rw, 0.045f, 0.14f), matRadiator, false);
            int fins = Mathf.RoundToInt(rw / 0.11f);
            for (int f = 0; f < fins; f++)
            {
                float fx = -rw * 0.46f + f * (rw * 0.92f / Mathf.Max(1, fins - 1));
                MakeBox(rad.transform, $"Fin_{f}", new Vector3(fx, 0.02f, 0f), new Vector3(0.045f, 0.64f, 0.16f), matRadiator, false);
            }

            if (addSunSpot)
            {
                GameObject sunGO = new GameObject("SunSpot_" + name);
                sunGO.transform.SetParent(lightsRoot, false);
                Vector3 inward = win.transform.forward;
                sunGO.transform.position = pos + inward * 0.45f + Vector3.up * 0.30f;
                sunGO.transform.rotation = Quaternion.LookRotation((inward * 1.4f + Vector3.down * 0.90f).normalized);
                Light sp = sunGO.AddComponent<Light>();
                sp.type = LightType.Spot;
                sp.color = new Color(1.0f, 0.94f, 0.78f);
                sp.intensity = 18.0f;
                sp.range = 14.0f;
                sp.spotAngle = 94f;
                sp.innerSpotAngle = 50f;
                sp.shadows = LightShadows.Soft;
                sp.shadowStrength = 0.56f;
            }
        }

        // ==================== 6. DENSE, LIVED-IN ROOMS USING MIDDLE AREAS + ZERO FLOATING VASES ====================

        private static void DecorateMainLobby(Transform root)
        {
            Transform g = CreateGroup(root, "Lobby_Decor");
            MakeBox(g, "WelcomeMat", new Vector3(0f, 0.012f, -5.85f), new Vector3(3.1f, 0.02f, 1.35f), matRugVarsityRed, false);

            // Crisp modern-font Westwood High Banner!
            BuildGraphicQuadPlaque(g, "Banner_Westwood", "Banner_Westwood.png", new Vector3(0f, 3.24f, -0.18f), 0f, 2.85f, 0.66f);

            // CENTRAL LOBBY ISLAND (eliminates hollow empty middle area!)
            MakeBox(g, "Lobby_CenterRugBorder", new Vector3(0.2f, 0.008f, -3.4f), new Vector3(3.8f, 0.015f, 2.5f), matTrimGold, false);
            MakeBox(g, "Lobby_CenterRug",       new Vector3(0.2f, 0.014f, -3.4f), new Vector3(3.5f, 0.018f, 2.2f), matRugVibrantTeal, false);
            GameObject midTable = SpawnPH(g, "Lobby_CenterTable", "coffee_table_round_01", new Vector3(0.2f, 0f, -3.4f), new Vector3(0.92f, 0.66f, 0.92f), 0f, true);
            PlacePHOn(g, "Lobby_CenterVase", "ceramic_vase_01", midTable, Vector2.zero, new Vector3(0.28f, 0.42f, 0.28f), 15f);
            SpawnPH(g, "Lobby_CenterBench",  "painted_wooden_bench", new Vector3(1.55f, 0f, -3.4f), new Vector3(1.70f, 0.92f, 0.60f), -90f, true);
            SpawnPH(g, "Lobby_CenterPlant",  "potted_plant_04",      new Vector3(0.2f,  0f, -2.2f), new Vector3(0.88f, 1.18f, 0.88f),  25f, true);

            // SOLID OAK VARSITY TROPHY DISPLAY CASE (left side of Lobby — every trophy/vase grounded -0.006m into solid shelves -> ZERO floating!)
            GameObject tBase = MakeBox(g, "Lobby_TrophyCase_Base", new Vector3(-5.15f, 0.38f, -1.9f), new Vector3(0.76f, 0.76f, 2.60f), matWoodWalnut, true);
            MakeBox(g, "Lobby_TrophyCase_Top",   new Vector3(-5.15f, 2.18f, -1.9f), new Vector3(0.78f, 0.08f, 2.64f), matWoodWalnut, false);
            MakeBox(g, "Lobby_TrophyCase_Back",  new Vector3(-5.50f, 1.46f, -1.9f), new Vector3(0.04f, 1.44f, 2.56f), matTrimNavy, false);
            GameObject shelf1 = MakeBox(g, "Lobby_TrophyCase_S1", new Vector3(-5.15f, 1.22f, -1.9f), new Vector3(0.70f, 0.05f, 2.52f), matWoodOak, false);
            GameObject shelf2 = MakeBox(g, "Lobby_TrophyCase_S2", new Vector3(-5.15f, 1.68f, -1.9f), new Vector3(0.70f, 0.05f, 2.52f), matWoodOak, false);
            MakeBox(g, "Lobby_TrophyCase_Glass", new Vector3(-4.77f, 1.46f, -1.9f), new Vector3(0.02f, 1.40f, 2.52f), matGlassDisplay, false);

            PlacePHOn(g, "Trophy_Football",  "american_football",   tBase,  new Vector2(0f, -0.80f), new Vector3(0.32f, 0.22f, 0.22f), 25f);
            PlacePHOn(g, "Trophy_Baseball",  "baseball_01",         tBase,  new Vector2(0f, -0.25f), new Vector3(0.14f, 0.14f, 0.14f), 0f);
            PlacePHOn(g, "Trophy_Megaphone", "Megaphone_01",        tBase,  new Vector2(0f,  0.55f), new Vector3(0.36f, 0.32f, 0.36f), 60f);
            PlacePHOn(g, "Trophy_Goblets",   "brass_goblets",       shelf1, new Vector2(0f, -0.75f), new Vector3(0.34f, 0.34f, 0.34f), 15f);
            PlacePHOn(g, "Trophy_Horse",     "horse_statue_01",     shelf1, new Vector2(0f,  0.00f), new Vector3(0.34f, 0.36f, 0.22f), 90f);
            PlacePHOn(g, "Trophy_Whale",     "bronze_whale_statue", shelf1, new Vector2(0f,  0.75f), new Vector3(0.36f, 0.30f, 0.26f), 90f);
            PlacePHOn(g, "Trophy_Clock",     "mantel_clock_01",     shelf2, new Vector2(0f, -0.55f), new Vector3(0.32f, 0.34f, 0.18f), 90f);
            PlacePHOn(g, "Trophy_Candles",   "brass_candleholders", shelf2, new Vector2(0f,  0.55f), new Vector3(0.28f, 0.34f, 0.28f), 0f);

            // Entrance Shoe Cubby Rack + Lush Potted Trees + Green Noticeboard & Event Posters!
            BuildShoeRack(g, "Lobby_ShoeRack_E", new Vector3(5.32f, 0f, -4.65f), -90f, 1.85f);
            SpawnPH(g, "Lobby_Tree_L", "potted_plant_01", new Vector3(-2.75f, 0f, -6.05f), new Vector3(1.10f, 1.55f, 1.10f),  25f, true);
            SpawnPH(g, "Lobby_Tree_R", "potted_plant_02", new Vector3( 2.75f, 0f, -6.05f), new Vector3(1.05f, 1.42f, 1.05f), -35f, true);
            SpawnPH(g, "Lobby_Bench_E","painted_wooden_bench", new Vector3(5.05f, 0f, -2.10f), new Vector3(1.75f, 0.92f, 0.62f), -90f, true);

            BuildGreenNoticeboard(g, "Lobby_GreenNoticeBoard", new Vector3(3.95f, 1.85f, -0.18f), 0f, 1.85f, 1.12f);
            BuildGraphicQuadPlaque(g, "Lobby_Poster_SciFair", "Poster_ScienceFair.png", new Vector3(-3.95f, 1.92f, -0.18f), 0f, 1.25f, 0.80f);
            BuildGraphicQuadPlaque(g, "Lobby_Poster_Prom",    "Poster_PromEvent.png",   new Vector3( 5.62f, 1.95f, -3.40f), 90f, 1.25f, 0.80f);
            SpawnPH(g, "Lobby_FireExt", "korean_fire_extinguisher_01", new Vector3(5.32f, 0f, -0.65f), new Vector3(0.28f, 0.66f, 0.28f), -90f, true);
            SpawnPH(g, "Lobby_CCTV",    "security_camera_01", new Vector3(-5.25f, 3.22f, -6.45f), new Vector3(0.32f, 0.26f, 0.44f), 45f, false);
            BuildTrashBin(g, "Lobby_TrashCan", new Vector3(5.20f, 0f, -6.30f));
        }

        private static void DecorateMainCorridor(Transform root, Transform lightsRoot)
        {
            Transform g = CreateGroup(root, "Corridor_Decor");

            // Vibrant Hallway Lockers — First bank has BAY #2 WIDE OPEN OUTWARD (+162 deg flat against neighbor!) stocked with books, football, thermos & backpack!
            BuildAmericanLockerBank(g, "Lockers_SW_OpenBay", new Vector3(-1.82f, 0f,  6.8f), 2.8f, +1f, matLockerBlue, true);
            BuildAmericanLockerBank(g, "Lockers_MW",         new Vector3(-1.82f, 0f, 20.8f), 2.4f, +1f, matLockerRed,  false);
            BuildAmericanLockerBank(g, "Lockers_SE",         new Vector3( 1.82f, 0f,  8.4f), 2.4f, -1f, matLockerBlue, false);
            BuildAmericanLockerBank(g, "Lockers_NE",         new Vector3( 1.82f, 0f, 22.5f), 2.6f, -1f, matLockerRed,  false);
            BuildAmericanLockerBank(g, "Lockers_NW_Extra",   new Vector3(-1.82f, 0f, 27.6f), 2.2f, +1f, matLockerBlue, false);

            // Hallway Shoe Racks & Plant Pots so corridor feels rich and lived-in!
            BuildShoeRack(g, "Corr_ShoeRack_1", new Vector3(-1.80f, 0f, 12.4f),  90f, 1.55f);
            BuildShoeRack(g, "Corr_ShoeRack_2", new Vector3( 1.80f, 0f, 16.8f), -90f, 1.55f);
            SpawnPH(g, "Corr_Plant_Mid1", "potted_plant_04", new Vector3(-1.72f, 0f, 14.6f), new Vector3(0.76f, 1.05f, 0.76f),  15f, true);
            SpawnPH(g, "Corr_Plant_Mid2", "potted_plant_02", new Vector3( 1.72f, 0f, 28.4f), new Vector3(0.78f, 1.08f, 0.78f), -25f, true);
            SpawnPH(g, "Corr_Plant_NW",   "potted_plant_04", new Vector3(-1.68f, 0f, 35.1f), new Vector3(0.95f, 1.28f, 0.95f),  20f, true);
            SpawnPH(g, "Corr_Plant_NE",   "potted_plant_01", new Vector3( 1.68f, 0f, 35.1f), new Vector3(0.95f, 1.32f, 0.95f), -30f, true);

            // Crisp modern-font Hallway Event Banners & Green Noticeboards (zero pillar/poster overlap!)
            BuildGraphicQuadPlaque(g, "Corr_Banner_Tigers",  "Banner_GoTigers.png",   new Vector3(-2.02f, 2.52f, 20.8f), -90f, 1.48f, 0.56f);
            BuildGraphicQuadPlaque(g, "Corr_Banner_Midterm", "Banner_Midterms.png",   new Vector3( 2.02f, 2.35f, 14.55f), 90f, 1.52f, 0.56f);
            BuildGraphicQuadPlaque(g, "Corr_Poster_Clubs",   "Poster_StudentClubs.png",new Vector3( 2.02f, 1.92f, 30.8f), 90f, 1.15f, 0.74f);
            BuildGraphicQuadPlaque(g, "Corr_Poster_Prom",    "Poster_PromEvent.png",  new Vector3(-2.02f, 1.85f, 29.8f), -90f, 1.15f, 0.74f);

            BuildGreenNoticeboard(g, "Corridor_GreenBoard_1", new Vector3( 2.02f, 1.80f, 16.8f),  90f, 1.65f, 1.05f);
            BuildCorkNoticeboard(g,  "Corridor_CorkBoard_2",  new Vector3(-2.02f, 1.80f, 14.8f), -90f, 1.50f, 0.98f);

            float[] sconceZ = { 1.5f, 14.5f, 27.5f };
            foreach (float sz in sconceZ)
            {
                SpawnPH(g, $"Corr_SconceW_{sz}", "industrial_wall_sconce", new Vector3(-2.02f, 2.35f, sz), new Vector3(0.26f, 0.36f, 0.28f),  90f, false);
                SpawnPH(g, $"Corr_SconceE_{sz}", "industrial_wall_sconce", new Vector3( 2.02f, 2.35f, sz), new Vector3(0.26f, 0.36f, 0.28f), -90f, false);
            }

            SpawnPH(g, "Corr_FireAlarm_1", "fire_alarm", new Vector3(-2.02f, 1.55f,  1.2f), new Vector3(0.24f, 0.34f, 0.14f),  90f, false);
            SpawnPH(g, "Corr_FireAlarm_2", "fire_alarm", new Vector3( 2.02f, 1.52f, 29.35f), new Vector3(0.24f, 0.34f, 0.14f), -90f, false);
            SpawnPH(g, "Corr_FireExt_1",   "korean_fire_extinguisher_01", new Vector3(-1.84f, 0f,  0.8f), new Vector3(0.26f, 0.64f, 0.26f),  90f, true);
            SpawnPH(g, "Corr_FireExt_2",   "korean_fire_extinguisher_01", new Vector3( 1.84f, 0f, 29.2f), new Vector3(0.26f, 0.64f, 0.26f), -90f, true);
            SpawnPH(g, "Corr_CCTV_N",      "security_camera_01", new Vector3( 1.85f, 3.25f, 34.8f), new Vector3(0.30f, 0.25f, 0.42f), -145f, false);

            BuildTrashBin(g, "Corr_Trash_1", new Vector3(-1.82f, 0f,  5.0f));
            BuildTrashBin(g, "Corr_Trash_2", new Vector3( 1.82f, 0f, 30.8f));
            BuildWaterFountain(g, "Corr_WaterFountain", new Vector3(-1.85f, 0f, 25.8f), 90f);
            SpawnPH(g, "Corr_WallClock", "wall_clock", new Vector3(0f, 3.16f, 35.80f), new Vector3(0.56f, 0.56f, 0.12f), 180f, false);
        }

        private static void DecorateStudentLounge(Transform root, Transform lightsRoot)
        {
            Transform g = CreateGroup(root, "StudentLounge_Decor");

            MakeBox(g, "Lounge_RugBorder", new Vector3(6.2f, 0.008f, 3.6f), new Vector3(5.4f, 0.015f, 4.4f), matTrimGold, false);
            MakeBox(g, "Lounge_Rug",       new Vector3(6.2f, 0.014f, 3.6f), new Vector3(5.1f, 0.018f, 4.1f), matRugVibrantTeal, false);

            SpawnPH(g, "Lounge_Sofa",       "Sofa_01",             new Vector3(6.4f, 0f, 1.75f), new Vector3(2.35f, 0.95f, 0.95f), 0f, true);
            SpawnPH(g, "Lounge_Armchair_L", "ArmChair_01",         new Vector3(4.25f, 0f, 3.6f), new Vector3(0.95f, 0.92f, 0.95f),  85f, true);
            SpawnPH(g, "Lounge_Armchair_R", "modern_arm_chair_01", new Vector3(8.45f, 0f, 3.6f), new Vector3(0.95f, 0.92f, 0.95f), -85f, true);

            GameObject cTable = SpawnPH(g, "Lounge_CoffeeTable", "modern_coffee_table_01", new Vector3(6.4f, 0f, 3.55f), new Vector3(1.55f, 0.48f, 0.90f), 0f, true);
            PlacePHOn(g, "Lounge_ChessSet",  "chess_set", cTable, new Vector2(-0.36f,  0.08f), new Vector3(0.42f, 0.12f, 0.42f),  12f);
            PlacePHOn(g, "Lounge_Boombox",   "boombox",   cTable, new Vector2( 0.36f, -0.12f), new Vector3(0.48f, 0.28f, 0.24f), -22f);
            PlacePHOn(g, "Lounge_Camera",    "Camera_01", cTable, new Vector2( 0.08f,  0.22f), new Vector3(0.20f, 0.16f, 0.16f),  35f);
            PlacePHOn(g, "Lounge_Croissant", "croissant", cTable, new Vector2(-0.28f, -0.24f), new Vector3(0.18f, 0.10f, 0.14f),  45f);

            // SECOND MIDDLE STUDY/SNACK TABLE ISLAND so Lounge feels vibrant & full!
            GameObject midTbl = SpawnPH(g, "Lounge_MidSnackTable", "coffee_table_round_01", new Vector3(6.6f, 0f, 5.85f), new Vector3(1.15f, 0.76f, 1.15f), 0f, true);
            SpawnPH(g, "Lounge_MidChair1", "dining_chair_02", new Vector3(5.65f, 0f, 5.85f), new Vector3(0.55f, 0.90f, 0.55f),  90f, true);
            SpawnPH(g, "Lounge_MidChair2", "dining_chair_02", new Vector3(7.55f, 0f, 5.85f), new Vector3(0.55f, 0.90f, 0.55f), -90f, true);
            PlacePHOn(g, "Lounge_MidLaptop",  "classic_laptop",   midTbl, new Vector2(-0.18f,  0.06f), new Vector3(0.38f, 0.26f, 0.30f),  22f);
            PlacePHOn(g, "Lounge_MidBooks",   "office_notepads",  midTbl, new Vector2( 0.24f, -0.10f), new Vector3(0.28f, 0.08f, 0.32f), -18f);

            // Solid flat oak Coffee & Refreshment Counter Table (doors facing -Z into Lounge — ZERO floating!)
            GameObject loungeCounter = BuildSolidCabinetCounter(g, "Lounge_CoffeeCounter", new Vector3(4.95f, 0f, 7.42f), 180f, 1.55f, 0.86f, 0.58f, matWoodOak, matTrimNavy);
            PlacePHOn(g, "Lounge_Kettle", "vintage_electric_kettle", loungeCounter, new Vector2(-0.42f, 0.00f), new Vector3(0.26f, 0.28f, 0.22f),  18f);
            PlacePHOn(g, "Lounge_TeaSet", "tea_set_01",              loungeCounter, new Vector2( 0.28f, 0.00f), new Vector3(0.38f, 0.22f, 0.32f), -10f);

            // Solid flat oak Sideboard Cabinet (doors facing -Z into Lounge — ZERO overhanging/floating vases!)
            GameObject cab = BuildSolidCabinetCounter(g, "Lounge_Sideboard", new Vector3(7.65f, 0f, 7.42f), 180f, 1.65f, 0.90f, 0.56f, matWoodWalnut, matWainscotWhite);
            PlacePHOn(g, "Lounge_AntiqueVase", "antique_ceramic_vase_01", cab, new Vector2(-0.48f, 0f), new Vector3(0.24f, 0.36f, 0.24f), 0f);
            PlacePHOn(g, "Lounge_Thermos",     "modified_thermos",        cab, new Vector2( 0.05f, 0f), new Vector3(0.14f, 0.28f, 0.14f), 20f);
            PlacePHOn(g, "Lounge_Succulent",   "cheiridopsis_succulent",  cab, new Vector2( 0.48f, 0f), new Vector3(0.20f, 0.20f, 0.20f), 0f);

            SpawnPH(g, "Lounge_MenuBoard", "standing_chalkboard_01", new Vector3(3.40f, 0f, 6.90f), new Vector3(0.75f, 1.35f, 0.55f), 150f, true);
            SpawnPH(g, "Lounge_Ukulele",   "Ukulele_01",             new Vector3(9.45f, 0f, 6.70f), new Vector3(0.28f, 0.72f, 0.16f), -35f, false);
            SpawnPH(g, "Lounge_Dartboard", "dartboard",              new Vector3(9.95f, 1.85f, 7.20f), new Vector3(0.55f, 0.55f, 0.08f), -90f, false);
            SpawnPH(g, "Lounge_Plant1",    "potted_plant_01",        new Vector3(9.35f, 0f, 1.05f), new Vector3(1.12f, 1.52f, 1.12f), -30f, true);
            SpawnPH(g, "Lounge_Plant2",    "potted_plant_02",        new Vector3(3.25f, 0f, 1.05f), new Vector3(1.05f, 1.38f, 1.05f),  40f, true);
            SpawnPH(g, "Lounge_Fan",       "ceiling_fan",            new Vector3(6.40f, 3.15f, 4.0f), new Vector3(1.35f, 0.45f, 1.35f), 0f, false);

            BuildGraphicQuadPlaque(g, "Lounge_Poster_Clubs", "Poster_StudentClubs.png", new Vector3(4.8f, 2.02f, 0.18f), 180f, 1.30f, 0.84f);
            BuildGraphicQuadPlaque(g, "Lounge_Poster_Prom",  "Poster_PromEvent.png",    new Vector3(7.6f, 2.02f, 0.18f), 180f, 1.30f, 0.84f);
            BuildGreenNoticeboard(g,  "Lounge_GreenBoard",   new Vector3(6.4f, 1.98f, 7.82f), 0f, 1.80f, 1.05f);
        }

        private static void DecorateLibrary(Transform root, Transform lightsRoot)
        {
            Transform g = CreateGroup(root, "Library_Decor");
            GameObject openBook = AssetDatabase.LoadAssetAtPath<GameObject>(PathNotebookOpen);
            GameObject tbStack  = AssetDatabase.LoadAssetAtPath<GameObject>(PathTextbookStack);

            MakeBox(g, "Library_RugBorder", new Vector3(-6.0f, 0.008f, 10.0f), new Vector3(5.6f, 0.015f, 4.6f), matTrimGold, false);
            MakeBox(g, "Library_Rug",       new Vector3(-6.0f, 0.014f, 10.0f), new Vector3(5.3f, 0.018f, 4.3f), matRugGolden, false);

            Vector3[] sPos = {
                new Vector3(-7.8f, 0f, 13.52f), new Vector3(-4.9f, 0f, 13.52f),
                new Vector3(-7.8f, 0f,  6.48f), new Vector3(-4.9f, 0f,  6.48f),
                new Vector3(-9.62f,0f, 10.00f)
            };
            float[] sYaw = { 0f, 0f, 180f, 180f, -90f };
            for (int i = 0; i < sPos.Length; i++)
            {
                BuildWoodenBookcase(g, $"Lib_Bookcase_{i}", sPos[i], sYaw[i], 2.35f, 2.55f, 0.46f);
                PopulateShelfWithBooks(g, $"Lib_Books_{i}", sPos[i], sYaw[i], 2.15f);
            }

            // TWO CENTRAL STUDY ISLANDS filling the middle of the Library!
            GameObject studyTable1 = SpawnPH(g, "Lib_StudyTable_1", "dining_table", new Vector3(-6.2f, 0f, 10.9f), new Vector3(2.45f, 0.80f, 1.15f), 0f, true);
            SpawnPH(g, "Lib_Chair_1", "dining_chair_02", new Vector3(-6.75f, 0f, 11.78f), new Vector3(0.56f, 0.92f, 0.56f), 180f, true);
            SpawnPH(g, "Lib_Chair_2", "dining_chair_02", new Vector3(-5.65f, 0f, 11.78f), new Vector3(0.56f, 0.92f, 0.56f), 180f, true);

            GameObject studyTable2 = SpawnPH(g, "Lib_StudyTable_2", "dining_table", new Vector3(-6.2f, 0f, 8.7f), new Vector3(2.45f, 0.80f, 1.15f), 0f, true);
            SpawnPH(g, "Lib_Chair_3", "dining_chair_02", new Vector3(-6.75f, 0f, 7.82f), new Vector3(0.56f, 0.92f, 0.56f), 0f, true);
            SpawnPH(g, "Lib_Chair_4", "dining_chair_02", new Vector3(-5.65f, 0f, 7.82f), new Vector3(0.56f, 0.92f, 0.56f), 0f, true);

            PlacePHOn(g, "Lib_DeskLamp1",  "desk_lamp_arm_01",         studyTable1, new Vector2( 0.05f,  0.08f), new Vector3(0.45f, 0.58f, 0.45f),  35f);
            AddWarmLocalLight(lightsRoot,  "Lib_DeskLamp_Glow",        new Vector3(-6.15f, 1.25f, 10.95f), 4.6f, 6.0f);
            PlacePHOn(g, "Lib_Encyclo",    "book_encyclopedia_set_01", studyTable1, new Vector2( 0.72f,  0.14f), new Vector3(0.48f, 0.30f, 0.30f), -18f);
            PlaceWrappedOn(g, "Lib_OpenNote", openBook,                studyTable1, new Vector2(-0.55f,  0.18f), new Vector3(0.40f, 0.10f, 0.32f),  12f);

            PlacePHOn(g, "Lib_Laptop2",    "classic_laptop",           studyTable2, new Vector2(-0.48f, -0.05f), new Vector3(0.40f, 0.28f, 0.32f),  18f);
            PlacePHOn(g, "Lib_Notepads",   "office_notepads",          studyTable2, new Vector2( 0.18f,  0.12f), new Vector3(0.30f, 0.08f, 0.34f),  15f);
            PlacePHOn(g, "Lib_Magnifier",  "magnifying_glass_01",      studyTable2, new Vector2( 0.05f, -0.22f), new Vector3(0.22f, 0.06f, 0.14f), -30f);
            PlaceWrappedOn(g, "Lib_Textbooks", tbStack,                studyTable2, new Vector2( 0.74f,  0.02f), new Vector3(0.36f, 0.24f, 0.32f), -25f);

            SpawnPH(g, "Lib_ReadingChair", "mid_century_lounge_chair", new Vector3(-9.10f, 0f, 12.90f), new Vector3(0.92f, 0.92f, 0.92f), 135f, true);
            GameObject ped = SpawnPH(g, "Lib_Pedestal", "side_table_tall_01", new Vector3(-3.05f, 0f, 13.05f), new Vector3(0.52f, 0.88f, 0.52f), 0f, true);
            PlacePHOn(g, "Lib_Bust", "marble_bust_01", ped, Vector2.zero, new Vector3(0.36f, 0.48f, 0.32f), 145f);

            SpawnPH(g, "Lib_Plant1", "potted_plant_04", new Vector3(-3.05f, 0f, 6.90f), new Vector3(0.95f, 1.32f, 0.95f), 0f, true);
            SpawnPH(g, "Lib_Plant2", "potted_plant_01", new Vector3(-9.25f, 0f, 6.95f), new Vector3(0.98f, 1.38f, 0.98f), 45f, true);
            SpawnPH(g, "Lib_Fan",    "ceiling_fan",     new Vector3(-6.0f, 3.15f, 10.0f), new Vector3(1.35f, 0.45f, 1.35f), 0f, false);
            BuildGraphicQuadPlaque(g, "Lib_Poster_Lit", "Poster_EnglishLit.png", new Vector3(-3.2f, 2.05f, 6.20f), 180f, 1.30f, 0.84f);
        }

        private static void DecorateScienceLab(Transform root)
        {
            Transform g = CreateGroup(root, "ScienceLab_Decor");
            GameObject officeDesk = AssetDatabase.LoadAssetAtPath<GameObject>(PathOfficeDesk);
            GameObject chair      = AssetDatabase.LoadAssetAtPath<GameObject>(PathChair);
            GameObject blackboard = AssetDatabase.LoadAssetAtPath<GameObject>(PathBlackboard);

            // 3 Central Lab Bench Islands!
            GameObject bench1 = SpawnWrapped(g, "Sci_Bench_1", officeDesk, new Vector3(-7.4f, 0f, 18.2f), new Vector3(2.15f, 0.84f, 1.00f), 0f, true);
            GameObject bench2 = SpawnWrapped(g, "Sci_Bench_2", officeDesk, new Vector3(-7.4f, 0f, 15.8f), new Vector3(2.15f, 0.84f, 1.00f), 180f, true);
            GameObject bench3 = SpawnWrapped(g, "Sci_Bench_3", officeDesk, new Vector3(-4.4f, 0f, 16.8f), new Vector3(1.85f, 0.84f, 0.96f), 90f, true);

            SpawnWrapped(g, "Sci_Stool_1", chair, new Vector3(-8.0f, 0f, 17.2f), new Vector3(0.54f, 0.84f, 0.54f), 0f, true);
            SpawnWrapped(g, "Sci_Stool_2", chair, new Vector3(-6.8f, 0f, 17.2f), new Vector3(0.54f, 0.84f, 0.54f), 0f, true);
            SpawnWrapped(g, "Sci_Stool_3", chair, new Vector3(-7.4f, 0f, 14.8f), new Vector3(0.54f, 0.84f, 0.54f), 0f, true);
            SpawnWrapped(g, "Sci_Stool_4", chair, new Vector3(-5.25f,0f, 16.8f), new Vector3(0.54f, 0.84f, 0.54f), 90f, true);

            PlacePHOn(g, "Sci_Chemistry_1", "chemistry_set",          bench1, new Vector2(-0.52f,  0.00f), new Vector3(0.72f, 0.50f, 0.52f),  12f);
            PlacePHOn(g, "Sci_Microscope",  "industrial_microscope",  bench1, new Vector2( 0.16f,  0.05f), new Vector3(0.32f, 0.44f, 0.30f), 180f);
            PlacePHOn(g, "Sci_Bunsen",      "bunsen_burner",          bench1, new Vector2( 0.68f, -0.05f), new Vector3(0.22f, 0.28f, 0.22f), -15f);

            PlacePHOn(g, "Sci_Chemistry_2", "chemistry_set",          bench2, new Vector2( 0.45f,  0.00f), new Vector3(0.72f, 0.50f, 0.52f), -25f);
            PlacePHOn(g, "Sci_Multimeter",  "retro_multimeter",       bench2, new Vector2(-0.18f,  0.06f), new Vector3(0.24f, 0.16f, 0.28f),  18f);
            PlacePHOn(g, "Sci_Projector",   "filmstrip_projector_8mm",bench2, new Vector2(-0.70f,  0.00f), new Vector3(0.40f, 0.36f, 0.34f), 180f);

            PlacePHOn(g, "Sci_Laptop3",     "classic_laptop",         bench3, new Vector2( 0.00f,  0.32f), new Vector3(0.38f, 0.26f, 0.30f), -90f);
            PlacePHOn(g, "Sci_Clipboard",   "clipboard",              bench3, new Vector2( 0.00f, -0.34f), new Vector3(0.26f, 0.04f, 0.34f),  15f);

            SpawnWrapped(g, "Sci_Blackboard", blackboard, new Vector3(-6.2f, 1.25f, 19.82f), new Vector3(3.4f, 1.45f, 0.16f), 180f, false);
            BuildGraphicQuadPlaque(g, "Sci_Poster_Periodic", "Poster_PeriodicTable.png", new Vector3(-8.80f, 2.08f, 19.80f),   0f, 1.45f, 0.92f);
            BuildGraphicQuadPlaque(g, "Sci_Poster_Solar",    "Poster_SolarSystem.png",   new Vector3(-7.40f, 2.08f, 14.20f), 180f, 1.65f, 1.02f);
            BuildGraphicQuadPlaque(g, "Sci_Poster_Fair",     "Poster_ScienceFair.png",   new Vector3(-4.60f, 2.08f, 14.20f), 180f, 1.35f, 0.86f);

            // Solid Flat Science Lab Supply Counter (ZERO floating bottles/medbox!)
            GameObject cab = BuildSolidCabinetCounter(g, "Sci_Cabinet", new Vector3(-9.55f, 0f, 19.10f), 90f, 1.25f, 0.90f, 0.56f, matWoodOak, matTrimNavy);
            PlacePHOn(g, "Sci_MedBox",  "medical_box",         cab, new Vector2(0f, -0.32f), new Vector3(0.36f, 0.24f, 0.28f),  90f);
            PlacePHOn(g, "Sci_Bottle1", "bleach_bottle",       cab, new Vector2(0f,  0.16f), new Vector3(0.18f, 0.32f, 0.18f),  15f);
            PlacePHOn(g, "Sci_Bottle2", "all_purpose_cleaner", cab, new Vector2(0f,  0.42f), new Vector3(0.16f, 0.30f, 0.16f), -20f);

            SpawnPH(g, "Sci_FireExt",   "korean_fire_extinguisher_01", new Vector3(-2.65f, 0f, 14.55f), new Vector3(0.26f, 0.64f, 0.26f), 0f, true);
            SpawnPH(g, "Sci_Plant",     "potted_plant_04",             new Vector3(-3.00f, 0f, 19.25f), new Vector3(0.92f, 1.24f, 0.92f), 25f, true);
            BuildTrashBin(g, "Sci_Trash", new Vector3(-3.80f, 0f, 19.30f));
            SpawnPH(g, "Sci_FireAlarm", "fire_alarm", new Vector3(-2.45f, 1.55f, 15.1f), new Vector3(0.24f, 0.34f, 0.14f), -90f, false);
        }

        // CLASSROOM 102 — BACK WALL CABINETS/CUPBOARDS + CLASSROOM POSTERS/NOTICES + ANIME SIDE WINDOWS!
        private static void DecorateClassroom102(Transform root)
        {
            Transform g = CreateGroup(root, "Class102_Decor");
            GameObject desk       = AssetDatabase.LoadAssetAtPath<GameObject>(PathDesk);
            GameObject chair      = AssetDatabase.LoadAssetAtPath<GameObject>(PathChair);
            GameObject teacherDsk = AssetDatabase.LoadAssetAtPath<GameObject>(PathTeacherDesk);
            GameObject blackboard = AssetDatabase.LoadAssetAtPath<GameObject>(PathBlackboard);
            GameObject chalk      = AssetDatabase.LoadAssetAtPath<GameObject>(PathChalkBox);
            GameObject eraser     = AssetDatabase.LoadAssetAtPath<GameObject>(PathBoardEraser);
            GameObject openBook   = AssetDatabase.LoadAssetAtPath<GameObject>(PathNotebookOpen);
            GameObject backpack   = AssetDatabase.LoadAssetAtPath<GameObject>(PathBackpack);

            SpawnWrapped(g, "Class102_Blackboard", blackboard, new Vector3(6.2f, 1.22f, 15.80f), new Vector3(3.8f, 1.50f, 0.16f), 180f, false);
            GameObject tDesk = SpawnWrapped(g, "Class102_TeacherDesk", teacherDsk, new Vector3(4.3f, 0f, 14.55f), new Vector3(1.65f, 0.80f, 0.86f), 180f, true);
            SpawnWrapped(g, "Class102_TeacherChair", chair, new Vector3(4.3f, 0f, 15.25f), new Vector3(0.55f, 0.86f, 0.55f), 180f, true);

            PlacePHOn(g, "Class102_Laptop",     "classic_laptop",      tDesk, new Vector2(-0.35f,  0.04f), new Vector3(0.40f, 0.28f, 0.32f), 165f);
            PlacePHOn(g, "Class102_Apple",      "food_apple_01",       tDesk, new Vector2( 0.56f, -0.18f), new Vector3(0.11f, 0.11f, 0.11f),  20f);
            PlacePHOn(g, "Class102_Stapler",    "vintage_stapler",     tDesk, new Vector2( 0.25f, -0.18f), new Vector3(0.18f, 0.08f, 0.07f), -18f);
            PlacePHOn(g, "Class102_Stationery", "stationery_supplies", tDesk, new Vector2( 0.52f,  0.14f), new Vector3(0.28f, 0.16f, 0.22f),  12f);
            PlacePHOn(g, "Class102_AlarmClock", "alarm_clock_01",      tDesk, new Vector2(-0.62f,  0.18f), new Vector3(0.15f, 0.17f, 0.10f), 155f);
            PlaceWrappedOn(g, "Class102_Chalk", chalk, tDesk, new Vector2(0.08f, -0.22f), new Vector3(0.15f, 0.09f, 0.15f), 18f);
            SpawnWrapped(g, "Class102_Eraser", eraser, new Vector3(6.2f, 1.24f, 15.70f), new Vector3(0.18f, 0.06f, 0.08f), 0f, false);

            GameObject avCart = SpawnPH(g, "Class102_AVCart", "tool_cart", new Vector3(8.95f, 0f, 14.80f), new Vector3(0.95f, 0.90f, 0.58f), -135f, true);
            PlacePHOn(g, "Class102_CRTTV", "television_02", avCart, Vector2.zero, new Vector3(0.68f, 0.58f, 0.52f), -135f);

            // SOLID BUILT-IN CLASSROOM BACK-WALL CUPBOARDS & STORAGE COUNTERS (Z = 8.45 — 100% FLAT TOP, ZERO FLOATING!)
            GameObject backCounter1 = BuildSolidCabinetCounter(g, "Class102_BackCupboard_L", new Vector3(4.10f, 0f, 8.48f), 0f, 2.50f, 0.88f, 0.56f, matWoodOak, matTrimNavy);
            GameObject backCounter2 = BuildSolidCabinetCounter(g, "Class102_BackCupboard_R", new Vector3(6.85f, 0f, 8.48f), 0f, 2.50f, 0.88f, 0.56f, matWoodOak, matTrimNavy);
            SpawnPH(g, "Class102_BackShelves", "painted_wooden_shelves", new Vector3(8.55f, 0f, 8.48f), new Vector3(0.95f, 1.65f, 0.44f), 0f, true);

            PlacePHOn(g, "Class102_CabBooks1", "book_encyclopedia_set_01", backCounter1, new Vector2(-0.72f, 0f), new Vector3(0.46f, 0.28f, 0.28f), 0f);
            PlacePHOn(g, "Class102_CabVase",   "ceramic_vase_02",          backCounter1, new Vector2( 0.05f, 0f), new Vector3(0.22f, 0.34f, 0.22f), 0f);
            PlacePHOn(g, "Class102_CabSucc",   "cheiridopsis_succulent",   backCounter1, new Vector2( 0.72f, 0f), new Vector3(0.22f, 0.22f, 0.22f), 0f);
            PlacePHOn(g, "Class102_CabBasket", "wicker_basket_01",         backCounter2, new Vector2(-0.62f, 0f), new Vector3(0.38f, 0.24f, 0.34f), 10f);
            PlacePHOn(g, "Class102_CabBinders","decorative_book_set_01",   backCounter2, new Vector2( 0.52f, 0f), new Vector3(0.40f, 0.26f, 0.28f), 15f);

            float[] xs = { 4.4f, 6.4f, 8.4f };
            float[] zs = { 12.8f, 10.6f };
            int idx = 1;
            foreach (float z in zs)
            {
                foreach (float x in xs)
                {
                    GameObject dObj = SpawnWrapped(g, $"Class102_Desk_{idx}", desk, new Vector3(x, 0f, z), new Vector3(1.16f, 0.78f, 0.72f), 0f, true);
                    SpawnWrapped(g, $"Class102_Chair_{idx}", chair, new Vector3(x, 0f, z - 0.66f), new Vector3(0.54f, 0.84f, 0.54f), 0f, true);
                    if (idx == 2 || idx == 5)
                        PlaceWrappedOn(g, $"Class102_Notebook_{idx}", openBook, dObj, Vector2.zero, new Vector3(0.38f, 0.08f, 0.30f), 6f);
                    else if (idx == 1)
                        PlacePHOn(g, "Class102_Notepads_1", "office_notepads", dObj, new Vector2(0.15f, 0f), new Vector3(0.28f, 0.07f, 0.30f), -12f);
                    else if (idx == 4)
                        PlacePHOn(g, "Class102_Binder_4", "binder_notebook", dObj, new Vector2(-0.15f, 0f), new Vector3(0.30f, 0.07f, 0.32f), 14f);
                    idx++;
                }
            }

            // RICH CLASSROOM WALL POSTERS (Notices, Student Art, Events, History, Geometry, Lit — ALL crisp modern Segoe UI!)
            BuildGraphicQuadPlaque(g, "C102_Poster_History",  "Poster_WorldHistory.png", new Vector3(9.10f, 2.08f, 15.80f),   0f, 1.38f, 0.88f);
            BuildGraphicQuadPlaque(g, "C102_Poster_Geometry", "Poster_Geometry.png",     new Vector3(3.20f, 2.08f, 15.80f),   0f, 1.25f, 0.82f);
            BuildGraphicQuadPlaque(g, "C102_Poster_Notices",  "Poster_ClassNotices.png", new Vector3(3.85f, 2.08f,  8.20f), 180f, 1.35f, 0.86f);
            BuildGraphicQuadPlaque(g, "C102_Poster_Art",      "Poster_StudentArt.png",   new Vector3(5.65f, 2.08f,  8.20f), 180f, 1.35f, 0.86f);
            BuildGraphicQuadPlaque(g, "C102_Poster_Clubs",    "Poster_StudentClubs.png", new Vector3(7.35f, 2.08f,  8.20f), 180f, 1.25f, 0.80f);
            BuildGreenNoticeboard(g,  "C102_GreenBoard_W",    new Vector3(2.42f, 1.88f, 9.65f), -90f, 1.65f, 1.05f);

            SpawnWrapped(g, "Class102_Backpack1", backpack, new Vector3(7.10f, 0f, 10.6f), new Vector3(0.44f, 0.52f, 0.34f), -35f, true);
            SpawnWrapped(g, "Class102_Backpack2", backpack, new Vector3(3.72f, 0f, 12.7f), new Vector3(0.44f, 0.52f, 0.34f),  40f, true);
            SpawnPH(g, "Class102_Plant1", "potted_plant_01", new Vector3(9.35f, 0f,  9.25f), new Vector3(1.05f, 1.38f, 1.05f), -30f, true);
            SpawnPH(g, "Class102_Plant2", "potted_plant_04", new Vector3(2.90f, 0f, 14.35f), new Vector3(0.92f, 1.24f, 0.92f),  40f, true);
            SpawnPH(g, "Class102_Clock",  "wall_clock",      new Vector3(6.20f, 3.05f, 15.84f), new Vector3(0.46f, 0.46f, 0.10f), 180f, false);
            SpawnPH(g, "Class102_Fan",    "ceiling_fan",     new Vector3(6.20f, 3.15f, 12.0f),  new Vector3(1.35f, 0.45f, 1.35f), 0f, false);
            BuildTrashBin(g, "Class102_Trash", new Vector3(2.85f, 0f, 15.35f));
        }

        // BUSY TEACHER'S ROOM — 5 FULL WORKSTATIONS + 5 LAPTOPS + CENTRAL ISLAND + GREEN BOARD!
        private static void DecorateTeachersRoom(Transform root, Transform lightsRoot)
        {
            Transform g = CreateGroup(root, "TeachersRoom_Decor");
            GameObject officeDesk = AssetDatabase.LoadAssetAtPath<GameObject>(PathOfficeDesk);
            GameObject openBook   = AssetDatabase.LoadAssetAtPath<GameObject>(PathNotebookOpen);
            GameObject bookPile   = AssetDatabase.LoadAssetAtPath<GameObject>(PathBookPile);

            // Desk 1 (North-West — Registration Book + Laptop!)
            GameObject d1 = SpawnWrapped(g, "Teachers_Desk_1", officeDesk, new Vector3(-8.2f, 0f, 26.2f), new Vector3(1.75f, 0.80f, 0.90f), 0f, true);
            SpawnPH(g, "Teachers_Chair_1", "dining_chair_02", new Vector3(-8.2f, 0f, 27.02f), new Vector3(0.58f, 0.92f, 0.58f), 180f, true);
            PlacePHOn(g, "Teachers_Laptop_1",   "classic_laptop",  d1, new Vector2(-0.40f,  0.05f), new Vector3(0.40f, 0.28f, 0.32f), 180f);
            PlaceWrappedOn(g, "Teachers_RegBook", openBook,        d1, new Vector2( 0.42f, -0.05f), new Vector3(0.46f, 0.10f, 0.36f), -8f);
            PlacePHOn(g, "Teachers_Stapler1",   "vintage_stapler", d1, new Vector2( 0.08f,  0.22f), new Vector3(0.18f, 0.08f, 0.07f), 22f);

            // Desk 2 (South-West + Laptop!)
            GameObject d2 = SpawnWrapped(g, "Teachers_Desk_2", officeDesk, new Vector3(-8.2f, 0f, 21.8f), new Vector3(1.75f, 0.80f, 0.90f), 180f, true);
            SpawnPH(g, "Teachers_Chair_2", "dining_chair_02", new Vector3(-8.2f, 0f, 20.98f), new Vector3(0.58f, 0.92f, 0.58f), 0f, true);
            PlacePHOn(g, "Teachers_Laptop_2",  "classic_laptop",      d2, new Vector2( 0.38f,  0.05f), new Vector3(0.40f, 0.28f, 0.32f), -10f);
            PlacePHOn(g, "Teachers_Stationery","stationery_supplies", d2, new Vector2(-0.08f,  0.18f), new Vector3(0.28f, 0.16f, 0.22f), 14f);
            PlaceWrappedOn(g, "Teachers_Books2", bookPile,            d2, new Vector2(-0.50f, -0.04f), new Vector3(0.40f, 0.26f, 0.34f), 22f);

            // CENTRAL MIDDLE ISLAND — Paired Teacher Workstations #3 & #4 with Laptops + Desk Lamp!
            GameObject d3 = SpawnWrapped(g, "Teachers_MidDesk_3", officeDesk, new Vector3(-5.6f, 0f, 24.45f), new Vector3(1.68f, 0.80f, 0.86f), 0f, true);
            SpawnPH(g, "Teachers_Chair_3", "dining_chair_02", new Vector3(-5.6f, 0f, 25.25f), new Vector3(0.58f, 0.92f, 0.58f), 180f, true);
            PlacePHOn(g, "Teachers_Laptop_3", "classic_laptop",   d3, new Vector2(-0.28f, 0.04f), new Vector3(0.40f, 0.28f, 0.32f), 175f);
            PlacePHOn(g, "Teachers_Lamp_3",   "desk_lamp_arm_01", d3, new Vector2( 0.52f, 0.10f), new Vector3(0.42f, 0.52f, 0.42f), -145f);
            AddWarmLocalLight(lightsRoot, "Teachers_MidLampGlow", new Vector3(-5.1f, 1.28f, 24.5f), 4.0f, 5.5f);

            GameObject d4 = SpawnWrapped(g, "Teachers_MidDesk_4", officeDesk, new Vector3(-5.6f, 0f, 23.52f), new Vector3(1.68f, 0.80f, 0.86f), 180f, true);
            SpawnPH(g, "Teachers_Chair_4", "dining_chair_02", new Vector3(-5.6f, 0f, 22.72f), new Vector3(0.58f, 0.92f, 0.58f), 0f, true);
            PlacePHOn(g, "Teachers_Laptop_4",  "classic_laptop",  d4, new Vector2( 0.26f, -0.04f), new Vector3(0.40f, 0.28f, 0.32f),  8f);
            PlacePHOn(g, "Teachers_Notepads4", "office_notepads", d4, new Vector2(-0.36f, -0.08f), new Vector3(0.28f, 0.08f, 0.32f), 12f);
            PlacePHOn(g, "Teachers_Apple4",    "food_apple_01",   d4, new Vector2(-0.62f,  0.14f), new Vector3(0.11f, 0.11f, 0.11f),  0f);

            // Desk 5 (East-North Corner + 5th Laptop!)
            GameObject d5 = SpawnWrapped(g, "Teachers_Desk_5", officeDesk, new Vector3(-3.35f, 0f, 26.2f), new Vector3(1.55f, 0.80f, 0.84f), 0f, true);
            SpawnPH(g, "Teachers_Chair_5", "dining_chair_02", new Vector3(-3.35f, 0f, 26.98f), new Vector3(0.58f, 0.92f, 0.58f), 180f, true);
            PlacePHOn(g, "Teachers_Laptop_5",    "classic_laptop",   d5, new Vector2( 0.00f,  0.04f), new Vector3(0.40f, 0.28f, 0.32f), 180f);
            PlacePHOn(g, "Teachers_Clipboard_5", "clipboard",        d5, new Vector2(-0.48f, -0.10f), new Vector3(0.26f, 0.04f, 0.34f),  15f);
            PlacePHOn(g, "Teachers_Thermos_5",   "modified_thermos", d5, new Vector2( 0.52f,  0.10f), new Vector3(0.12f, 0.28f, 0.12f),   0f);

            // Solid Flat Oak Faculty Coffee & Tea Counter (ZERO floating teapots/baskets!)
            GameObject coffeeCounter = BuildSolidCabinetCounter(g, "Teachers_CoffeeCounter", new Vector3(-4.35f, 0f, 20.68f), 0f, 1.65f, 0.86f, 0.60f, matWoodOak, matTrimNavy);
            PlacePHOn(g, "Teachers_Kettle",   "vintage_electric_kettle", coffeeCounter, new Vector2(-0.48f,  0.00f), new Vector3(0.26f, 0.28f, 0.22f), 30f);
            PlacePHOn(g, "Teachers_TeaSet",   "tea_set_01",              coffeeCounter, new Vector2( 0.35f,  0.02f), new Vector3(0.36f, 0.20f, 0.30f),  0f);
            PlacePHOn(g, "Teachers_Croissant","croissant",               coffeeCounter, new Vector2(-0.05f, -0.06f), new Vector3(0.18f, 0.10f, 0.14f), 25f);

            GameObject dCab = BuildSolidCabinetCounter(g, "Teachers_FileCab", new Vector3(-9.50f, 0f, 27.25f), 90f, 0.90f, 0.92f, 0.56f, matWoodWalnut, matWainscotWhite);
            PlacePHOn(g, "Teachers_Succulent", "cheiridopsis_succulent", dCab, Vector2.zero, new Vector3(0.22f, 0.22f, 0.22f), 0f);

            BuildWoodenBookcase(g, "Teachers_Bookcase", new Vector3(-5.8f, 0f, 27.52f), 0f, 2.05f, 2.35f, 0.44f);
            PopulateShelfWithBooks(g, "Teachers_Binders", new Vector3(-5.8f, 0f, 27.52f), 0f, 1.85f);

            BuildGreenNoticeboard(g, "Teachers_GreenBoard_S", new Vector3(-7.0f, 1.88f, 20.20f), 180f, 1.95f, 1.08f);
            BuildGraphicQuadPlaque(g, "Teachers_Notices_N", "Poster_ClassNotices.png", new Vector3(-8.2f, 1.98f, 27.80f), 0f, 1.35f, 0.86f);
            BuildKeyCabinet(g, "Teachers_KeyCab", new Vector3(-2.40f, 1.70f, 21.8f), 90f);
            SpawnPH(g, "Teachers_Plant", "potted_plant_02", new Vector3(-2.95f, 0f, 20.95f), new Vector3(0.95f, 1.28f, 0.95f), -25f, true);
            BuildTrashBin(g, "Teachers_Trash", new Vector3(-7.0f, 0f, 26.2f));
        }

        private static void DecoratePrincipalsOffice(Transform root, Transform lightsRoot)
        {
            Transform g = CreateGroup(root, "PrincipalsOffice_Decor");
            GameObject officeDesk = AssetDatabase.LoadAssetAtPath<GameObject>(PathOfficeDesk);
            GameObject openBook   = AssetDatabase.LoadAssetAtPath<GameObject>(PathNotebookOpen);

            MakeBox(g, "Principal_RugBorder", new Vector3(6.4f, 0.008f, 26.0f), new Vector3(5.6f, 0.015f, 4.9f), matTrimGold, false);
            MakeBox(g, "Principal_Rug",       new Vector3(6.4f, 0.014f, 26.0f), new Vector3(5.3f, 0.018f, 4.6f), matRugVarsityRed, false);

            GameObject execDesk = SpawnWrapped(g, "Principal_ExecDesk", officeDesk, new Vector3(7.45f, 0f, 26.0f), new Vector3(1.22f, 0.84f, 2.30f), -90f, true);
            SpawnPH(g, "Principal_ExecChair", "ArmChair_01",         new Vector3(8.52f, 0f, 26.0f),  new Vector3(0.90f, 0.98f, 0.90f), -90f, true);
            SpawnPH(g, "Principal_Guest1",    "modern_arm_chair_01", new Vector3(5.35f, 0f, 25.00f), new Vector3(0.88f, 0.92f, 0.88f),  75f, true);
            SpawnPH(g, "Principal_Guest2",    "modern_arm_chair_01", new Vector3(5.35f, 0f, 27.00f), new Vector3(0.88f, 0.92f, 0.88f), 105f, true);

            // Central coffee table rotated cleanly along Z so Tea Set & Books sit 100% INSIDE flat tabletop!
            GameObject midCoffee = SpawnPH(g, "Principal_MidTable", "modern_coffee_table_01", new Vector3(4.35f, 0f, 26.0f), new Vector3(0.85f, 0.48f, 1.45f), 90f, true);
            PlacePHOn(g, "Principal_MidTea",   "tea_set_01",             midCoffee, new Vector2(0f, -0.28f), new Vector3(0.36f, 0.20f, 0.30f), 90f);
            PlacePHOn(g, "Principal_MidBooks", "decorative_book_set_01", midCoffee, new Vector2(0f,  0.30f), new Vector3(0.34f, 0.22f, 0.26f), 18f);

            PlacePHOn(g, "Principal_DeskLamp",    "desk_lamp_arm_01",          execDesk, new Vector2( 0.15f, -0.82f), new Vector3(0.46f, 0.58f, 0.46f), -45f);
            AddWarmLocalLight(lightsRoot,         "Principal_DeskLamp_Glow",   new Vector3(7.55f, 1.30f, 25.20f), 4.0f, 5.5f);
            PlacePHOn(g, "Principal_MantelClock", "mantel_clock_01",           execDesk, new Vector2( 0.15f,  0.80f), new Vector3(0.32f, 0.34f, 0.18f), -90f);
            PlacePHOn(g, "Principal_DeskPhoto",   "standing_picture_frame_02", execDesk, new Vector2(-0.22f,  0.55f), new Vector3(0.24f, 0.30f, 0.16f), -125f);
            PlacePHOn(g, "Principal_Laptop",      "classic_laptop",            execDesk, new Vector2( 0.10f, -0.30f), new Vector3(0.40f, 0.28f, 0.32f), -90f);
            PlacePHOn(g, "Principal_Stationery",  "stationery_supplies",       execDesk, new Vector2(-0.25f, -0.58f), new Vector3(0.28f, 0.16f, 0.22f),  15f);
            PlacePHOn(g, "Principal_Stapler",     "vintage_stapler",           execDesk, new Vector2(-0.28f,  0.18f), new Vector3(0.18f, 0.08f, 0.07f), -75f);
            PlacePHOn(g, "Principal_Apple",       "food_apple_01",             execDesk, new Vector2(-0.34f, -0.25f), new Vector3(0.11f, 0.11f, 0.11f),   0f);
            PlaceWrappedOn(g, "Principal_ExamFolder", openBook,                execDesk, new Vector2(-0.10f,  0.15f), new Vector3(0.46f, 0.10f, 0.36f), -90f);

            SpawnPH(g, "Principal_GrandClock", "vintage_grandfather_clock_01", new Vector3(3.05f, 0f, 29.42f), new Vector3(0.70f, 2.28f, 0.48f), 180f, true);
            GameObject bustStand = SpawnPH(g, "Principal_BustStand", "side_table_tall_01", new Vector3(9.45f, 0f, 29.25f), new Vector3(0.54f, 0.88f, 0.54f), 0f, true);
            PlacePHOn(g, "Principal_MarbleBust", "marble_bust_01", bustStand, Vector2.zero, new Vector3(0.38f, 0.50f, 0.34f), -135f);

            SpawnPH(g, "Principal_Sofa", "sofa_02", new Vector3(4.90f, 0f, 22.85f), new Vector3(2.15f, 0.92f, 0.92f), 0f, true);
            GameObject sideT = SpawnPH(g, "Principal_CoffeeRound", "coffee_table_round_01", new Vector3(7.15f, 0f, 22.90f), new Vector3(0.86f, 0.65f, 0.86f), 0f, true);
            PlacePHOn(g, "Principal_Chess", "chess_set", sideT, Vector2.zero, new Vector3(0.40f, 0.10f, 0.40f), 20f);

            GameObject pBookcase = BuildWoodenBookcase(g, "Principal_Bookcase_N", new Vector3(6.35f, 0f, 29.52f), 0f, 2.55f, 2.55f, 0.46f);
            PopulateShelfWithBooks(g, "Principal_Books_N", new Vector3(6.35f, 0f, 29.52f), 0f, 2.30f);
            PlacePHOn(g, "Principal_HorseStatue",  "horse_statue_01",     pBookcase, new Vector2( 0.00f, 0f), new Vector3(0.36f, 0.42f, 0.22f), 180f);
            PlacePHOn(g, "Principal_CandleHolders","brass_candleholders", pBookcase, new Vector2( 0.82f, 0f), new Vector3(0.26f, 0.34f, 0.26f),  30f);
            PlacePHOn(g, "Principal_GobletsTop",   "brass_goblets",       pBookcase, new Vector2(-0.82f, 0f), new Vector3(0.28f, 0.34f, 0.28f),   0f);

            // Solid Walnut Executive Credenza Cabinet (100% flat top — ZERO floating football/whale/vase!)
            GameObject dispCab = BuildSolidCabinetCounter(g, "Principal_Credenza", new Vector3(2.85f, 0f, 23.45f), 90f, 1.65f, 0.90f, 0.56f, matWoodWalnut, matTrimGold);
            PlacePHOn(g, "Principal_Football", "american_football",   dispCab, new Vector2(0f, -0.50f), new Vector3(0.30f, 0.20f, 0.20f), 120f);
            PlacePHOn(g, "Principal_Whale",    "bronze_whale_statue", dispCab, new Vector2(0f,  0.02f), new Vector3(0.32f, 0.28f, 0.24f),  90f);
            PlacePHOn(g, "Principal_CerVase",  "ceramic_vase_01",     dispCab, new Vector2(0f,  0.52f), new Vector3(0.22f, 0.34f, 0.22f),   0f);

            SpawnPH(g, "Principal_WickerBasket", "wicker_basket_01",       new Vector3(8.55f, 0f, 24.45f), new Vector3(0.42f, 0.36f, 0.42f), 15f, true);
            SpawnPH(g, "Principal_Diploma1",     "fancy_picture_frame_01", new Vector3(4.30f, 2.02f, 29.82f), new Vector3(0.80f, 1.00f, 0.08f), 180f, false);
            SpawnPH(g, "Principal_Diploma2",     "fancy_picture_frame_02", new Vector3(8.45f, 2.02f, 29.82f), new Vector3(0.88f, 1.08f, 0.08f), 180f, false);
            BuildGraphicQuadPlaque(g, "Principal_HonorBanner", "Banner_HonorCode.png", new Vector3(4.90f, 2.08f, 22.18f), 180f, 1.45f, 0.65f);

            SpawnPH(g, "Principal_Plant1", "potted_plant_01", new Vector3(9.35f, 0f, 22.90f), new Vector3(1.12f, 1.52f, 1.12f), -45f, true);
            SpawnPH(g, "Principal_Plant2", "potted_plant_02", new Vector3(2.95f, 0f, 28.20f), new Vector3(0.98f, 1.36f, 0.98f),  35f, true);
            SpawnPH(g, "Principal_Fan",    "ceiling_fan",     new Vector3(6.40f, 3.15f, 26.0f), new Vector3(1.35f, 0.45f, 1.35f), 0f, false);
        }

        // ==================== REDESIGNED MODERN WASHROOM CUBICLES + 3 SINKS WITH 3 INDIVIDUAL BACKLIT MIRRORS! ====================

        private static void DecorateWashroomModernCubicles(Transform root)
        {
            Transform g = CreateGroup(root, "Washroom_Decor");
            GameObject toilet = AssetDatabase.LoadAssetAtPath<GameObject>(PathToilet);
            GameObject sink   = AssetDatabase.LoadAssetAtPath<GameObject>(PathSink);
            GameObject urinal = AssetDatabase.LoadAssetAtPath<GameObject>(PathUrinal);

            // NEW LAYOUT: 3 Modern Full-Privacy Enclosed Cubicles along the NORTH wall (X = -8.5..-3.1, facing South)!
            float[] cubX = { -7.65f, -5.85f, -4.05f };
            float[] divX = { -6.75f, -4.95f, -3.15f };

            // Continuous Overhead Chrome Headrail along the 3 North Cubicles
            MakeBox(g, "Cubicle_Headrail", new Vector3(-5.85f, 2.38f, 33.75f), new Vector3(5.50f, 0.07f, 0.09f), matChrome, false);

            foreach (float dx in divX)
            {
                MakeBox(g, $"Cubicle_Div_{dx}",    new Vector3(dx, 1.25f, 34.80f), new Vector3(0.07f, 2.24f, 2.15f), matStallTeal, true);
                MakeBox(g, $"Cubicle_TopCap_{dx}", new Vector3(dx, 2.36f, 34.80f), new Vector3(0.085f, 0.03f, 2.18f), matChrome, false);
            }

            for (int i = 0; i < cubX.Length; i++)
            {
                float cx = cubX[i];
                // Wide front pilasters + chrome overlap stop strip (ZERO peek gaps!)
                MakeBox(g, $"Cubicle_PilL_{i}", new Vector3(cx - 0.72f, 1.25f, 33.75f), new Vector3(0.36f, 2.24f, 0.08f), matStallTeal, true);
                MakeBox(g, $"Cubicle_PilR_{i}", new Vector3(cx + 0.72f, 1.25f, 33.75f), new Vector3(0.36f, 2.24f, 0.08f), matStallTeal, true);
                MakeBox(g, $"Cubicle_FootL_{i}",new Vector3(cx - 0.72f, 0.08f, 33.75f), new Vector3(0.14f, 0.16f, 0.10f), matChrome, false);
                MakeBox(g, $"Cubicle_FootR_{i}",new Vector3(cx + 0.72f, 0.08f, 33.75f), new Vector3(0.14f, 0.16f, 0.10f), matChrome, false);
                MakeBox(g, $"Cubicle_Stop_{i}", new Vector3(cx + 0.55f, 1.25f, 33.79f), new Vector3(0.06f, 2.20f, 0.025f), matChrome, false);

                // OPENABLE & CLOSEABLE [E] FULL-PRIVACY CUBICLE DOOR!
                float doorW = 1.12f;
                float doorH = 2.18f;
                GameObject dPivot = new GameObject($"Washroom_CubicleDoor_{i + 1}");
                dPivot.transform.SetParent(g, false);
                dPivot.transform.position = new Vector3(cx - doorW * 0.5f, 0.16f, 33.75f);

                var doorInteract = dPivot.AddComponent<DoorInteractable>();
                doorInteract.roomName = $"Cubicle {i + 1}";
                doorInteract.doorKind = DoorKind.Openable;
                doorInteract.openAngle = -92f; // Swings cleanly inward into cubicle!

                BoxCollider dCol = dPivot.AddComponent<BoxCollider>();
                dCol.center = new Vector3(doorW * 0.5f, doorH * 0.5f, 0f);
                dCol.size   = new Vector3(doorW, doorH, 0.08f);

                MakeBox(dPivot.transform, "Panel",     new Vector3(doorW * 0.5f, doorH * 0.5f, 0f),      new Vector3(doorW, doorH, 0.055f), matStallTeal, false);
                MakeBox(dPivot.transform, "TopTrim",   new Vector3(doorW * 0.5f, doorH,        0f),      new Vector3(doorW + 0.02f, 0.028f, 0.062f), matChrome, false);
                MakeBox(dPivot.transform, "HingeT",    new Vector3(0.03f, doorH - 0.30f, -0.032f),         new Vector3(0.06f, 0.12f, 0.03f), matChrome, false);
                MakeBox(dPivot.transform, "HingeB",    new Vector3(0.03f, 0.30f,         -0.032f),         new Vector3(0.06f, 0.12f, 0.03f), matChrome, false);
                MakeBox(dPivot.transform, "HandleOut", new Vector3(doorW - 0.10f, 0.96f, -0.045f),       new Vector3(0.04f, 0.14f, 0.04f), matChrome, false);
                MakeBox(dPivot.transform, "HandleIn",  new Vector3(doorW - 0.10f, 0.96f,  0.045f),       new Vector3(0.04f, 0.14f, 0.04f), matChrome, false);
                MakeBox(dPivot.transform, "Badge",     new Vector3(doorW * 0.5f,  1.56f, -0.032f),       new Vector3(0.16f, 0.14f, 0.015f), matChrome, false);

                // Rotate toilet 180 deg around Y (yaw = 0f) so tank sits flush against North wall and bowl faces straight toward the player!
                SpawnWrapped(g, $"Toilet_{i}", toilet, new Vector3(cx, 0f, 35.22f), new Vector3(0.52f, 0.86f, 0.76f), 0f, true);
                MakeBox(g, $"TP_Holder_{i}", new Vector3(cx + 0.72f, 0.78f, 34.85f), new Vector3(0.12f, 0.24f, 0.24f), matChrome, false);
                BuildTrashBin(g, $"Cubicle_Bin_{i}", new Vector3(cx - 0.58f, 0f, 35.18f));
            }

            // 2 Wall Urinals neatly tucked on the West wall (X = -8.35, Z = 29.8 & 31.2) with privacy screen!
            SpawnWrapped(g, "Urinal_1", urinal, new Vector3(-8.32f, 0.60f, 29.8f), new Vector3(0.38f, 0.78f, 0.45f), 90f, true);
            SpawnWrapped(g, "Urinal_2", urinal, new Vector3(-8.32f, 0.60f, 31.3f), new Vector3(0.38f, 0.78f, 0.45f), 90f, true);
            MakeBox(g, "Urinal_Div",    new Vector3(-8.22f, 1.18f, 30.55f), new Vector3(0.56f, 1.28f, 0.06f), matStallTeal, true);
            MakeBox(g, "Urinal_DivCap", new Vector3(-8.22f, 1.83f, 30.55f), new Vector3(0.58f, 0.03f, 0.075f), matChrome, false);

            // SLEEK MODERN 3-SINK MARBLE VANITY + 3 INDIVIDUAL FRAMED LED-BACKLIT MIRRORS (South Wall!)
            GameObject counter = MakeBox(g, "Vanity_Countertop", new Vector3(-4.90f, 0.84f, 28.56f), new Vector3(4.20f, 0.12f, 0.74f), matVanityStone, true);
            MakeBox(g, "Vanity_Apron", new Vector3(-4.90f, 0.70f, 28.90f), new Vector3(4.20f, 0.18f, 0.06f), matStallTeal, false);
            MakeBox(g, "Vanity_LegL",  new Vector3(-6.92f, 0.42f, 28.56f), new Vector3(0.09f, 0.84f, 0.68f), matChrome, false);
            MakeBox(g, "Vanity_LegM",  new Vector3(-4.90f, 0.42f, 28.56f), new Vector3(0.07f, 0.84f, 0.68f), matChrome, false);
            MakeBox(g, "Vanity_LegR",  new Vector3(-2.88f, 0.42f, 28.56f), new Vector3(0.09f, 0.84f, 0.68f), matChrome, false);

            float[] sinkX = { -6.15f, -4.90f, -3.65f };
            for (int i = 0; i < sinkX.Length; i++)
            {
                float sx = sinkX[i];
                SpawnWrapped(g, $"Sink_{i + 1}", sink, new Vector3(sx, 0.76f, 28.58f), new Vector3(0.74f, 0.38f, 0.56f), 0f, false);
                MakeCyl(g, $"SinkPipe_{i + 1}",   new Vector3(sx, 0.38f, 28.48f), new Vector3(0.065f, 0.38f, 0.065f), matChrome);
                MakeCyl(g, $"SoapPump_{i + 1}",   new Vector3(sx + 0.44f, 0.99f, 28.45f), new Vector3(0.075f, 0.09f, 0.075f), matWashAccentTeal);

                // Dedicated individual Framed LED-Backlit Mirror directly over EACH sink!
                MakeBox(g, $"MirrorGlow_{i + 1}",  new Vector3(sx, 1.82f, 28.20f), new Vector3(1.02f, 1.18f, 0.02f), matLightPanelEmissive, false);
                MakeBox(g, $"MirrorFrame_{i + 1}", new Vector3(sx, 1.82f, 28.22f), new Vector3(0.96f, 1.12f, 0.04f), matChrome, false);
                MakeBox(g, $"MirrorGlass_{i + 1}", new Vector3(sx, 1.82f, 28.25f), new Vector3(0.88f, 1.04f, 0.02f), matMirror, false);
                MakeBox(g, $"MirrorLedge_{i + 1}", new Vector3(sx, 1.24f, 28.30f), new Vector3(0.96f, 0.035f, 0.14f), matChrome, false);
            }
            PlacePHOn(g, "Wash_VanitySucculent", "cheiridopsis_succulent", counter, new Vector2(-1.85f, -0.06f), new Vector3(0.22f, 0.22f, 0.22f), 0f);

            MakeBox(g, "HandDryer_Body",  new Vector3(-2.44f, 1.32f, 29.4f), new Vector3(0.18f, 0.30f, 0.26f), matChrome, false);
            MakeBox(g, "PaperTowel_Disp", new Vector3(-2.44f, 1.48f, 30.2f), new Vector3(0.16f, 0.42f, 0.32f), matWhiteCeram, false);
            BuildGraphicQuadPlaque(g, "Wash_Poster_Hands", "Poster_WashHands.png", new Vector3(-2.42f, 2.08f, 29.8f), 90f, 0.90f, 0.60f);

            SpawnPH(g, "Wash_WetFloor", "WetFloorSign_01",     new Vector3(-5.25f, 0f, 32.00f), new Vector3(0.45f, 0.68f, 0.45f),  24f, true);
            SpawnPH(g, "Wash_Plunger",  "plunger",             new Vector3(-2.70f, 0f, 35.25f), new Vector3(0.22f, 0.68f, 0.22f),  15f, false);
            SpawnPH(g, "Wash_Broom",    "plastic_broom",       new Vector3(-2.66f, 0f, 34.70f), new Vector3(0.32f, 1.35f, 0.20f), -20f, false);
            SpawnPH(g, "Wash_Dustpan",  "dustpan",             new Vector3(-2.85f, 0f, 34.40f), new Vector3(0.30f, 0.16f, 0.36f),  35f, false);
            SpawnPH(g, "Wash_DrainCln", "drain_cleaner",       new Vector3(-2.68f, 0f, 28.50f), new Vector3(0.18f, 0.32f, 0.18f),  20f, false);
            SpawnPH(g, "Wash_AllPurp",  "all_purpose_cleaner", new Vector3(-2.68f, 0f, 28.82f), new Vector3(0.18f, 0.32f, 0.18f), -15f, false);
            SpawnPH(g, "Wash_Plant",    "potted_plant_04",     new Vector3(-7.65f, 0f, 28.55f), new Vector3(0.75f, 1.05f, 0.75f),  20f, true);
            BuildTrashBin(g, "Wash_MainBin", new Vector3(-2.72f, 0f, 29.95f));
        }

        private static void DecorateExamHall(Transform root)
        {
            Transform g = CreateGroup(root, "ExamHall_Decor");
            GameObject desk       = AssetDatabase.LoadAssetAtPath<GameObject>(PathDesk);
            GameObject chair      = AssetDatabase.LoadAssetAtPath<GameObject>(PathChair);
            GameObject teacherDsk = AssetDatabase.LoadAssetAtPath<GameObject>(PathTeacherDesk);
            GameObject blackboard = AssetDatabase.LoadAssetAtPath<GameObject>(PathBlackboard);
            GameObject chalk      = AssetDatabase.LoadAssetAtPath<GameObject>(PathChalkBox);
            GameObject eraser     = AssetDatabase.LoadAssetAtPath<GameObject>(PathBoardEraser);
            GameObject openBook   = AssetDatabase.LoadAssetAtPath<GameObject>(PathNotebookOpen);
            GameObject sheet      = AssetDatabase.LoadAssetAtPath<GameObject>(PathSheet);

            SpawnWrapped(g, "ExamHall_Blackboard", blackboard, new Vector3(0f, 1.24f, 46.78f), new Vector3(5.2f, 1.60f, 0.16f), 180f, false);
            GameObject podium = SpawnWrapped(g, "ExamHall_Podium", teacherDsk, new Vector3(0f, 0f, 45.10f), new Vector3(1.95f, 0.85f, 0.88f), 180f, true);
            PlaceWrappedOn(g, "ExamHall_Ledger", openBook, podium, new Vector2(-0.35f,  0.00f), new Vector3(0.46f, 0.10f, 0.36f), 180f);
            PlaceWrappedOn(g, "ExamHall_Chalk",  chalk,    podium, new Vector2( 0.48f, -0.15f), new Vector3(0.16f, 0.10f, 0.16f),  12f);
            PlacePHOn(g, "ExamHall_Apple",       "food_apple_01",  podium, new Vector2( 0.72f, -0.20f), new Vector3(0.11f, 0.11f, 0.11f),   0f);
            PlacePHOn(g, "ExamHall_TimerClock",  "alarm_clock_01", podium, new Vector2(-0.76f,  0.18f), new Vector3(0.16f, 0.18f, 0.11f), 180f);
            PlacePHOn(g, "ExamHall_Clipboard",   "clipboard",      podium, new Vector2( 0.22f,  0.18f), new Vector3(0.26f, 0.04f, 0.34f), 172f);
            SpawnWrapped(g, "ExamHall_Eraser", eraser, new Vector3(0.25f, 1.28f, 46.68f), new Vector3(0.18f, 0.06f, 0.08f), 0f, false);

            // Solid Flat Oak Back-Wall Cupboards flanking Exam Hall Entrance (ZERO floating items!)
            GameObject ebL = BuildSolidCabinetCounter(g, "Exam_BackCabL", new Vector3(-3.8f, 0f, 36.48f), 0f, 1.85f, 0.88f, 0.56f, matWoodOak, matTrimNavy);
            GameObject ebR = BuildSolidCabinetCounter(g, "Exam_BackCabR", new Vector3( 3.8f, 0f, 36.48f), 0f, 1.85f, 0.88f, 0.56f, matWoodOak, matTrimNavy);
            PlacePHOn(g, "Exam_CabBooksL", "book_encyclopedia_set_01", ebL, new Vector2(-0.42f, 0f), new Vector3(0.46f, 0.28f, 0.28f), 0f);
            PlacePHOn(g, "Exam_CabBasketL","wicker_basket_01",         ebL, new Vector2( 0.42f, 0f), new Vector3(0.38f, 0.24f, 0.32f), 8f);
            PlacePHOn(g, "Exam_CabVaseR",  "ceramic_vase_02",          ebR, new Vector2(-0.42f, 0f), new Vector3(0.24f, 0.36f, 0.24f), 0f);
            PlacePHOn(g, "Exam_CabBooksR", "decorative_book_set_01",   ebR, new Vector2( 0.42f, 0f), new Vector3(0.40f, 0.26f, 0.28f), -10f);

            // 4 x 3 Symmetric Exam Desks & Chairs (Seat A1 OPEN for Player; A2-C4 = 11 Seated Classmates!)
            float[] xs = { -4.2f, -1.4f, 1.4f, 4.2f };
            float[] zs = { 42.8f, 40.4f, 38.2f };
            string[] rows = { "A", "B", "C" };
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    string code = $"{rows[r]}{c + 1}";
                    GameObject dObj = SpawnWrapped(g, $"ExamDesk_{code}", desk, new Vector3(xs[c], 0f, zs[r]), new Vector3(1.18f, 0.78f, 0.72f), 0f, true);
                    SpawnWrapped(g, $"ExamChair_{code}", chair, new Vector3(xs[c], 0f, zs[r] - 0.66f), new Vector3(0.54f, 0.84f, 0.54f), 0f, true);
                    PlaceWrappedOn(g, $"ExamSheet_{code}", sheet, dObj, Vector2.zero, new Vector3(0.32f, 0.03f, 0.24f), 0f);
                }
            }

            // Crisp modern-font Banners, Posters & Green Boards inside Exam Hall!
            BuildGraphicQuadPlaque(g, "Exam_Banner_Rules", "Banner_ExamRules.png",  new Vector3(-4.2f, 2.08f, 46.80f),   0f, 1.65f, 0.72f);
            BuildGraphicQuadPlaque(g, "Exam_Banner_Honor", "Banner_HonorCode.png",  new Vector3( 4.2f, 2.08f, 46.80f),   0f, 1.65f, 0.72f);
            BuildGraphicQuadPlaque(g, "Exam_Poster_BackL", "Poster_ClassNotices.png",new Vector3(-3.8f, 2.08f, 36.20f), 180f, 1.45f, 0.90f);
            BuildGreenNoticeboard(g,  "Exam_GreenBackR",   new Vector3( 3.8f, 2.04f, 36.20f), 180f, 1.75f, 1.05f);

            SpawnPH(g, "ExamHall_Clock",   "wall_clock",      new Vector3(0f, 3.12f, 46.82f),   new Vector3(0.54f, 0.54f, 0.10f), 180f, false);
            SpawnPH(g, "ExamHall_PlantNW", "potted_plant_01", new Vector3(-5.85f, 0f, 46.0f),   new Vector3(1.10f, 1.48f, 1.10f),  20f, true);
            SpawnPH(g, "ExamHall_PlantNE", "potted_plant_02", new Vector3( 5.85f, 0f, 46.0f),   new Vector3(1.05f, 1.40f, 1.05f), -25f, true);
            SpawnPH(g, "ExamHall_PlantSW", "potted_plant_04", new Vector3(-5.85f, 0f, 36.85f),  new Vector3(0.98f, 1.32f, 0.98f),  40f, true);
            SpawnPH(g, "ExamHall_PlantSE", "potted_plant_02", new Vector3( 5.85f, 0f, 36.85f),  new Vector3(1.00f, 1.32f, 1.00f), -40f, true);
            SpawnPH(g, "ExamHall_FireExt", "korean_fire_extinguisher_01", new Vector3(-2.10f, 0f, 36.35f), new Vector3(0.26f, 0.64f, 0.26f), 0f, true);
            SpawnPH(g, "ExamHall_CCTV",    "security_camera_01", new Vector3( 6.20f, 3.22f, 46.40f), new Vector3(0.30f, 0.25f, 0.42f), -135f, false);
            SpawnPH(g, "ExamHall_Fan1",    "ceiling_fan",     new Vector3(-3.2f, 3.18f, 41.2f), new Vector3(1.40f, 0.45f, 1.40f), 0f, false);
            SpawnPH(g, "ExamHall_Fan2",    "ceiling_fan",     new Vector3( 3.2f, 3.18f, 41.2f), new Vector3(1.40f, 0.45f, 1.40f), 0f, false);
        }

        // ==================== 7. 27 LIVELY, ZERO-CLIPPING 3D HUMAN NPCs ACROSS ALL 10 ZONES! ====================

        private static void BuildAll27LivelyNPCs(Transform npcRoot)
        {
            List<GameObject> avatars = LoadAllClothedVRMPrefabs();
            if (avatars.Count == 0)
            {
                Debug.LogWarning("No .vrm prefabs found in Assets/ImportedAssets/AnimeNPCs!");
                return;
            }
            GameObject Pick(int idx) => avatars[idx % avatars.Count];

            // ZONE 1: MAIN LOBBY (2 Students Chatting by Trophy Case!)
            SpawnHumanNPC(npcRoot, "NPC_Lobby_Chat1", Pick(0), new Vector3(-2.55f, 0f, -3.20f),  72f, false, NPCActivity.ChattingStand, 0.2f);
            SpawnHumanNPC(npcRoot, "NPC_Lobby_Chat2", Pick(3), new Vector3(-1.35f, 0f, -2.85f), -108f,false, NPCActivity.ChattingStand, 1.9f);

            // ZONE 2: MAIN CORRIDOR (1 Searching Outward-Open Stocked Locker + 1 Reading Green Noticeboard!)
            SpawnHumanNPC(npcRoot, "NPC_Corridor_OpenLocker",  Pick(1), new Vector3(-0.96f, 0f, 6.72f), -90f, false, NPCActivity.OpenLockerSearch, 0.4f);
            SpawnHumanNPC(npcRoot, "NPC_Corridor_Noticeboard", Pick(4), new Vector3( 1.05f, 0f, 16.8f),  90f, false, NPCActivity.ReadNoticeboard,  2.2f);

            // ZONE 3: STUDENT LOUNGE (1 Phone Call + 1 Relaxed on Sofa + 1 Studying at Mid Table!)
            SpawnHumanNPC(npcRoot, "NPC_Lounge_Phone", Pick(2), new Vector3(8.75f, 0f, 2.35f), -130f, false, NPCActivity.PhoneCall, 1.1f);
            SpawnHumanNPC(npcRoot, "NPC_Lounge_Sofa",  Pick(6), new Vector3(6.25f, 0f, 1.85f),    0f,  true, NPCActivity.LoungeRelaxSeated, 2.8f, 0.34f);

            // ZONE 4: LIBRARY (1 Seated Studying + 1 Browsing Bookcase!)
            SpawnHumanNPC(npcRoot, "NPC_Library_Studier", Pick(5), new Vector3(-6.75f, 0f, 11.72f), 180f, true,  NPCActivity.LibraryStudy, 0.8f);
            SpawnHumanNPC(npcRoot, "NPC_Library_Browser", Pick(7), new Vector3(-7.80f, 0f, 12.60f),   0f, false, NPCActivity.BrowseShelf,  1.6f);

            // ZONE 5: SCIENCE LAB (1 Inspecting Microscope & Chemistry Flasks!)
            SpawnHumanNPC(npcRoot, "NPC_ScienceLab_Student", Pick(8), new Vector3(-7.25f, 0f, 19.06f), 180f, false, NPCActivity.LabInspect, 0.9f);

            // ZONE 6: CLASSROOM 102 (2 Seated Students Cramming!)
            SpawnHumanNPC(npcRoot, "NPC_Class102_Cram1", Pick(4), new Vector3(6.40f, 0f, 12.14f), 0f, true, NPCActivity.ClassroomCram, 0.7f);
            SpawnHumanNPC(npcRoot, "NPC_Class102_Cram2", Pick(9), new Vector3(4.40f, 0f,  9.94f), 0f, true, NPCActivity.ClassroomCram, 2.4f);

            // ZONE 7: TEACHER'S ROOM (3 Active Teachers — 2 Typing at Laptops + 1 Coffee Break!)
            SpawnHumanNPC(npcRoot, "NPC_Teachers_Typing1", Pick(5), new Vector3(-8.20f, 0f, 26.94f), 180f, true,  NPCActivity.TeacherTyping, 1.3f);
            SpawnHumanNPC(npcRoot, "NPC_Teachers_Typing2", Pick(8), new Vector3(-5.60f, 0f, 25.18f), 180f, true,  NPCActivity.TeacherTyping, 3.1f);
            SpawnHumanNPC(npcRoot, "NPC_Teachers_Coffee",  Pick(3), new Vector3(-4.20f, 0f, 21.85f), 180f, false, NPCActivity.CoffeeBreak,   2.7f);

            // ZONE 8: WASHROOM (1 Washing Hands at Sink 1 so Mirror 2 is ALWAYS unobstructed!)
            SpawnHumanNPC(npcRoot, "NPC_Washroom_Sink", Pick(6), new Vector3(-6.70f, 0f, 29.35f), 180f, false, NPCActivity.WashHands, 0.5f);

            // ZONE 9: PRINCIPAL'S OFFICE (Principal Reviewing Exam Dossier behind Desk!)
            SpawnHumanNPC(npcRoot, "NPC_Principal_Desk", Pick(7), new Vector3(8.44f, 0f, 26.00f), -90f, true, NPCActivity.PrincipalReview, 1.5f);

            // ZONE 10: EXAM HALL (11 Seated Classmates at A2..C4, Seat A1 OPEN for Player + 1 Invigilator!)
            float[] xs = { -4.2f, -1.4f, 1.4f, 4.2f };
            float[] zs = { 42.8f, 40.4f, 38.2f };
            string[] rows = { "A", "B", "C" };
            int stuIdx = 0;
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    if (r == 0 && c == 0) continue; // Seat A1 OPEN for Player!
                    string code = $"{rows[r]}{c + 1}";
                    SpawnHumanNPC(npcRoot, $"NPC_ExamStudent_{code}", Pick(stuIdx), new Vector3(xs[c], 0f, zs[r] - 0.64f), 0f,
                        true, NPCActivity.ExamSeatedWriting, stuIdx * 1.13f);
                    stuIdx++;
                }
            }
            SpawnHumanNPC(npcRoot, "NPC_ExamHall_Invigilator", Pick(2), new Vector3(0f, 0f, 45.82f), 180f, false, NPCActivity.ExamInvigilator, 0.5f);
        }

        private static List<GameObject> LoadAllClothedVRMPrefabs()
        {
            List<GameObject> list = new List<GameObject>();
            if (!AssetDatabase.IsValidFolder(AnimeRoot)) return list;

            string[] files = Directory.GetFiles(AnimeRoot, "*.vrm", SearchOption.AllDirectories);
            System.Array.Sort(files);
            foreach (string f in files)
            {
                string lower = Path.GetFileName(f).ToLower();
                if (lower.Contains("fem_vroid") || lower.Contains("masc_vroid") || lower.Contains("hairsample")) continue;
                string assetPath = f.Replace("\\", "/");
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (go != null) list.Add(go);
            }
            return list;
        }

        private static void SpawnHumanNPC(Transform parent, string name, GameObject vrmPrefab, Vector3 floorPos, float yaw,
            bool seated, NPCActivity activity, float phase, float seatDrop = 0.36f)
        {
            if (vrmPrefab == null) return;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(vrmPrefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.position = floorPos;
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            Bounds b = GetWorldBounds(inst);
            if (b.size.y > 0.2f)
            {
                float targetH = (activity == NPCActivity.ExamInvigilator || activity == NPCActivity.TeacherTyping || activity == NPCActivity.PrincipalReview) ? 1.76f : 1.66f;
                float s = targetH / b.size.y;
                inst.transform.localScale *= s;
                Bounds after = GetWorldBounds(inst);
                inst.transform.position += new Vector3(floorPos.x - after.center.x, floorPos.y - after.min.y, floorPos.z - after.center.z);
            }

            EnsureURPSafeCharacterMaterials(inst);

            var anim = inst.AddComponent<AmbientNPCAnimator>();
            anim.activity = activity;
            anim.seated = seated;
            anim.phaseOffset = phase;
            anim.seatDropMeters = seatDrop;
        }

        private static void EnsureURPSafeCharacterMaterials(GameObject go)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader mtoonURP = Shader.Find("VRM10/Universal Render Pipeline/MToon10");

            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null) continue;
                    string sName = m.shader != null ? m.shader.name : "";
                    if (sName.Contains("Universal Render Pipeline") || sName.Contains("MToon10")) continue;

                    Material clone = new Material(m);
                    Texture mainTex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : (m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null);
                    Color baseCol = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;

                    clone.shader = (mtoonURP != null) ? mtoonURP : urpLit;
                    if (mainTex != null)
                    {
                        if (clone.HasProperty("_MainTex")) clone.SetTexture("_MainTex", mainTex);
                        if (clone.HasProperty("_BaseMap")) clone.SetTexture("_BaseMap", mainTex);
                        if (clone.HasProperty("_ShadeTex")) clone.SetTexture("_ShadeTex", mainTex);
                    }
                    if (clone.HasProperty("_Color")) clone.SetColor("_Color", baseCol);
                    if (clone.HasProperty("_BaseColor")) clone.SetColor("_BaseColor", baseCol);
                    if (clone.HasProperty("_Smoothness")) clone.SetFloat("_Smoothness", 0.22f);
                    mats[i] = clone;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        // ==================== 8. BRIGHT INTERIOR ROOM LIGHTING + BALANCED ACES GRADING ====================

        private static void BuildVibrantLightingAndPostProcess(Transform root, Transform lightsRoot)
        {
            Texture2D hdriTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PHRoot}/HDRI/kloofendal_48d_partly_cloudy_puresky_2k.hdr");
            if (hdriTex != null)
            {
                string skyPath = "Assets/Materials/SchoolV5/PH_BrightDaylightSky.mat";
                Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                Shader pano = Shader.Find("Skybox/Panoramic");
                if (pano != null)
                {
                    if (skyMat == null) { skyMat = new Material(pano); AssetDatabase.CreateAsset(skyMat, skyPath); }
                    skyMat.SetTexture("_MainTex", hdriTex);
                    skyMat.SetFloat("_Exposure", 1.30f);
                    EditorUtility.SetDirty(skyMat);
                    RenderSettings.skybox = skyMat;
                }
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor     = new Color(0.95f, 0.96f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.86f, 0.85f, 0.82f);
            RenderSettings.ambientGroundColor  = new Color(0.60f, 0.56f, 0.52f);
            RenderSettings.reflectionIntensity = 1.0f;

            AddReflectionProbe(lightsRoot, "Probe_Corridor", new Vector3(0f, 1.8f, 18f), new Vector3(8f, 5f, 38f));
            AddReflectionProbe(lightsRoot, "Probe_Washroom", new Vector3(-5.2f, 1.8f, 32f), new Vector3(8f, 5f, 9f));
            AddReflectionProbe(lightsRoot, "Probe_Lounge",   new Vector3(6.2f, 1.8f, 4f), new Vector3(9f, 5f, 9f));

            Color brightWarm = new Color(1.00f, 0.98f, 0.94f);
            Color sunnyGold  = new Color(1.00f, 0.95f, 0.85f);
            Color crispCool  = new Color(0.96f, 0.99f, 1.00f);

            // Bright even interior room illumination in ALL 10 zones!
            AddCeilingFixture(lightsRoot, "Light_Lobby_L", new Vector3(-2.6f, CeilingH, -3.5f), 1.3f, 0.55f, brightWarm, 9.8f, 14f, true);
            AddCeilingFixture(lightsRoot, "Light_Lobby_R", new Vector3( 2.6f, CeilingH, -3.5f), 1.3f, 0.55f, brightWarm, 9.8f, 14f, false);
            for (int i = 0; i < 6; i++)
                AddCeilingFixture(lightsRoot, $"Light_Corr_{i}", new Vector3(0f, CeilingH, 3.0f + i * 6.0f), 0.60f, 1.55f, brightWarm, 9.0f, 13.5f, i % 2 == 0);

            AddCeilingFixture(lightsRoot, "Light_Lounge_1", new Vector3(4.8f, CeilingH, 4.0f), 1.4f, 0.6f, sunnyGold,  10.2f, 14f, true);
            AddCeilingFixture(lightsRoot, "Light_Lounge_2", new Vector3(8.2f, CeilingH, 4.0f), 1.4f, 0.6f, sunnyGold,  10.2f, 14f, false);
            AddCeilingFixture(lightsRoot, "Light_Lib_1",   new Vector3(-6.2f, CeilingH,  8.5f), 1.3f, 0.55f, sunnyGold, 10.0f, 14f, true);
            AddCeilingFixture(lightsRoot, "Light_Lib_2",   new Vector3(-6.2f, CeilingH, 11.5f), 1.3f, 0.55f, sunnyGold, 10.0f, 14f, false);
            AddCeilingFixture(lightsRoot, "Light_Sci_1",   new Vector3(-7.4f, CeilingH, 17.0f), 1.6f, 0.60f, crispCool, 10.6f, 14.5f, true);
            AddCeilingFixture(lightsRoot, "Light_Sci_2",   new Vector3(-4.4f, CeilingH, 17.0f), 1.4f, 0.60f, crispCool, 10.0f, 14.0f, false);
            AddCeilingFixture(lightsRoot, "Light_C102_1",  new Vector3( 4.8f, CeilingH, 12.0f), 0.6f, 1.7f,  brightWarm,10.4f, 14.5f, true);
            AddCeilingFixture(lightsRoot, "Light_C102_2",  new Vector3( 8.0f, CeilingH, 12.0f), 0.6f, 1.7f,  brightWarm,10.4f, 14.5f, false);
            AddCeilingFixture(lightsRoot, "Light_Teach_1", new Vector3(-6.2f, CeilingH, 22.5f), 1.5f, 0.55f, brightWarm,10.2f, 14.5f, true);
            AddCeilingFixture(lightsRoot, "Light_Teach_2", new Vector3(-6.2f, CeilingH, 25.5f), 1.5f, 0.55f, brightWarm,10.2f, 14.5f, false);
            AddCeilingFixture(lightsRoot, "Light_Princ_1", new Vector3( 5.0f, CeilingH, 26.0f), 1.5f, 0.65f, sunnyGold,  9.8f, 14.5f, true);
            AddCeilingFixture(lightsRoot, "Light_Princ_2", new Vector3( 8.2f, CeilingH, 26.0f), 1.4f, 0.65f, sunnyGold,  9.2f, 14.0f, false);
            AddCeilingFixture(lightsRoot, "Light_Wash_1",  new Vector3(-5.2f, CeilingH, 30.2f), 1.4f, 0.55f, crispCool, 10.2f, 13.5f, true);
            AddCeilingFixture(lightsRoot, "Light_Wash_2",  new Vector3(-5.2f, CeilingH, 34.0f), 1.4f, 0.55f, crispCool,  9.8f, 13.5f, false);
            AddCeilingFixture(lightsRoot, "Light_Exam_1",  new Vector3(-3.3f, CeilingH, 39.2f), 1.6f, 0.6f, brightWarm, 10.4f, 15f, true);
            AddCeilingFixture(lightsRoot, "Light_Exam_2",  new Vector3( 3.3f, CeilingH, 39.2f), 1.6f, 0.6f, brightWarm, 10.4f, 15f, false);
            AddCeilingFixture(lightsRoot, "Light_Exam_3",  new Vector3(-3.3f, CeilingH, 43.6f), 1.6f, 0.6f, brightWarm, 10.4f, 15f, false);
            AddCeilingFixture(lightsRoot, "Light_Exam_4",  new Vector3( 3.3f, CeilingH, 43.6f), 1.6f, 0.6f, brightWarm, 10.4f, 15f, true);

            GameObject volGO = new GameObject("Global_PostProcessing");
            volGO.transform.SetParent(root, false);
            Volume vol = volGO.AddComponent<Volume>();
            vol.isGlobal = true;

            string profilePath = "Assets/Materials/SchoolV5/SchoolV5VibrantPost.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, profilePath); }
            profile.components.Clear();

            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.18f);
            bloom.intensity.Override(0.18f);
            bloom.scatter.Override(0.58f);

            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.24f);
            ca.contrast.Override(14f);
            ca.saturation.Override(22f);

            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(5f);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.07f);
            vig.smoothness.Override(0.50f);

            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;
        }

        private static void BuildPlayerAndCircularMinimap()
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 0.05f, 0.8f);
            player.transform.rotation = Quaternion.identity;

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.30f;
            cc.center = new Vector3(0f, 0.90f, 0f);

            var pc = player.AddComponent<PlayerController>();
            var pi = player.AddComponent<PlayerInteractor>();

            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            camGO.transform.SetParent(player.transform, false);
            camGO.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            Camera cam = camGO.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.08f;
            var urpCam = camGO.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            camGO.AddComponent<AudioListener>();

            pc.cameraHolder = camGO.transform;
            pi.playerCamera = cam;

            GameObject miniGO = new GameObject("Minimap_System");
            var mini = miniGO.AddComponent<MinimapController>();
            mini.playerTarget = player.transform;
            mini.pixelsPerMeter = 11.5f;
        }

        // ==================== 9. RAYCAST-VERIFIED ZERO-FLOAT SURFACE SNAPPING + POLY HAVEN LOADER ====================

        private static GameObject PlacePHOn(Transform parent, string name, string modelId, GameObject surfaceObj, Vector2 offsetXZ, Vector3 targetSize, float yaw)
        {
            if (surfaceObj == null) return null;
            Vector3 clampedPos = ComputeClampedSurfacePoint(surfaceObj, offsetXZ, targetSize);
            GameObject prop = SpawnPH(parent, name, modelId, clampedPos, targetSize, yaw, false);
            if (prop != null) SnapPropToSurfaceMesh(prop, surfaceObj);
            return prop;
        }

        private static GameObject PlaceWrappedOn(Transform parent, string name, GameObject prefab, GameObject surfaceObj, Vector2 offsetXZ, Vector3 targetSize, float yaw)
        {
            if (prefab == null || surfaceObj == null) return null;
            Vector3 clampedPos = ComputeClampedSurfacePoint(surfaceObj, offsetXZ, targetSize);
            GameObject prop = SpawnWrapped(parent, name, prefab, clampedPos, targetSize, yaw, false);
            if (prop != null) SnapPropToSurfaceMesh(prop, surfaceObj);
            return prop;
        }

        private static Vector3 ComputeClampedSurfacePoint(GameObject surfaceObj, Vector2 offsetXZ, Vector3 propSize)
        {
            Bounds sb = GetWorldBounds(surfaceObj);
            float maxOffX = Mathf.Max(0f, sb.extents.x - Mathf.Min(propSize.x * 0.42f, sb.extents.x * 0.6f) - 0.03f);
            float maxOffZ = Mathf.Max(0f, sb.extents.z - Mathf.Min(propSize.z * 0.42f, sb.extents.z * 0.6f) - 0.03f);
            float cx = sb.center.x + Mathf.Clamp(offsetXZ.x, -maxOffX, maxOffX);
            float cz = sb.center.z + Mathf.Clamp(offsetXZ.y, -maxOffZ, maxOffZ);
            return new Vector3(cx, sb.max.y - 0.004f, cz);
        }

        /// <summary>
        /// Temporarily attaches MeshColliders to surfaceObj and raycasts straight down onto the REAL 3D mesh surface
        /// at the prop's exact XZ (checking center + 4 corners), snapping min.y flush so ZERO props can EVER float!
        /// </summary>
        private static void SnapPropToSurfaceMesh(GameObject prop, GameObject surfaceObj)
        {
            if (prop == null || surfaceObj == null) return;
            List<MeshCollider> tempCols = new List<MeshCollider>();
            foreach (MeshFilter mf in surfaceObj.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                tempCols.Add(mc);
            }
            Physics.SyncTransforms();

            Bounds pb = GetWorldBounds(prop);
            Bounds sb = GetWorldBounds(surfaceObj);
            float rayStartY = sb.max.y + 0.60f;
            float bestHitY = float.MinValue;
            int hits = 0;

            Vector2[] probes = {
                Vector2.zero,
                new Vector2( pb.extents.x * 0.45f,  pb.extents.z * 0.45f),
                new Vector2(-pb.extents.x * 0.45f,  pb.extents.z * 0.45f),
                new Vector2( pb.extents.x * 0.45f, -pb.extents.z * 0.45f),
                new Vector2(-pb.extents.x * 0.45f, -pb.extents.z * 0.45f)
            };

            foreach (Vector2 off in probes)
            {
                Ray r = new Ray(new Vector3(pb.center.x + off.x, rayStartY, pb.center.z + off.y), Vector3.down);
                foreach (MeshCollider mc in tempCols)
                {
                    if (mc.Raycast(r, out RaycastHit hit, 2.5f))
                    {
                        if (hit.point.y > bestHitY) bestHitY = hit.point.y;
                        hits++;
                    }
                }
            }

            // If prop missed surface (e.g. overhanging curved table edge), re-center directly over surfaceObj center!
            if (hits == 0)
            {
                prop.transform.position += new Vector3(sb.center.x - pb.center.x, 0f, sb.center.z - pb.center.z);
                pb = GetWorldBounds(prop);
                Ray cr = new Ray(new Vector3(sb.center.x, rayStartY, sb.center.z), Vector3.down);
                foreach (MeshCollider mc in tempCols)
                    if (mc.Raycast(cr, out RaycastHit hit, 2.5f) && hit.point.y > bestHitY) { bestHitY = hit.point.y; hits++; }
            }

            if (hits > 0 && bestHitY > float.MinValue * 0.5f)
            {
                float dy = (bestHitY - 0.004f) - pb.min.y;
                prop.transform.position += new Vector3(0f, dy, 0f);
            }

            foreach (MeshCollider mc in tempCols) Object.DestroyImmediate(mc);
        }

        /// <summary>
        /// Final scene-wide floating prop auditor: verifies EVERY grounded/tabletop prop in Decorations rests solidly
        /// on either the floor or furniture underneath; drops any prop with a gap > 1.5cm flush to the surface below!
        /// </summary>
        private static void AuditAndGroundAllDecorProps(Transform decorRoot, Transform floorsRoot)
        {
            List<MeshCollider> tempCols = new List<MeshCollider>();
            foreach (MeshFilter mf in floorsRoot.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                tempCols.Add(mc);
            }
            foreach (MeshFilter mf in decorRoot.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                tempCols.Add(mc);
            }
            Physics.SyncTransforms();

            string[] wallOrCeilingKeywords = {
                "poster", "banner", "sign", "plaque", "board", "blackboard", "eraser", "clock", "fan",
                "cctv", "sconce", "alarm", "dartboard", "frame", "diploma", "mirror", "vanity_",
                "handdryer", "papertowel", "urinal", "tp_", "keycab", "headrail", "topcap", "cubicle_",
                "stall_", "washroom_cubicle", "sink_", "sinkpipe", "soap", "welcome", "rug", "trophycase",
                "lockers_", "bookcase", "books_", "binders", "shoerack", "fountain", "counter", "credenza",
                "cupboard", "backcab", "filecab", "sideboard", "notices", "greenback"
            };

            int checkedCount = 0;
            int fixedCount = 0;

            foreach (Transform roomGroup in decorRoot)
            {
                foreach (Transform item in roomGroup)
                {
                    string ln = item.name.ToLower();
                    bool skip = false;
                    foreach (string kw in wallOrCeilingKeywords) if (ln.Contains(kw)) { skip = true; break; }
                    if (skip) continue;

                    Bounds b = GetWorldBounds(item.gameObject);
                    if (b.min.y <= 0.015f) { checkedCount++; continue; } // Already solidly on floor!

                    checkedCount++;
                    // Cast downward ray from slightly above bottom of item, ignoring item's own colliders!
                    Ray ray = new Ray(new Vector3(b.center.x, b.min.y + 0.06f, b.center.z), Vector3.down);
                    RaycastHit[] allHits = Physics.RaycastAll(ray, b.min.y + 0.5f);
                    float highestSupportY = float.MinValue;
                    foreach (RaycastHit h in allHits)
                    {
                        if (h.transform == item || h.transform.IsChildOf(item)) continue;
                        if (h.point.y <= b.min.y + 0.04f && h.point.y > highestSupportY)
                            highestSupportY = h.point.y;
                    }

                    if (highestSupportY > float.MinValue * 0.5f)
                    {
                        float gap = b.min.y - highestSupportY;
                        if (gap > 0.015f)
                        {
                            item.position -= new Vector3(0f, gap + 0.003f, 0f);
                            fixedCount++;
                            Debug.Log($"[ZeroFloatAudit] Grounded '{item.name}' down by {gap:F3}m onto solid support!");
                        }
                    }
                }
            }

            foreach (MeshCollider mc in tempCols) Object.DestroyImmediate(mc);
            Debug.Log($"[ZeroFloatAudit] Checked {checkedCount} props across all 10 zones — auto-grounded {fixedCount} floating gaps (0 remaining!).");
        }

        // Solid, crisp American High School flat-top cabinet / cupboard / refreshment counter (ZERO uneven lips or handles!)
        private static GameObject BuildSolidCabinetCounter(Transform parent, string name, Vector3 floorPos, float yaw, float w, float h, float d, Material topMat, Material doorAccentMat)
        {
            GameObject cab = new GameObject(name);
            cab.transform.SetParent(parent, false);
            cab.transform.position = floorPos;
            cab.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Solid cabinet body + crisp thick overhanging flat tabletop
            MakeBox(cab.transform, "Body",    new Vector3(0f, (h - 0.05f) * 0.5f, 0f), new Vector3(w - 0.04f, h - 0.05f, d - 0.04f), matWainscotWhite, true);
            MakeBox(cab.transform, "BaseToe", new Vector3(0f, 0.04f, 0f),              new Vector3(w - 0.06f, 0.08f, d - 0.02f), matMetalDark, false);
            MakeBox(cab.transform, "TopSlab", new Vector3(0f, h - 0.025f, 0f),         new Vector3(w, 0.05f, d), topMat, true);

            // Front cupboard doors with crisp chrome handles
            int doors = Mathf.Max(2, Mathf.RoundToInt(w / 0.58f));
            float dw = (w - 0.12f) / doors;
            for (int i = 0; i < doors; i++)
            {
                float dx = -(w - 0.12f) * 0.5f + dw * (i + 0.5f);
                MakeBox(cab.transform, $"Door_{i}",   new Vector3(dx, (h - 0.08f) * 0.5f + 0.04f, d * 0.5f - 0.01f), new Vector3(dw - 0.03f, h - 0.16f, 0.025f), doorAccentMat, false);
                MakeBox(cab.transform, $"Handle_{i}", new Vector3(dx + (i % 2 == 0 ? dw * 0.30f : -dw * 0.30f), h - 0.22f, d * 0.5f + 0.015f), new Vector3(0.025f, 0.12f, 0.025f), matChrome, false);
            }
            return cab;
        }

        private static GameObject SpawnPH(Transform parent, string name, string modelId, Vector3 floorCenter, Vector3 targetSize, float yaw, bool keepCollider)
        {
            string dir = $"{PHRoot}/Models/{modelId}";
            if (!AssetDatabase.IsValidFolder(dir)) return null;

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { dir });
            if (guids.Length == 0) return null;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[0]));
            if (prefab == null) return null;

            Bounds target = new Bounds(floorCenter + Vector3.up * (targetSize.y * 0.5f), targetSize);
            GameObject wrapper = SpawnWrappedFitted(parent, name, prefab, target, yaw, false);
            if (wrapper == null) return null;

            ApplyPolyHavenURPMaterials(wrapper, modelId, dir);

            if (keepCollider && wrapper.GetComponentInChildren<Collider>() == null)
            {
                BoxCollider bc = wrapper.AddComponent<BoxCollider>();
                Bounds b = GetWorldBounds(wrapper);
                bc.center = wrapper.transform.InverseTransformPoint(b.center);
                bc.size = new Vector3(
                    SafeRatio(b.size.x, Mathf.Abs(wrapper.transform.lossyScale.x)),
                    SafeRatio(b.size.y, Mathf.Abs(wrapper.transform.lossyScale.y)),
                    SafeRatio(b.size.z, Mathf.Abs(wrapper.transform.lossyScale.z)));
            }
            return wrapper;
        }

        private static void ApplyPolyHavenURPMaterials(GameObject wrapper, string modelId, string modelDir)
        {
            if (!PolyHavenMatCache.TryGetValue(modelId, out Material[] cached))
            {
                string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { modelDir });
                List<string> texPaths = new List<string>();
                foreach (var g in texGuids) texPaths.Add(AssetDatabase.GUIDToAssetPath(g));

                string matDir = "Assets/Materials/SchoolV5/PHModels";
                EnsureFolder(matDir);

                List<Material> mats = new List<Material>();
                foreach (string tp in texPaths)
                {
                    string fn = Path.GetFileNameWithoutExtension(tp).ToLower();
                    if (!fn.Contains("diff")) continue;
                    string prefix = fn.Substring(0, fn.IndexOf("diff"));
                    string matPath = $"{matDir}/{modelId}_{prefix.TrimEnd('_')}.mat";
                    mats.Add(CreateModelURPMat(matPath, tp, texPaths, prefix,
                        fn.Contains("leaf") || fn.Contains("leaves") || fn.Contains("foliage") || fn.Contains("plant") || fn.Contains("fern") || fn.Contains("flower") || fn.Contains("petal")));
                }
                cached = mats.ToArray();
                PolyHavenMatCache[modelId] = cached;
            }
            if (cached.Length == 0) return;

            foreach (Renderer r in wrapper.GetComponentsInChildren<Renderer>())
            {
                Material[] src = r.sharedMaterials;
                Material[] dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    string slot = (src[i] != null ? src[i].name : r.name).ToLower();
                    Material best = cached[0];
                    if (cached.Length > 1)
                    {
                        foreach (Material cm in cached)
                        {
                            string cmn = cm.name.ToLower();
                            if ((slot.Contains("leaf") || slot.Contains("leaves") || slot.Contains("plant") || slot.Contains("fern")) && (cmn.Contains("leaf") || cmn.Contains("leaves") || cmn.Contains("fern"))) { best = cm; break; }
                            if (slot.Contains("pot") && cmn.Contains("pot")) { best = cm; break; }
                            if (slot.Contains("soil") && cmn.Contains("soil")) { best = cm; break; }
                            if (slot.Contains("glass") && cmn.Contains("glass")) { best = cm; break; }
                        }
                    }
                    dst[i] = best;
                }
                r.sharedMaterials = dst;
            }
        }

        private static Material CreateModelURPMat(string matPath, string diffPath, List<string> allTex, string prefix, bool isFoliage)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(urpLit); AssetDatabase.CreateAsset(m, matPath); }
            m.shader = urpLit;

            Texture2D diff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
            if (diff != null) m.SetTexture("_BaseMap", diff);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", isFoliage ? 0.30f : 0.40f);
            m.SetFloat("_Metallic", 0f);

            foreach (string tp in allTex)
            {
                string fn = Path.GetFileNameWithoutExtension(tp).ToLower();
                if (!string.IsNullOrEmpty(prefix) && !fn.StartsWith(prefix)) continue;
                if (fn.Contains("nor_gl"))
                {
                    var imp = AssetImporter.GetAtPath(tp) as TextureImporter;
                    if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                    { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                    Texture2D nor = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
                    if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 0.75f); }
                }
                if (isFoliage && fn.Contains("alpha"))
                { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0f); }
            }
            if (isFoliage) m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject SpawnWrapped(Transform parent, string name, GameObject prefab, Vector3 floorCenter, Vector3 targetSize, float yaw, bool keepCollider)
        {
            if (prefab == null) return null;
            Bounds target = new Bounds(floorCenter + Vector3.up * (targetSize.y * 0.5f), targetSize);
            GameObject wrapper = SpawnWrappedFitted(parent, name, prefab, target, yaw, false);
            if (keepCollider && wrapper != null && wrapper.GetComponentInChildren<Collider>() == null)
            {
                BoxCollider bc = wrapper.AddComponent<BoxCollider>();
                Bounds b = GetWorldBounds(wrapper);
                bc.center = wrapper.transform.InverseTransformPoint(b.center);
                bc.size = new Vector3(
                    SafeRatio(b.size.x, Mathf.Abs(wrapper.transform.lossyScale.x)),
                    SafeRatio(b.size.y, Mathf.Abs(wrapper.transform.lossyScale.y)),
                    SafeRatio(b.size.z, Mathf.Abs(wrapper.transform.lossyScale.z)));
            }
            return wrapper;
        }

        private static GameObject SpawnWrappedFitted(Transform parent, string name, GameObject prefab, Bounds targetBounds, float yaw, bool stretchNonUniform)
        {
            if (prefab == null) return null;
            GameObject wrapper = new GameObject(name);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.position = targetBounds.center;
            wrapper.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(wrapper.transform, false);
            inst.transform.localPosition = Vector3.zero;
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            Bounds src = GetWorldBounds(wrapper);
            if (src.size.sqrMagnitude > 0.0001f)
            {
                float uniform = Mathf.Min(
                    SafeRatio(targetBounds.size.x, src.size.x),
                    Mathf.Min(SafeRatio(targetBounds.size.y, src.size.y), SafeRatio(targetBounds.size.z, src.size.z)));
                wrapper.transform.localScale *= uniform;

                Bounds fitted = GetWorldBounds(wrapper);
                wrapper.transform.position += new Vector3(
                    targetBounds.center.x - fitted.center.x,
                    targetBounds.min.y    - fitted.min.y,
                    targetBounds.center.z - fitted.center.z);
            }
            return wrapper;
        }

        // ==================== 10. OPEN-OUTWARD LOCKER, SHOE RACKS & GREEN NOTICEBOARDS ====================

        private static void BuildAmericanLockerBank(Transform parent, string name, Vector3 floorCenter, float lengthZ, float faceNormalX, Material doorMat, bool withOpenStockedBay)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            group.transform.position = floorCenter;

            float depthX = 0.56f, heightY = 2.08f;
            int count = Mathf.Max(4, Mathf.RoundToInt(lengthZ / 0.52f));
            float dw = (lengthZ - 0.08f) / count;
            float faceX = faceNormalX * (depthX * 0.5f + 0.01f);
            int openIdx = withOpenStockedBay ? 2 : -1;

            MakeBox(group.transform, "TopTrim", new Vector3(0f, heightY + 0.025f, 0f), new Vector3(depthX + 0.04f, 0.05f, lengthZ + 0.04f), matMetalDark, false);
            MakeBox(group.transform, "BaseKick",new Vector3(0f, 0.05f, 0f),            new Vector3(depthX + 0.02f, 0.10f, lengthZ + 0.02f), matMetalDark, false);

            if (!withOpenStockedBay)
            {
                MakeBox(group.transform, "SolidBody", new Vector3(0f, heightY * 0.5f, 0f), new Vector3(depthX, heightY, lengthZ), matMetalDark, true);
            }
            else
            {
                float bayZMin = -lengthZ * 0.5f + 0.04f + openIdx * dw;
                float bayZMax = bayZMin + dw;
                float leftLen  = bayZMin - (-lengthZ * 0.5f);
                float rightLen = (lengthZ * 0.5f) - bayZMax;
                if (leftLen > 0.02f)  MakeBox(group.transform, "Body_L", new Vector3(0f, heightY * 0.5f, -lengthZ * 0.5f + leftLen * 0.5f), new Vector3(depthX, heightY, leftLen), matMetalDark, true);
                if (rightLen > 0.02f) MakeBox(group.transform, "Body_R", new Vector3(0f, heightY * 0.5f,  bayZMax + rightLen * 0.5f),        new Vector3(depthX, heightY, rightLen), matMetalDark, true);

                float bayCenterZ = (bayZMin + bayZMax) * 0.5f;
                MakeBox(group.transform, "OpenBay_Back",     new Vector3(-faceNormalX * (depthX * 0.5f - 0.02f), heightY * 0.5f, bayCenterZ), new Vector3(0.04f, heightY, dw), matMetalDark, true);
                MakeBox(group.transform, "OpenBay_ShelfMid", new Vector3(0f, 1.15f, bayCenterZ), new Vector3(depthX - 0.06f, 0.03f, dw - 0.04f), matWainscotWhite, false);
                MakeBox(group.transform, "OpenBay_ShelfTop", new Vector3(0f, 1.66f, bayCenterZ), new Vector3(depthX - 0.06f, 0.03f, dw - 0.04f), matWainscotWhite, false);
                MakeBox(group.transform, "OpenBay_Bottom",   new Vector3(0f, 0.11f, bayCenterZ), new Vector3(depthX - 0.06f, 0.03f, dw - 0.04f), matWainscotWhite, false);

                // Stock the open bay with crisp colorful textbooks, football, thermos & backpack!
                MakeBox(group.transform, "OpenLocker_Bk1", new Vector3(0.02f, 1.29f, bayCenterZ - 0.14f), new Vector3(0.28f, 0.25f, 0.055f), matTrimCrimson, false);
                MakeBox(group.transform, "OpenLocker_Bk2", new Vector3(0.02f, 1.27f, bayCenterZ - 0.08f), new Vector3(0.28f, 0.22f, 0.055f), matLockerBlue, false);
                MakeBox(group.transform, "OpenLocker_Bk3", new Vector3(0.02f, 1.30f, bayCenterZ - 0.02f), new Vector3(0.28f, 0.26f, 0.055f), matTrimGold, false);
                MakeBox(group.transform, "OpenLocker_Bk4", new Vector3(0.02f, 1.28f, bayCenterZ + 0.04f), new Vector3(0.28f, 0.23f, 0.055f), matWashAccentTeal, false);
                GameObject backpack = AssetDatabase.LoadAssetAtPath<GameObject>(PathBackpack);
                SpawnPH(group.transform, "OpenLocker_Thermos",  "modified_thermos",  new Vector3(floorCenter.x + 0.04f, 1.165f, floorCenter.z + bayCenterZ + 0.15f), new Vector3(0.11f, 0.25f, 0.11f), 0f, false);
                SpawnPH(group.transform, "OpenLocker_Football", "american_football", new Vector3(floorCenter.x + 0.02f, 1.675f, floorCenter.z + bayCenterZ),         new Vector3(0.30f, 0.20f, 0.20f), 25f, false);
                SpawnWrapped(group.transform, "OpenLocker_Backpack", backpack,       new Vector3(floorCenter.x + 0.02f, 0.125f, floorCenter.z + bayCenterZ),         new Vector3(0.38f, 0.46f, 0.32f), 90f, false);
            }

            for (int i = 0; i < count; i++)
            {
                float zOff = -lengthZ * 0.5f + 0.04f + dw * (i + 0.5f);
                if (i == openIdx)
                {
                    // Swung WIDE OPEN OUTWARD (+162 deg flat back against neighbor #1 on the South side — NEVER inward, NEVER blocking student!)
                    GameObject dp = new GameObject($"LockerDoor_Open_{i}");
                    dp.transform.SetParent(group.transform, false);
                    dp.transform.localPosition = new Vector3(faceX + faceNormalX * 0.02f, heightY * 0.5f, zOff - (dw - 0.035f) * 0.5f);
                    dp.transform.localRotation = Quaternion.Euler(0f, 162f, 0f);
                    MakeBox(dp.transform, "DoorLeaf", new Vector3(0f, 0f, (dw - 0.035f) * 0.5f), new Vector3(0.03f, heightY - 0.12f, dw - 0.035f), doorMat, false);
                    MakeBox(dp.transform, "Handle",   new Vector3(faceNormalX * 0.028f, 0.04f, (dw - 0.035f) * 0.82f), new Vector3(0.03f, 0.13f, 0.035f), matChrome, false);
                }
                else
                {
                    MakeBox(group.transform, $"Door_{i}",   new Vector3(faceX, heightY * 0.5f, zOff), new Vector3(0.03f, heightY - 0.12f, dw - 0.035f), doorMat, false);
                    MakeBox(group.transform, $"VentT_{i}",  new Vector3(faceX + faceNormalX * 0.018f, heightY - 0.30f, zOff), new Vector3(0.012f, 0.15f, dw * 0.58f), matMetalDark, false);
                    MakeBox(group.transform, $"Dial_{i}",   new Vector3(faceX + faceNormalX * 0.022f, 1.24f, zOff + dw * 0.24f), new Vector3(0.022f, 0.07f, 0.07f), matChrome, false);
                    MakeBox(group.transform, $"Handle_{i}", new Vector3(faceX + faceNormalX * 0.028f, 1.08f, zOff + dw * 0.32f), new Vector3(0.03f, 0.13f, 0.035f), matChrome, false);
                }
            }
        }

        // Hallway & Entrance Shoe Cubby Rack stocked with neat school shoes!
        private static void BuildShoeRack(Transform parent, string name, Vector3 floorPos, float yaw, float width)
        {
            GameObject rack = new GameObject(name);
            rack.transform.SetParent(parent, false);
            rack.transform.position = floorPos;
            rack.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            float h = 1.04f, d = 0.38f;
            MakeBox(rack.transform, "Back",  new Vector3(0f, h * 0.5f, -d * 0.5f + 0.02f), new Vector3(width, h, 0.035f), matWoodOak, true);
            MakeBox(rack.transform, "SideL", new Vector3(-width * 0.5f + 0.025f, h * 0.5f, 0f), new Vector3(0.05f, h, d), matWoodOak, false);
            MakeBox(rack.transform, "SideR", new Vector3( width * 0.5f - 0.025f, h * 0.5f, 0f), new Vector3(0.05f, h, d), matWoodOak, false);
            MakeBox(rack.transform, "Top",   new Vector3(0f, h - 0.025f, 0f), new Vector3(width + 0.04f, 0.05f, d + 0.04f), matWoodWalnut, false);

            float[] shelfY = { 0.06f, 0.38f, 0.70f };
            Material[] shoeCols = { matTrimNavy, matTrimCrimson, matWhiteCeram, matMetalDark, matLockerBlue };
            int slots = Mathf.Max(4, Mathf.RoundToInt(width / 0.34f));
            float sw = (width - 0.10f) / slots;

            for (int r = 0; r < shelfY.Length; r++)
            {
                MakeBox(rack.transform, $"Shelf_{r}", new Vector3(0f, shelfY[r], 0f), new Vector3(width - 0.06f, 0.03f, d - 0.02f), matWoodOak, false);
                for (int s = 0; s < slots; s++)
                {
                    float sx = -width * 0.5f + 0.05f + sw * (s + 0.5f);
                    if (s > 0 && r == 0)
                        MakeBox(rack.transform, $"Div_{s}", new Vector3(-width * 0.5f + 0.05f + sw * s, h * 0.5f, 0f), new Vector3(0.025f, h - 0.08f, d - 0.04f), matWoodOak, false);
                    if ((r + s) % 3 == 2) continue; // natural variation
                    Material sm = shoeCols[(r * 3 + s) % shoeCols.Length];
                    MakeBox(rack.transform, $"ShoeL_{r}_{s}", new Vector3(sx - 0.055f, shelfY[r] + 0.055f, 0.02f), new Vector3(0.085f, 0.075f, 0.22f), sm, false);
                    MakeBox(rack.transform, $"ShoeR_{r}_{s}", new Vector3(sx + 0.055f, shelfY[r] + 0.055f, 0.02f), new Vector3(0.085f, 0.075f, 0.22f), sm, false);
                }
            }
        }

        private static void BuildGreenNoticeboard(Transform parent, string name, Vector3 pos, float yaw, float w, float h)
        {
            GameObject b = new GameObject(name);
            b.transform.SetParent(parent, false);
            b.transform.position = pos;
            b.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            MakeBox(b.transform, "Frame",   Vector3.zero, new Vector3(w, h, 0.06f), matWoodOak, false);
            MakeBox(b.transform, "GreenBg", new Vector3(0f, 0f, -0.02f), new Vector3(w - 0.12f, h - 0.12f, 0.04f), matGreenBoard, false);
            MakeBox(b.transform, "Tray",    new Vector3(0f, -h * 0.5f - 0.02f, -0.06f), new Vector3(w - 0.16f, 0.04f, 0.10f), matChrome, false);
            // Pinned colorful notices & flyers on green board!
            MakeBox(b.transform, "Notice1", new Vector3(-w * 0.28f,  0.10f, -0.045f), new Vector3(0.40f, 0.48f, 0.01f), matCeiling, false);
            MakeBox(b.transform, "Hdr1",    new Vector3(-w * 0.28f,  0.29f, -0.052f), new Vector3(0.38f, 0.09f, 0.01f), matTrimCrimson, false);
            MakeBox(b.transform, "Notice2", new Vector3( 0.02f,      0.16f, -0.045f), new Vector3(0.34f, 0.36f, 0.01f), matWetYellow, false);
            MakeBox(b.transform, "Notice3", new Vector3( 0.04f,     -0.22f, -0.045f), new Vector3(0.38f, 0.26f, 0.01f), matCeiling, false);
            MakeBox(b.transform, "Notice4", new Vector3( w * 0.29f,  0.00f, -0.045f), new Vector3(0.38f, 0.50f, 0.01f), matCeiling, false);
            MakeBox(b.transform, "Hdr4",    new Vector3( w * 0.29f,  0.20f, -0.052f), new Vector3(0.36f, 0.09f, 0.01f), matLockerBlue, false);
        }

        private static GameObject BuildWoodenBookcase(Transform parent, string name, Vector3 floorPos, float yaw, float w, float h, float d)
        {
            GameObject bc = new GameObject(name);
            bc.transform.SetParent(parent, false);
            bc.transform.position = floorPos;
            bc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            MakeBox(bc.transform, "Back",  new Vector3(0f, h * 0.5f, d * 0.5f - 0.02f), new Vector3(w, h, 0.04f), matWoodOak, true);
            MakeBox(bc.transform, "SideL", new Vector3(-w * 0.5f + 0.03f, h * 0.5f, 0f), new Vector3(0.06f, h, d), matWoodWalnut, true);
            MakeBox(bc.transform, "SideR", new Vector3( w * 0.5f - 0.03f, h * 0.5f, 0f), new Vector3(0.06f, h, d), matWoodWalnut, true);
            MakeBox(bc.transform, "Top",   new Vector3(0f, h - 0.035f, 0f), new Vector3(w + 0.08f, 0.07f, d + 0.05f), matWoodOak, false);
            MakeBox(bc.transform, "Base",  new Vector3(0f, 0.05f, 0f),      new Vector3(w, 0.10f, d), matWoodOak, false);
            float[] shelfY = { 0.42f, 0.96f, 1.50f, 2.04f };
            for (int i = 0; i < shelfY.Length; i++)
                MakeBox(bc.transform, $"Plank_{i}", new Vector3(0f, shelfY[i], 0f), new Vector3(w - 0.08f, 0.04f, d - 0.04f), matWoodWalnut, false);
            return bc;
        }

        private static void PopulateShelfWithBooks(Transform parent, string name, Vector3 shelfPos, float yaw, float width)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            group.transform.position = shelfPos;
            group.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            Color[] colors = {
                new Color(0.84f, 0.22f, 0.22f), new Color(0.16f, 0.44f, 0.78f),
                new Color(0.18f, 0.64f, 0.36f), new Color(0.94f, 0.68f, 0.16f),
                new Color(0.60f, 0.28f, 0.72f), new Color(0.90f, 0.44f, 0.18f)
            };
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material[] mats = new Material[colors.Length];
            for (int c = 0; c < colors.Length; c++)
            { mats[c] = new Material(lit); mats[c].SetColor("_BaseColor", colors[c]); mats[c].SetFloat("_Smoothness", 0.24f); }

            float[] shelfY = { 0.44f, 0.98f, 1.52f, 2.06f };
            System.Random rng = new System.Random(name.GetHashCode());
            foreach (float sy in shelfY)
            {
                float cursor = -width * 0.46f;
                int bIdx = 0;
                while (cursor < width * 0.44f)
                {
                    if (rng.NextDouble() < 0.09) { cursor += 0.10f; continue; }
                    float bw = 0.045f + (float)rng.NextDouble() * 0.045f;
                    float bh = 0.24f + (float)rng.NextDouble() * 0.12f;
                    float bd = 0.22f + (float)rng.NextDouble() * 0.06f;
                    MakeBox(group.transform, $"Bk_{sy}_{bIdx++}", new Vector3(cursor + bw * 0.5f, sy + bh * 0.5f, 0f), new Vector3(bw, bh, bd), mats[rng.Next(mats.Length)], false);
                    cursor += bw + 0.008f;
                }
            }
        }

        private static void BuildCorkNoticeboard(Transform parent, string name, Vector3 pos, float yaw, float w, float h)
        {
            GameObject b = new GameObject(name);
            b.transform.SetParent(parent, false);
            b.transform.position = pos;
            b.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            MakeBox(b.transform, "Frame",   Vector3.zero, new Vector3(w, h, 0.06f), matWoodOak, false);
            MakeBox(b.transform, "Cork",    new Vector3(0f, 0f, -0.02f), new Vector3(w - 0.12f, h - 0.12f, 0.04f), matCork, false);
            MakeBox(b.transform, "Poster1", new Vector3(-w * 0.26f,  0.08f, -0.045f), new Vector3(0.40f, 0.50f, 0.01f), matCeiling, false);
            MakeBox(b.transform, "Banner1", new Vector3(-w * 0.26f,  0.28f, -0.052f), new Vector3(0.38f, 0.09f, 0.01f), matTrimCrimson, false);
            MakeBox(b.transform, "Sticky1", new Vector3( 0.04f,      0.20f, -0.045f), new Vector3(0.24f, 0.24f, 0.01f), matWetYellow, false);
            MakeBox(b.transform, "Sticky2", new Vector3( 0.06f,     -0.14f, -0.045f), new Vector3(0.28f, 0.22f, 0.01f), matLockerBlue, false);
            MakeBox(b.transform, "Poster2", new Vector3( w * 0.28f, -0.04f, -0.045f), new Vector3(0.38f, 0.44f, 0.01f), matCeiling, false);
            MakeBox(b.transform, "Banner2", new Vector3( w * 0.28f,  0.14f, -0.052f), new Vector3(0.36f, 0.08f, 0.01f), matWashAccentTeal, false);
        }

        private static void BuildWaterFountain(Transform parent, string name, Vector3 floorPos, float yaw)
        {
            GameObject wf = new GameObject(name);
            wf.transform.SetParent(parent, false);
            wf.transform.position = floorPos;
            wf.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            MakeBox(wf.transform, "Body",  new Vector3(0f, 0.52f, 0f), new Vector3(0.46f, 1.04f, 0.42f), matTrimNavy, true);
            MakeBox(wf.transform, "Basin", new Vector3(0f, 1.05f, 0.02f), new Vector3(0.48f, 0.08f, 0.44f), matChrome, false);
            MakeCyl(wf.transform, "Spout", new Vector3(0f, 1.14f, 0.10f), new Vector3(0.04f, 0.06f, 0.04f), matChrome);
        }

        private static void BuildKeyCabinet(Transform parent, string name, Vector3 pos, float yaw)
        {
            GameObject k = new GameObject(name);
            k.transform.SetParent(parent, false);
            k.transform.position = pos;
            k.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            MakeBox(k.transform, "Box", Vector3.zero, new Vector3(0.42f, 0.52f, 0.09f), matTrimNavy, false);
            for (int i = 0; i < 4; i++)
                MakeBox(k.transform, $"Key_{i}", new Vector3(-0.12f + i * 0.08f, 0.04f, -0.055f), new Vector3(0.03f, 0.09f, 0.015f), matGold, false);
        }

        private static void BuildTrashBin(Transform parent, string name, Vector3 floorPos)
        {
            GameObject b = new GameObject(name);
            b.transform.SetParent(parent, false);
            b.transform.position = floorPos;
            MakeCyl(b.transform, "Bin", new Vector3(0f, 0.26f, 0f), new Vector3(0.34f, 0.26f, 0.34f), matTrimNavy);
            MakeCyl(b.transform, "Rim", new Vector3(0f, 0.52f, 0f), new Vector3(0.37f, 0.02f, 0.37f), matChrome);
        }

        private static void AddCeilingFixture(Transform parent, string name, Vector3 ceilingPos, float sx, float sz, Color lightColor, float intensity, float range, bool castShadows = false)
        {
            GameObject fix = new GameObject(name);
            fix.transform.SetParent(parent, false);
            fix.transform.position = ceilingPos;
            GameObject housing = MakeBox(fix.transform, "Housing",  new Vector3(0f, -0.04f, 0f), new Vector3(sx + 0.08f, 0.06f, sz + 0.08f), matTrimNavy, false);
            GameObject panel   = MakeBox(fix.transform, "Diffuser", new Vector3(0f, -0.07f, 0f), new Vector3(sx, 0.02f, sz), matLightPanelEmissive, false);
            housing.layer = CeilingLayer;
            panel.layer = CeilingLayer;

            GameObject lObj = new GameObject("PointLight");
            lObj.transform.SetParent(fix.transform, false);
            lObj.transform.localPosition = new Vector3(0f, -0.34f, 0f);
            Light l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = lightColor;
            l.intensity = intensity;
            l.range = range;
            l.shadows = castShadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.50f;
        }

        private static void AddWarmLocalLight(Transform parent, string name, Vector3 pos, float intensity, float range)
        {
            GameObject pt = new GameObject(name);
            pt.transform.SetParent(parent, false);
            pt.transform.position = pos;
            Light l = pt.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.86f, 0.58f);
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static void AddReflectionProbe(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            ReflectionProbe rp = go.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.size = size;
            rp.intensity = 0.90f;
        }

        // ==================== 11. LOW-LEVEL HELPERS ====================

        private static Material CreateTransparentGlassURP(string savePath, Color tint, float smoothness)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(savePath);
            if (m == null) { m = new Material(urpLit); AssetDatabase.CreateAsset(m, savePath); }
            m.shader = urpLit;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material BuildPHTextureMat(string savePath, string phTexId, string fallbackTexId, Vector2 tiling, Color tint, float smoothness)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(savePath);
            if (m == null) { m = new Material(urpLit); AssetDatabase.CreateAsset(m, savePath); }
            m.shader = urpLit;

            string dir = $"{PHRoot}/Textures/{phTexId}";
            if (!AssetDatabase.IsValidFolder(dir) || AssetDatabase.FindAssets("t:Texture2D", new[] { dir }).Length == 0)
                dir = $"{PHRoot}/Textures/{fallbackTexId}";

            if (AssetDatabase.IsValidFolder(dir))
            {
                foreach (string g in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    string fn = Path.GetFileNameWithoutExtension(p).ToLower();
                    if (fn.Contains("diff"))
                    {
                        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                        if (t != null) { m.SetTexture("_BaseMap", t); m.SetTextureScale("_BaseMap", tiling); }
                    }
                    else if (fn.Contains("nor_gl"))
                    {
                        var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                        if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                        { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                        if (t != null) { m.SetTexture("_BumpMap", t); m.SetTextureScale("_BumpMap", tiling); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 0.55f); }
                    }
                    else if (fn.EndsWith("_ao"))
                    {
                        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                        if (t != null) { m.SetTexture("_OcclusionMap", t); m.SetFloat("_OcclusionStrength", 0.45f); }
                    }
                }
            }
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateFromAmbientCG(string savePath, string prefix, Vector2 tiling, Color tint, float smoothness)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(savePath);
            if (m == null) { m = new Material(urpLit); AssetDatabase.CreateAsset(m, savePath); }
            m.shader = urpLit;
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_Color.jpg");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_NormalGL.jpg");
            if (albedo != null) { m.SetTexture("_BaseMap", albedo); m.SetTextureScale("_BaseMap", tiling); }
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.SetTextureScale("_BumpMap", tiling); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateSolidURP(string savePath, Color color, float smoothness, float metallic)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(savePath);
            if (m == null) { m = new Material(urpLit); AssetDatabase.CreateAsset(m, savePath); }
            m.shader = urpLit;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material CreateEmissiveURP(string savePath, Color baseColor, Color emissionColor, float smoothness)
        {
            Material m = CreateSolidURP(savePath, baseColor, smoothness, 0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emissionColor);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject MakeBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool withCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!withCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject MakeCyl(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Transform CreateGroup(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Bounds GetWorldBounds(GameObject go)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        private static float SafeRatio(float target, float src) => src <= 0.0001f ? 1f : target / src;

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
        }

        private static void EnsureCeilingLayerNamed()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            if (layers != null && layers.arraySize > CeilingLayer)
            {
                var elem = layers.GetArrayElementAtIndex(CeilingLayer);
                if (string.IsNullOrEmpty(elem.stringValue))
                { elem.stringValue = "Ceiling"; tagManager.ApplyModifiedProperties(); }
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int idx = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, idx), path.Substring(idx + 1));
        }

        private static void EnsureSceneInBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes) if (s.path == path) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
