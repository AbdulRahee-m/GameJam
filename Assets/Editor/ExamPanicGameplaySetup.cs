using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ExamPanic.Gameplay;
using ExamPanic.UI;

namespace ExamPanic.EditorTools
{
    [InitializeOnLoad]
    public static class ExamPanicGameplaySetup
    {
        static ExamPanicGameplaySetup()
        {
            // Automatically apply World Polish v4 (relocated Barnaby, 41 redesigned boards/plaques/chalkboards,
            // 30 cast voices, 16 NPCVoiceReactors, 40 interactive world props, and solid collisions) once cleanly!
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Animals_FREE/Prefabs/Kitty_001.prefab") == null) return;
                if (GameObject.Find("WorldPolishV6_Applied") != null) return;

                WireGameplayIntoActiveScene();
            };
        }
        [MenuItem("Exam Panic/Wire Complete Gameplay Systems into Scene")]
        public static void WireGameplayIntoActiveScene()
        {
            // 0. Ensure Inspector-editable ExamPanicUITheme asset exists in Assets/Resources/
            EnsureThemeAsset();

            // 1. Create or reuse ExamPanic_GameManager root with all modular systems
            GameObject mgr = GameObject.Find("ExamPanic_GameManager");
            if (mgr == null) mgr = new GameObject("ExamPanic_GameManager");

            EnsureComp<CheatInventory>(mgr);
            AudioManager audioMgr = EnsureComp<AudioManager>(mgr);
            WireAllAudioClips(audioMgr);
            EnsureComp<CutsceneManager>(mgr);
            EnsureComp<DialogueUI>(mgr);
            EnsureComp<ObjectiveHUD>(mgr);
            EnsureComp<SeatingChartUI>(mgr);
            EnsureComp<PrepPuzzleUI>(mgr);
            EnsureComp<StartMenuUI>(mgr);
            EnsureComp<ResultsReportCardUI>(mgr);
            EnsureComp<ExamPaperUI>(mgr);
            EnsureComp<TheoryBookReader>(mgr);
            EnsureComp<StudentRegistry>(mgr);
            EnsureComp<BathroomPhoneUI>(mgr);
            EnsureComp<MirrorFocusUI>(mgr);
            EnsureComp<InteractiveCheatMiniUI>(mgr);
            EnsureComp<SchoolAtmosphereAndVFX>(mgr);
            EnsureComp<FirstPersonCarryRig>(mgr);
            EnsureComp<PrincipalOfficeStealth>(mgr);
            EnsureComp<NeighborPeekOverlayUI>(mgr);
            EnsureComp<ExamPhaseController>(mgr);
            GameFlowManager flow = EnsureComp<GameFlowManager>(mgr);
            // Explicitly stamp solo-plan durations onto serialized scene component!
            flow.prepDurationSeconds = 300f;
            flow.earlyChimeElapsedSeconds = 90f;
            flow.bellRushDurationSeconds = 35f;
            flow.examDurationSeconds = 160f;

            // 2. Wire InvigilatorAI onto NPC_ExamHall_Invigilator
            GameObject invObj = GameObject.Find("NPC_ExamHall_Invigilator");
            if (invObj != null) EnsureComp<InvigilatorAI>(invObj);

            // 3. Wire School Run Featured Favors + Exam-Time Washroom Mirrors & Chairs!
            int wired = 0;
            // Featured School Run Favors (tap [E] -> opens PrepPuzzleUI!)
            wired += WireProp("NPC_Class102_Cram1", PrepInteractionKind.CopyClass102Bottle,    "Help Kai Open Shaken Revision Bottle", 0.0f);
            wired += WireProp("Lib_Encyclo",        PrepInteractionKind.RipLibraryPage,        "Order 3 Books on Library Returns Cart", 0.0f);

            // Exam-Time 30-Second Washroom Pass Interactables!
            wired += WireProp("MirrorFrame_2",      PrepInteractionKind.WashroomMirror2Slip,      "Hold [E] Unfold Hidden Answer Slip Behind Mirror 2", 3.0f);
            wired += WireProp("MirrorFrame_3",      PrepInteractionKind.WashroomMirror3BonusSlip, "Hold [E] Read Kai's Bonus Slip Behind Mirror 3", 5.0f);
            foreach (string code in StudentRegistry.SeatCodes)
                wired += WireProp($"ExamChair_{code}", PrepInteractionKind.ReturnToAssignedChair, $"Sit Back Down at Seat {code}", 0.0f);

            // Theory-of-the-Day loop (interactive micro-puzzles!)
            wired += WireProp("Class102_TeacherDesk", PrepInteractionKind.ReadExamSlip,       "Search Desk for Today's Exam Slip", 0.0f);
            wired += WireProp("Class102_Notepads_1",  PrepInteractionKind.TakeTheoryNote,     "Tear Out Revision Notes from Class 102", 0.0f);
            wired += WireProp("Wash_MainBin",         PrepInteractionKind.StashSpotTextbook,  "Hide the Textbook Behind the Washroom Bin", 0.0f);
            wired += WireProp("Wash_Plant",           PrepInteractionKind.StashSpotNote,      "Tuck the Notes Under the Washroom Plant", 0.0f);

            // Plan v3: Principal's Laptop, Teachers' Lounge Hints, Canteen Ice Cream, Science Lab UV, Washroom Phone Cistern, Rotating Phone Spots, Bell-Rush Planting!
            wired += WireProp("Principal_Laptop",     PrepInteractionKind.OpenSeatingChart,   "Open Principal's Laptop", 0.0f);
            wired += WireProp("Teachers_Desk_1",      PrepInteractionKind.ReadLoungeHints,    "Inspect Coffee-Stained Lounge Hints", 0.0f);
            wired += WireProp("Lounge_MidSnackTable", PrepInteractionKind.GrabCanteenIceCream,"Scoop Brain-Freeze Ice Cream", 0.0f);
            wired += WireProp("Sci_Bench_3",          PrepInteractionKind.CraftScienceUVInk,  "Mix UV Penlight Ink", 0.0f);
            wired += WireProp("Toilet_1",             PrepInteractionKind.StashPhoneCistern,  "Washroom Toilet Cistern (Phone)", 0.0f);
            wired += WireProp("Exam_BackCabL",        PrepInteractionKind.BellRushPlantSpot,  "Plant Carried Items (Bell Rush)", 0.0f);

            // 3 Rotating Lost Phone spots
            wired += WirePhoneSpot("Lounge_Sofa",            PhoneSpawnSpot.LoungeSofaCushion);
            wired += WirePhoneSpot("NPC_Corridor_OpenLocker",PhoneSpawnSpot.CorridorLockerBank);
            wired += WirePhoneSpot("Class102_AVCart",        PhoneSpawnSpot.Class102LostProperty);

            // 5 physical theory textbooks on Library shelf
            wired += SpawnLibraryTheoryBooks();

            // 3 cute animated rigged School Pets (2 Cats: Mochi & Shadow + 1 Dog: Barnaby in Principal's Office!)
            wired += SpawnSchoolCats();

            // Redesign ALL 41 school boards, header/blade signs, real-name faculty plaques, green noticeboards & chalkboards!
            UpgradeCorridorRoomBoards();

            // Wire full-cast reactive NPC voice lines & [E] banter across ALL 16 school NPCs (incl. Washroom Chloe!)
            int npcCount = WireFullCastVoiceReactors();

            // Wire 40+ interactive world props across ALL 10 school zones for rich exploration!
            int propCount = WireInteractiveWorldProps();

            // Ensure EVERY solid furniture prop, desk, table, locker, sofa, bookshelf, counter & NPC has a solid collider!
            FixAllSolidObjectCollisions();

            // Add visible crooked folded paper corner peeking out behind Mirror 2 & Mirror 3!
            AttachCrookedCornerSlip("MirrorFrame_2", "Mirror2_CrookedSlipCorner", new Vector3(0.46f, -0.46f, 0.03f));
            AttachCrookedCornerSlip("MirrorFrame_3", "Mirror3_CrookedSlipCorner", new Vector3(0.46f, -0.46f, 0.03f));

            // Stamp version marker so InitializeOnLoad knows World Polish v6 is baked into the scene cleanly
            if (GameObject.Find("WorldPolishV6_Applied") == null)
            {
                GameObject marker = new GameObject("WorldPolishV6_Applied");
                marker.transform.SetParent(mgr.transform, false);
            }

            // Ensure all new Resources/UI sprites have WebGL-optimal compression & itch.io settings ready!
            WebGLItchOptimizer.OptimizeForItchWebGL();

            // 4. Mark scene dirty and save cleanly
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[ExamPanicGameplaySetup] SUCCESS! Wired ExamPanic_GameManager, InvigilatorAI, {wired} Quest Interactables, {npcCount} Voiced NPCs, {propCount} Interactive World Props, 30 Voice Clips & 41 Westwood Academy Boards into '{scene.name}'!");
        }

