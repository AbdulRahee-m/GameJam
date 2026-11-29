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

        /// <summary>A bribed classmate turned you in — possibly before the exam even started.</summary>
        public bool ReportedByClassmate;

        /// <summary>True when a classmate reported you during Prep before you ever sat the exam.</summary>
        public bool ReportedDuringPrep;

        /// <summary>Found with the phone in your hand. The one offence with no explaining away.</summary>
        public bool CaughtWithPhone;

        /// <summary>Any ending where the paper never counted: caught, reported, absent, locked out.</summary>
        public bool Disqualified =>
            CaughtWithPhone || CaughtRedHanded || CaughtWithMirrorNote || ReportedByClassmate ||
            MissedLateBell || AbsentAtBell;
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
        public string DailyNoticeHeadline;
        public float BellBonusMarks;
        public int ExamDayNumber;
        public int CatsFedCount;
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

        /// <summary>The subject set today. Fixed for the whole exam day, Retry included.</summary>
        public string CurrentTheoryId { get; private set; } = "";
        public ExamScenarioKind CurrentScenario { get; private set; } = ExamScenarioKind.MixedPapers;
        public DailyRunConfig TodayConfig { get; private set; }
        public float PrepSecondsUnused { get; private set; }
        public float BellBonusMarks => Mathf.Min(10f, PrepSecondsUnused * 0.05f);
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
            if (GetComponent<StudentRegistry>() == null) gameObject.AddComponent<StudentRegistry>();
            if (GetComponent<BathroomPhoneUI>() == null) gameObject.AddComponent<BathroomPhoneUI>();
            if (GetComponent<MirrorFocusUI>() == null) gameObject.AddComponent<MirrorFocusUI>();
            if (GetComponent<InteractiveCheatMiniUI>() == null) gameObject.AddComponent<InteractiveCheatMiniUI>();
            if (GetComponent<SchoolAtmosphereAndVFX>() == null) gameObject.AddComponent<SchoolAtmosphereAndVFX>();
            if (GetComponent<FirstPersonCarryRig>() == null) gameObject.AddComponent<FirstPersonCarryRig>();
            if (GetComponent<PrincipalOfficeStealth>() == null) gameObject.AddComponent<PrincipalOfficeStealth>();
            if (GetComponent<CampusEasterEggs>() == null) gameObject.AddComponent<CampusEasterEggs>();
            if (GetComponent<PauseMenuUI>() == null) gameObject.AddComponent<PauseMenuUI>();
            if (GetComponent<VRMFaceLightingTuner>() == null) gameObject.AddComponent<VRMFaceLightingTuner>();
            if (GetComponent<NeighborPeekOverlayUI>() == null) gameObject.AddComponent<NeighborPeekOverlayUI>();
            if (GetComponent<ExamPhaseController>() == null) gameObject.AddComponent<ExamPhaseController>();
        }

        private void Start()
        {
            FindExamHallDoors();
            EnsureWashroomUVMirrorInteractable();
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                playerTransform = p.transform;
                playerCC = p.GetComponent<CharacterController>();
            }

            LockExamHallForPrep(true);
            PermanentRecord.ResetSessionDay();
            OpenStartMenu();
        }

        /// <summary>
        /// Guarantees MirrorFrame_1 has the WriteUVCrib interactable even if the scene was not
        /// re-saved after adding WriteUVCrib, and gives Chloe room at the right edge of Mirror 1
        /// so she never blocks the mirror raycast.
        /// </summary>
        private static void EnsureWashroomUVMirrorInteractable()
        {
            GameObject m1 = GameObject.Find("MirrorFrame_1");
            if (m1 != null)
            {
                PrepInteractable pi = m1.GetComponent<PrepInteractable>();
                if (pi == null)
                {
                    pi = m1.AddComponent<PrepInteractable>();
                    pi.kind = PrepInteractionKind.WriteUVCrib;
                    pi.promptLabel = "Write UV Crib on Your Arm";
                    pi.holdDuration = 0f;
                }
                if (m1.GetComponentInChildren<Collider>() == null)
                {
                    BoxCollider bc = m1.AddComponent<BoxCollider>();
                    bc.isTrigger = true;
                    bc.size = new Vector3(1.1f, 1.3f, 8f);
                }
            }

            GameObject chloe = GameObject.Find("NPC_Washroom_Sink");
            if (chloe != null && chloe.transform.position.x > -6.45f)
            {
                Vector3 p = chloe.transform.position;
                chloe.transform.position = new Vector3(-6.62f, p.y, 29.36f);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // Browser focus-loss policy: pause prep/exam/pass clocks together when alt-tabbed!
            IsClockPaused = !hasFocus;
        }

        public void OpenStartMenu()
        {
            if (CurrentPhase == GamePhase.GameOver)
                PermanentRecord.ResetSessionDay();
            SetPhase(GamePhase.StartMenu);
            DialogueUI.Instance?.HideImmediate();
            CutsceneManager.Instance?.HideImmediate();
            PrepPuzzleUI.Instance?.Close();
            InteractiveCheatMiniUI.Instance?.Close();
            SeatingChartUI.Instance?.Close();
            PrincipalOfficeStealth.Instance?.ClosePersuasion();
            BathroomPhoneUI.Instance?.Close();
            MirrorFocusUI.Instance?.Close();
            ExamPaperUI.Instance?.HideImmediate();
            TheoryBookReader.Instance?.HideImmediate();
            PauseMenuUI.Instance?.ForceClose();
            ResultsReportCardUI.Instance?.Hide();
            StartMenuUI.Instance?.Show(CurrentScenario);
        }

        /// <summary>
        /// Kept only for Editor QA menu compatibility — redirects cleanly to StartSchoolRun unless explicitly QA-tested.
        /// </summary>
        public void StartInstantExamRun()
        {
            StartSchoolRun();
        }

        /// <summary>
        /// Mandatory Main Game Flow: Cutscene -> Opening Dialogue -> 300s Prep Phase -> 35s Bell Rush -> 160s Exam -> Report Card.
        /// Rolls Freshness Engine (Daily Notice, Facility Closures, Student Roster, Phone Location) every Exam Day!
        /// </summary>
        public void StartSchoolRun() => StartSchoolRun(rollFreshSeed: true);

        /// <summary>
        /// Starts a school run, rolling a new seed first unless the caller already picked one.
        ///
        /// The roll has to happen here. CurrentSeed's field initialiser is a fixed number, and the
        /// only other place that re-rolled it was "Next Exam Day" — so launching the game, playing,
        /// quitting and launching again dealt the identical theory, Daily Notice and phone spot
        /// every single time. Everything downstream derives from this one integer.
        /// </summary>
        public void StartSchoolRun(bool rollFreshSeed)
        {
            if (rollFreshSeed) RollNewSeed();

            StartMenuUI.Instance?.Hide();
            IsSchoolRunMode = true;
            PrepSecondsUnused = 0f;

            int day = PermanentRecord.ExamDayNumber;
            TodayConfig = DailyRunConfig.Generate(CurrentSeed, day);
            CurrentScenario = TodayConfig.HasNotice(DailyNoticeKind.SilentHall)
                ? ExamScenarioKind.SilentHall
                : ExamScenarioKind.MixedPapers;

            // One pick per exam day, never a subject already sat this playthrough. Every later
            // deal for this day is pinned to it, so a Retry re-deals the identical paper.
            CurrentTheoryId = PickTheoryForToday();
            PermanentRecord.NoteTheorySat(CurrentTheoryId);

            CurrentDeal = ExamPaperDeal.Generate(CurrentSeed, CurrentScenario, false, CurrentTheoryId);
            Ledger = new ExamEventLedger { IsSchoolRun = true, RunSeed = CurrentSeed, Scenario = CurrentScenario };
            CheatInventory.Instance.ResetAll("B2");
            ExamDeskMirrors.ClearAll();
            StudentRegistry.Instance?.GenerateForRun(CurrentSeed, CurrentDeal.TheoryId, TodayConfig.HasNotice(DailyNoticeKind.MixedPapers), "B2");
            TodayConfig.ApplyToSceneDoors();
            PrepPuzzleUI.Instance?.ResetForNewRun(CurrentDeal);
            PrincipalOfficeStealth.Instance?.ResetForNewRun();
            CampusEasterEggs.Instance?.ResetForNewRun();
            PrepInteractable.ResetLibraryCartPlacements();
            FirstPersonCarryRig.Instance?.RefreshCarryVisuals();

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
            int day = PermanentRecord.ExamDayNumber;
            string noticeName = TodayConfig != null ? TodayConfig.GetNoticeHeadline() : "Standard Rules";
            string closedStr = TodayConfig != null ? TodayConfig.GetClosureSummaryLine() : "All rooms are open today.";

            DialogueLine[] openingLines;
            if (day == 1)
            {
                openingLines = new[]
                {
                    new DialogueLine("TESSA", "Hey, wake up! The first final exam starts in five minutes!", "", false, "AvatarSample_A"),
                    new DialogueLine("YOU", "Five minutes?! I slept through the whole semester!", "player_day1_a", true),
                    new DialogueLine("YOU", "Wait... Ms. Nair leaves today's paper slip on her desk in Room 102. If I move fast, I might actually survive this.", "player_day1_b", true)
                };
            }
            else if (day == 2)
            {
                openingLines = new[]
                {
                    new DialogueLine("TESSA", $"Day two already, and Principal Hale tightened the rules: {noticeName}.", "", false, "AvatarSample_A"),
                    new DialogueLine("TESSA", closedStr, "", false, "AvatarSample_A"),
                    new DialogueLine("YOU", "Got it. Time to get creative before Mr. Sterling locks those exam doors.", "player_day2", true)
                };
            }
            else
            {
                openingLines = new[]
                {
                    new DialogueLine("TESSA", $"Final day of exams! Today's notice is {noticeName}.", "", false, "AvatarSample_A"),
                    new DialogueLine("TESSA", closedStr, "", false, "AvatarSample_A"),
                    new DialogueLine("YOU", "Pass this last paper and I graduate from Westwood. Let's make these five minutes count!", "player_day3", true)
                };
            }

            DialogueUI.Instance.PlaySequence(openingLines, true, () =>
            {
                SetPhase(GamePhase.PrepPhase);
                AudioManager.Instance?.PlayBGM(false);
            });
        }

        public void SkipPrepToBell()
        {
            if (CurrentPhase != GamePhase.PrepPhase) return;
            PrepSecondsUnused = Mathf.Max(0f, PrepTimeRemaining);
            PrepPuzzleUI.Instance?.ForceCloseOnBell();
            InteractiveCheatMiniUI.Instance?.Close();
            SeatingChartUI.Instance?.Close();
            PrepTimeRemaining = 0f;
            TriggerPrepBellRush();
        }

        private void TriggerPrepBellRush()
        {
            BellRushRemaining = bellRushDurationSeconds;
            SetPhase(GamePhase.BellRush);

            AudioManager.Instance?.PlayBell();
            AudioManager.Instance?.PlayVoiceSterlingRush();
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
            InteractiveCheatMiniUI.Instance?.Close();
            SeatingChartUI.Instance?.Close();
            PrincipalOfficeStealth.Instance?.ClosePersuasion();
            BathroomPhoneUI.Instance?.Close();
            MirrorFocusUI.Instance?.Close();
            PauseMenuUI.Instance?.ForceClose();
            ExamPaperUI.Instance?.HideImmediate();
            ExamTimeRemaining = examDurationSeconds;
            CheatInventory.Instance?.ResetExamConsumablesOnly();

            bool bagSweep = TodayConfig != null && TodayConfig.HasNotice(DailyNoticeKind.BagSweep);
            string seized = CheatInventory.Instance != null ? CheatInventory.Instance.SmuggleCarriedItemsIntoExam(bagSweep) : "";

            bool isA1 = CheatInventory.Instance != null && CheatInventory.Instance.AssignedSeatCode == "A1";
            if (CurrentDeal == null)
                CurrentDeal = ExamPaperDeal.Generate(CurrentSeed, CurrentScenario, isA1, CurrentTheoryId);
            else
                CurrentDeal = ExamPaperDeal.Generate(CurrentDeal.Seed, CurrentDeal.Scenario, isA1, CurrentTheoryId);

            foreach (var d in examHallDoors)
                if (d != null && d.IsOpen) d.ForceClose();

            SetExamSubstate(ExamSubstate.Seated);
            SetPhase(GamePhase.ExamPhase);
            AudioManager.Instance?.PlayBGM(true);
            AudioManager.Instance?.PlayVoiceTeacherStart();
            ExamPhaseController.Instance?.BeginExam(CheatInventory.Instance.AssignedSeatCode, CurrentDeal);

            string bagWarn = !string.IsNullOrEmpty(seized)
                ? $"Bag sweep at the door! Mr. Sterling confiscated your {seized}. "
                : "";
            DialogueUI.Instance?.ShowInnerThought(
                "MR. STERLING",
                $"{bagWarn}Eyes forward on your own paper. Talking or wandering eyes will not be tolerated. Begin.",
                4.2f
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
            BathroomPhoneUI.Instance?.Close();
            MirrorFocusUI.Instance?.Close();
            InteractiveCheatMiniUI.Instance?.Close();
            PauseMenuUI.Instance?.ForceClose();

            // Apply Bell Bonus to passing/non-caught scores!
            if (!summary.CaughtRedHanded && !summary.CaughtWithMirrorNote && !summary.MissedLateBell &&
                !summary.AbsentAtBell && !summary.ReportedByClassmate)
            {
                summary.BellBonusMarks = BellBonusMarks;
                summary.FinalScorePercent = Mathf.Clamp(summary.FinalScorePercent + BellBonusMarks, 0f, 100f);
                summary.Passed = ExamPaperDeal.IsPassingScore(summary.FinalScorePercent);
            }
            summary.ExamDayNumber = PermanentRecord.ExamDayNumber;
            summary.DailyNoticeHeadline = TodayConfig != null ? TodayConfig.GetNoticeHeadline() : "STANDARD";
            summary.CatsFedCount = CheatInventory.Instance != null ? CheatInventory.Instance.CatsFedCount : 0;

            string grade = ComputeGradeLetter(summary);
            PermanentRecord.RecordRunCompleted(summary, grade);

            if (summary.Passed)
            {
                AudioManager.Instance?.PlayWin();
                if (playerTransform != null)
                    SchoolAtmosphereAndVFX.Instance?.BurstPaperConfetti(playerTransform.position + Vector3.up * 1.6f);
            }
            else
            {
                AudioManager.Instance?.PlayCaught();
            }

            ResultsReportCardUI.Instance?.ShowResults(summary);
        }

        public static string ComputeGradeLetter(ExamRunSummary s)
        {
            if (s.Disqualified || !s.Passed) return "F";
            return ExamPaperDeal.GradeLetterForScore(s.FinalScorePercent, s.TeacherWarnings);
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
            Ledger.BetrayedByBribedClassmate = false;
            Ledger.CaughtWithPhone = false;

            BeginExamPhase();
        }

        /// <summary>
        /// "Next Exam Day": Advances Day #1 -> Day #2 -> Day #3 with a fresh seed & notice!
        /// </summary>
        public void StartNewPaper()
        {
            ResultsReportCardUI.Instance?.Hide();
            ExamPhaseController.Instance?.CleanupExamState();
            PermanentRecord.AdvanceToNextExamDay();
            StartSchoolRun(rollFreshSeed: true);
        }

        /// <summary>
        /// A classmate sold you out during Prep, before you ever sat down. There is no exam to
        /// finish, so the run ends here and the report card explains why.
        /// </summary>
        public void FailRunReportedDuringPrep(string classmateName, int disciplinaryRating)
        {
            if (CurrentPhase == GamePhase.GameOver) return;

            Ledger.BetrayedByBribedClassmate = true;
            AudioManager.Instance?.PlayTeacherAlert();
            DialogueUI.Instance?.ShowInnerThought(
                "PRINCIPAL HALE",
                $"{classmateName} came straight to my office about your little offer. You will not be sitting this paper.",
                4.4f);

            FinishExam(new ExamRunSummary
            {
                Passed = false,
                CaughtRedHanded = true,
                ReportedByClassmate = true,
                ReportedDuringPrep = true,
                FinalScorePercent = 0f,
                ExamTimeLeft = 0f,
                ScenarioName = CurrentDeal != null ? CurrentDeal.ScenarioDisplayName : "MIXED PAPERS",
                TheoryName = CurrentDeal != null ? CurrentDeal.TheoryDisplayName : "UNKNOWN PAPER",
                QuestionsBlank = ExamPaperDeal.BlockCount,
                PeakSuspicion = 100f,
                TrueIncidentLine = $"{classmateName} (Disciplinary {disciplinaryRating}/10) took your money and reported you before the bell.",
                RunSeed = CurrentSeed
            });
        }

        /// <summary>
        /// Today's subject.
        ///
        /// While this playthrough still has unused theories — which covers the whole three-day
        /// game, and the first five days of Endless Finals — it draws from those, so no paper is
        /// ever a rerun of one you have already prepared for.
        ///
        /// Past five days there is nothing left to be fresh, so repeats are allowed, with one
        /// rule kept: never the same subject two days running. Sitting BANANA on Thursday and
        /// again on Friday would hand the player the textbook they are still carrying.
        /// </summary>
        private string PickTheoryForToday()
        {
            var bank = ExamTheoryBank.All;

            List<string> pool = new List<string>();
            foreach (ExamTheory t in bank)
                if (!PermanentRecord.HasSatTheory(t.id)) pool.Add(t.id);

            if (pool.Count == 0)
                foreach (ExamTheory t in bank)
                    if (t.id != PermanentRecord.LastTheorySat) pool.Add(t.id);

            // Only reachable with a single-theory bank; better one repeat than no paper at all.
            if (pool.Count == 0)
                foreach (ExamTheory t in bank) pool.Add(t.id);

            // Seeded off the run so the choice is still reproducible from a paper code.
            System.Random rng = new System.Random(CurrentSeed ^ 0x7E57);
            return pool[rng.Next(0, pool.Count)];
        }

        /// <summary>A fresh paper code. Retry deliberately does not call this, so it re-deals the same paper.</summary>
        public void RollNewSeed()
        {
            CurrentSeed = UnityEngine.Random.Range(1000, 99999);
            Debug.Log($"[ExamPanic] New run seed {CurrentSeed} (Exam Day {PermanentRecord.ExamDayNumber}).");
        }

        public void RestartFullRun()
        {
            Time.timeScale = 1f;
            PermanentRecord.ResetSessionDay();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void DebugJumpToPrep()
        {
            StartMenuUI.Instance?.Hide();
            DialogueUI.Instance?.HideImmediate();
            CutsceneManager.Instance?.HideImmediate();
            IsSchoolRunMode = true;
            CurrentDeal = ExamPaperDeal.Generate(CurrentSeed, CurrentScenario, false, CurrentTheoryId);
            Ledger = new ExamEventLedger { IsSchoolRun = true, RunSeed = CurrentSeed, Scenario = CurrentScenario };
            CheatInventory.Instance.ResetAll("B2");
            ExamDeskMirrors.ClearAll();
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
            CurrentDeal = ExamPaperDeal.Generate(CurrentSeed, CurrentScenario, false, CurrentTheoryId);
            Ledger = new ExamEventLedger { IsSchoolRun = true, RunSeed = CurrentSeed, Scenario = CurrentScenario };
            CheatInventory.Instance.ResetAll("B2");
            ExamDeskMirrors.ClearAll();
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
            if (PrincipalOfficeStealth.Instance != null && PrincipalOfficeStealth.Instance.IsPersuasionOpen) return true;
            if (PrepPuzzleUI.Instance != null && PrepPuzzleUI.Instance.IsOpen) return true;
            if (InteractiveCheatMiniUI.Instance != null && InteractiveCheatMiniUI.Instance.IsOpen) return true;
            if (BathroomPhoneUI.Instance != null && BathroomPhoneUI.Instance.IsOpen) return true;
            if (ExamPaperUI.Instance != null && ExamPaperUI.Instance.IsOpen) return true;
            if (PauseMenuUI.Instance != null && PauseMenuUI.Instance.IsOpen) return true;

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
