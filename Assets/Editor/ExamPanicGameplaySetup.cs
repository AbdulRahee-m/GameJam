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
            // Automatically upgrade scene to rigged cats + Navy/Gold room boards + solid collisions once in open Editor!
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ImportedAssets/Cats/Cat_Rigged.glb") == null) return;
                GameObject mochi = GameObject.Find("SchoolCat_Mochi");
                bool needsCatUpgrade = mochi != null && mochi.transform.Find("CatModelRoot/Mochi_RiggedMesh") == null;
                bool needsBoardUpgrade = GameObject.Find("AcademyBoardTitle") == null;
                if (!needsCatUpgrade && !needsBoardUpgrade) return;

                SpawnSchoolCats();
                UpgradeCorridorRoomBoards();
                FixAllSolidObjectCollisions();
                var scene = EditorSceneManager.GetActiveScene();
                if (scene.IsValid())
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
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

            // 3 cute animated rigged School Cats across the map (Mochi, Shadow, Biscuit)!
            wired += SpawnSchoolCats();

            // Upgrade all corridor room name plaques to Reference Image #4 (Navy & Brass-Gold Chamfered Plaques)!
            UpgradeCorridorRoomBoards();

            // Ensure EVERY solid furniture prop, desk, table, locker, sofa, bookshelf, counter & NPC has a solid collider!
            FixAllSolidObjectCollisions();

            // Add visible crooked folded paper corner peeking out behind Mirror 2 & Mirror 3!
            AttachCrookedCornerSlip("MirrorFrame_2", "Mirror2_CrookedSlipCorner", new Vector3(0.46f, -0.46f, 0.03f));
            AttachCrookedCornerSlip("MirrorFrame_3", "Mirror3_CrookedSlipCorner", new Vector3(0.46f, -0.46f, 0.03f));

            // 4. Mark scene dirty and save cleanly
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[ExamPanicGameplaySetup] SUCCESS! Wired ExamPanic_GameManager, InvigilatorAI, {wired} Plan v3 Interactables + 5 Textbooks + 3 School Cats into '{scene.name}'!");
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

            EditorUtility.SetDirty(am);
            Debug.Log("[ExamPanicGameplaySetup] Wired 15/15 AudioClips (4 dynamic BGM tracks + corridor student chatter + 10 ElevenLabs NPC voices) with WebGL Vorbis optimization!");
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

        private static int SpawnSchoolCats()
        {
            const string rootName = "SchoolCats_EasterEgg";
            GameObject old = GameObject.Find(rootName);
            if (old != null) Object.DestroyImmediate(old);

            GameObject root = new GameObject(rootName);
            AssetDatabase.Refresh();

            const string riggedCatPath = "Assets/ImportedAssets/Cats/Cat_Rigged.glb";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(riggedCatPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            if (!AssetDatabase.IsValidFolder("Assets/ImportedAssets/Cats/Materials"))
                AssetDatabase.CreateFolder("Assets/ImportedAssets/Cats", "Materials");

            // Exactly 3 cats placed naturally across 3 cozy spots in the school!
            var specs = new[]
            {
                ("Mochi",   new Vector3( 4.95f, 0f,  5.05f), -135f, new Color(1.00f, 0.86f, 0.68f)), // Warm Ginger tint (Student Lounge)
                ("Shadow",  new Vector3(-7.60f, 0f,  7.45f),   35f, new Color(0.62f, 0.64f, 0.68f)), // Charcoal Tuxedo tint (Library corner)
                ("Biscuit", new Vector3( 8.85f, 0f, 13.60f), -130f, new Color(0.98f, 0.94f, 0.84f))  // Cream Siamese tint (Class 102 sunny corner)
            };

            int made = 0;
            foreach (var (name, pos, yaw, furTint) in specs)
            {
                GameObject cat = new GameObject($"SchoolCat_{name}");
                cat.transform.SetParent(root.transform, false);
                cat.transform.position = pos;
                cat.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

                if (prefab != null)
                {
                    GameObject modelHolder = new GameObject("CatModelRoot");
                    modelHolder.transform.SetParent(cat.transform, false);

                    GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    inst.name = $"{name}_RiggedMesh";
                    inst.transform.SetParent(modelHolder.transform, false);
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.identity;

                    // Convert to saved URP Lit material with subtle natural fur tint (preserves Cat_albedo texture!)
                    if (urpLit != null)
                    {
                        int matIdx = 0;
                        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>())
                        {
                            Material[] mats = r.sharedMaterials;
                            bool changed = false;
                            for (int i = 0; i < mats.Length; i++)
                            {
                                Material m = mats[i];
                                if (m == null) continue;
                                string matPath = $"Assets/ImportedAssets/Cats/Materials/{name}_Fur_{matIdx++}.mat";
                                Material clone = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                                if (clone == null)
                                {
                                    clone = new Material(urpLit);
                                    AssetDatabase.CreateAsset(clone, matPath);
                                }
                                else clone.shader = urpLit;

                                Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
                                if (tex != null) clone.SetTexture("_BaseMap", tex);
                                clone.SetColor("_BaseColor", furTint);
                                clone.SetFloat("_Smoothness", 0.16f);
                                EditorUtility.SetDirty(clone);
                                mats[i] = clone;
                                changed = true;
                            }
                            if (changed) r.sharedMaterials = mats;
                        }
                    }

                    // Normalize exact cat height (0.42m standing) and snap paws 100% flush onto floor Y = 0!
                    Renderer[] rends = inst.GetComponentsInChildren<Renderer>();
                    if (rends.Length > 0)
                    {
                        Bounds b = rends[0].bounds;
                        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                        if (b.size.y > 0.001f)
                        {
                            float scale = 0.42f / b.size.y;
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
                    Debug.LogWarning($"[ExamPanicGameplaySetup] Rigged cat not found at '{riggedCatPath}'!");
                }

                SchoolCatEasterEgg comp = cat.AddComponent<SchoolCatEasterEgg>();
                comp.catName = name;

                PrepInteractable pi = cat.AddComponent<PrepInteractable>();
                pi.kind = PrepInteractionKind.PetSchoolCat;
                pi.catName = name;
                pi.promptLabel = $"Feed & Pet '{name}' (Reduces Stress!)";
                pi.holdDuration = 0f;
                pi.beaconOffset = new Vector3(0f, 0.48f, 0f);

                made++;
            }

            Debug.Log($"[ExamPanicGameplaySetup] Spawned {made} rigged 34-bone School Cats (Mochi, Shadow, Biscuit) grounded flush on floor!");
            return made;
        }

        /// <summary>
        /// Reference Image #4: Restyles corridor room boards into crisp Navy & Brass-Gold Chamfered Double-Bordered Plaques
        /// with an engraved gold book-and-laurel emblem and clean ivory lettering!
        /// </summary>
        private static void UpgradeCorridorRoomBoards()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/RoomBoards"))
                AssetDatabase.CreateFolder("Assets/Materials", "RoomBoards");

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string texPath = "Assets/Materials/RoomBoards/AcademyPlaque_Base.png";
            Texture2D baseTex = AcademyUIArt.CreateRoomPlaqueTexture("");
            System.IO.File.WriteAllBytes(texPath, baseTex.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
            Texture2D savedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            string matPath = "Assets/Materials/RoomBoards/AcademyPlaque_NavyGold.mat";
            Material plaqueMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (plaqueMat == null)
            {
                plaqueMat = new Material(urpLit);
                AssetDatabase.CreateAsset(plaqueMat, matPath);
            }
            plaqueMat.shader = urpLit;
            if (savedTex != null) plaqueMat.SetTexture("_BaseMap", savedTex);
            plaqueMat.SetColor("_BaseColor", Color.white);
            plaqueMat.SetFloat("_Metallic", 0.25f);
            plaqueMat.SetFloat("_Smoothness", 0.42f);
            EditorUtility.SetDirty(plaqueMat);

            var labelMap = new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "Sign_StudentLounge", "STUDENT LOUNGE" },
                { "Sign_ExamHall",      "EXAM HALL" },
                { "Door_Library",       "LIBRARY" },
                { "Door_ScienceLab",    "SCIENCE LAB" },
                { "Door_TeachersRoom",  "TEACHER'S ROOM" },
                { "Door_Washroom",      "RESTROOM" },
                { "Door_Classroom102",  "ROOM 102" },
                { "Door_PrincipalsOffice", "PRINCIPAL'S OFFICE" },
                { "Door_Locked_Class101", "ROOM 101" },
                { "Door_Locked_ComputerLab", "COMPUTER LAB" },
                { "Door_Locked_Nurse",  "NURSE'S OFFICE" },
                { "Door_Locked_Janitor","JANITOR CLOSET" }
            };

            int upgraded = 0;
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (!go.name.StartsWith("Sign_") && !go.name.StartsWith("RoomPlaque_")) continue;
                Renderer r = go.GetComponent<Renderer>();
                if (r == null) continue;

                // Determine crisp room label from object or parent door name
                string title = "";
                if (labelMap.TryGetValue(go.name, out string direct)) title = direct;
                else if (go.transform.parent != null && labelMap.TryGetValue(go.transform.parent.name, out string par)) title = par;
                else title = go.name.Replace("Sign_", "").Replace("RoomPlaque_", "").Replace("_", " ").ToUpperInvariant();

                r.sharedMaterial = plaqueMat;

                // Ensure crisp ivory 3D text centered in the right-hand field of the Navy & Gold plaque
                Transform oldTxt = go.transform.Find("AcademyBoardTitle");
                if (oldTxt != null) Object.DestroyImmediate(oldTxt.gameObject);

                GameObject txtGO = new GameObject("AcademyBoardTitle");
                txtGO.transform.SetParent(go.transform, false);
                txtGO.transform.localPosition = new Vector3(0.11f, 0f, -0.02f);
                txtGO.transform.localRotation = Quaternion.identity;
                Vector3 ls = go.transform.lossyScale;
                txtGO.transform.localScale = new Vector3(
                    1f / Mathf.Max(0.05f, Mathf.Abs(ls.x)),
                    1f / Mathf.Max(0.05f, Mathf.Abs(ls.y)),
                    1f
                );

                TextMesh tm = txtGO.AddComponent<TextMesh>();
                tm.text = title;
                tm.fontSize = 48;
                tm.characterSize = 0.032f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.fontStyle = FontStyle.Bold;
                tm.color = new Color(0.96f, 0.93f, 0.86f);
                upgraded++;
            }

            Debug.Log($"[ExamPanicGameplaySetup] Upgraded {upgraded} corridor Room Name Boards to Navy & Brass-Gold Academy plaques!");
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
                "Pencil", "Book_", "LibBook_", "SchoolCat_"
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