        private static void EnsureThemeAsset()
        {
            const string themePath = "Assets/Resources/ExamPanicUITheme.asset";
            ExamPanicUITheme asset = AssetDatabase.LoadAssetAtPath<ExamPanicUITheme>(themePath);
            if (asset == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                    AssetDatabase.CreateFolder("Assets", "Resources");
                asset = ScriptableObject.CreateInstance<ExamPanicUITheme>();
                asset.LoadDefaultFonts();
                AssetDatabase.CreateAsset(asset, themePath);
            }
            else
            {
                asset.LoadDefaultFonts();
                EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssets();
        }

        private static void WireAllAudioClips(AudioManager am)
        {
            if (am == null) return;
            AssetDatabase.Refresh();

            am.bgmCorridor              = LoadAndOptimizeAudio("Assets/Audio/Music/bgm_corridor.mp3", true);
            am.bgmRoomPrep              = LoadAndOptimizeAudio("Assets/Audio/Music/bgm_room_prep.mp3", true);
            am.bgmExamWriting           = LoadAndOptimizeAudio("Assets/Audio/Music/bgm_exam_writing.mp3", true);
            am.bgmExamCheating          = LoadAndOptimizeAudio("Assets/Audio/Music/bgm_exam_cheating.mp3", true);
            am.corridorStudentsAmbience = LoadAndOptimizeAudio("Assets/Audio/Ambience/ambience_corridor_students.mp3", true);

            am.voiceKaiBottleAsk        = LoadAndOptimizeAudio("Assets/Audio/Voices/voice_kai_bottle_ask.mp3", false);
            am.voiceKaiBottleThanks     = LoadAndOptimizeAudio("Assets/Audio/Voices/voice_kai_bottle_thanks.mp3", false);
            am.voiceKaiExamFavor        = LoadAndOptimizeAudio("Assets/Audio/Voices/voice_kai_exam_favor.mp3", false);
            am.voiceLibraryAsk          = LoadAndOptimizeAudio("Assets/Audio/Voices/voice_library_ask.mp3", false);
            am.voiceLibraryThanks       = LoadAndOptimizeAudio("Assets/Audio/Voices/voice_library_thanks.mp3", false);
            am.voiceTeacherStart        = LoadAndOptimizeAudio("Assets/Audio/Voices/voice_teacher_start.mp3", false);
            am.voiceTeacherPass         = LoadAndOptimizeAudio("Assets/Audio/Voices/voice_teacher_pass.mp3", false);
            am.voiceTeacherWarning      = LoadAndOptimizeAudio("Assets/Audio/Voices/voice_teacher_warning.mp3", false);
            am.voiceTeacherOverdue      = LoadAndOptimizeAudio("Assets/Audio/Voices/voice_teacher_overdue.mp3", false);
            am.voiceTeacherCaught       = LoadAndOptimizeAudio("Assets/Audio/Voices/voice_teacher_caught.mp3", false);

            // Wire all 20 new Westwood Academy Full-Cast Neural Voice Clips!
            if (am.castVoices == null) am.castVoices = new System.Collections.Generic.List<AudioManager.NamedVoiceClip>();
            am.castVoices.Clear();
            var castFiles = new (string key, string file)[]
            {
                ("chloe_washroom_1", "voice_chloe_washroom_1.mp3"),
                ("chloe_washroom_2", "voice_chloe_washroom_2.mp3"),
                ("chloe_dryer",      "voice_chloe_dryer.mp3"),
                ("principal_warn",   "voice_principal_warn.mp3"),
                ("principal_talk",   "voice_principal_talk.mp3"),
                ("ms_nair",          "voice_ms_nair.mp3"),
                ("dr_takahashi",     "voice_dr_takahashi.mp3"),
                ("mr_pendelton",     "voice_mr_pendelton.mp3"),
                ("tessa_lobby",      "voice_tessa_lobby.mp3"),
                ("devon_lobby",      "voice_devon_lobby.mp3"),
                ("yuki_locker",      "voice_yuki_locker.mp3"),
                ("marcus_board",     "voice_marcus_board.mp3"),
                ("zoe_phone",        "voice_zoe_phone.mp3"),
                ("noah_sofa",        "voice_noah_sofa.mp3"),
                ("hana_library",     "voice_hana_library.mp3"),
                ("liam_library",     "voice_liam_library.mp3"),
                ("dev_sciencelab",   "voice_dev_sciencelab.mp3"),
                ("eva_class102",     "voice_eva_class102.mp3"),
                ("maya_whisper",     "voice_maya_whisper.mp3"),
                ("sterling_rush",    "voice_sterling_rush.mp3"),
            };

            int castLoaded = 0;
            foreach (var (key, file) in castFiles)
            {
                AudioClip c = LoadAndOptimizeAudio($"Assets/Audio/Voices/{file}", false);
                if (c != null)
                {
                    am.castVoices.Add(new AudioManager.NamedVoiceClip { key = key, clip = c });
                    castLoaded++;
                }
            }

            EditorUtility.SetDirty(am);
            Debug.Log($"[ExamPanicGameplaySetup] Wired 15 core AudioClips + {castLoaded}/{castFiles.Length} Full-Cast Voice Clips with WebGL Vorbis optimization!");
        }

        private static AudioClip LoadAndOptimizeAudio(string assetPath, bool isLoopingMusic)
        {
            AudioImporter imp = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (imp != null)
            {
                AudioImporterSampleSettings settings = imp.defaultSampleSettings;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = isLoopingMusic ? 0.50f : 0.65f;
                settings.loadType = isLoopingMusic ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                imp.defaultSampleSettings = settings;
                imp.forceToMono = !isLoopingMusic;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        }

        /// <summary>
        /// Builds five standing textbooks on the library shelf, one per theory, each with a
        /// coloured cover and a readable spine label. Rebuilt from scratch every run so the set
        /// always matches ExamTheoryBank.
        /// </summary>
        private static int SpawnLibraryTheoryBooks()
        {
            GameObject anchor = GameObject.Find("Lib_Textbooks");
            if (anchor == null)
            {
                Debug.LogWarning("[ExamPanicGameplaySetup] Could not find 'Lib_Textbooks' to anchor the theory books!");
                return 0;
            }

            const string rootName = "Library_TheoryBooks";
            Transform existing = anchor.transform.Find(rootName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            GameObject root = new GameObject(rootName);
            root.transform.SetParent(anchor.transform, false);
            // Undo any non-uniform scale on the shelf prop so the books come out the right size.
            Vector3 s = anchor.transform.lossyScale;
            root.transform.localScale = new Vector3(
                1f / Mathf.Max(0.0001f, Mathf.Abs(s.x)),
                1f / Mathf.Max(0.0001f, Mathf.Abs(s.y)),
                1f / Mathf.Max(0.0001f, Mathf.Abs(s.z)));
            root.transform.localPosition = new Vector3(0f, 0.30f, 0f);

            Color[] covers =
            {
                new Color(0.86f, 0.70f, 0.16f), // banana
                new Color(0.42f, 0.55f, 0.78f), // sock
                new Color(0.52f, 0.56f, 0.58f), // pigeon
                new Color(0.76f, 0.48f, 0.28f), // sandwich
                new Color(0.40f, 0.32f, 0.62f), // nap
            };

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            int made = 0;
            var theories = ExamTheoryBank.All;

            for (int i = 0; i < theories.Count; i++)
            {
                ExamTheory t = theories[i];

                GameObject book = GameObject.CreatePrimitive(PrimitiveType.Cube);
                book.name = $"LibBook_{t.id}";
                book.transform.SetParent(root.transform, false);
                book.transform.localPosition = new Vector3(-0.17f + i * 0.085f, 0f, 0f);
                book.transform.localScale = new Vector3(0.055f, 0.235f, 0.17f);
                book.transform.localRotation = Quaternion.Euler(0f, 0f, i == 2 ? -7f : 0f);

                Material m = new Material(lit);
                m.SetColor("_BaseColor", covers[i % covers.Length]);
                m.SetColor("_Color", covers[i % covers.Length]);
                book.GetComponent<Renderer>().sharedMaterial = m;

                BoxCollider bc = book.GetComponent<BoxCollider>();
                bc.isTrigger = true;
                // Widen the trigger so the player does not have to pixel-hunt a thin spine.
                bc.size = new Vector3(2.4f, 1.1f, 1.6f);

                PrepInteractable pi = book.AddComponent<PrepInteractable>();
                pi.kind = PrepInteractionKind.TakeTheoryTextbook;
                pi.theoryId = t.id;
                pi.promptLabel = $"Take \"{t.bookTitle}\"";
                pi.holdDuration = 0f;

                // Spine label, rotated to read down the spine like a real shelved book.
                GameObject label = new GameObject("SpineLabel");
                label.transform.SetParent(book.transform, false);
                label.transform.localPosition = new Vector3(0f, 0f, -0.52f);
                label.transform.localRotation = Quaternion.Euler(0f, 180f, 90f);
                label.transform.localScale = new Vector3(0.9f / 0.055f * 0.012f, 0.9f / 0.235f * 0.012f, 1f);
                TextMesh tm = label.AddComponent<TextMesh>();
                tm.text = t.displayName.Replace(" ", "\n");
                tm.fontSize = 48;
                tm.characterSize = 0.06f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.98f, 0.96f, 0.88f);

                made++;
            }

            Debug.Log($"[ExamPanicGameplaySetup] Built {made} library theory books under 'Lib_Textbooks'.");
            return made;
        }

        private static void AttachCrookedCornerSlip(string mirrorName, string slipName, Vector3 localOffset)
        {
            GameObject mirror = GameObject.Find(mirrorName);
            if (mirror == null) return;
            Transform existing = mirror.transform.Find(slipName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            GameObject slip = GameObject.CreatePrimitive(PrimitiveType.Quad);
            slip.name = slipName;
            slip.transform.SetParent(mirror.transform, false);
            // Undo mirror's non-uniform localScale so slip is a crisp 10cm x 12cm crooked folded corner!
            Vector3 ms = mirror.transform.localScale;
            slip.transform.localPosition = new Vector3(
                localOffset.x / Mathf.Max(0.01f, ms.x),
                localOffset.y / Mathf.Max(0.01f, ms.y),
                localOffset.z / Mathf.Max(0.01f, ms.z)
            );
            slip.transform.localScale = new Vector3(
                0.11f / Mathf.Max(0.01f, ms.x),
                0.13f / Mathf.Max(0.01f, ms.y),
                1f
            );
            slip.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
            Object.DestroyImmediate(slip.GetComponent<Collider>());

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(lit);
            m.SetColor("_BaseColor", new Color(0.99f, 0.94f, 0.72f));
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.95f, 0.85f, 0.45f) * 0.45f);
            slip.GetComponent<Renderer>().sharedMaterial = m;
        }

        private static T EnsureComp<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            if (c == null) c = go.AddComponent<T>();
            return c;
        }

