using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ExamPanic.Gameplay;

namespace ExamPanic.EditorTools
{
    public static class ExamPanicGameplaySetup
    {
        [MenuItem("Exam Panic/Wire Complete Gameplay Systems into Scene")]
        public static void WireGameplayIntoActiveScene()
        {
            // 1. Create or reuse ExamPanic_GameManager root with all modular systems
            GameObject mgr = GameObject.Find("ExamPanic_GameManager");
            if (mgr == null) mgr = new GameObject("ExamPanic_GameManager");

            EnsureComp<CheatInventory>(mgr);
            EnsureComp<AudioManager>(mgr);
            EnsureComp<CutsceneManager>(mgr);
            EnsureComp<DialogueUI>(mgr);
            EnsureComp<ObjectiveHUD>(mgr);
            EnsureComp<SeatingChartUI>(mgr);
            EnsureComp<ResultsReportCardUI>(mgr);
            EnsureComp<ExamPhaseController>(mgr);
            EnsureComp<GameFlowManager>(mgr);

            // 2. Wire InvigilatorAI onto NPC_ExamHall_Invigilator
            GameObject invObj = GameObject.Find("NPC_ExamHall_Invigilator");
            if (invObj != null) EnsureComp<InvigilatorAI>(invObj);

            // 3. Wire all 8 Prep Phase Interactables onto exact existing props across the school!
            int wired = 0;
            wired += WireProp("Teachers_Laptop_1",    PrepInteractionKind.OpenSeatingChart,      "Open Seating Chart (Swap Seat Next to Maya)", 0.0f);
            wired += WireProp("Principal_ExamFolder", PrepInteractionKind.PeekPrincipalExam,     "Peek at Today's Exam Master Paper (+25%)",     2.0f);
            wired += WireProp("Principal_MidTable",   PrepInteractionKind.DistractPrincipal,     "Knock on Table to Distract Principal",         0.0f);
            wired += WireProp("Lib_Encyclo",          PrepInteractionKind.RipLibraryPage,        "Rip Formula Page from Textbook ([1] Crib)",    1.8f);
            wired += WireProp("Sci_Chemistry_1",      PrepInteractionKind.CraftScienceUVInk,     "Mix Invisible UV Ink on Wrist ([2] UV Light)", 1.8f);
            wired += WireProp("Lounge_Boombox",       PrepInteractionKind.GrabLoungePrankRemote, "Grab Prank Alarm Remote ([3] Distract x2)",    1.5f);
            wired += WireProp("NPC_Class102_Cram1",   PrepInteractionKind.CopyClass102Bottle,    "Copy Cram Strip onto Water Bottle ([4] Sip)",  1.6f);
            wired += WireProp("Vanity_Countertop",    PrepInteractionKind.SplashWashroomWater,   "Splash Cold Water (Calm Nerves -25% Suspicion)", 1.4f);

            // 4. Mark scene dirty and save cleanly
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[ExamPanicGameplaySetup] SUCCESS! Wired ExamPanic_GameManager, InvigilatorAI, and {wired}/8 PrepInteractables into '{scene.name}'!");
        }

        [MenuItem("Exam Panic/QA (Play Mode)/Jump to Prep Phase")]
        public static void QAJumpPrep()
        {
            if (Application.isPlaying && GameFlowManager.Instance != null)
                GameFlowManager.Instance.DebugJumpToPrep();
        }

        [MenuItem("Exam Panic/QA (Play Mode)/Open Seating Chart UI")]
        public static void QAOpenSeating()
        {
            if (Application.isPlaying && SeatingChartUI.Instance != null)
                SeatingChartUI.Instance.Open();
        }

        [MenuItem("Exam Panic/QA (Play Mode)/Jump to Exam Phase (All Cheats)")]
        public static void QAJumpExam()
        {
            if (Application.isPlaying && GameFlowManager.Instance != null)
            {
                SeatingChartUI.Instance?.Close();
                GameFlowManager.Instance.DebugJumpToExamAllCheats();
            }
        }

        [MenuItem("Exam Panic/QA (Play Mode)/Preview Results Report Card")]
        public static void QAPreviewResults()
        {
            if (Application.isPlaying && GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.FinishExam(new ExamRunSummary
                {
                    Passed = true,
                    FinalScorePercent = 100f,
                    ExamTimeLeft = 34f,
                    ToolsGathered = 6,
                    TeacherWarnings = 0,
                    TimesPeeked = 9,
                    CloseCalls = 3,
                    PeakSuspicion = 44f
                });
            }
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

            // Ensure generous interactable collider so raycast hits effortlessly
            if (go.GetComponentInChildren<Collider>() == null)
            {
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = new Vector3(0.85f, 1.25f, 0.85f);
                bc.center = new Vector3(0f, 0.65f, 0f);
            }

            return 1;
        }
    }
}
