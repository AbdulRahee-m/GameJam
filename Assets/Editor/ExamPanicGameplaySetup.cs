using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ExamPanic.Gameplay;
using ExamPanic.UI;

namespace ExamPanic.EditorTools
{
    public static class ExamPanicGameplaySetup
    {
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
            wired += WireProp("ExamChair_B2",       PrepInteractionKind.ReturnToAssignedChair,    "Sit Back Down at Seat B2", 0.0f);
            wired += WireProp("ExamChair_A1",       PrepInteractionKind.ReturnToAssignedChair,    "Sit Back Down at Seat A1", 0.0f);

            // Theory-of-the-Day loop: read the slip -> grab the matching book/notes -> hide them in
            // the washroom -> pull them back out during the 30-second exam washroom pass.
            wired += WireProp("Class102_TeacherDesk", PrepInteractionKind.ReadExamSlip,       "Read the Exam Slip (Today's Paper)", 3.0f);
            wired += WireProp("Class102_Notepads_1",  PrepInteractionKind.TakeTheoryNote,     "Take Revision Notes from Class 102", 0.0f);
            wired += WireProp("Wash_MainBin",         PrepInteractionKind.StashSpotTextbook,  "Hide the Textbook Behind the Washroom Bin", 0.0f);
            wired += WireProp("Wash_Plant",           PrepInteractionKind.StashSpotNote,      "Tuck the Notes Under the Washroom Plant", 0.0f);

            // One physical book per theory on the library shelf, each with a labelled spine, so
            // picking the right one is a deliberate choice rather than a dice roll.
            wired += SpawnLibraryTheoryBooks();

            // Add visible crooked folded paper corner peeking out behind Mirror 2 & Mirror 3!
            AttachCrookedCornerSlip("MirrorFrame_2", "Mirror2_CrookedSlipCorner", new Vector3(0.46f, -0.46f, 0.03f));
            AttachCrookedCornerSlip("MirrorFrame_3", "Mirror3_CrookedSlipCorner", new Vector3(0.46f, -0.46f, 0.03f));

            // 4. Mark scene dirty and save cleanly
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[ExamPanicGameplaySetup] SUCCESS! Wired ExamPanic_GameManager, InvigilatorAI, {wired}/15 Interactables (Kai Bottle, Library Cart, Mirrors 2 & 3, Chairs B2 & A1, Exam Slip, Notes, 2 Washroom Stash Spots, 5 Library Theory Books) into '{scene.name}'!");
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