        private static int WirePhoneSpot(string objectName, PhoneSpawnSpot spot)
        {
            GameObject go = GameObject.Find(objectName);
            if (go == null)
            {
                Debug.LogWarning($"[ExamPanicGameplaySetup] Could not find phone spot '{objectName}'!");
                return 0;
            }
            PrepInteractable pi = EnsureComp<PrepInteractable>(go);
            pi.kind = PrepInteractionKind.FindLostPhone;
            pi.phoneSpotTag = spot;
            pi.promptLabel = "Search for Lost Smartphone";
            pi.holdDuration = 0f;
            if (go.GetComponentInChildren<Collider>() == null)
            {
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(1.1f, 1.3f, 1.1f);
                bc.center = new Vector3(0f, 0.55f, 0f);
            }
            return 1;
        }

        /// <summary>
        /// Spawns 3 animated pets from "Animals FREE - Animated Low Poly 3D Models" (ithappy):
        /// - 2 Cats (Mochi in Student Lounge, Shadow in Library) using Kitty_001.prefab + Kitty.controller
        /// - 1 Dog (Barnaby in Main Lobby) using Dog_001.prefab + Dog.controller
        /// Feeding each pet reduces Exam Stress / Suspicion (-18% per pet, up to -54%)!
        /// </summary>
        private static int SpawnSchoolCats()
        {
            const string rootName = "SchoolCats_EasterEgg";
            GameObject old = GameObject.Find(rootName);
            if (old != null) Object.DestroyImmediate(old);

            GameObject root = new GameObject(rootName);
            AssetDatabase.Refresh();

            GameObject kittyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Animals_FREE/Prefabs/Kitty_001.prefab");
            GameObject dogPrefab   = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Animals_FREE/Prefabs/Dog_001.prefab");
            RuntimeAnimatorController kittyCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/Kitty.controller");
            RuntimeAnimatorController dogCtrl   = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/ithappy/Animals_FREE/Animations/Animation_Controllers/Dog.controller");

            var specs = new[]
            {
                ("Mochi",   false, kittyPrefab, kittyCtrl, new Vector3( 5.10f, 0f,  4.95f), -135f, 0.42f, 0.72f), // Cat 1: Student Lounge carpet
                ("Shadow",  false, kittyPrefab, kittyCtrl, new Vector3(-7.45f, 0f,  7.60f),   35f, 0.42f, 0.65f), // Cat 2: Library cozy corner
                ("Barnaby", true,  dogPrefab,   dogCtrl,   new Vector3( 6.25f, 0f, 24.15f), -140f, 0.60f, 0.42f)  // Dog 1: Clear center of Principal Hale's rug!
            };

            int made = 0;
            foreach (var (name, isDog, prefab, ctrl, pos, yaw, targetHeight, wanderRad) in specs)
            {
                GameObject petObj = new GameObject($"SchoolPet_{name}");
                petObj.transform.SetParent(root.transform, false);
                petObj.transform.position = pos;
                petObj.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                if (prefab != null)
                {
                    GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    inst.name = $"{name}_AnimatedModel";
                    inst.transform.SetParent(petObj.transform, false);
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.identity;

                    // Assign the native ithappy AnimatorController (Idle / Walk / Run BlendTree!)
                    Animator anim = inst.GetComponentInChildren<Animator>();
                    if (anim == null) anim = inst.AddComponent<Animator>();
                    if (ctrl != null) anim.runtimeAnimatorController = ctrl;
                    anim.applyRootMotion = false;
                    anim.enabled = true;

                    // Normalize realistic animal scale & snap paws 100% flush onto floor Y = 0!
                    Renderer[] rends = inst.GetComponentsInChildren<Renderer>();
                    if (rends.Length > 0)
                    {
                        Bounds b = rends[0].bounds;
                        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                        if (b.size.y > 0.001f)
                        {
                            float scale = targetHeight / b.size.y;
                            inst.transform.localScale *= scale;
                            Bounds after = rends[0].bounds;
                            for (int i = 1; i < rends.Length; i++) after.Encapsulate(rends[i].bounds);
                            inst.transform.position += new Vector3(
                                pos.x - after.center.x,
                                pos.y - after.min.y,
                                pos.z - after.center.z
                            );
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"[ExamPanicGameplaySetup] Missing ithappy animal prefab for '{name}'!");
                }

                SchoolCatEasterEgg comp = petObj.AddComponent<SchoolCatEasterEgg>();
                comp.catName = name;
                comp.isDog = isDog;
                comp.wanderRadius = wanderRad;

                PrepInteractable pi = petObj.AddComponent<PrepInteractable>();
                pi.kind = PrepInteractionKind.PetSchoolCat;
                pi.catName = name;
                pi.promptLabel = $"Pet & Feed '{name}' (Reduces Stress!)";
                pi.holdDuration = 0f;
                pi.beaconOffset = new Vector3(0f, targetHeight + 0.18f, 0f);

                made++;
            }

            Debug.Log($"[ExamPanicGameplaySetup] Spawned {made} animated ithappy School Pets: 2 Cats (Mochi, Shadow) + 1 Dog (Barnaby)!");
            return made;
        }

        /// <summary>
        /// World Polish v4: Refreshes ALL 41 crisp high-DPI Westwood Academy graphics (HeaderSigns, BladeSigns,
        /// real-name TeacherPlaques, Banners, Posters), upgrades all 7 Green Noticeboards with crisp readable
        /// memo sheets, and mounts chalk writing onto Science Lab, Class 102, and Exam Hall Blackboards!
        /// </summary>
        private static void UpgradeCorridorRoomBoards()
        {
            const string graphicsDir = "Assets/Materials/SchoolV5/Graphics";
            AssetDatabase.Refresh();
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // 1. Ensure EVERY PNG in Assets/Materials/SchoolV5/Graphics/ imports crisp at 1024px with Aniso=8 & Clamp!
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { graphicsDir });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null)
                {
                    bool changed = ti.maxTextureSize < 1024 || ti.wrapMode != TextureWrapMode.Clamp || ti.anisoLevel < 8;
                    if (changed)
                    {
                        ti.maxTextureSize = 1024;
                        ti.wrapMode = TextureWrapMode.Clamp;
                        ti.filterMode = FilterMode.Trilinear;
                        ti.anisoLevel = 8;
                        ti.mipmapEnabled = true;
                        ti.SaveAndReimport();
                    }
                }

