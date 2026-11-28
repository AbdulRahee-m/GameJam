using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using ExamPanic.Interaction;

namespace ExamPanic.Gameplay
{
    public enum GamePhase
    {
        StartMenu,
        IntroCutscene,
        OpeningDialogue,
        PrepPhase,
        BellRush,
        SeatingCutscene,
        ExamPhase,
        GameOver
    }

    public enum ExamSubstate
    {
        Seated,
        RequestingPass,
        AwayInWashroom,
        ReturningToSeat
    }

    public struct ExamRunSummary
    {
        public bool Passed;
        public bool CaughtRedHanded;
        public bool CaughtWithMirrorNote;
        public bool MissedLateBell;
        public bool AbsentAtBell;
        public float FinalScorePercent;
        public float ExamTimeLeft;
        public int ToolsGathered;
        public int TeacherWarnings;
        public int TimesPeeked;
        public int CloseCalls;
        public float PeakSuspicion;
        public string ScenarioName;
        public string TheoryName;
        public int QuestionsCorrect;
        public int QuestionsWritten;
        public int QuestionsBlank;
        public string TrueIncidentLine;
        public int RunSeed;
    }

    /// <summary>
    /// Master single-source-of-truth Game Flow Manager:
    /// - Start Menu ("Sit the exam" primary instant start + "School Run · Start in the corridor")
    /// - 300s School Run Prep Phase + 90s Practice Chime (optional bonuses close, core favors remain!)
    /// - 35s Bell Rush -> Seating Cutscene -> 160s Exam Phase (with Seated / Requesting / AwayInWashroom substates)
    /// - Shared focus-loss clock pause, deterministic seeded paper deals, same-paper Retry & New Paper!
    /// </summary>
    public class GameFlowManager : MonoBehaviour
    {
        public static GameFlowManager Instance { get; private set; }

        [Header("Phase Durations (Seconds)")]
        public float prepDurationSeconds = 300f;     // 5 min School Run Prep (theory intel + stashing takes time)
        public float earlyChimeElapsedSeconds = 90f; // 90s practice chime closes optional early bonuses
        public float bellRushDurationSeconds = 35f;  // 35s Exam Hall rush
        public float examDurationSeconds = 160f;     // 160s Seated + Excursion Exam

        [Header("Exam Hall Doors (Auto-Found if Left Empty)")]
        public List<DoorInteractable> examHallDoors = new List<DoorInteractable>();

        public GamePhase CurrentPhase { get; private set; } = GamePhase.StartMenu;
        public ExamSubstate CurrentExamSubstate { get; private set; } = ExamSubstate.Seated;

        public float PrepTimeRemaining { get; private set; }
        public float BellRushRemaining { get; private set; }
        public float ExamTimeRemaining { get; private set; }
        public bool EarlyChimePassed { get; private set; }
        public float EarlyChimeRemaining => Mathf.Max(0f, earlyChimeElapsedSeconds - (prepDurationSeconds - PrepTimeRemaining));

        public bool IsSchoolRunMode { get; private set; }
        public bool IsClockPaused { get; private set; }
        public int CurrentSeed { get; private set; } = 1042;
        public ExamScenarioKind CurrentScenario { get; private set; } = ExamScenarioKind.MixedPapers;
        public ExamPaperDeal CurrentDeal { get; private set; }
        public ExamEventLedger Ledger { get; private set; } = new ExamEventLedger();

        public event Action<GamePhase> OnPhaseChanged;
        public event Action<ExamSubstate> OnExamSubstateChanged;

        private bool warnedThirtySeconds;
        private bool warnedFifteenSeconds;
        private Transform playerTransform;
        private CharacterController playerCC;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (GetComponent<CheatInventory>() == null) gameObject.AddComponent<CheatInventory>();
            if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();
            if (GetComponent<CutsceneManager>() == null) gameObject.AddComponent<CutsceneManager>();
            if (GetComponent<DialogueUI>() == null) gameObject.AddComponent<DialogueUI>();
            if (GetComponent<ObjectiveHUD>() == null) gameObject.AddComponent<ObjectiveHUD>();
            if (GetComponent<SeatingChartUI>() == null) gameObject.AddComponent<SeatingChartUI>();
            if (GetComponent<PrepPuzzleUI>() == null) gameObject.AddComponent<PrepPuzzleUI>();
            if (GetComponent<StartMenuUI>() == null) gameObject.AddComponent<StartMenuUI>();
            if (GetComponent<ResultsReportCardUI>() == null) gameObject.AddComponent<ResultsReportCardUI>();
            if (GetComponent<ExamPaperUI>() == null) gameObject.AddComponent<ExamPaperUI>();
            if (GetComponent<TheoryBookReader>() == null) gameObject.AddComponent<TheoryBookReader>();
            if (GetComponent<ExamPhaseController>() == null) gameObject.AddComponent<ExamPhaseController>();
        }

