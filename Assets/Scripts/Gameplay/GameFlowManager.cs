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
        IntroCutscene,
        OpeningDialogue,
        PrepPhase,
        BellRush,
        SeatingCutscene,
        ExamPhase,
        GameOver
    }

    public struct ExamRunSummary
    {
        public bool Passed;
        public bool CaughtRedHanded;
        public bool MissedLateBell;
        public float FinalScorePercent;
        public float ExamTimeLeft;
        public int ToolsGathered;
        public int TeacherWarnings;
        public int TimesPeeked;
        public int CloseCalls;
        public float PeakSuspicion;
    }

    /// <summary>
    /// Master 2-phase game state machine:
    /// Intro Cutscene -> Genshin-Style Panic Dialogue -> 4:00 Prep Phase ->
    /// School Bell Rush (Exam Hall Unlocks!) -> Seating Cutscene -> 2:00 Exam Phase -> Report Card.
    /// </summary>
    public class GameFlowManager : MonoBehaviour
    {
        public static GameFlowManager Instance { get; private set; }

        [Header("Phase Durations (Seconds)")]
        public float prepDurationSeconds = 240f;     // 4:00 Prep Phase
        public float bellRushDurationSeconds = 35f;  // 0:35 to sprint into Exam Hall after bell
        public float examDurationSeconds = 120f;     // 2:00 Seated Exam Phase

        [Header("Exam Hall Doors (Auto-Found if Left Empty)")]
        public List<DoorInteractable> examHallDoors = new List<DoorInteractable>();

        public GamePhase CurrentPhase { get; private set; } = GamePhase.IntroCutscene;
        public float PrepTimeRemaining { get; private set; }
        public float BellRushRemaining { get; private set; }
        public float ExamTimeRemaining { get; private set; }

        public event Action<GamePhase> OnPhaseChanged;

        private bool warnedOneMinute;
        private bool warnedTwentySeconds;
        private Transform playerTransform;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            // Auto-ensure sibling managers exist on this GameObject
            if (GetComponent<CheatInventory>() == null) gameObject.AddComponent<CheatInventory>();
            if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();
            if (GetComponent<CutsceneManager>() == null) gameObject.AddComponent<CutsceneManager>();
            if (GetComponent<DialogueUI>() == null) gameObject.AddComponent<DialogueUI>();
            if (GetComponent<ObjectiveHUD>() == null) gameObject.AddComponent<ObjectiveHUD>();
            if (GetComponent<SeatingChartUI>() == null) gameObject.AddComponent<SeatingChartUI>();
            if (GetComponent<ResultsReportCardUI>() == null) gameObject.AddComponent<ResultsReportCardUI>();
            if (GetComponent<ExamPhaseController>() == null) gameObject.AddComponent<ExamPhaseController>();
        }

        private void Start()
        {
            FindExamHallDoors();
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTransform = p.transform;

            PrepTimeRemaining = prepDurationSeconds;
            BellRushRemaining = bellRushDurationSeconds;
            ExamTimeRemaining = examDurationSeconds;

            LockExamHallForPrep(true);

            // Kick off full game loop starting with Intro Cutscene
            SetPhase(GamePhase.IntroCutscene);
            CutsceneManager.Instance.PlayIntroCutscene(BeginOpeningDialogue);
        }

        private void Update()
        {
            if (CurrentPhase == GamePhase.PrepPhase)
            {
                PrepTimeRemaining -= Time.deltaTime;

                if (!warnedOneMinute && PrepTimeRemaining <= 60f)
                {
                    warnedOneMinute = true;
                    DialogueUI.Instance?.ShowInnerThought("YOU", "Only ONE minute left until the bell! Wrap up whatever cheat I can grab!", 3.5f);
                }
                else if (!warnedTwentySeconds && PrepTimeRemaining <= 20f)
                {
                    warnedTwentySeconds = true;
                    AudioManager.Instance?.PlayTeacherAlert();
                    DialogueUI.Instance?.ShowInnerThought("YOU", "20 seconds!! Better start heading toward the Exam Hall at the North end!", 3.5f);
                }

                // Convenient shortcut [R] to ring bell early once player feels prepared (at least 1 tool)
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.rKey.wasPressedThisFrame &&
                    !IsCursorNeededForUI() &&
                    CheatInventory.Instance != null && CheatInventory.Instance.TotalToolsUnlocked >= 1)
                {
                    SkipPrepToBell();
                    return;
                }

                if (PrepTimeRemaining <= 0f)
                {
                    PrepTimeRemaining = 0f;
                    TriggerPrepBellRush();
                }
            }
            else if (CurrentPhase == GamePhase.BellRush)
            {
                BellRushRemaining -= Time.deltaTime;

                // Detect player crossing into Exam Hall (Z >= 36.25f)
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
                        CaughtRedHanded = false,
                        MissedLateBell = true,
                        FinalScorePercent = 0f,
                        ExamTimeLeft = 0f,
                        ToolsGathered = CheatInventory.Instance != null ? CheatInventory.Instance.MainObjectivesCompleted : 0
                    });
                }
            }
            else if (CurrentPhase == GamePhase.ExamPhase)
            {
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
                new DialogueLine("YOU", "Wait... TODAY is the Final Exam?! Oh my god... I didn't study a SINGLE page!!"),
                new DialogueLine("YOU", "I can't fail this. If I fail this paper, I'm completely done for..."),
                new DialogueLine("YOU", "Okay, breathe! The Exam Hall stays locked for 4 minutes before the bell rings."),
                new DialogueLine("YOU", "Let's improvise! Check the Teacher's Room, Principal's Office, Library, Science Lab, Lounge — gather every cheating edge I can before the bell!")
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
            PrepTimeRemaining = 0f;
            TriggerPrepBellRush();
        }

        private void TriggerPrepBellRush()
        {
            BellRushRemaining = bellRushDurationSeconds;
            SetPhase(GamePhase.BellRush);

            AudioManager.Instance?.PlayBell();
            LockExamHallForPrep(false);

            // Auto-swing Exam Hall double doors slightly open so player sees it's open
            foreach (var d in examHallDoors)
            {
                if (d != null && !d.IsOpen) d.ForceOpen();
            }

            DialogueUI.Instance?.ShowInnerThought(
                "YOU",
                "THE BELL!! The Exam Hall is open — SPRINT to the North end of the corridor before the doors lock!",
                5.0f
            );
        }

        public void OnPlayerEnteredExamHall()
        {
            if (CurrentPhase != GamePhase.BellRush) return;

            SetPhase(GamePhase.SeatingCutscene);
            string seat = CheatInventory.Instance != null ? CheatInventory.Instance.AssignedSeatCode : "A1";
            bool swapped = CheatInventory.Instance != null && CheatInventory.Instance.Has(CheatTool.SeatingChartSwapped);

            CutsceneManager.Instance.PlaySeatingCutscene(seat, swapped, BeginExamPhase);
        }

        private void BeginExamPhase()
        {
            ExamTimeRemaining = examDurationSeconds;
            CheatInventory.Instance?.ResetExamConsumablesOnly();

            // Close Exam Hall doors behind player
            foreach (var d in examHallDoors)
            {
                if (d != null && d.IsOpen) d.ForceClose();
            }

            SetPhase(GamePhase.ExamPhase);
            AudioManager.Instance?.PlayBGM(true);
            ExamPhaseController.Instance?.BeginExam(CheatInventory.Instance.AssignedSeatCode);

            DialogueUI.Instance?.ShowInnerThought(
                "INVIGILATOR",
                "Pens ready! You have 2 MINUTES. Keep your eyes strictly on your OWN paper!",
                4.2f
            );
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

        public void RetryExamPhaseOnly()
        {
            ResultsReportCardUI.Instance?.Hide();
            ExamPhaseController.Instance?.CleanupExamState();
            BeginExamPhase();
        }

        public void RestartFullRun()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void DebugJumpToPrep()
        {
            DialogueUI.Instance?.HideImmediate();
            CutsceneManager.Instance?.HideImmediate();
            SetPhase(GamePhase.PrepPhase);
        }

        public void DebugJumpToExamAllCheats()
        {
            DialogueUI.Instance?.HideImmediate();
            CutsceneManager.Instance?.HideImmediate();
            if (CheatInventory.Instance != null)
            {
                CheatInventory.Instance.Unlock(CheatTool.SeatingChartSwapped);
                CheatInventory.Instance.Unlock(CheatTool.PrincipalExamPeek);
                CheatInventory.Instance.Unlock(CheatTool.LibraryRippedPage);
                CheatInventory.Instance.Unlock(CheatTool.ScienceLabUVInk);
                CheatInventory.Instance.Unlock(CheatTool.LoungePrankRemote);
                CheatInventory.Instance.Unlock(CheatTool.Class102WaterBottle);
                CheatInventory.Instance.Unlock(CheatTool.WashroomCalmNerves);
            }
            BeginExamPhase();
        }

        public bool IsPlayerMovementAllowed()
        {
            if (CurrentPhase != GamePhase.PrepPhase && CurrentPhase != GamePhase.BellRush)
                return false;
            if (IsCursorNeededForUI())
                return false;
            return true;
        }

        public bool IsCursorNeededForUI()
        {
            if (CurrentPhase == GamePhase.IntroCutscene ||
                CurrentPhase == GamePhase.OpeningDialogue ||
                CurrentPhase == GamePhase.SeatingCutscene ||
                CurrentPhase == GamePhase.GameOver)
                return true;

            if (DialogueUI.Instance != null && DialogueUI.Instance.IsModalActive)
                return true;
            if (SeatingChartUI.Instance != null && SeatingChartUI.Instance.IsOpen)
                return true;

            return false;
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
            {
                if (d == null) continue;
                d.SetPrepLocked(locked);
            }
        }
    }
}