                // Refresh or create matching .mat so every plaque/blade/header/poster automatically displays the new texture!
                string baseName = System.IO.Path.GetFileNameWithoutExtension(path);
                string matPath = $"{graphicsDir}/{baseName}.mat";
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                mat.shader = urpLit;
                if (tex != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                }
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.24f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.06f);
                EditorUtility.SetDirty(mat);
            }

            // 2. Clean up any legacy 3D TextMesh ("AcademyBoardTitle") overlays from previous passes and restore crisp GraphicFace mats!
            int cleanedSigns = 0;
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                Transform oldTxt = go.transform.Find("AcademyBoardTitle");
                if (oldTxt != null) Object.DestroyImmediate(oldTxt.gameObject);

                if (go.name == "Sign_StudentLounge" || go.name == "Sign_ExamHall")
                {
                    string matName = go.name == "Sign_StudentLounge" ? "Sign_STUDENT_LOUNGE" : "Sign_EXAM_HALL";
                    Material restored = AssetDatabase.LoadAssetAtPath<Material>($"{graphicsDir}/{matName}.mat");
                    Transform face = go.transform.Find("GraphicFace");
                    if (face != null && restored != null)
                    {
                        Renderer fr = face.GetComponent<Renderer>();
                        if (fr != null) fr.sharedMaterial = restored;
                        cleanedSigns++;
                    }
                    else if (restored != null)
                    {
                        Renderer r = go.GetComponent<Renderer>();
                        if (r != null) { r.sharedMaterial = restored; cleanedSigns++; }
                    }
                }
            }

            // 3. Upgrade all Green Noticeboards (replace blocky placeholder rectangles with crisp Academy Noticeboard graphic!)
            Material noticeMat = AssetDatabase.LoadAssetAtPath<Material>($"{graphicsDir}/NoticeBoard_AcademyMemos.mat");
            string[] greenBoards =
            {
                "Lobby_GreenNoticeBoard", "Corridor_GreenBoard_1", "Lounge_GreenBoard",
                "C102_GreenBoard_W", "Teachers_GreenBoard_S", "Exam_GreenBackR"
            };
            int boardsUpgraded = 0;
            if (noticeMat != null)
            {
                foreach (string bn in greenBoards)
                {
                    GameObject b = GameObject.Find(bn);
                    if (b == null) continue;

                    // Remove legacy blank white/yellow/red cube placeholders
                    string[] oldBits = { "Notice1", "Hdr1", "Notice2", "Notice3", "Notice4", "Hdr4", "AcademyNoticeFace" };
                    foreach (string bit in oldBits)
                    {
                        Transform child = b.transform.Find(bit);
                        if (child != null) Object.DestroyImmediate(child.gameObject);
                    }

                    Transform greenBg = b.transform.Find("GreenBg");
                    Vector2 sz = greenBg != null ? new Vector2(greenBg.localScale.x, greenBg.localScale.y) : new Vector2(1.55f, 0.96f);

                    GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    quad.name = "AcademyNoticeFace";
                    Object.DestroyImmediate(quad.GetComponent<Collider>());
                    quad.transform.SetParent(b.transform, false);
                    quad.transform.localPosition = new Vector3(0f, 0f, -0.044f);
                    quad.transform.localRotation = Quaternion.identity;
                    quad.transform.localScale = new Vector3(sz.x, sz.y, 1f);
                    quad.GetComponent<Renderer>().sharedMaterial = noticeMat;
                    boardsUpgraded++;
                }
            }

            // 4. Mount crisp handwritten Chalkboard writing overlays onto Science Lab, Class 102, and Exam Hall Blackboards!
            int chalks = 0;
            chalks += MountChalkboardDecal("Class102_Blackboard", $"{graphicsDir}/Chalk_Class102.mat");
            chalks += MountChalkboardDecal("Sci_Blackboard",      $"{graphicsDir}/Chalk_ScienceLab.mat");
            chalks += MountChalkboardDecal("ExamHall_Blackboard", $"{graphicsDir}/Chalk_ExamHall.mat");

            AssetDatabase.SaveAssets();
            Debug.Log($"[ExamPanicGameplaySetup] Refreshed {guids.Length} Westwood Academy graphics, cleaned {cleanedSigns} signs, upgraded {boardsUpgraded} green noticeboards & {chalks} classroom chalkboards!");
        }

        private static int MountChalkboardDecal(string boardName, string matPath)
        {
            GameObject bb = GameObject.Find(boardName);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (bb == null || mat == null) return 0;

            string decalName = $"{boardName}_ChalkWriting";
            GameObject old = GameObject.Find(decalName);
            if (old != null) Object.DestroyImmediate(old);

            Renderer[] rends = bb.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return 0;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

            // All 3 school blackboards sit on the NORTH wall of their rooms, so their front writing face looks -Z (Quaternion.identity for Quad)!
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = decalName;
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(bb.transform.parent, true);
            q.transform.position = new Vector3(b.center.x, b.center.y + 0.03f, b.min.z - 0.014f);
            q.transform.rotation = Quaternion.identity;
            q.transform.localScale = new Vector3(b.size.x * 0.90f, b.size.y * 0.80f, 1f);
            q.GetComponent<Renderer>().sharedMaterial = mat;
            return 1;
        }

        /// <summary>
        /// Wires expressive spoken neural voices, real character names, [E] chat banter, and stare/proximity
        /// triggers onto EVERY non-exam NPC in Westwood Academy (including Chloe in the Washroom!).
        /// </summary>
        private static int WireFullCastVoiceReactors()
        {
            int count = 0;

            // WASHROOM — Chloe (Pick(6) Sendagaya_Shino, FEMALE) — NO "Ew!"
            count += WireNPCVoice("NPC_Washroom_Sink", "Chloe", "Classmate",
                "chloe_washroom_1", "Hey! Get lost! What is wrong with you?!",
                "chloe_washroom_2", "Are you seriously still standing there?! Get out right now!",
                enableStare: true, angry: true, allowDuringPass: true, stareDist: 3.9f, stareSecs: 0.90f);

            // PRINCIPAL'S OFFICE — Principal Margaret Hale (Pick(7) Victoria_Rubin, FEMALE)
            count += WireNPCVoice("NPC_Principal_Desk", "Principal Margaret Hale", "Head of Academy",
                "principal_warn", "Excuse me! Students do not linger behind my desk. Get to the hall.",
                "principal_talk", "Shouldn't you be preparing for Mr. Sterling's exam? Hands off my laptop!",
                enableStare: true, angry: true, allowDuringPass: false, stareDist: 3.1f, stareSecs: 1.55f);

            // TEACHER'S ROOM — 100% Visually Gender-Matched Westwood Faculty!
            count += WireNPCVoice("NPC_Teachers_Typing1", "Ms. Priya Nair", "Room 102",
                "ms_nair", "Hey, staff only! Were you just trying to peek at my grading sheet?",
                "", "", enableStare: true, angry: true, allowDuringPass: false, stareDist: 2.8f, stareSecs: 1.50f);

            count += WireNPCVoice("NPC_Teachers_Typing2", "Dr. Elena Sato", "Science Lab",
                "dr_takahashi", "Five minutes before finals and you're wandering into the faculty room?",
                "", "", enableStare: false, angry: true, allowDuringPass: false, stareDist: 3.0f, stareSecs: 1.8f);

            count += WireNPCVoice("NPC_Teachers_Coffee", "Ms. Evelyn Mercer", "Room 101",
                "mr_pendelton", "Hands off my espresso. I have ninety essays to grade before noon.",
                "", "", enableStare: false, angry: true, allowDuringPass: false, stareDist: 3.0f, stareSecs: 1.8f);

            // MAIN LOBBY — Tessa (Pick(0) Female) & Nadia (Pick(3) Female!)
            count += WireNPCVoice("NPC_Lobby_Chat1", "Tessa", "Classmate",
                "tessa_lobby", "Wait, you didn't study at all?! Check Ms. Nair's desk in Room 102 before the bell!",
                "", "", enableStare: false, angry: false, allowDuringPass: false, stareDist: 3.2f, stareSecs: 2.0f);

            count += WireNPCVoice("NPC_Lobby_Chat2", "Nadia", "Classmate",
                "devon_lobby", "I heard Mr. Sterling is in a terrible mood today. Don't get caught looking sideways.",
                "", "", enableStare: false, angry: false, allowDuringPass: false, stareDist: 3.2f, stareSecs: 2.0f);

            // CORRIDOR — Yuki (Pick(1) Female) & Marcus (Pick(4) Male)
            count += WireNPCVoice("NPC_Corridor_OpenLocker", "Yuki", "Classmate",
                "yuki_locker", "Ugh, my locker's stuck again! Wait—did someone drop a phone in here earlier?",
                "", "", enableStare: false, angry: false, allowDuringPass: false, stareDist: 3.0f, stareSecs: 2.0f);

            count += WireNPCVoice("NPC_Corridor_Noticeboard", "Marcus", "Classmate",
                "marcus_board", "Did you see the noticeboard? They actually locked off one of the rooms today.",
                "", "", enableStare: false, angry: false, allowDuringPass: false, stareDist: 3.0f, stareSecs: 2.0f);

            // STUDENT LOUNGE — Leo (Pick(2) Male!) & Mina (Pick(6) Female!)
            count += WireNPCVoice("NPC_Lounge_Phone", "Leo", "Classmate",
                "zoe_phone", "Hold on, I'm on a call... yeah, someone left free ice cream over on the snack table!",
                "", "", enableStare: false, angry: false, allowDuringPass: false, stareDist: 3.0f, stareSecs: 2.0f);

            count += WireNPCVoice("NPC_Lounge_Sofa", "Mina", "Sleepy Classmate",
                "noah_sofa", "Five minutes till finals? Just... give me ten more seconds on this sofa...",
                "", "", enableStare: false, angry: false, allowDuringPass: false, stareDist: 3.0f, stareSecs: 2.0f);

            // LIBRARY — Hana (Pick(5) Female) & Sophie (Pick(7) Female!)
            count += WireNPCVoice("NPC_Library_Studier", "Hana", "Classmate",
                "hana_library", "Shhh! Mrs. Vance will kick us out if we talk. Grab the right textbook quietly!",
                "", "", enableStare: false, angry: false, allowDuringPass: false, stareDist: 3.0f, stareSecs: 2.0f);

            count += WireNPCVoice("NPC_Library_Browser", "Sophie", "Classmate",
                "liam_library", "All five textbooks look the same from the spine. Make sure you know today's topic first!",
                "", "", enableStare: false, angry: false, allowDuringPass: false, stareDist: 3.0f, stareSecs: 2.0f);

            // SCIENCE LAB — Rina (Pick(8) Vita, Female!)
            count += WireNPCVoice("NPC_ScienceLab_Student", "Rina", "Lab Partner",
                "dev_sciencelab", "Careful with that beaker! The invisible ink only glows under the penlight.",
                "", "", enableStare: false, angry: false, allowDuringPass: false, stareDist: 3.0f, stareSecs: 2.0f);

            // ROOM 102 — Eva (Pick(9) Female) & Kai (Pick(4) Male)
            count += WireNPCVoice("NPC_Class102_Cram2", "Eva", "Classmate",
                "eva_class102", "Don't talk to me right now, I'm trying to memorize twelve chapters in four minutes!",
                "", "", enableStare: false, angry: true, allowDuringPass: false, stareDist: 3.0f, stareSecs: 2.0f);

            count += WireNPCVoice("NPC_Class102_Cram1", "Kai", "Best Friend",
                "", "Thanks again for opening my bottle! Look for my bonus slip behind Washroom Mirror 3.",
                "", "", enableStare: false, angry: false, allowDuringPass: false, stareDist: 3.0f, stareSecs: 2.0f);

            return count;
        }

        private static int WireNPCVoice(string npcObjName, string charName, string role,
            string v1, string l1, string v2, string l2,
            bool enableStare, bool angry, bool allowDuringPass, float stareDist, float stareSecs)
        {
            GameObject go = GameObject.Find(npcObjName);
            if (go == null)
            {
                Debug.LogWarning($"[ExamPanicGameplaySetup] Could not find NPC '{npcObjName}' for voice wiring!");
                return 0;
            }

            NPCVoiceReactor rx = EnsureComp<NPCVoiceReactor>(go);
            rx.characterName = charName;
            rx.roleTitle = role;
            rx.primaryVoiceKey = v1;
            rx.primaryLine = l1;
            rx.secondaryVoiceKey = v2;
            rx.secondaryLine = l2;
            rx.enableStareTrigger = enableStare;
            rx.isAngryReaction = angry;
            rx.allowDuringWashroomPass = allowDuringPass;
            rx.stareDistance = stareDist;
            rx.stareSecondsRequired = stareSecs;
            EditorUtility.SetDirty(rx);

            // Ensure raycast hits NPC cleanly for [E] Talk!
            if (go.GetComponentInChildren<Collider>() == null)
            {
                CapsuleCollider cc = go.AddComponent<CapsuleCollider>();
                cc.isTrigger = false;
                cc.center = new Vector3(0f, 0.85f, 0f);
                cc.radius = 0.30f;
                cc.height = 1.70f;
            }
            return 1;
        }

        /// <summary>
        /// Wires 40+ tactile, funny, zero-clutter interactive world props across all 10 school zones!
        /// </summary>
        private static int WireInteractiveWorldProps()
        {
            int n = 0;

            // --- MAIN LOBBY ---
            n += WireWorldProp("Trophy_Goblets",         WorldPropActionKind.InspectQuip,           "Inspect Westwood Trophy Case",    "TROPHY CASE",
                "1994 Debate Champions, 2019 Science Bowl Gold... and zero trophies for 'Last-Minute Cramming.'",
                "Wait—someone scratched 'CHECK ROOM 102 DESK' into the brass goblet base!");
            n += WireWorldProp("Trophy_Horse",           WorldPropActionKind.InspectQuip,           "Inspect Bronze Horse Trophy",     "TROPHY CASE",
                "Awarded to Westwood Track Team. Good practice for the 35-second Bell Rush sprint!", "");
            n += WireWorldProp("Lobby_GreenNoticeBoard", WorldPropActionKind.ReadBoardOrNote,       "Read Main Noticeboard",           "DAILY NOTICE", "", "");
            n += WireWorldProp("Lobby_CCTV",             WorldPropActionKind.InspectQuip,           "Wave at Security Camera",         "SECURITY CCTV",
                "You wave awkwardly at the blinking red lens. Principal Margaret Hale is definitely judging you.", "");

            // --- MAIN CORRIDOR ---
            n += WireWorldProp("Corr_WaterFountain",     WorldPropActionKind.WaterFountainCalm,     "Drink Cold Water (-5% Stress)",   "WATER FOUNTAIN", "", "");
            n += WireWorldProp("Corr_FireAlarm_1",       WorldPropActionKind.FireAlarmTempt,        "Inspect Fire Alarm Pull",         "FIRE ALARM", "", "");
            n += WireWorldProp("Corr_FireAlarm_2",       WorldPropActionKind.FireAlarmTempt,        "Inspect Fire Alarm Pull",         "FIRE ALARM", "", "");
            n += WireWorldProp("Corr_FireExt_1",         WorldPropActionKind.InspectQuip,           "Inspect Fire Extinguisher",       "SAFETY GEAR",
                "Inspected last month. Sadly cannot extinguish my burning GPA.", "");
            n += WireWorldProp("Corr_WallClock",         WorldPropActionKind.GrandfatherClockChime, "Check Hallway Clock",             "HALLWAY CLOCK", "", "");
            n += WireWorldProp("Corridor_GreenBoard_1",  WorldPropActionKind.ReadBoardOrNote,       "Read Corridor Noticeboard",       "DAILY NOTICE", "", "");
            n += WireWorldProp("Corridor_CorkBoard_2",   WorldPropActionKind.ReadBoardOrNote,       "Read Student Flyers",             "CORRIDOR FLYERS",
                "Flyer: 'Lost Smartphone! Reward: eternal gratitude. Last seen near the Lounge, Lockers, or Room 102!'", "");

            // --- STUDENT LOUNGE ---
            n += WireWorldProp("Lounge_Dartboard",       WorldPropActionKind.DartboardThrow,        "Throw a Dart",                    "DARTBOARD", "", "");
            n += WireWorldProp("Lounge_Ukulele",         WorldPropActionKind.UkuleleStrum,          "Strum the Ukulele",               "UKULELE", "", "");
            n += WireWorldProp("Lounge_Boombox",         WorldPropActionKind.BoomboxToggle,         "Tap Retro Boombox",               "BOOMBOX", "", "");
            n += WireWorldProp("Lounge_ChessSet",        WorldPropActionKind.ChessMove,             "Make a Chess Move",               "LOUNGE CHESS", "", "");
            n += WireWorldProp("Lounge_Kettle",          WorldPropActionKind.InspectQuip,           "Check Lounge Kettle",             "ELECTRIC KETTLE",
                "Still piping hot! Student Council must have brewed emergency midnight cramming tea.", "");
            n += WireWorldProp("Lounge_MenuBoard",       WorldPropActionKind.ReadBoardOrNote,       "Read Lounge Menu Board",          "LOUNGE SPECIALS",
                "TODAY'S MENU: Brain-Freeze Ice Cream ($10 — makes classmates sneeze!), Mystery Croissant, Double Espresso.", "");
            n += WireWorldProp("Lounge_Croissant",       WorldPropActionKind.InspectQuip,           "Inspect Half-Eaten Croissant",    "MYSTERY PASTRY",
                "Rock solid. Could probably break open a locked door with this thing.", "");

            // --- LIBRARY ---
            n += WireWorldProp("Lib_Bust",               WorldPropActionKind.InspectQuip,           "Inspect Founder's Marble Bust",   "MARBLE BUST",
                "Founder Nathaniel Westwood (1898). His marble eyes look deeply disappointed in my study habits.", "");
            n += WireWorldProp("Lib_DeskLamp1",          WorldPropActionKind.DeskLampToggle,        "Switch Library Desk Lamp",        "DESK LAMP", "", "");
            n += WireWorldProp("Lib_Magnifier",          WorldPropActionKind.InspectQuip,           "Peek Through Magnifying Glass",   "MAGNIFYING GLASS",
                "Great for reading microscopic cheat notes... or pretending to be Sherlock Holmes.", "");
            n += WireWorldProp("Lib_Laptop2",            WorldPropActionKind.InspectQuip,           "Check Library Catalog PC",        "LIBRARY CATALOG",
                "5 Theory Textbooks on shelf: Banana Theory, Sock Paradox, Pigeon Logic, Sandwich Law, Strategic Napping.", "");

            // --- SCIENCE LAB ---
            n += WireWorldProp("Sci_Bunsen",             WorldPropActionKind.BunsenBurnerToggle,    "Ignite / Toggle Bunsen Burner",   "BUNSEN BURNER", "", "");
            n += WireWorldProp("Sci_Microscope",         WorldPropActionKind.InspectQuip,           "Look Into Lab Microscope",        "MICROSCOPE",
                "Tiny cells dividing neatly under the lens. Even that amoeba is more prepared for finals than me.", "");
            n += WireWorldProp("Sci_Projector",          WorldPropActionKind.InspectQuip,           "Spin 8mm Film Projector",         "8MM PROJECTOR",
                "*Click-whirrr!* Vintage 1974 lab safety film reel. Nobody has touched this since Principal Hale was a student.", "");
            n += WireWorldProp("Sci_Multimeter",         WorldPropActionKind.InspectQuip,           "Test Retro Multimeter",           "MULTIMETER",
                "Needle spikes to 999 Volts! Wait—that's just measuring my current exam anxiety.", "");
            n += WireWorldProp("Sci_MedBox",             WorldPropActionKind.InspectQuip,           "Inspect Lab First-Aid Kit",       "FIRST-AID KIT",
                "Bandages, eye wash, and zero cures for forgetting to study for 12 years.", "");
            n += WireWorldProp("Sci_Blackboard",         WorldPropActionKind.ReadBoardOrNote,       "Read Science Lab Chalkboard",     "DR. SATO'S BOARD",
                "Optical Reagent Lab: Luminol, Peroxide, and Catalyst create an invisible blue UV glow on Bench 3.", "");

            // --- CLASSROOM 102 ---
            n += WireWorldProp("Class102_AlarmClock",    WorldPropActionKind.AlarmClockRing,        "Ring Teacher's Alarm Clock",      "ALARM CLOCK", "", "");
            n += WireWorldProp("Class102_CRTTV",         WorldPropActionKind.CrtTvSmack,            "Tap Retro CRT Television",        "AV CART TV", "", "");
            n += WireWorldProp("Class102_Apple",         WorldPropActionKind.InspectQuip,           "Inspect Teacher's Shiny Apple",   "RED APPLE",
                "Polished to a literal mirror shine. Someone is desperately trying to bribe Ms. Priya Nair for extra credit.", "");
            n += WireWorldProp("Class102_Blackboard",    WorldPropActionKind.ReadBoardOrNote,       "Read Room 102 Chalkboard",        "MS. NAIR'S BOARD",
                "\"f'(x) = 2x + 3. Check the Teacher's Desk for today's paper theory code — Late Bell locks after 35s!\"", "");
            n += WireWorldProp("Class102_Backpack1",     WorldPropActionKind.InspectQuip,           "Peek at Classmate's Backpack",    "STUDENT BACKPACK",
                "Stuffed with 14 highlighters, energy drinks, and tear-stained calculus flashcards.", "");

            // --- TEACHER'S ROOM ---
            n += WireWorldProp("Teachers_Kettle",        WorldPropActionKind.InspectQuip,           "Check Faculty Espresso Kettle",   "FACULTY COFFEE",
                "Triple-strength dark roast. Ms. Mercer runs entirely on this liquid rocket fuel.", "");
            n += WireWorldProp("Teachers_Croissant",     WorldPropActionKind.InspectQuip,           "Eye the Faculty Croissant",       "STAFF PASTRY",
                "Freshly buttered staff-only pastry... better not steal it or Ms. Nair will flunk me on sight!", "");
            n += WireWorldProp("Teachers_Laptop_2",      WorldPropActionKind.InspectQuip,           "Glance at Faculty Laptop",        "STAFF LAPTOP",
                "Screen locked! Screensaver reads: 'Grading 140 Papers — Do Not Disturb.'", "");
            n += WireWorldProp("Teachers_GreenBoard_S",  WorldPropActionKind.ReadBoardOrNote,       "Read Faculty Bulletin Board",     "FACULTY BOARD",
                "STAFF MEMO: Remember to lock the Exam Hall doors 35 seconds after the Prep Bell! — Principal Margaret Hale", "");

            // --- WASHROOM ---
            n += WireWorldProp("HandDryer_Body",         WorldPropActionKind.HandDryerBlast,        "Blast Chrome Hand Dryer",         "HAND DRYER", "", "");
            n += WireWorldProp("Sink_1",                 WorldPropActionKind.WashroomSinkSplash,    "Splash Cold Water (-8% Stress)",  "WASHROOM SINK", "", "");
            n += WireWorldProp("Sink_3",                 WorldPropActionKind.WashroomSinkSplash,    "Splash Cold Water (-8% Stress)",  "WASHROOM SINK", "", "");
            n += WireWorldProp("Wash_WetFloor",          WorldPropActionKind.InspectQuip,           "Inspect Wet Floor Sign",          "CAUTION SIGN",
                "Freshly mopped! Don't slip during your 30-second Washroom Pass sprint!", "");
            n += WireWorldProp("Wash_Plunger",           WorldPropActionKind.InspectQuip,           "Inspect Emergency Plunger",       "WASHROOM PLUNGER",
                "Definitely NOT putting this in my cheat inventory.", "");

            // --- PRINCIPAL'S OFFICE ---
            n += WireWorldProp("Principal_GrandClock",   WorldPropActionKind.GrandfatherClockChime, "Chime Antique Grandfather Clock", "GRANDFATHER CLOCK", "", "");
            n += WireWorldProp("Principal_Chess",        WorldPropActionKind.ChessMove,             "Move Principal's Chess Piece",    "PRINCIPAL'S CHESS", "", "");
            n += WireWorldProp("Principal_MarbleBust",   WorldPropActionKind.InspectQuip,           "Inspect Academy Bust",            "MARBLE BUST",
                "Engraved plaque: 'Excellence Through Preparation.' Yeah... awkward.", "");
            n += WireWorldProp("Principal_DeskPhoto",    WorldPropActionKind.InspectQuip,           "Look at Framed Desk Photo",       "FRAMED PHOTO",
                "A heartwarming photo of Principal Margaret Hale winning 'Best Dog Owner' with Barnaby!", "");
            n += WireWorldProp("Principal_MidTea",       WorldPropActionKind.InspectQuip,           "Inspect Porcelain Tea Set",       "EARL GREY TEA",
                "Smells like fancy bergamot tea. Fancy enough to match a chamfered brass plaque!", "");

            // --- EXAM HALL (During Bell Rush!) ---
            n += WireWorldProp("ExamHall_Blackboard",    WorldPropActionKind.ReadBoardOrNote,       "Read Exam Hall Chalkboard",       "EXAM HALL RULES",
                "PROCTOR MR. VICTOR STERLING: Pass Mark 60/100 • Eyes Forward • Raise Hand [H] for 30s Washroom Pass!", "");
            n += WireWorldProp("ExamHall_TimerClock",    WorldPropActionKind.InspectQuip,           "Inspect Proctor's Stopwatch",     "EXAM STOPWATCH",
                "Ticking down relentlessly... better take my assigned seat before Mr. Sterling locks the door!", "");

            return n;
        }

        private static int WireWorldProp(string objectName, WorldPropActionKind kind, string prompt,
            string header, string primaryMsg, string altMsg)
        {
            GameObject go = GameObject.Find(objectName);
            if (go == null) return 0;

            WorldPropInteractable wp = EnsureComp<WorldPropInteractable>(go);
            wp.actionKind = kind;
            wp.promptLabel = prompt;
            wp.speakerHeader = header;
            wp.primaryMessage = primaryMsg;
            wp.alternateMessage = altMsg;
            EditorUtility.SetDirty(wp);

            // Guarantee raycast crosshair hits small decorative props cleanly without blocking player movement!
            if (go.GetComponentInChildren<Collider>() == null)
            {
                Renderer[] rends = go.GetComponentsInChildren<Renderer>();
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    Vector3 ls = go.transform.lossyScale;
                    bc.center = go.transform.InverseTransformPoint(b.center);
                    bc.size = new Vector3(
                        Mathf.Max(0.32f, b.size.x) / Mathf.Max(0.01f, Mathf.Abs(ls.x)),
                        Mathf.Max(0.32f, b.size.y) / Mathf.Max(0.01f, Mathf.Abs(ls.y)),
                        Mathf.Max(0.32f, b.size.z) / Mathf.Max(0.01f, Mathf.Abs(ls.z))
                    );
                }
                else
                {
                    bc.size = new Vector3(0.5f, 0.5f, 0.5f);
                }
            }
            return 1;
        }

        /// <summary>
        /// Collision Audit & Fix:
        /// Guarantees every solid furniture piece, desk, chair, sofa, locker, bookshelf, counter, sink, toilet,
        /// plant, cabinet, and NPC has a tight NON-TRIGGER BoxCollider so the player can NEVER pass through objects!
        /// Keeps doorways, floors, rugs, posters, curtains, ceiling lights/fans, and tiny props snag-free.
        /// </summary>
        private static void FixAllSolidObjectCollisions()
        {
            string[] solidKeywords =
            {
                "Desk", "Chair", "Table", "Sofa", "Armchair", "Couch", "Bench", "Locker", "Bookcase",
                "Shelf", "Shelves", "Cabinet", "Credenza", "Counter", "Vanity", "Sink", "Toilet", "Urinal",
                "Podium", "TrophyCase", "GrandClock", "Cart", "Bin", "Plant", "Tree", "NPC_", "Stand",
                "Cubicle_Div", "Cubicle_Pil", "Stool", "Guest"
            };

            string[] skipKeywords =
            {
                "Door", "Rug", "Floor", "Ceiling", "Light", "Fan", "Poster", "Banner", "Sign_", "Plaque",
                "Beacon", "Trigger", "Slip", "MirrorGlow", "Trim", "Accent", "Headrail", "Clock", "CCTV",
                "Sconce", "Window", "Curtain", "Wall", "Player", "ExamSheet", "Chalk", "Eraser", "Apple",
                "Pencil", "Book_", "LibBook_", "SchoolCat_", "SchoolPet_"
            };

            int fixedCount = 0;
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (!go.activeInHierarchy) continue;
                string n = go.name;

                bool skip = false;
                foreach (string sk in skipKeywords)
                    if (n.IndexOf(sk, System.StringComparison.OrdinalIgnoreCase) >= 0) { skip = true; break; }
                if (skip) continue;

                bool isSolidTarget = false;
                foreach (string kw in solidKeywords)
                    if (n.IndexOf(kw, System.StringComparison.OrdinalIgnoreCase) >= 0) { isSolidTarget = true; break; }
                if (!isSolidTarget) continue;

                // Skip tiny child meshes inside a parent that already has a solid collider
                bool parentHasSolid = false;
                Transform p = go.transform.parent;
                while (p != null)
                {
                    Collider pc = p.GetComponent<Collider>();
                    if (pc != null && !pc.isTrigger) { parentHasSolid = true; break; }
                    p = p.parent;
                }
                if (parentHasSolid) continue;

                // Check if this object already has a non-trigger collider
                bool hasSolid = false;
                foreach (Collider c in go.GetComponentsInChildren<Collider>())
                {
                    if (!c.isTrigger && c.enabled) { hasSolid = true; break; }
                }
                if (hasSolid) continue;

                // Compute tight world bounds across all renderers (skip tiny tabletop clutter < 0.28m)
                Renderer[] rends = go.GetComponentsInChildren<Renderer>();
                if (rends.Length == 0) continue;
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

                if (b.size.y < 0.28f || (b.size.x < 0.22f && b.size.z < 0.22f)) continue;
                if (b.min.y > 1.85f) continue; // Ignore high wall/ceiling-mounted props

                // Add a clean child SolidColliderBox in world-aligned scale so non-uniform parent scales never distort it!
                Transform existingCol = go.transform.Find("AutoSolidCollider");
                if (existingCol != null) Object.DestroyImmediate(existingCol.gameObject);

                GameObject colObj = new GameObject("AutoSolidCollider");
                colObj.transform.SetParent(go.transform, true);
                colObj.transform.position = b.center;
                colObj.transform.rotation = Quaternion.identity;
                colObj.transform.localScale = Vector3.one;

                // Undo parent lossy scale cleanly
                Vector3 ls = colObj.transform.lossyScale;
                BoxCollider bc = colObj.AddComponent<BoxCollider>();
                bc.isTrigger = false;
                // Slightly inset by 4cm so player glides smoothly without catching on sharp corners!
                bc.size = new Vector3(
                    Mathf.Max(0.18f, b.size.x - 0.04f) / Mathf.Max(0.01f, Mathf.Abs(ls.x)),
                    Mathf.Max(0.25f, b.size.y) / Mathf.Max(0.01f, Mathf.Abs(ls.y)),
                    Mathf.Max(0.18f, b.size.z - 0.04f) / Mathf.Max(0.01f, Mathf.Abs(ls.z))
                );
                fixedCount++;
            }

            Debug.Log($"[ExamPanicGameplaySetup] Collision Audit: Added {fixedCount} solid non-trigger BoxColliders to furniture/props/NPCs!");
        }

        private static int WireProp(string objectName, PrepInteractionKind kind, string prompt, float holdSecs)
        {
            GameObject go = GameObject.Find(objectName);
            if (go == null)
            {
                Debug.LogWarning($"[ExamPanicGameplaySetup] Could not find prop '{objectName}' for {kind}!");
                return 0;
            }

            PrepInteractable pi = EnsureComp<PrepInteractable>(go);
            pi.kind = kind;
            pi.promptLabel = prompt;
            pi.holdDuration = holdSecs;

            if (go.GetComponentInChildren<Collider>() == null)
            {
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(1.1f, 1.3f, 1.1f);
                bc.center = new Vector3(0f, 0.55f, 0f);
            }

            return 1;
        }

        // ==================== PLAY MODE QA SHORTCUTS ====================

        [MenuItem("Exam Panic/QA (Play Mode)/1. Show Start Menu")]
        public static void QAShowStartMenu()
        {
            if (Application.isPlaying) GameFlowManager.Instance?.OpenStartMenu();
        }

        [MenuItem("Exam Panic/QA (Play Mode)/2. Jump to School Run Prep (90s)")]
        public static void QAJumpPrep()
        {
            if (Application.isPlaying) GameFlowManager.Instance?.DebugJumpToPrep();
        }

        [MenuItem("Exam Panic/QA (Play Mode)/3. Open Kai Bottle Puzzle")]
        public static void QAOpenBottle()
        {
            if (Application.isPlaying) PrepPuzzleUI.Instance?.OpenKaiBottle();
        }

        [MenuItem("Exam Panic/QA (Play Mode)/4. Open Library Returns Cart Puzzle")]
        public static void QAOpenLibrary()
        {
            if (Application.isPlaying) PrepPuzzleUI.Instance?.OpenLibraryCart();
        }

        [MenuItem("Exam Panic/QA (Play Mode)/5. Instant Sit The Exam (B2)")]
        public static void QAInstantExam()
        {
            if (Application.isPlaying) GameFlowManager.Instance?.StartInstantExamRun();
        }

        [MenuItem("Exam Panic/QA (Play Mode)/7. Trigger 30s Washroom Pass (At Mirror 2)")]
        public static void QAWashroomPass()
        {
            if (Application.isPlaying) ExamPhaseController.Instance?.DebugGrantWashroomPassForQA();
        }

        [MenuItem("Exam Panic/QA (Play Mode)/6. Preview Results Report Card")]
        public static void QAPreviewResults()
        {
            if (Application.isPlaying && GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.FinishExam(new ExamRunSummary
                {
                    Passed = true,
                    FinalScorePercent = 77f,
                    ExamTimeLeft = 18f,
                    ToolsGathered = 2,
                    TeacherWarnings = 0,
                    TimesPeeked = 7,
                    CloseCalls = 2,
                    PeakSuspicion = 48f,
                    ScenarioName = "MIXED PAPERS",
                    TrueIncidentLine = "Returned to your chair with 2s left on the washroom pass!",
                    RunSeed = 1042
                });
            }
        }
    }
}