        private void Start()
        {
            FindExamHallDoors();
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                playerTransform = p.transform;
                playerCC = p.GetComponent<CharacterController>();
            }

            LockExamHallForPrep(true);
            OpenStartMenu();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Browser focus-loss policy: pause prep/exam/pass clocks together when alt-tabbed!
            IsClockPaused = !hasFocus;
        }

        public void OpenStartMenu()
        {
            SetPhase(GamePhase.StartMenu);
            DialogueUI.Instance?.HideImmediate();
            CutsceneManager.Instance?.HideImmediate();
            PrepPuzzleUI.Instance?.Close();
            ExamPaperUI.Instance?.HideImmediate();
            TheoryBookReader.Instance?.HideImmediate();
            ResultsReportCardUI.Instance?.Hide();
            StartMenuUI.Instance?.Show(CurrentScenario);
        }

        /// <summary>
        /// Primary Launch Mode: "Sit the exam" — jumps immediately into Seat B2 beside Maya & Kai!
        /// </summary>
        public void StartInstantExamRun()
        {
            StartMenuUI.Instance?.Hide();
            PrepPuzzleUI.Instance?.Close();
            SeatingChartUI.Instance?.Close();
            IsSchoolRunMode = false;

            CurrentDeal = ExamPaperDeal.Generate(CurrentSeed, CurrentScenario, false);
            Ledger = new ExamEventLedger { IsSchoolRun = false, RunSeed = CurrentSeed, Scenario = CurrentScenario };
            CheatInventory.Instance.SetupInstantExamKit(CurrentDeal);

            BeginExamPhase();
        }

        /// <summary>
        /// Secondary Launch Mode: "School Run - Start in the corridor" - 5 min Prep: read the slip, stash, and run favors!
        /// </summary>
        public void StartSchoolRun()
        {
            StartMenuUI.Instance?.Hide();
            IsSchoolRunMode = true;

            CurrentDeal = ExamPaperDeal.Generate(CurrentSeed, CurrentScenario, false);
            Ledger = new ExamEventLedger { IsSchoolRun = true, RunSeed = CurrentSeed, Scenario = CurrentScenario };
            CheatInventory.Instance.ResetAll("B2"); // B2 default so Class 102 & Library rewards pair with Maya/Kai!
            PrepPuzzleUI.Instance?.ResetForNewRun(CurrentDeal);

            ResetPlayerToCorridorStart();
            PrepTimeRemaining = prepDurationSeconds;
            BellRushRemaining = bellRushDurationSeconds;
            ExamTimeRemaining = examDurationSeconds;
            EarlyChimePassed = false;
            warnedThirtySeconds = false;
            warnedFifteenSeconds = false;
            LockExamHallForPrep(true);

            SetPhase(GamePhase.IntroCutscene);
            CutsceneManager.Instance.PlayIntroCutscene(BeginOpeningDialogue);
        }

        private void Update()
        {
            if (IsClockPaused) return;

            if (CurrentPhase == GamePhase.PrepPhase)
            {
                PrepTimeRemaining -= Time.deltaTime;

                // 90s Practice Chime closes optional early bonuses (core favors remain open!)
                if (!EarlyChimePassed && (prepDurationSeconds - PrepTimeRemaining) >= earlyChimeElapsedSeconds)
                {
                    EarlyChimePassed = true;
                    AudioManager.Instance?.PlayDialogueBlip();
                    DialogueUI.Instance?.ShowInnerThought(
                        "HALL CHIME",
                        "Practice chime! Early bonus scraps are gone — both Kai's Bottle and the Library Cart favors stay open until the bell!",
                        4.2f
                    );
                }

                if (!warnedThirtySeconds && PrepTimeRemaining <= 30f)
                {
                    warnedThirtySeconds = true;
                    DialogueUI.Instance?.ShowInnerThought("YOU", "30 seconds left until the Prep Bell! Finish up or head North!", 3.2f);
                }
                else if (!warnedFifteenSeconds && PrepTimeRemaining <= 15f)
                {
                    warnedFifteenSeconds = true;
                    AudioManager.Instance?.PlayTeacherAlert();
                    DialogueUI.Instance?.ShowInnerThought("YOU", "15 seconds! Exam Hall doors open at the North end!", 3.0f);
                }

                // Deliberate "Go to the exam [R]" works even with an empty inventory! (Blocked while puzzle owns input!)
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.rKey.wasPressedThisFrame && !IsCursorNeededForUI())
                {
                    SkipPrepToBell();
                    return;
                }

                // At exact time equality, the bell wins — close any active puzzle cleanly!
                if (PrepTimeRemaining <= 0f)
                {
                    PrepTimeRemaining = 0f;
                    PrepPuzzleUI.Instance?.ForceCloseOnBell();
                    TriggerPrepBellRush();
                }
            }
            else if (CurrentPhase == GamePhase.BellRush)
            {
                BellRushRemaining -= Time.deltaTime;

                if (playerTransform != null && playerTransform.position.z >= 36.25f)
                {
                    OnPlayerEnteredExamHall();
                    return;
                }

                if (BellRushRemaining <= 0f)
                {
                    BellRushRemaining = 0f;
                    FinishExam(new ExamRunSummary
                    {
                        Passed = false,
                        MissedLateBell = true,
                        FinalScorePercent = 0f,
                        ExamTimeLeft = 0f,
                        ToolsGathered = CheatInventory.Instance != null ? CheatInventory.Instance.FeaturedFavorsCompleted : 0,
                        ScenarioName = CurrentDeal != null ? CurrentDeal.ScenarioDisplayName : "MIXED PAPERS",
                        TrueIncidentLine = "Missed the 35-second Late Bell — the Exam Hall doors locked right in front of you.",
                        RunSeed = CurrentSeed
                    });
                }
            }
            else if (CurrentPhase == GamePhase.ExamPhase)
            {
                // Main 160s Exam clock advances across ALL exam substates (Seated, Requesting, AwayInWashroom)!
                ExamTimeRemaining -= Time.deltaTime;
                if (ExamTimeRemaining <= 0f)
                {
                    ExamTimeRemaining = 0f;
                    ExamPhaseController.Instance?.OnExamTimerExpired();
                }
            }
        }

        private void BeginOpeningDialogue()
        {
            SetPhase(GamePhase.OpeningDialogue);

            DialogueLine[] openingLines =
            {
                new DialogueLine("YOU", "FIVE MINUTES until the Final Exam bell! I did not study a SINGLE page!!"),
                new DialogueLine("YOU", "They never tell us which paper it is until we sit down. But the exam slip is sitting right there on the Class 102 teacher's desk..."),
                new DialogueLine("YOU", "Read the slip FIRST. Then grab the matching textbook from the Library and the notes from Class 102 — and hide them in the washroom before the bell."),
                new DialogueLine("KAI (CLASS 102)", "Psst — over in Class 102! My revision strip is stuck inside a shaken bottle. Open it dry and it's yours!"),
                new DialogueLine("LIBRARIAN AIDE (LIBRARY)", "Quick, in the Library! Help me put 3 returns-cart books back in order before collection and take my bookmark tracing!"),
                new DialogueLine("YOU", "Five minutes, two favors, and a paper I can't name yet. Early bonuses close at 90s — or press [R] anytime to rush straight to the Exam!")
            };

            DialogueUI.Instance.PlaySequence(openingLines, true, () =>
            {
                SetPhase(GamePhase.PrepPhase);
                AudioManager.Instance?.PlayBGM(false);
            });
        }

        public void SkipPrepToBell()
        {
            if (CurrentPhase != GamePhase.PrepPhase) return;
            PrepPuzzleUI.Instance?.ForceCloseOnBell();
            PrepTimeRemaining = 0f;
            TriggerPrepBellRush();
        }

        private void TriggerPrepBellRush()
        {
            BellRushRemaining = bellRushDurationSeconds;
            SetPhase(GamePhase.BellRush);

            AudioManager.Instance?.PlayBell();
            LockExamHallForPrep(false);
            foreach (var d in examHallDoors)
                if (d != null && !d.IsOpen) d.ForceOpen();

            DialogueUI.Instance?.ShowInnerThought(
                "YOU",
                "THE BELL RANG! Sprint through the Exam Hall doors at the North end (35s before lockout)!",
                4.5f
            );
        }

        public void OnPlayerEnteredExamHall()
        {
            if (CurrentPhase != GamePhase.BellRush) return;

            SetPhase(GamePhase.SeatingCutscene);
            string seat = CheatInventory.Instance != null ? CheatInventory.Instance.AssignedSeatCode : "B2";
            CutsceneManager.Instance.PlaySeatingCutscene(seat, seat == "B2", BeginExamPhase);
        }

        private void BeginExamPhase()
        {
            PrepPuzzleUI.Instance?.Close();
            SeatingChartUI.Instance?.Close();
            ExamPaperUI.Instance?.HideImmediate();
            ExamTimeRemaining = examDurationSeconds;
            CheatInventory.Instance?.ResetExamConsumablesOnly();
            // A book still in your hands at the bell gets taped under the desk; one left in
            // the washroom stays there. That choice is made in Prep, not during the exam.
            CheatInventory.Instance?.SmuggleCarriedBookToDesk();

            // Fresh deal blocks using the EXACT same seed so Retry preserves the identical paper!
            bool isA1 = CheatInventory.Instance != null && CheatInventory.Instance.AssignedSeatCode == "A1";
            if (CurrentDeal == null)
                CurrentDeal = ExamPaperDeal.Generate(CurrentSeed, CurrentScenario, isA1);
            else
                CurrentDeal = ExamPaperDeal.Generate(CurrentDeal.Seed, CurrentDeal.Scenario, isA1);

            foreach (var d in examHallDoors)
                if (d != null && d.IsOpen) d.ForceClose();

            SetExamSubstate(ExamSubstate.Seated);
            SetPhase(GamePhase.ExamPhase);
            AudioManager.Instance?.PlayBGM(true);
            AudioManager.Instance?.PlayVoiceTeacherStart();
            ExamPhaseController.Instance?.BeginExam(CheatInventory.Instance.AssignedSeatCode, CurrentDeal);

            DialogueUI.Instance?.ShowInnerThought(
                "INVIGILATOR",
                $"({CurrentDeal.TheoryDisplayName}) 160 seconds! [P] lifts your question paper — tick an answer, then put it down and hold [SPACE] to write it in. [B] reads the book under your desk (risky!), [D] peeks at Maya, [H] asks for a washroom pass!",
                4.8f
            );
        }

        public void SetExamSubstate(ExamSubstate next)
        {
            CurrentExamSubstate = next;
            OnExamSubstateChanged?.Invoke(next);
        }

        public void FinishExam(ExamRunSummary summary)
        {
            if (CurrentPhase == GamePhase.GameOver) return;
            SetPhase(GamePhase.GameOver);
            AudioManager.Instance?.StopBGM();

            if (summary.Passed) AudioManager.Instance?.PlayWin();
            else AudioManager.Instance?.PlayCaught();

            ResultsReportCardUI.Instance?.ShowResults(summary);
        }

        /// <summary>
        /// "Retry this paper": Restores the EXACT same seed, scenario, and prep rewards without paying any puzzle twice!
        /// </summary>
        public void RetryThisPaper()
        {
            ResultsReportCardUI.Instance?.Hide();
            ExamPhaseController.Instance?.CleanupExamState();
            // Reset exam-specific event flags while keeping prep facts!
            Ledger.TimeToFirstInk = -1f;
            Ledger.HelpedKaiAtDesk = false;
            Ledger.UsedKaiDistraction = false;
            Ledger.TookWashroomPass = false;
            Ledger.ReadMirrorSlip1 = false;
            Ledger.ReadMirrorSlip2 = false;
            Ledger.ReturnedLateButClean = false;
            Ledger.PassSecondsLeftOnReturn = -1f;
            Ledger.CaughtWithMirrorNote = false;
            Ledger.AbsentAtBell = false;
            Ledger.HandedInEarly = false;
            Ledger.CloseCalls = 0;
            Ledger.TeacherWarnings = 0;
            Ledger.UsedBottleInk = false;
            Ledger.UsedLibraryInk = false;

            BeginExamPhase();
        }

        /// <summary>
        /// "New paper": Alternates Mixed Papers <-> Silent Hall with a fresh seed!
        /// </summary>
        public void StartNewPaper()
        {
            ResultsReportCardUI.Instance?.Hide();
            ExamPhaseController.Instance?.CleanupExamState();
            CurrentScenario = CurrentScenario == ExamScenarioKind.MixedPapers
                ? ExamScenarioKind.SilentHall
                : ExamScenarioKind.MixedPapers;
            CurrentSeed = UnityEngine.Random.Range(1000, 99999);
            StartInstantExamRun();
        }

        public void RestartFullRun()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void DebugJumpToPrep()
        {
            StartMenuUI.Instance?.Hide();
            DialogueUI.Instance?.HideImmediate();
            CutsceneManager.Instance?.HideImmediate();
            IsSchoolRunMode = true;
            CurrentDeal = ExamPaperDeal.Generate(CurrentSeed, CurrentScenario, false);
            Ledger = new ExamEventLedger { IsSchoolRun = true, RunSeed = CurrentSeed, Scenario = CurrentScenario };
            CheatInventory.Instance.ResetAll("B2");
            PrepPuzzleUI.Instance?.ResetForNewRun(CurrentDeal);
            ResetPlayerToCorridorStart();
            PrepTimeRemaining = prepDurationSeconds;
            EarlyChimePassed = false;
            LockExamHallForPrep(true);
            SetPhase(GamePhase.PrepPhase);
        }

        public void DebugJumpToExamAllCheats()
        {
            StartMenuUI.Instance?.Hide();
            DialogueUI.Instance?.HideImmediate();
            CutsceneManager.Instance?.HideImmediate();
            PrepPuzzleUI.Instance?.Close();
            CurrentDeal = ExamPaperDeal.Generate(CurrentSeed, CurrentScenario, false);
            Ledger = new ExamEventLedger { IsSchoolRun = true, RunSeed = CurrentSeed, Scenario = CurrentScenario };
            CheatInventory.Instance.ResetAll("B2");
            CheatInventory.Instance.Unlock(CheatTool.SeatingChartSwapped);
            CheatInventory.Instance.UnlockBottleReward(CurrentDeal.BottleBlockIndex, true);
            CheatInventory.Instance.UnlockLibraryReward(CurrentDeal.LibraryBlockIndex1);
            CheatInventory.Instance.UnlockLibrarySecondBlock(CurrentDeal.LibraryBlockIndex2);
            BeginExamPhase();
        }

        public bool IsPlayerMovementAllowed()
        {
            if (IsCursorNeededForUI()) return false;
            // The book is read with [A]/[D] to turn pages, so you stand still while it is up.
            if (TheoryBookReader.Instance != null && TheoryBookReader.Instance.IsOpen) return false;
            if (CurrentPhase == GamePhase.PrepPhase || CurrentPhase == GamePhase.BellRush) return true;
            if (CurrentPhase == GamePhase.ExamPhase &&
                (CurrentExamSubstate == ExamSubstate.AwayInWashroom || CurrentExamSubstate == ExamSubstate.ReturningToSeat))
                return true;
            return false;
        }

        public bool IsCursorNeededForUI()
        {
            if (CurrentPhase == GamePhase.StartMenu ||
                CurrentPhase == GamePhase.IntroCutscene ||
                CurrentPhase == GamePhase.OpeningDialogue ||
                CurrentPhase == GamePhase.SeatingCutscene ||
                CurrentPhase == GamePhase.GameOver)
                return true;

            if (StartMenuUI.Instance != null && StartMenuUI.Instance.IsOpen) return true;
            if (DialogueUI.Instance != null && DialogueUI.Instance.IsModalActive) return true;
            if (SeatingChartUI.Instance != null && SeatingChartUI.Instance.IsOpen) return true;
            if (PrepPuzzleUI.Instance != null && PrepPuzzleUI.Instance.IsOpen) return true;
            if (ExamPaperUI.Instance != null && ExamPaperUI.Instance.IsOpen) return true;

            return false;
        }

        private void ResetPlayerToCorridorStart()
        {
            if (playerTransform == null) return;
            if (playerCC != null) playerCC.enabled = false;
            playerTransform.position = new Vector3(0f, 0.05f, 0.8f);
            playerTransform.rotation = Quaternion.identity;
            Camera cam = playerTransform.GetComponentInChildren<Camera>();
            if (cam != null)
            {
                cam.transform.localPosition = new Vector3(0f, 1.62f, 0f);
                cam.transform.localRotation = Quaternion.identity;
                cam.fieldOfView = 60f;
            }
            if (playerCC != null) playerCC.enabled = true;
        }

        private void SetPhase(GamePhase next)
        {
            CurrentPhase = next;
            OnPhaseChanged?.Invoke(next);
        }

        private void FindExamHallDoors()
        {
            if (examHallDoors.Count > 0) return;
            DoorInteractable[] all = FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None);
            foreach (var d in all)
            {
                if (d.gameObject.name.IndexOf("ExamHall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    d.roomLabel.IndexOf("Exam Hall", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    examHallDoors.Add(d);
                }
            }
        }

        private void LockExamHallForPrep(bool locked)
        {
            foreach (var d in examHallDoors)
                if (d != null) d.SetPrepLocked(locked);
        }
    }
}
