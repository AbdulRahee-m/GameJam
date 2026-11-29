using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ExamPanic.Interaction;
using ExamPanic.NPC;

namespace ExamPanic.Gameplay
{
    public enum ExamAction
    {
        Idle,
        Writing,
        PeekingLeft,
        PeekingRight,
        CribSheet,
        UVPenlight,
        WaterBottle,
        ActInnocent,
        TippingToKai,
        ReadingBook,  // textbook from under the desk, open in your lap - fully visible
        MirrorFocus,  // peering into a placed compact mirror across the room
        AnswerKeyHeist // sneaking a read of the front-desk answer key while teacher is distracted!
    }

    public enum KaiFavorState
    {
        NotYetOffered,
        RequestActive,
        FavorReady,
        FavorSpent
    }

    /// <summary>
    /// Complete Phase 2 Exam Controller (Solo Build Plan):
    /// - Single 5x20-mark scoring model: Sources -> unwrittenMemory; Writing [SPACE] -> writtenMarks (blank writing = 0!)
    /// - Two authored scenarios (Mixed Papers & Silent Hall) drawn live on the 3D exam sheet
    /// - Maya page-flip cadence (guaranteed safe opening 10s!), Kai desk note & pencil-case distraction [F]
    /// - Early Hand-In [ENTER] once the score clears the fail ceiling
    /// - Signature 30-Second Washroom Pass [H]: Stand up, walk real corridor/doors, hold [E] at Mirror 2/3, stow note, return to chair!
    /// </summary>
    public class ExamPhaseController : MonoBehaviour
    {
        public static ExamPhaseController Instance { get; private set; }

        public ExamPaperDeal ActiveDeal { get; private set; }
        public int ActiveBlockIndex { get; private set; }
        public ExamBlockState CurrentBlock => (ActiveDeal != null && ActiveBlockIndex >= 0 && ActiveBlockIndex < ExamPaperDeal.BlockCount) ? ActiveDeal.Blocks[ActiveBlockIndex] : null;

        public float ExamScorePercent => ActiveDeal != null ? ActiveDeal.TotalWrittenMarks : 0f;
        public float MemoryBuffer => CurrentBlock != null ? Mathf.Clamp01(CurrentBlock.unwrittenMemory / ExamPaperDeal.MarksPerBlock) : 0f;
        public float SuspicionPercent { get; private set; }
        public ExamAction CurrentAction { get; private set; } = ExamAction.Idle;
        public KaiFavorState KaiState { get; private set; } = KaiFavorState.NotYetOffered;
        public int KaiAskedBlockIndex { get; private set; } = -1;

        public bool MayaPageExposed { get; private set; } = true;
        public string NeighborFeedbackText { get; private set; } = "";
        public bool PaperHasInkBlot { get; private set; }

        // 30-Second Washroom Pass State
        public bool PassAlreadyUsed { get; private set; }
        public float PassTimeRemaining { get; private set; }
        public bool PassOverdueTriggered { get; private set; }
        public bool IsHoldingExposedMirrorNote { get; private set; }
        public float MirrorReadProgress { get; private set; }
        public bool CanReadMirror2 => !mirrorRevokedByTeacher && (!mirror1Memorized || (!mirror2Memorized && !HasMirror3Access));
        public bool CanReadMirror3 => !mirrorRevokedByTeacher && HasMirror3Access && !mirror2Memorized;
        private bool HasMirror3Access => CheatInventory.Instance != null && CheatInventory.Instance.HasMirror3Clue;

        public bool IsVisiblyCheating =>
            CurrentAction == ExamAction.PeekingLeft ||
            CurrentAction == ExamAction.PeekingRight ||
            CurrentAction == ExamAction.CribSheet ||
            CurrentAction == ExamAction.UVPenlight ||
            CurrentAction == ExamAction.TippingToKai ||
            CurrentAction == ExamAction.ReadingBook ||
            CurrentAction == ExamAction.MirrorFocus ||
            CurrentAction == ExamAction.AnswerKeyHeist;

        public bool IsSeated => GameFlowManager.Instance != null &&
                                GameFlowManager.Instance.CurrentPhase == GamePhase.ExamPhase &&
                                GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.Seated;

        public bool IsAway => GameFlowManager.Instance != null &&
                              GameFlowManager.Instance.CurrentPhase == GamePhase.ExamPhase &&
                              (GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom ||
                               GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.ReturningToSeat);

        public bool IsRequestingPass => GameFlowManager.Instance != null &&
                                        GameFlowManager.Instance.CurrentPhase == GamePhase.ExamPhase &&
                                        GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.RequestingPass;

        /// <summary>Uninterrupted seconds of [SPACE] needed to commit one ticked answer to the sheet.</summary>
        public const float WriteSecondsPerAnswer = 1.35f;

        private bool examRunning;
        private bool caughtSequenceRunning;
        public bool IsCaughtSequenceRunning => caughtSequenceRunning;
        private bool warningTriggered;
        private int warningCount;

        /// <summary>Warnings so far this exam. The HUD needs it to preview an S honestly.</summary>
        public int WarningCount => warningCount;
        private int timesPeeked;
        private int closeCalls;
        private float peakSuspicion;
        private float examElapsed;
        private float focusGuardTimer;
        private ExamAction lastFrameAction;

        // Track source attribution for honest Report Card lines
        private readonly HashSet<int> bottleMemBlocks = new HashSet<int>();
        private readonly HashSet<int> libraryMemBlocks = new HashSet<int>();

        // Washroom excursion internals
        private bool mirror1Memorized;
        private bool mirror2Memorized;
        private bool mirrorRevokedByTeacher;
        private float mirrorHoldTimer;
        private float noteStowTimer;
        private float passTickSoundTimer;
        private bool passExcusePending;
        private float passApprovalDelay;
        private bool passApprovalReady;
        private string passRequestFeedback = "";
        public string PassRequestFeedback => passRequestFeedback;

        // Kai trade timer
        private float kaiShareProgress;

        // Plan v3 Social Cheats, Sneezer, Tap Code, Spot Check, Answer-Key Heist & Washroom Argument!
        private float sneezerCooldown = 22f;
        private bool sneezerTelegraphActive;
        private float sneezerTelegraphTimer;
        private bool spotCheckFired;
        private float heistProgress;
        private int typoChallengesUsed;
        private readonly HashSet<int> usedPassExcuses = new HashSet<int>();
        private int passRefusalCount;
        private bool tapCodeListening;
        private float tapCodeTimer;
        private int tapCodeRemainingTaps;
        private float betrayalCooldown;

        /// <summary>
        /// Shared by [G] and [T]. Both are the same classmate sticking their neck out, so they draw
        /// on one pool of three favours and cannot be fired back to back.
        /// </summary>
        private const float BribeRequestCooldownSeconds = 20f;
        private float bribeRequestCooldown;

        /// <summary>Seconds until the bribed classmate will risk looking your way again.</summary>
        public float BribeRequestCooldown => Mathf.Max(0f, bribeRequestCooldown);

        // Scene refs & camera rig
        private Transform playerTransform;
        private CharacterController playerCC;
        private Camera mainCam;
        private Vector3 baseSeatCamPos;
        private Vector3 assignedDeskPos;
        private bool sittingNextToMaya;
        private bool isSeatA1;

        private float lookYaw;
        private float lookPitch = 15f;
        private float curLeanX;
        private float curRollZ;
        private float curFov = 60f;
        private float shakeTimer;
        private float shakeAmp;
        private float heartbeatTimer;
        private float rustleCooldown;
        private float bottleWatchTimer;

        // 3D Desk & Hand Props
        private GameObject examPropsRoot;
        private Texture2D examPaperTex;
        private int lastDrawnInkLines;
        private Transform pencilTr;
        private Transform cribSheetTr;
        private Transform uvWristTr;
        private Light uvLight;
        private Transform bottleTr;
        private GameObject mirrorNoteHandProp;

        /// <summary>Every exam-hall NPC we relocated this run, with where to put it back.</summary>
        private readonly List<KeyValuePair<GameObject, Vector3>> movedSeatNpcs =
            new List<KeyValuePair<GameObject, Vector3>>();

        /// <summary>Live mapping from current Exam Hall seat code to the 3D classmate sitting there.</summary>
        private readonly Dictionary<string, GameObject> activeSeatNpcs =
            new Dictionary<string, GameObject>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        public void BeginExam(string seatCode, ExamPaperDeal deal)
        {
            GameObject pObj = GameObject.FindWithTag("Player");
            if (pObj == null)
            {
                // Silently returning here leaves examRunning false, which kills every exam key at once.
                Debug.LogError("[ExamPanic] BeginExam: nothing in the scene is tagged 'Player', so the exam " +
                               "cannot start and no desk input will respond.");
                return;
            }
            playerTransform = pObj.transform;
            playerCC = pObj.GetComponent<CharacterController>();
            mainCam = pObj.GetComponentInChildren<Camera>();

            ActiveDeal = deal;
            ActiveBlockIndex = 0;

            isSeatA1 = seatCode == "A1";
            sittingNextToMaya = !isSeatA1;
            assignedDeskPos = StudentRegistry.GetDeskWorldPos(seatCode);

            ApplyExamHallSeating(seatCode);
            ExamDeskMirrors.SyncToInventory();

            // Apply the Principal 25-mark head start as two whole blocks (2 x 12.5) if earned!
            CheatInventory inv = CheatInventory.Instance;
            if (inv != null && inv.Has(CheatTool.PrincipalExamPeek) && ActiveDeal != null)
            {
                ActiveDeal.Blocks[0].writtenMarks = ExamPaperDeal.MarksPerBlock;
                ActiveDeal.Blocks[1].writtenMarks = ExamPaperDeal.MarksPerBlock;
                ActiveDeal.Blocks[1].unwrittenMemory = 0f;
                ActiveBlockIndex = 2;
                if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.UsedPrincipalBonus = true;
            }

            // Reset runtime state
            SuspicionPercent = 0f;
            warningTriggered = false;
            warningCount = 0;
            timesPeeked = 0;
            closeCalls = 0;
            peakSuspicion = 0f;
            examElapsed = 0f;
            bottleWatchTimer = 0f;
            caughtSequenceRunning = false;
            CurrentAction = ExamAction.Idle;
            lastFrameAction = ExamAction.Idle;
            KaiState = KaiFavorState.NotYetOffered;
            KaiAskedBlockIndex = -1;
            kaiShareProgress = 0f;
            MayaPageExposed = true;
            NeighborFeedbackText = "";
            PaperHasInkBlot = (deal != null && deal.Seed % 2 == 0);

            PassAlreadyUsed = false;
            PassTimeRemaining = 30f;
            PassOverdueTriggered = false;
            IsHoldingExposedMirrorNote = false;
            mirror1Memorized = false;
            mirror2Memorized = false;
            mirrorRevokedByTeacher = false;
            mirrorHoldTimer = 0f;
            noteStowTimer = 0f;
            passApprovalDelay = 0f;
            passApprovalReady = false;
            passRequestFeedback = "";

            bottleMemBlocks.Clear();
            libraryMemBlocks.Clear();
            usedPassExcuses.Clear();
            passRefusalCount = 0;
            typoChallengesUsed = 0;
            sneezerCooldown = 21f;
            sneezerTelegraphActive = false;
            spotCheckFired = false;
            heistProgress = 0f;
            tapCodeListening = false;
            betrayalCooldown = 0f;
            bribeRequestCooldown = 0f;

            SeatPlayerAtDeskTransform();
            BuildFirstPersonDeskAndCheatProps();
            StartInvigilatorAI();

            // During Exam Phase, Chloe (NPC_Washroom_Sink) is taking the exam — hide her from the Washroom
            // so Mirror 2 & Washroom pass animations NEVER overlap or block the player's view!
            SetWashroomNpcVisible(false);

            examRunning = true;
        }

        private GameObject cachedWashroomNpc;

        private void SetWashroomNpcVisible(bool visible)
        {
            if (cachedWashroomNpc == null)
                cachedWashroomNpc = GameObject.Find("NPC_Washroom_Sink");
            if (cachedWashroomNpc != null)
                cachedWashroomNpc.SetActive(visible);
        }

        private void SeatPlayerAtDeskTransform()
        {
            if (playerCC != null) playerCC.enabled = false;
            playerTransform.position = new Vector3(assignedDeskPos.x, 0f, assignedDeskPos.z - 0.62f);
            playerTransform.rotation = Quaternion.identity;

            lookYaw = 0f;
            lookPitch = 15f;
            curLeanX = 0f;
            curRollZ = 0f;
            curFov = 60f;
            baseSeatCamPos = new Vector3(0f, 1.32f, 0.08f);
            if (mainCam != null)
            {
                mainCam.transform.localPosition = baseSeatCamPos;
                mainCam.transform.localRotation = Quaternion.Euler(lookPitch, lookYaw, 0f);
                mainCam.fieldOfView = 60f;
            }
            if (examPropsRoot != null) examPropsRoot.SetActive(true);
            if (mirrorNoteHandProp != null) mirrorNoteHandProp.SetActive(false);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            focusGuardTimer = 0.25f;
        }

        public void CleanupExamState()
        {
            examRunning = false;
            caughtSequenceRunning = false;
            IsHoldingExposedMirrorNote = false;
            if (examPropsRoot != null) Destroy(examPropsRoot);
            if (mirrorNoteHandProp != null) Destroy(mirrorNoteHandProp);
            if (examPaperTex != null) Destroy(examPaperTex);
            if (InvigilatorAI.Instance != null) InvigilatorAI.Instance.StopExamPatrol();
            SetWashroomNpcVisible(true);
            for (int i = movedSeatNpcs.Count - 1; i >= 0; i--)
                if (movedSeatNpcs[i].Key != null)
                    movedSeatNpcs[i].Key.transform.position = movedSeatNpcs[i].Value;
            movedSeatNpcs.Clear();
            activeSeatNpcs.Clear();
            if (mainCam != null) mainCam.fieldOfView = 60f;
            if (playerCC != null) playerCC.enabled = true;
        }

        public void TriggerCameraShake(float duration, float amplitude)
        {
            shakeTimer = Mathf.Max(shakeTimer, duration);
            shakeAmp = Mathf.Max(shakeAmp, amplitude);
        }

        public void OnExamTimerExpired()
        {
            if (!examRunning || caughtSequenceRunning) return;

            // Priority rule: Confirmed catch > Reseated > Bell Collection!
            if (IsAway)
            {
                if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.AbsentAtBell = true;
                CompleteExam(passed: false, caught: false, caughtWithMirror: false, absentAtBell: true);
                return;
            }

            CompleteExam(passed: ExamPaperDeal.IsPassingScore(ExamScorePercent), caught: false, caughtWithMirror: false, absentAtBell: false);
        }

        private void Update()
        {
            if (!examRunning || caughtSequenceRunning) return;
            if (GameFlowManager.Instance != null && GameFlowManager.Instance.IsClockPaused) return;
            if (PauseMenuUI.Instance != null && PauseMenuUI.Instance.IsOpen) return;

            float dt = Time.deltaTime;
            examElapsed += dt;
            if (focusGuardTimer > 0f) focusGuardTimer -= dt;

            // Maya's predictable page-flip cadence: GUARANTEED exposed for first 12 seconds, then 8.5s open / 3.0s covered!
            if (examElapsed < 12.0f)
                MayaPageExposed = true;
            else
                MayaPageExposed = ((examElapsed - 12.0f) % 11.5f) < 8.5f;

            // Dispatch by current Exam Substate!
            if (IsRequestingPass)
            {
                UpdatePassRequestDialog(dt);
                AnimateCameraAndDeskProps();
                return;
            }

            if (IsAway)
            {
                UpdateWashroomPassExcursion(dt);
                return;
            }

            // --- SEATED EXAM LOOP ---
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            // Head down over the question paper: the clock and the invigilator keep going, but you
            // cannot peek, write or watch the room until you close it. That blindness IS the cost.
            bool paperOpen = ExamPaperUI.Instance != null && ExamPaperUI.Instance.IsOpen;

            if (!paperOpen && mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                focusGuardTimer = 0.25f; // Browser focus click can NEVER also hand in or trigger a choice!
            }

            // The under-desk textbook or placed compact mirror is open — plainly visible cheating!
            bool bookOpen = TheoryBookReader.Instance != null && TheoryBookReader.Instance.IsOpenAtDesk;
            bool mirrorOpen = MirrorFocusUI.Instance != null && MirrorFocusUI.Instance.IsOpen;

            if (bookOpen)
            {
                if (CurrentAction != ExamAction.ReadingBook)
                {
                    AbandonPartialWrite();
                    timesPeeked++;
                    AudioManager.Instance?.PlayPaperRustle();
                }
                CurrentAction = ExamAction.ReadingBook;
                lastFrameAction = ExamAction.ReadingBook;
            }
            else if (mirrorOpen)
            {
                if (CurrentAction != ExamAction.MirrorFocus)
                {
                    AbandonPartialWrite();
                    timesPeeked++;
                }
                CurrentAction = ExamAction.MirrorFocus;
                lastFrameAction = ExamAction.MirrorFocus;
            }
            else if (paperOpen)
            {
                if (CurrentAction != ExamAction.Idle)
                {
                    AbandonPartialWrite();
                    CurrentAction = ExamAction.Idle;
                    lastFrameAction = ExamAction.Idle;
                }
            }
            else
            {
                HandleSeatedLook(mouse);
                HandleSeatedExamInput(kb, mouse, dt);
            }

            UpdatePlanV3ExamSystems(dt);
            UpdateKaiOfferTrigger();
            SimulateCheatingAndSuspicion(dt);
            AnimateCameraAndDeskProps();
            UpdateLiveExamSheetInk();
        }

        // ==================== SEATED CONTROLS & PICK-THEN-WRITE SCORING ====================

        private void HandleSeatedLook(Mouse mouse)
        {
            if (mouse == null || Cursor.lockState != CursorLockMode.Locked) return;
            Vector2 d = mouse.delta.ReadValue();
            d.x = Mathf.Clamp(d.x, -70f, 70f);
            d.y = Mathf.Clamp(d.y, -70f, 70f);

            lookYaw   = Mathf.Clamp(lookYaw + d.x * 0.14f, -82f, 82f);
            lookPitch = Mathf.Clamp(lookPitch - d.y * 0.14f, -42f, 56f);
        }

        private void HandleSeatedExamInput(Keyboard kb, Mouse mouse, float dt)
        {
            if (kb == null) return;
            CheatInventory inv = CheatInventory.Instance;

            // [P] Pick up the question paper and tick your answers
            if (kb.pKey.wasPressedThisFrame && focusGuardTimer <= 0f)
            {
                OpenExamPaper();
                return;
            }

            // [B] Ease the textbook out from under the desk. Visible cheating the whole time.
            if (kb.bKey.wasPressedThisFrame && focusGuardTimer <= 0f)
            {
                OpenUnderDeskBook();
                return;
            }

            // [M] Peer into placed Compact Mirrors (focus minigame!)
            if (kb.mKey.wasPressedThisFrame && focusGuardTimer <= 0f)
            {
                MirrorFocusUI.Instance?.Open();
                return;
            }

            // [G] Signal bribed classmate to angle their answer sheet toward you!
            if (kb.gKey.wasPressedThisFrame && focusGuardTimer <= 0f)
            {
                TryUseBribedGenius();
                return;
            }

            // [T] Pencil Tap Code with bribed neighbour (count audible taps by ear!)
            if (kb.tKey.wasPressedThisFrame && focusGuardTimer <= 0f)
            {
                TryTriggerTapCode();
                return;
            }

            // [TAB] Switch to next incomplete question block
            if (kb.tabKey.wasPressedThisFrame)
                SelectNextIncompleteBlock(true);

            // [ENTER] Explicit Hand-In once the paper is out of F territory!
            if (kb.enterKey.wasPressedThisFrame && focusGuardTimer <= 0f && ExamPaperDeal.IsPassingScore(ExamScorePercent))
            {
                if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.HandedInEarly = true;
                CompleteExam(passed: true, caught: false, caughtWithMirror: false, absentAtBell: false);
                return;
            }

            // [H] Raise Hand for the 30-Second Washroom Pass!
            if (kb.hKey.wasPressedThisFrame)
            {
                TryOpenWashroomPassRequest();
                return;
            }

            // [F] Single visible desk interaction: Help Kai OR Call Kai's Pencil-Case Distraction!
            if (kb.fKey.wasPressedThisFrame && KaiState == KaiFavorState.FavorReady)
            {
                TriggerKaiPencilCaseDistraction();
                return;
            }

            // [3] Cabinet Prank Remote (if owned from School Run!)
            if (kb.digit3Key.wasPressedThisFrame && inv != null && inv.ConsumeDistractionCharge())
            {
                AudioManager.Instance?.PlayPrankAlarm();
                TriggerCameraShake(0.18f, 0.04f);
                InvigilatorAI.Instance?.TriggerDistraction(new Vector3(-3.8f, 0f, 36.6f), "WHAT IS THAT RINGTONE?! Whose phone is in the back cabinet?!");
            }

            ExamAction next = ExamAction.Idle;

            if (kb.kKey.isPressed && InvigilatorAI.Instance != null && InvigilatorAI.Instance.IsDistracted)
                next = ExamAction.AnswerKeyHeist;
            else if (kb.fKey.isPressed && KaiState == KaiFavorState.RequestActive)
                next = ExamAction.TippingToKai;
            else if (kb.sKey.isPressed || (mouse != null && mouse.rightButton.isPressed))
                next = ExamAction.ActInnocent;
            else if (kb.digit1Key.isPressed && inv != null && inv.Has(CheatTool.LibraryRippedPage) && !inv.CribSheetSpent)
                next = ExamAction.CribSheet;
            else if (kb.digit2Key.isPressed && inv != null && inv.UVCribWritten && !inv.UVCribSpent)
                next = ExamAction.UVPenlight;
            else if (kb.digit4Key.isPressed && inv != null && inv.Has(CheatTool.Class102WaterBottle))
                next = ExamAction.WaterBottle;
            else if (kb.aKey.isPressed || kb.qKey.isPressed)
                next = ExamAction.PeekingLeft;
            else if (kb.dKey.isPressed || kb.eKey.isPressed)
                next = ExamAction.PeekingRight;
            else if (kb.spaceKey.isPressed || (mouse != null && mouse.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked && focusGuardTimer <= 0f))
                next = ExamAction.Writing;

            if (next != lastFrameAction)
            {
                bool startedCheat = next == ExamAction.PeekingLeft || next == ExamAction.PeekingRight ||
                                    next == ExamAction.CribSheet || next == ExamAction.UVPenlight ||
                                    next == ExamAction.WaterBottle;
                if (startedCheat) timesPeeked++;

                if (next == ExamAction.CribSheet)
                {
                    AudioManager.Instance?.PlayPaperRustle();
                    float noiseR = (CurrentBlock != null && CurrentBlock.question.isSilentSection) ? 8.5f : 4.8f;
                    InvigilatorAI.Instance?.NotifyNoiseHeard(assignedDeskPos, noiseR);
                }

                bool hidFromCheat = (lastFrameAction == ExamAction.CribSheet || lastFrameAction == ExamAction.PeekingLeft || lastFrameAction == ExamAction.PeekingRight) &&
                                    (next == ExamAction.Writing || next == ExamAction.ActInnocent || next == ExamAction.Idle);
                if (hidFromCheat && InvigilatorAI.Instance != null && InvigilatorAI.Instance.IsWatchingPlayer && SuspicionPercent >= 35f)
                {
                    closeCalls++;
                    if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.CloseCalls = closeCalls;
                }

                // Stopping mid-answer scrubs the half-written line - the answer does not partially count.
                if (lastFrameAction == ExamAction.Writing && next != ExamAction.Writing)
                    AbandonPartialWrite();

                lastFrameAction = next;
            }

            CurrentAction = next;
        }

        private void SimulateCheatingAndSuspicion(float dt)
        {
            if (CurrentBlock == null) return;

            InvigilatorAI ai = InvigilatorAI.Instance;
            bool watched = ai != null && ai.IsWatchingPlayer;
            float watchMult = ai != null ? Mathf.Max(0.45f, ai.WatchIntensity) : 0.5f;
            float calmMult = CheatInventory.Instance != null ? CheatInventory.Instance.SuspicionMultiplier : 1.0f;
            CheatInventory inv = CheatInventory.Instance;

            NeighborFeedbackText = "";

            // 1. STRICT MEMORY-TO-INK SCORING (Blank writing = ZERO marks!)
            switch (CurrentAction)
            {
                case ExamAction.Writing:
                {
                    // Pick-then-write: you ink the box you ticked in the paper UI [P]. Writing takes
                    // WriteSecondsPerAnswer of uninterrupted [SPACE] - let go early and the half-formed
                    // answer is scrubbed, which is what makes the invigilator's turns actually cost you.
                    if (CurrentBlock.IsInked)
                    {
                        NeighborFeedbackText = $"Question {ActiveBlockIndex + 1} is already written. [TAB] for the next one.";
                        SelectNextIncompleteBlock(false);
                    }
                    else if (!CurrentBlock.HasSelection)
                    {
                        NeighborFeedbackText = "Nothing ticked for this question! Open the paper with [P] and choose an answer first.";
                    }
                    else
                    {
                        CurrentBlock.inkProgress += dt / WriteSecondsPerAnswer;

                        if (GameFlowManager.Instance != null)
                        {
                            if (GameFlowManager.Instance.Ledger.TimeToFirstInk < 0f)
                                GameFlowManager.Instance.Ledger.TimeToFirstInk = examElapsed;
                            if (bottleMemBlocks.Contains(ActiveBlockIndex))
                                GameFlowManager.Instance.Ledger.UsedBottleInk = true;
                            if (libraryMemBlocks.Contains(ActiveBlockIndex))
                                GameFlowManager.Instance.Ledger.UsedLibraryInk = true;
                        }

                        if (CurrentBlock.inkProgress >= 1f)
                        {
                            bool wasRight = CurrentBlock.selectedBox == CurrentBlock.question.playerBox;
                            CurrentBlock.CommitInk();
                            AudioManager.Instance?.PlayDialogueBlip();
                            SchoolAtmosphereAndVFX.Instance?.BurstInkSplash(assignedDeskPos + new Vector3(0f, 0.85f, 0f));

                            // The sheet never tells you whether you were right - only the report card does.
                            NeighborFeedbackText = wasRight || !CurrentBlock.IsAnswerKnown
                                ? $"Question {ActiveBlockIndex + 1} written down."
                                : $"Question {ActiveBlockIndex + 1} written down... that is not what you memorised.";

                            SelectNextIncompleteBlock(false);
                        }
                    }
                    break;
                }

                case ExamAction.PeekingRight:
                {
                    // Right neighbor = Maya (B3) at B2, or Sam (A2) at A1!
                    bool matches = CurrentBlock.question.primarySeatSource == NeighborSourceSide.MayaRight;
                    if (!matches)
                    {
                        NeighborFeedbackText = $"MAYA'S PAGE MISMATCH! Her booklet is open to another section — check KAI on LEFT [A]!";
                    }
                    else if (!MayaPageExposed)
                    {
                        NeighborFeedbackText = "Maya's arm is covering her corner — wait 2s for her page flip!";
                    }
                    else
                    {
                        // v6 Responsive ~1.4s Eye-Focus peeking rate (shows live angled Maya/Sam sheet via NeighborPeekOverlayUI!)
                        float rate = sittingNextToMaya ? 8.8f : 6.8f;
                        AddUnwrittenMemory(ActiveBlockIndex, dt * rate);
                        bool focused = CurrentBlock.IsAnswerKnown;
                        string seatNow = CheatInventory.Instance != null ? CheatInventory.Instance.AssignedSeatCode : "B2";
                        StudentProfile rightNbr = StudentRegistry.Instance != null ? StudentRegistry.Instance.GetRightNeighbor(seatNow) : null;
                        string who = rightNbr != null ? rightNbr.Name : (sittingNextToMaya ? "Maya" : "Tessa");
                        NeighborFeedbackText = focused
                            ? $"Peeked {who}: \"{CurrentBlock.question.correctValue}\" logged! Open [P] to tick it."
                            : $"Focusing on {who}'s exam sheet...";
                    }
                    break;
                }

                case ExamAction.PeekingLeft:
                {
                    if (isSeatA1)
                    {
                        NeighborFeedbackText = "Solid classroom wall on your left! Lean RIGHT [D] or use a Cheat Tool!";
                    }
                    else
                    {
                        bool matches = CurrentBlock.question.primarySeatSource == NeighborSourceSide.LeftNeighbor;
                        if (matches)
                        {
                            AddUnwrittenMemory(ActiveBlockIndex, dt * 7.5f);
                            bool focused = CurrentBlock.IsAnswerKnown;
                            NeighborFeedbackText = focused
                                ? $"Peeked Kai: \"{CurrentBlock.question.correctValue}\" logged! Open [P] to tick it."
                                : "Focusing on Kai's exam sheet...";
                        }
                        else
                        {
                            NeighborFeedbackText = "Kai's sheet has a different section — lean RIGHT [D] to check Maya!";
                        }
                    }
                    break;
                }

                case ExamAction.CribSheet:
                {
                    // Auto-select matching incomplete block from Library Crib!
                    int matchBlock = FindMatchingToolBlock(inv.LibraryBlockIndex1, inv.LibraryBlockIndex2);
                    if (matchBlock >= 0)
                    {
                        ActiveBlockIndex = matchBlock;
                        AddUnwrittenMemory(matchBlock, dt * 5.0f);
                        libraryMemBlocks.Add(matchBlock);
                        NeighborFeedbackText = $"Library Note (Question {matchBlock + 1}): {ActiveDeal.Blocks[matchBlock].question.clueText}";
                    }
                    else
                    {
                        inv.SpendCribSheet();
                        NeighborFeedbackText = "Nothing left on the ripped page worth reading. Tuck it away.";
                    }

                    rustleCooldown -= dt;
                    if (rustleCooldown <= 0f)
                    {
                        rustleCooldown = CurrentBlock.question.isSilentSection ? 0.9f : 1.6f;
                        AudioManager.Instance?.PlayPaperRustle();
                        float noiseR = CurrentBlock.question.isSilentSection ? 8.5f : 4.8f;
                        ai?.NotifyNoiseHeard(assignedDeskPos, noiseR);
                    }
                    break;
                }

                case ExamAction.UVPenlight:
                {
                    // Only what you actually wrote on your arm at the washroom mirror, and only
                    // until it is all transferred — then the ink is smudged and gone.
                    int uvBlock = FindFirstUnfinished(inv.UVCribBlocks);
                    if (uvBlock >= 0)
                    {
                        ActiveBlockIndex = uvBlock;
                        AddUnwrittenMemory(uvBlock, dt * 4.0f);
                        NeighborFeedbackText = $"UV ink on your arm (Question {uvBlock + 1}): {ActiveDeal.Blocks[uvBlock].question.clueText}";
                    }
                    else
                    {
                        inv.SpendUVCrib();
                        NeighborFeedbackText = "Everything you wrote on your arm is on the paper. The ink is spent.";
                    }
                    break;
                }

                case ExamAction.WaterBottle:
                {
                    int bIdx = inv != null ? inv.BottleBlockIndex : -1;
                    if (bIdx >= 0 && bIdx < ExamPaperDeal.BlockCount && !ActiveDeal.Blocks[bIdx].IsComplete)
                    {
                        ActiveBlockIndex = bIdx;
                        AddUnwrittenMemory(bIdx, dt * 4.2f);
                        bottleMemBlocks.Add(bIdx);
                        NeighborFeedbackText = $"Kai's Bottle Strip (Question {bIdx + 1}): {ActiveDeal.Blocks[bIdx].question.clueText}";
                    }
                    else
                    {
                        NeighborFeedbackText = "Kai's bottle answer is already written on your paper!";
                    }
                    break;
                }

                case ExamAction.TippingToKai:
                {
                    kaiShareProgress += dt;
                    NeighborFeedbackText = $"Tipping Q{KaiAskedBlockIndex + 1} to Kai... {Mathf.Clamp01(kaiShareProgress / 1.8f) * 100f:F0}%";
                    if (kaiShareProgress >= 1.8f)
                    {
                        KaiState = KaiFavorState.FavorReady;
                        if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.HelpedKaiAtDesk = true;
                        AudioManager.Instance?.PlayPickupSuccess();
                        DialogueUI.Instance?.ShowInnerThought("KAI", "Lifesaver! Tap F whenever you need me to drop my pencil case and pull Mr. Sterling away.", 3.8f);
                    }
                    break;
                }

                case ExamAction.AnswerKeyHeist:
                {
                    // Front-desk answer key heist: requires ~7.5s of stacked distraction; turning back = INSTANT CAUGHT!
                    if (ai != null && !ai.IsDistracted)
                    {
                        DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "WHAT ARE YOU DOING AT MY FRONT DESK?! ZERO TOLERANCE — EXPELLED!!", 3.6f);
                        StartCoroutine(RunCaughtDramaticRoutine(caughtWithMirrorNote: false));
                        return;
                    }
                    heistProgress += dt / 7.5f;
                    NeighborFeedbackText = $"HEIST! Reading Front-Desk Answer Key... {Mathf.Clamp01(heistProgress) * 100f:F0}% (Stack distractions!)";
                    if (heistProgress >= 1f)
                    {
                        heistProgress = 0f;
                        int granted = 0;
                        for (int i = 0; i < ExamPaperDeal.BlockCount && granted < 3; i++)
                        {
                            if (!ActiveDeal.Blocks[i].IsInked && !ActiveDeal.Blocks[i].IsAnswerKnown)
                            {
                                AddUnwrittenMemory(i, ExamPaperDeal.MarksPerBlock);
                                granted++;
                            }
                        }
                        AudioManager.Instance?.PlayPickupSuccess();
                        SchoolAtmosphereAndVFX.Instance?.BurstSparkles(new Vector3(0f, 1.3f, 45.1f));
                        DialogueUI.Instance?.ShowInnerThought("HEIST COMPLETE!", $"Memorized {granted} EXACT answers right off the Invigilator's front-desk key!! Open [P] to tick them!", 4.6f);
                    }
                    break;
                }
            }

            // 2. Suspicion Calculation
            float suspDelta = 0f;
            if (watched)
            {
                switch (CurrentAction)
                {
                    case ExamAction.CribSheet:
                        suspDelta = (CurrentBlock.question.isSilentSection ? 62f : 44f) * watchMult * calmMult;
                        break;
                    case ExamAction.PeekingLeft:
                    case ExamAction.PeekingRight:
                        suspDelta = 34f * watchMult * calmMult;
                        break;
                    case ExamAction.ReadingBook:
                        suspDelta = 46f * watchMult * calmMult;
                        break;
                    case ExamAction.MirrorFocus:
                        suspDelta = 38f * watchMult * calmMult;
                        break;
                    case ExamAction.TippingToKai:
                        suspDelta = 30f * watchMult * calmMult;
                        break;
                    case ExamAction.UVPenlight:
                        float dist = Vector3.Distance(ai.transform.position, assignedDeskPos);
                        suspDelta = (dist < 4.2f ? 22f : 5f) * watchMult * calmMult;
                        break;
                    case ExamAction.WaterBottle:
                        bottleWatchTimer += dt;
                        suspDelta = bottleWatchTimer > 2.2f ? 18f * watchMult * calmMult : 0f;
                        break;
                    case ExamAction.ActInnocent:
                        bottleWatchTimer = 0f;
                        suspDelta = -14f;
                        break;
                    case ExamAction.Writing:
                        bottleWatchTimer = 0f;
                        suspDelta = -6.5f;
                        break;
                    default:
                        bottleWatchTimer = 0f;
                        suspDelta = -3.0f;
                        break;
                }
            }
            else
            {
                bottleWatchTimer = 0f;
                suspDelta = CurrentAction == ExamAction.ActInnocent ? -15f : -7.5f;
            }

            SuspicionPercent = Mathf.Clamp(SuspicionPercent + suspDelta * dt, 0f, 100f);
            if (SuspicionPercent > peakSuspicion) peakSuspicion = SuspicionPercent;

            if (SuspicionPercent >= 42f)
            {
                heartbeatTimer -= dt;
                if (heartbeatTimer <= 0f)
                {
                    heartbeatTimer = Mathf.Lerp(0.85f, 0.34f, (SuspicionPercent - 42f) / 58f);
                    AudioManager.Instance?.PlayHeartbeat();
                }
            }

            // 50% First Warning Desk-Slam Strike! (Also triggers betrayal pressure on high-disciplinary bribed targets!)
            if (!warningTriggered && SuspicionPercent >= 50f)
            {
                warningTriggered = true;
                warningCount++;
                if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.TeacherWarnings = warningCount;
                ai?.TriggerWarningDeskSlam();
                CheckBribedTargetBetrayal("your warning strike");
            }

            if (SuspicionPercent >= 100f)
                StartCoroutine(RunCaughtDramaticRoutine(caughtWithMirrorNote: false));
            else if (ExamScorePercent >= 99.95f)
                CompleteExam(passed: true, caught: false, caughtWithMirror: false, absentAtBell: false);
        }

        /// <summary>Opens the question paper so the player can tick answers. Safe to call any time.</summary>
        public void OpenExamPaper()
        {
            if (!IsSeated || ActiveDeal == null) return;
            AbandonPartialWrite();
            AudioManager.Instance?.PlayPaperRustle();
            ExamPaperUI.Instance?.Open();
        }

        /// <summary>
        /// Open the textbook taped under the desk. Only possible if you carried it in rather than
        /// stashing it in the washroom. Reading it here is in plain sight.
        /// </summary>
        public void OpenUnderDeskBook()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (!IsSeated || inv == null || ActiveDeal == null) return;

            if (!inv.HasUnderDeskBook)
            {
                NeighborFeedbackText = inv.HasStashedBook
                    ? "Your book is hidden in the washroom, not here. Ask for the pass with [H]."
                    : "No book under this desk. You never smuggled one in.";
                return;
            }

            if (inv.UnderDeskBookSpent)
            {
                NeighborFeedbackText = "You have had your look. Taking it out again is pushing your luck too far.";
                return;
            }

            // Grabbing a book without checking the slip is a real risk, and this is where it bites.
            if (inv.UnderDeskBookTheoryId != ActiveDeal.TheoryId)
            {
                ExamTheory wrong = ExamTheoryBank.ById(inv.UnderDeskBookTheoryId);
                inv.SpendUnderDeskBook();
                NeighborFeedbackText = wrong != null
                    ? $"This is {wrong.professor}'s {wrong.displayName} textbook. Today's paper is {ActiveDeal.TheoryDisplayName}. Useless."
                    : "Wrong textbook. Nothing in here is on today's paper.";
                AudioManager.Instance?.PlayTeacherAlert();
                return;
            }

            if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.UsedStashedBook = true;
            TheoryBookReader.Instance?.Open(inv.UnderDeskBookTheoryId, atDesk: true);
            inv.SpendUnderDeskBook();
        }

        /// <summary>First listed block that still has no ink and no confirmed answer, or -1.</summary>
        private int FindFirstUnfinished(List<int> blocks)
        {
            if (blocks == null || ActiveDeal == null) return -1;
            foreach (int idx in blocks)
            {
                ExamBlockState b = ActiveDeal.BlockAt(idx);
                if (b != null && !b.IsInked && !b.IsAnswerKnown) return idx;
            }
            return -1;
        }

        /// <summary>A half-finished line is scrubbed out - partial writing never counts.</summary>
        private void AbandonPartialWrite()
        {
            if (ActiveDeal == null) return;
            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                ExamBlockState b = ActiveDeal.Blocks[i];
                if (b != null && !b.IsInked) b.inkProgress = 0f;
            }
        }

        /// <summary>Called by the paper UI when the player ticks a box. Re-ticking is free; inking is not.</summary>
        public void SetSelectedAnswer(int blockIdx, string box)
        {
            if (ActiveDeal == null || blockIdx < 0 || blockIdx >= ExamPaperDeal.BlockCount) return;
            ExamBlockState blk = ActiveDeal.Blocks[blockIdx];
            if (blk == null || blk.IsInked) return;

            blk.selectedBox = box;
            blk.inkProgress = 0f;
            ActiveBlockIndex = blkIndexClamped(blockIdx);
            AudioManager.Instance?.PlayDialogueBlip();
        }

        private int blkIndexClamped(int i) => Mathf.Clamp(i, 0, ExamPaperDeal.BlockCount - 1);

        /// <summary>How many ticked answers are still waiting to be written onto the sheet.</summary>
        public int PendingWriteCount
        {
            get
            {
                if (ActiveDeal == null) return 0;
                int n = 0;
                for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
                    if (ActiveDeal.Blocks[i] != null && ActiveDeal.Blocks[i].NeedsWriting) n++;
                return n;
            }
        }

        private int CountBlocks(System.Func<ExamBlockState, bool> predicate)
        {
            if (ActiveDeal == null) return 0;
            int n = 0;
            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                ExamBlockState b = ActiveDeal.Blocks[i];
                if (b != null && predicate(b)) n++;
            }
            return n;
        }

        private void AddUnwrittenMemory(int blockIdx, float amount)
        {
            if (ActiveDeal == null || blockIdx < 0 || blockIdx >= ExamPaperDeal.BlockCount) return;
            ExamBlockState blk = ActiveDeal.Blocks[blockIdx];
            blk.unwrittenMemory = Mathf.Min(ExamPaperDeal.MarksPerBlock, blk.unwrittenMemory + amount);
        }

        private int FindMatchingToolBlock(int b1, int b2)
        {
            if (b1 >= 0 && b1 < ExamPaperDeal.BlockCount)
            {
                ExamBlockState blk1 = ActiveDeal.Blocks[b1];
                if (blk1 != null && !blk1.IsInked && !blk1.IsAnswerKnown) return b1;
            }
            if (b2 >= 0 && b2 < ExamPaperDeal.BlockCount)
            {
                ExamBlockState blk2 = ActiveDeal.Blocks[b2];
                if (blk2 != null && !blk2.IsInked && !blk2.IsAnswerKnown) return b2;
            }
            return -1;
        }

        /// <summary>Point the paper at a specific question, for a cheat that chose it for you.</summary>
        public void FocusBlock(int idx)
        {
            if (ActiveDeal == null || idx < 0 || idx >= ExamPaperDeal.BlockCount) return;
            ActiveBlockIndex = idx;
        }

        private void SelectNextIncompleteBlock(bool wrap)
        {
            if (ActiveDeal == null) return;
            for (int step = 1; step <= ExamPaperDeal.BlockCount; step++)
            {
                int idx = (ActiveBlockIndex + step) % ExamPaperDeal.BlockCount;
                if (!ActiveDeal.Blocks[idx].IsComplete)
                {
                    ActiveBlockIndex = idx;
                    return;
                }
            }
        }

        private void UpdateKaiOfferTrigger()
        {
            if (KaiState != KaiFavorState.NotYetOffered) return;
            if (examElapsed < 10.5f || ExamScorePercent < 12f) return;
            if (InvigilatorAI.Instance != null && (InvigilatorAI.Instance.State == InvigilatorState.WarningSlam || InvigilatorAI.Instance.State == InvigilatorState.WarningMarch))
                return;

            // Find a block the player has ACTUALLY written marks on!
            int writtenIdx = -1;
            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                if (ActiveDeal.Blocks[i].writtenMarks >= ExamPaperDeal.MarksPerBlock * 0.4f) { writtenIdx = i; break; }
            }
            if (writtenIdx < 0) return;

            KaiAskedBlockIndex = writtenIdx;
            KaiState = KaiFavorState.RequestActive;
            if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.KaiRequestedBlock = writtenIdx;
            AudioManager.Instance?.PlayVoiceKaiExamFavor();

            bool helpedBottle = GameFlowManager.Instance != null && GameFlowManager.Instance.Ledger.SolvedKaiBottle;
            string line = helpedBottle
                ? $"Psst! I lent you my bottle label — let me see Question {writtenIdx + 1}? (Hold [F] to tip sheet for a pencil-case distraction!)"
                : $"Psst! What did you get for Question {writtenIdx + 1}? (Hold [F] to tip sheet — I'll owe you a pencil-case distraction!)";
            DialogueUI.Instance?.ShowInnerThought("KAI", line, 4.6f);
        }

        private void TriggerKaiPencilCaseDistraction()
        {
            KaiState = KaiFavorState.FavorSpent;
            if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.UsedKaiDistraction = true;
            AudioManager.Instance?.PlayPencilCaseCrash();
            TriggerCameraShake(0.22f, 0.06f);
            // Pulls teacher to far corner (X = -3.8, Z = 37.4) for 6.8 seconds!
            InvigilatorAI.Instance?.TriggerDistraction(new Vector3(-3.8f, 0f, 37.4f), "KAI! Pick up every single pen on that floor right now!");
            DialogueUI.Instance?.ShowInnerThought("KAI", "Go! Look while Mr. Sterling is over here!", 3.4f);
        }

        // ==================== 30-SECOND WASHROOM PASS ====================

        private void TryOpenWashroomPassRequest()
        {
            if (PassAlreadyUsed)
            {
                DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "You already used your one washroom pass for this exam!", 2.8f);
                return;
            }
            if (GameFlowManager.Instance != null && GameFlowManager.Instance.ExamTimeRemaining < 40f)
            {
                DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "Less than 40 seconds left — no hall passes during the final stretch!", 2.8f);
                return;
            }
            if (InvigilatorAI.Instance != null &&
                (InvigilatorAI.Instance.State == InvigilatorState.WarningSlam || InvigilatorAI.Instance.State == InvigilatorState.WarningMarch))
            {
                DialogueUI.Instance?.ShowInnerThought("YOU", "Better wait until Mr. Sterling calms down before raising my hand.", 2.6f);
                return;
            }

            passApprovalDelay = 0f;
            passApprovalReady = false;
            passExcusePending = false;
            passRequestFeedback =
                "RAISE HAND — Choose once-per-run excuse (Invigilator weighs timing, record & proof):\n" +
                "[1] Washroom emergency   [2] Pen leaked (needs ink blot!)   [3] Contact lens slipped   [4] Stomach cramp\n" +
                "[5] \"Sir, is this question a typo?\" (FREE hint, 2x max!)   |   [ESC] Cancel";
            CurrentAction = ExamAction.Idle;
            GameFlowManager.Instance?.SetExamSubstate(ExamSubstate.RequestingPass);
            AudioManager.Instance?.PlayDialogueBlip();
        }

        private void UpdatePassRequestDialog(float dt)
        {
            if (passApprovalDelay > 0f)
            {
                passApprovalDelay -= dt;
                if (passApprovalDelay <= 0f)
                {
                    if (passApprovalReady)
                    {
                        GrantWashroomPassAndStandUp();
                    }
                    else if (passExcusePending)
                    {
                        passExcusePending = false;
                        GameFlowManager.Instance?.SetExamSubstate(ExamSubstate.Seated);
                    }
                }
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb == null || focusGuardTimer > 0f) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                GameFlowManager.Instance?.SetExamSubstate(ExamSubstate.Seated);
                return;
            }

            // [5] "Sir, is Q4 a typo?" — free funny hint delivered in her voice, 2x max!
            if (kb.digit5Key.wasPressedThisFrame)
            {
                typoChallengesUsed++;
                if (typoChallengesUsed <= 2 && CurrentBlock != null)
                {
                    AudioManager.Instance?.PlayDialogueBlip();
                    string emphasis = CurrentBlock.question.correctValue.Split(' ')[0].ToUpper();
                    DialogueUI.Instance?.ShowInnerThought(
                        "INVIGILATOR (RE-READING ALOUD)",
                        $"\"No typo! Read Q{ActiveBlockIndex + 1} again: '{CurrentBlock.question.shortPrompt}' — pay attention to the '{emphasis}' figure!\" ({2 - typoChallengesUsed} left)",
                        5.0f
                    );
                    GameFlowManager.Instance?.SetExamSubstate(ExamSubstate.Seated);
                }
                else
                {
                    SuspicionPercent = Mathf.Clamp(SuspicionPercent + 18f, 0f, 100f);
                    AudioManager.Instance?.PlayTeacherAlert();
                    DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "\"That is THREE times! Stop stalling and keep your eyes on your desk!\" (+18% Suspicion!)", 3.8f);
                    GameFlowManager.Instance?.SetExamSubstate(ExamSubstate.Seated);
                }
                return;
            }

            int pickedExcuse = kb.digit1Key.wasPressedThisFrame ? 1 :
                               kb.digit2Key.wasPressedThisFrame ? 2 :
                               kb.digit3Key.wasPressedThisFrame ? 3 :
                               kb.digit4Key.wasPressedThisFrame ? 4 : 0;
            if (pickedExcuse == 0) return;

            if (usedPassExcuses.Contains(pickedExcuse))
            {
                passRequestFeedback = "INVIGILATOR: \"You ALREADY tried that excuse today!\" Pick another or [ESC]!";
                AudioManager.Instance?.PlayTeacherAlert();
                return;
            }
            usedPassExcuses.Add(pickedExcuse);

            // Real Plausibility x Record Argument!
            float plausibility = 0.78f;
            if (examElapsed < 14f) plausibility -= 0.48f;          // Asking at 0:08 is absurd!
            plausibility -= SuspicionPercent * 0.006f;             // High suspicion hurts credibility
            plausibility -= passRefusalCount * 0.14f;
            if (pickedExcuse == 2) plausibility = PaperHasInkBlot ? 0.99f : 0.08f; // Needs real ink blot!
            if (pickedExcuse == 3) plausibility += 0.08f;

            bool approved = pickedExcuse == 2 ? PaperHasInkBlot : (Random.value <= Mathf.Clamp(plausibility, 0.12f, 0.96f));
            if (approved)
            {
                passRequestFeedback = pickedExcuse == 2
                    ? "INVIGILATOR: \"Ugh, ink all over your fingers! Wash up — 30 seconds sharp!\""
                    : "INVIGILATOR: \"Fine... Thirty seconds. Back in your seat before the bell!\"";
                passApprovalDelay = pickedExcuse == 2 ? 0.55f : 1.05f;
                passApprovalReady = true;
                AudioManager.Instance?.PlayDialogueBlip();
            }
            else
            {
                passRefusalCount++;
                SuspicionPercent = Mathf.Clamp(SuspicionPercent + 10f, 0f, 100f);
                passRequestFeedback = examElapsed < 14f
                    ? "INVIGILATOR: \"The exam JUST started! Sit down!\" (+10% Suspicion)"
                    : pickedExcuse == 2
                        ? "INVIGILATOR: \"Your paper is spotless! Don't lie to me!\" (+10% Suspicion)"
                        : "INVIGILATOR: \"I don't buy it. Eyes back on your exam!\" (+10% Suspicion)";
                passApprovalDelay = 1.65f;
                passExcusePending = true;
                passApprovalReady = false;
                AudioManager.Instance?.PlayTeacherAlert();
            }
        }

        public void DebugGrantWashroomPassForQA()
        {
            if (!examRunning) return;
            GrantWashroomPassAndStandUp();
            // Position player in Washroom looking straight at Mirror 2 & its crooked yellow slip corner!
            if (playerCC != null) playerCC.enabled = false;
            playerTransform.position = new Vector3(-4.90f, 0.05f, 30.65f);
            playerTransform.rotation = Quaternion.Euler(0f, 180f, 0f);
            if (playerCC != null) playerCC.enabled = true;
        }

        private void GrantWashroomPassAndStandUp()
        {
            PassAlreadyUsed = true;
            PassTimeRemaining = 30.0f;
            PassOverdueTriggered = false;
            IsHoldingExposedMirrorNote = false;
            passTickSoundTimer = 0f;

            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.Ledger.TookWashroomPass = true;
                // Swing Exam Hall doors open so player can walk cleanly out into the corridor!
                foreach (var d in GameFlowManager.Instance.examHallDoors)
                    if (d != null) d.ForceOpen();
                GameFlowManager.Instance.SetExamSubstate(ExamSubstate.AwayInWashroom);
            }

            // Stand player up in the aisle beside their desk with full WASD + Door control!
            if (examPropsRoot != null) examPropsRoot.SetActive(false);
            float standX = sittingNextToMaya ? -0.15f : -2.85f;
            Vector3 standPos = new Vector3(standX, 0.05f, assignedDeskPos.z - 0.55f);
            playerTransform.position = standPos;
            playerTransform.rotation = Quaternion.Euler(0f, 180f, 0f); // Facing South toward Exam Hall Exit!
            InvigilatorAI.Instance?.ClearPlayerExitAisle(standPos);
            if (mainCam != null)
            {
                mainCam.transform.localPosition = new Vector3(0f, 1.62f, 0f);
                mainCam.transform.localRotation = Quaternion.identity;
                mainCam.fieldOfView = 60f;
            }
            if (playerCC != null) playerCC.enabled = true;

            DialogueUI.Instance?.ShowInnerThought(
                "INVIGILATOR",
                "Thirty seconds! Back in your seat before the bell! (Hint: Check behind MIRROR 2 in the Restroom!)",
                4.2f
            );
            AudioManager.Instance?.PlayVoiceTeacherPass();
        }

        private void UpdateWashroomPassExcursion(float dt)
        {
            if (PassTimeRemaining > 0f)
            {
                PassTimeRemaining = Mathf.Max(0f, PassTimeRemaining - dt);
                if (PassTimeRemaining <= 5.0f && PassTimeRemaining > 0f)
                {
                    passTickSoundTimer -= dt;
                    if (passTickSoundTimer <= 0f)
                    {
                        passTickSoundTimer = 0.85f;
                        AudioManager.Instance?.PlayDialogueBlip();
                    }
                }
                if (PassTimeRemaining <= 0f && !PassOverdueTriggered)
                {
                    PassOverdueTriggered = true;
                    InvigilatorAI.Instance?.StartOverdueWashroomSearch(playerTransform);
                    DialogueUI.Instance?.ShowInnerThought(
                        "WARNING",
                        "PASS EXPIRED! You hear the Invigilator's shoes striding down the corridor toward the Washroom — HIDE THE NOTE!",
                        4.2f
                    );
                }
            }

            // Animate stowing the mirror note cleanly when player releases [E]!
            if (noteStowTimer > 0f)
            {
                noteStowTimer -= dt;
                if (mirrorNoteHandProp != null)
                {
                    mirrorNoteHandProp.transform.localPosition = Vector3.Lerp(
                        mirrorNoteHandProp.transform.localPosition,
                        new Vector3(0f, -0.58f, 0.28f),
                        dt * 14f
                    );
                    if (noteStowTimer <= 0f) mirrorNoteHandProp.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Called continuously by PlayerInteractor while holding [E] at Mirror 2 or Mirror 3!
        /// Reading grants ZERO written marks — only unlocks memory once you reseat at your desk!
        /// </summary>
        public void TickMirrorNoteRead(bool isMirror3, float dt)
        {
            if (!IsAway || mirrorRevokedByTeacher) return;

            IsHoldingExposedMirrorNote = true;
            noteStowTimer = 0f;

            if (mirrorNoteHandProp != null)
            {
                mirrorNoteHandProp.SetActive(true);
                mirrorNoteHandProp.transform.localPosition = Vector3.Lerp(
                    mirrorNoteHandProp.transform.localPosition,
                    new Vector3(0f, -0.10f, 0.42f),
                    dt * 14f
                );
            }

            if (!isMirror3 && !mirror1Memorized)
            {
                // First reference takes 3.0 seconds
                mirrorHoldTimer += dt;
                MirrorReadProgress = Mathf.Clamp01(mirrorHoldTimer / 3.0f);
                if (mirrorHoldTimer >= 3.0f)
                {
                    mirror1Memorized = true;
                    mirrorHoldTimer = 0f;
                    MirrorReadProgress = 0f;
                    if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.ReadMirrorSlip1 = true;
                    AudioManager.Instance?.PlayPickupSuccess();
                    int b1 = ActiveDeal != null ? ActiveDeal.MirrorSlip1BlockIndex : 4;
                    DialogueUI.Instance?.ShowInnerThought(
                        "YOU",
                        $"Memorized Q{b1 + 1} ({ActiveDeal.Blocks[b1].question.clueText})! Release [E] to fold & run, OR keep holding 5s to read the reverse!",
                        4.2f
                    );
                }
            }
            else if (!mirror2Memorized && (isMirror3 || !HasMirror3Access))
            {
                // Greedy second reference (reverse of Mirror 2 OR Kai's Mirror 3) takes 5.0 seconds!
                mirrorHoldTimer += dt;
                MirrorReadProgress = Mathf.Clamp01(mirrorHoldTimer / 5.0f);
                if (mirrorHoldTimer >= 5.0f)
                {
                    mirror2Memorized = true;
                    mirrorHoldTimer = 0f;
                    MirrorReadProgress = 0f;
                    if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.ReadMirrorSlip2 = true;
                    AudioManager.Instance?.PlayPickupSuccess();
                    int b2 = ActiveDeal != null ? ActiveDeal.MirrorSlip2BlockIndex : 2;
                    DialogueUI.Instance?.ShowInnerThought(
                        "YOU",
                        $"GOT THE SECOND LINE TOO! Q{b2 + 1} ({ActiveDeal.Blocks[b2].question.clueText})! Fold it and SPRINT back to your chair!",
                        4.2f
                    );
                }
            }
        }

        public void ReleaseMirrorNoteRead()
        {
            if (!IsHoldingExposedMirrorNote) return;
            IsHoldingExposedMirrorNote = false;
            mirrorHoldTimer = 0f;
            MirrorReadProgress = 0f;
            noteStowTimer = 0.42f;
            AudioManager.Instance?.PlayPaperRustle();
        }

        public string GetMirror2Prompt()
        {
            if (mirrorRevokedByTeacher) return "Mirror 2 — Teacher is watching! Get back to your desk!";
            if (!mirror1Memorized) return "Hold [E] (3s) — Unfold Hidden Answer Slip Behind Mirror 2";
            if (!mirror2Memorized && !HasMirror3Access) return "Hold [E] (5s) — Get Greedy & Read Reverse Side of Slip!";
            return "Mirror 2 Slip Memorized — Sprint back to your Exam Chair!";
        }

        public string GetMirror3Prompt()
        {
            if (mirrorRevokedByTeacher) return "Mirror 3 — Teacher is watching! Get back to your desk!";
            if (!mirror2Memorized) return "Hold [E] (5s) — Read Kai's Bonus Slip Behind Mirror 3!";
            return "Mirror 3 Bonus Memorized — Sprint back to your Exam Chair!";
        }

        /// <summary>
        /// Washroom-pass retrieval of the textbook hidden during Prep.
        /// Only a book matching TODAY'S theory is any use — the wrong one burns pass seconds and
        /// gives nothing, which is the whole point of reading the teacher's desk slip first.
        /// Like the mirror slips, this grants MEMORY only; marks are written back at the desk.
        /// </summary>
        public void RetrieveStashedBook()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv == null || ActiveDeal == null) return;
            if (!IsAway || !inv.HasStashedBook || inv.RetrievedStashedBook) return;

            inv.MarkBookRetrieved();

            // The book is READ, not cashed in. It states the facts in prose; the player has to
            // carry them back to the desk in their own head and tick the boxes themselves.
            TheoryBookReader.Instance?.Open(inv.StashedBookTheoryId, atDesk: false);

            if (inv.StashedBookMatches(ActiveDeal.TheoryId))
            {
                if (GameFlowManager.Instance != null)
                    GameFlowManager.Instance.Ledger.UsedStashedBook = true;

                AudioManager.Instance?.PlayPickupSuccess();
                DialogueUI.Instance?.ShowInnerThought(
                    "YOU",
                    "The right book. Read fast, remember the figures - the pass clock is still running.",
                    4.2f
                );
            }
            else
            {
                ExamTheory wrong = ExamTheoryBank.ById(inv.StashedBookTheoryId);
                AudioManager.Instance?.PlayTeacherAlert();
                DialogueUI.Instance?.ShowInnerThought(
                    "YOU",
                    $"\"{wrong.bookTitle}\". The paper out there is {ActiveDeal.TheoryDisplayName}. I hid the wrong book and wasted the pass.",
                    4.8f
                );
            }
        }

        /// <summary>Washroom-pass retrieval of the notes hidden during Prep. Covers one block.</summary>
        public void RetrieveStashedNote()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv == null || ActiveDeal == null) return;
            if (!IsAway || !inv.HasStashedNote || inv.RetrievedStashedNote) return;

            inv.MarkNoteRetrieved();
            AudioManager.Instance?.PlayPaperRustle();

            if (inv.StashedNoteMatches(ActiveDeal.TheoryId))
            {
                AddUnwrittenMemory(ActiveDeal.NoteBlockIndex, ExamPaperDeal.MarksPerBlock);
                if (!ActiveDeal.Blocks[ActiveDeal.NoteBlockIndex].IsComplete)
                    ActiveBlockIndex = ActiveDeal.NoteBlockIndex;

                if (GameFlowManager.Instance != null)
                    GameFlowManager.Instance.Ledger.UsedStashedNote = true;

                AudioManager.Instance?.PlayPickupSuccess();
                DialogueUI.Instance?.ShowInnerThought(
                    "YOU",
                    $"Question {ActiveDeal.NoteBlockIndex + 1} is right here in my own handwriting. Back to the chair!",
                    4.2f
                );
            }
            else
            {
                ExamTheory wrong = ExamTheoryBank.ById(inv.StashedNoteTheoryId);
                DialogueUI.Instance?.ShowInnerThought(
                    "YOU",
                    $"These are my {wrong.displayName} notes. Useless today. Absolutely useless.",
                    4.4f
                );
            }
        }

        /// <summary>
        /// True while the stashed phone is out in the washroom. There is no stowing it — the pass
        /// clock runs the whole time it is open, so letting it expire means being found with it.
        /// </summary>
        public bool IsPhoneOutInWashroom =>
            IsAway && BathroomPhoneUI.Instance != null && BathroomPhoneUI.Instance.IsOpen;

        public void OnTeacherFoundInWashroom(bool noteWasExposed)
        {
            if (!examRunning || caughtSequenceRunning) return;

            // A phone cannot be folded into a sleeve. Found holding it, there is no clean recovery.
            if (IsPhoneOutInWashroom)
            {
                BathroomPhoneUI.Instance.Close();
                if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.CaughtWithPhone = true;
                StartCoroutine(RunCaughtDramaticRoutine(
                    caughtWithMirrorNote: false,
                    customBark: "A PHONE?! IN MY RESTROOM, DURING MY EXAM?! HAND IT OVER. YOU ARE DONE."));
                return;
            }

            if (noteWasExposed)
            {
                if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.CaughtWithMirrorNote = true;
                StartCoroutine(RunCaughtDramaticRoutine(caughtWithMirrorNote: true));
            }
            else
            {
                // Clean recovery! Note was stowed — Teacher gives a warning & sends you back to desk!
                mirrorRevokedByTeacher = true;
                warningCount++;
                if (GameFlowManager.Instance != null)
                {
                    GameFlowManager.Instance.Ledger.TeacherWarnings = warningCount;
                    GameFlowManager.Instance.Ledger.ReturnedLateButClean = true;
                    GameFlowManager.Instance.SetExamSubstate(ExamSubstate.ReturningToSeat);
                }
                AudioManager.Instance?.PlayDeskSlam();
                // (InvigilatorAI already played PlayVoiceTeacherOverdue spatially when clicking the washroom door!)
                DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "Your 30 seconds are UP! Back to your desk. NOW! (Warning recorded — mirror slip unavailable)", 4.6f, "AvatarSample_C");
            }
        }

        /// <summary>
        /// Interacting [E] with Assigned Chair cleanly ends the Washroom Pass WITHOUT resetting score/ink/clock!
        /// </summary>
        public void ReseatFromWashroomPass()
        {
            if (!IsAway) return;

            ReleaseMirrorNoteRead();
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.Ledger.PassSecondsLeftOnReturn = PassTimeRemaining;
                GameFlowManager.Instance.SetExamSubstate(ExamSubstate.Seated);
                foreach (var d in GameFlowManager.Instance.examHallDoors)
                    if (d != null && d.IsOpen) d.ForceClose();
            }

            // Transfer memorized mirror references into unwrittenMemory (ONLY writing at the desk creates real marks!)
            if (ActiveDeal != null)
            {
                if (mirror1Memorized)
                {
                    int b1 = ActiveDeal.MirrorSlip1BlockIndex;
                    AddUnwrittenMemory(b1, ExamPaperDeal.MarksPerBlock);
                    if (!ActiveDeal.Blocks[b1].IsComplete) ActiveBlockIndex = b1;
                }
                if (mirror2Memorized)
                {
                    int b2 = ActiveDeal.MirrorSlip2BlockIndex;
                    AddUnwrittenMemory(b2, ExamPaperDeal.MarksPerBlock);
                }
            }

            SeatPlayerAtDeskTransform();
            InvigilatorAI.Instance?.ResumePatrolAfterExcursion();
            AudioManager.Instance?.PlayPickupSuccess();

            string msg = (mirror1Memorized || mirror2Memorized)
                ? "Made it back to the chair! Your memorized mirror answers are loaded in Brain Buffer — open [P] to tick and hold [SPACE] to write them down!"
                : $"Back in your seat safely! Keep writing — anything over {Mathf.RoundToInt(ExamPaperDeal.FailCeilingMarks)} marks passes!";
            DialogueUI.Instance?.ShowInnerThought("YOU", msg, 3.8f);
        }

        // ==================== CAUGHT / COMPLETE & ANIMATED 3D PROPS ====================

        private IEnumerator RunCaughtDramaticRoutine(bool caughtWithMirrorNote, string customBark = null, float barkDelay = 0f)
        {
            caughtSequenceRunning = true;
            IsHoldingExposedMirrorNote = false;

            // Optional brief pause so a preceding classmate betrayal caption & portrait can be read
            // before the Invigilator's bark replaces DialogueUI.
            if (barkDelay > 0f)
                yield return new WaitForSeconds(barkDelay);

            AudioManager.Instance?.PlayCaught();
            AudioManager.Instance?.PlayVoiceTeacherCaught();
            TriggerCameraShake(0.65f, 0.22f);
            InvigilatorAI.Instance?.TriggerCaughtSequence();

            string bark = !string.IsNullOrEmpty(customBark)
                ? customBark
                : caughtWithMirrorNote
                    ? "CAUGHT WITH THE MIRROR NOTE!! HAND THAT ANSWER KEY OVER RIGHT NOW!!"
                    : "CAUGHT RED-HANDED!! HAND OVER THAT EXAM PAPER RIGHT NOW!!";
            DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", bark, 2.2f);

            float t = 0f;
            Quaternion startRot = mainCam != null ? mainCam.transform.rotation : Quaternion.identity;
            // Ensure minimum 1.65m separation from teacher so the caught close-up NEVER clips into the teacher's mesh!
            if (mainCam != null && InvigilatorAI.Instance != null && playerTransform != null)
            {
                Vector3 toPlayer = playerTransform.position - InvigilatorAI.Instance.transform.position;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;
                if (dist < 1.65f)
                {
                    Vector3 dir = dist > 0.05f ? toPlayer.normalized : -InvigilatorAI.Instance.transform.forward;
                    if (playerCC != null) playerCC.enabled = false;
                    playerTransform.position = InvigilatorAI.Instance.transform.position + dir * 1.65f;
                    if (playerCC != null) playerCC.enabled = true;
                }
            }
            while (t < 1.25f)
            {
                t += Time.deltaTime;
                if (mainCam != null && InvigilatorAI.Instance != null)
                {
                    Vector3 facePos = InvigilatorAI.Instance.transform.position + Vector3.up * 1.48f;
                    Quaternion targetRot = Quaternion.LookRotation((facePos - mainCam.transform.position).normalized, Vector3.up);
                    mainCam.transform.rotation = Quaternion.Slerp(startRot, targetRot, Mathf.Clamp01(t * 2.8f));
                    mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, 42f, Time.deltaTime * 4f);
                }
                yield return null;
            }

            CompleteExam(passed: false, caught: true, caughtWithMirror: caughtWithMirrorNote, absentAtBell: false);
        }

        private void CompleteExam(bool passed, bool caught, bool caughtWithMirror, bool absentAtBell)
        {
            examRunning = false;
            InvigilatorAI.Instance?.StopExamPatrol();

            ExamEventLedger led = GameFlowManager.Instance != null ? GameFlowManager.Instance.Ledger : new ExamEventLedger();
            ExamRunSummary summary = new ExamRunSummary
            {
                Passed = passed,
                CaughtRedHanded = caught,
                ReportedByClassmate = led.BetrayedByBribedClassmate,
                CaughtWithPhone = led.CaughtWithPhone,
                CaughtWithMirrorNote = caughtWithMirror,
                MissedLateBell = false,
                AbsentAtBell = absentAtBell,
                FinalScorePercent = ExamScorePercent,
                ExamTimeLeft = GameFlowManager.Instance != null ? GameFlowManager.Instance.ExamTimeRemaining : 0f,
                ToolsGathered = CheatInventory.Instance != null ? CheatInventory.Instance.FeaturedFavorsCompleted : 0,
                TeacherWarnings = warningCount,
                TimesPeeked = timesPeeked,
                CloseCalls = closeCalls,
                PeakSuspicion = peakSuspicion,
                ScenarioName = ActiveDeal != null ? ActiveDeal.ScenarioDisplayName : "MIXED PAPERS",
                TheoryName = ActiveDeal != null ? ActiveDeal.TheoryDisplayName : "UNKNOWN PAPER",
                QuestionsCorrect = CountBlocks(b => b.IsCorrect),
                QuestionsWritten = CountBlocks(b => b.IsInked),
                QuestionsBlank = CountBlocks(b => !b.IsInked),
                TrueIncidentLine = led.BuildTrueIncidentLine(passed, caught),
                RunSeed = ActiveDeal != null ? ActiveDeal.Seed : 0
            };

            GameFlowManager.Instance?.FinishExam(summary);
        }

        private void AnimateCameraAndDeskProps()
        {
            if (mainCam == null) return;
            float dt = Time.deltaTime;

            float targetLeanX = CurrentAction == ExamAction.PeekingLeft || CurrentAction == ExamAction.TippingToKai ? -0.60f :
                                CurrentAction == ExamAction.PeekingRight ?  0.60f : 0f;
            float targetRollZ = CurrentAction == ExamAction.PeekingLeft || CurrentAction == ExamAction.TippingToKai ?  15f :
                                CurrentAction == ExamAction.PeekingRight ? -15f : 0f;
            float targetFov   = (CurrentAction == ExamAction.PeekingLeft || CurrentAction == ExamAction.PeekingRight) ? 45f :
                                CurrentAction == ExamAction.WaterBottle ? 48f : 60f;
            float innocentDip = CurrentAction == ExamAction.ActInnocent ? 0.14f : 0f;
            float innocentPitch = CurrentAction == ExamAction.ActInnocent ? 20f : 0f;

            curLeanX = Mathf.Lerp(curLeanX, targetLeanX, dt * 11f);
            curRollZ = Mathf.Lerp(curRollZ, targetRollZ, dt * 11f);
            curFov   = Mathf.Lerp(curFov,   targetFov,   dt * 9f);

            Vector3 shakeOff = Vector3.zero;
            if (shakeTimer > 0f)
            {
                shakeTimer -= dt;
                shakeOff = Random.insideUnitSphere * shakeAmp * Mathf.Clamp01(shakeTimer * 3f);
            }

            mainCam.transform.localPosition = baseSeatCamPos + new Vector3(curLeanX, -innocentDip, Mathf.Abs(curLeanX) * 0.25f) + shakeOff;
            mainCam.transform.localRotation = Quaternion.Euler(Mathf.Clamp(lookPitch + innocentPitch, -42f, 65f), lookYaw, curRollZ);
            mainCam.fieldOfView = curFov;

            if (pencilTr != null)
            {
                // The hand animates whenever an answer is actually being committed, which is now
                // driven by ink progress rather than by memory draining away.
                bool activelyWritingInk = CurrentAction == ExamAction.Writing && CurrentBlock != null &&
                                          CurrentBlock.NeedsWriting && CurrentBlock.inkProgress > 0f;
                if (activelyWritingInk)
                {
                    float sx = Mathf.Sin(Time.time * 28f) * 0.055f;
                    float sz = Mathf.Cos(Time.time * 16f) * 0.025f;
                    pencilTr.localPosition = Vector3.Lerp(pencilTr.localPosition, new Vector3(0.05f + sx, 0.85f, 0.02f + sz), dt * 20f);
                    pencilTr.localRotation = Quaternion.Euler(48f + Mathf.Sin(Time.time * 28f) * 8f, -18f, -24f);
                }
                else
                {
                    pencilTr.localPosition = Vector3.Lerp(pencilTr.localPosition, new Vector3(0.24f, 0.80f, -0.04f), dt * 12f);
                    pencilTr.localRotation = Quaternion.Euler(90f, 15f, 0f);
                }
            }

            if (cribSheetTr != null)
            {
                Vector3 cribTarget = CurrentAction == ExamAction.CribSheet
                    ? new Vector3(-0.18f, -0.14f, 0.44f)
                    : new Vector3(-0.22f, -0.55f, 0.30f);
                cribSheetTr.localPosition = Vector3.Lerp(cribSheetTr.localPosition, cribTarget, dt * 18f);
                cribSheetTr.localRotation = Quaternion.Euler(CurrentAction == ExamAction.CribSheet ? -12f : 45f, 10f, 4f);
            }

            if (uvWristTr != null)
            {
                bool activeUV = CurrentAction == ExamAction.UVPenlight;
                Vector3 uvTarget = activeUV ? new Vector3(-0.14f, -0.18f, 0.40f) : new Vector3(-0.35f, -0.58f, 0.25f);
                uvWristTr.localPosition = Vector3.Lerp(uvWristTr.localPosition, uvTarget, dt * 16f);
                if (uvLight != null) uvLight.enabled = activeUV;
            }

            if (bottleTr != null)
            {
                bool activeBottle = CurrentAction == ExamAction.WaterBottle;
                Vector3 bTarget = activeBottle ? new Vector3(0.18f, -0.10f, 0.42f) : new Vector3(0.32f, -0.48f, 0.56f);
                bottleTr.localPosition = Vector3.Lerp(bottleTr.localPosition, bTarget, dt * 13f);
                bottleTr.localRotation = Quaternion.Euler(activeBottle ? -18f : 0f, activeBottle ? -35f : 0f, activeBottle ? 12f : 0f);
            }
        }

        private void BuildFirstPersonDeskAndCheatProps()
        {
            if (examPropsRoot != null) Destroy(examPropsRoot);
            if (mirrorNoteHandProp != null) Destroy(mirrorNoteHandProp);
            examPropsRoot = new GameObject("ExamFP_Props");
            examPropsRoot.transform.position = assignedDeskPos;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.name = "FP_ExamSheet";
            sheet.transform.SetParent(examPropsRoot.transform, false);
            sheet.transform.localPosition = new Vector3(0f, 0.795f, 0.02f);
            sheet.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sheet.transform.localScale = new Vector3(0.36f, 0.46f, 1f);
            Destroy(sheet.GetComponent<Collider>());

            examPaperTex = new Texture2D(256, 320, TextureFormat.RGBA32, false);
            lastDrawnInkLines = -1;
            Material paperMat = new Material(lit);
            paperMat.SetTexture("_BaseMap", examPaperTex);
            sheet.GetComponent<Renderer>().sharedMaterial = paperMat;
            UpdateLiveExamSheetInk();

            GameObject pen = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pen.name = "FP_Pencil";
            pen.transform.SetParent(examPropsRoot.transform, false);
            pen.transform.localScale = new Vector3(0.012f, 0.095f, 0.012f);
            pen.transform.localPosition = new Vector3(0.24f, 0.80f, -0.04f);
            Destroy(pen.GetComponent<Collider>());
            Material penMat = new Material(lit);
            penMat.SetColor("_BaseColor", new Color(0.95f, 0.72f, 0.14f));
            pen.GetComponent<Renderer>().sharedMaterial = penMat;
            pencilTr = pen.transform;

            // v6 Real 3D Printed Exam Sheets on EVERY classmate desk (so leaning left/right visibly shows real papers!)
            Texture2D neighborPaperTex = CreateFormulaPaperTexture(new Color(0.97f, 0.94f, 0.86f), new Color(0.14f, 0.24f, 0.42f));
            Material neighborPaperMat = new Material(lit);
            if (neighborPaperMat.HasProperty("_BaseMap")) neighborPaperMat.SetTexture("_BaseMap", neighborPaperTex);
            if (neighborPaperMat.HasProperty("_MainTex")) neighborPaperMat.SetTexture("_MainTex", neighborPaperTex);
            foreach (string code in StudentRegistry.SeatCodes)
            {
                Vector3 dPos = StudentRegistry.GetDeskWorldPos(code);
                if (Vector3.Distance(dPos, assignedDeskPos) < 0.25f) continue;
                GameObject nSheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
                nSheet.name = $"NeighborExamSheet_{code}";
                nSheet.transform.SetParent(examPropsRoot.transform, true);
                nSheet.transform.position = new Vector3(dPos.x, 0.796f, dPos.z + 0.02f);
                nSheet.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                nSheet.transform.localScale = new Vector3(0.36f, 0.46f, 1f);
                Destroy(nSheet.GetComponent<Collider>());
                nSheet.GetComponent<Renderer>().sharedMaterial = neighborPaperMat;
            }

            if (mainCam == null) return;
            CheatInventory inv = CheatInventory.Instance;

            // Exposed Mirror Note prop in player's hand while reading behind Mirror 2/3!
            mirrorNoteHandProp = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mirrorNoteHandProp.name = "FP_MirrorSlipNote";
            mirrorNoteHandProp.transform.SetParent(mainCam.transform, false);
            mirrorNoteHandProp.transform.localPosition = new Vector3(0f, -0.58f, 0.28f);
            mirrorNoteHandProp.transform.localScale = new Vector3(0.26f, 0.30f, 1f);
            Destroy(mirrorNoteHandProp.GetComponent<Collider>());
            Material mnMat = new Material(lit);
            mnMat.SetTexture("_BaseMap", CreateFormulaPaperTexture(new Color(0.99f, 0.96f, 0.82f), new Color(0.68f, 0.14f, 0.16f)));
            mirrorNoteHandProp.GetComponent<Renderer>().sharedMaterial = mnMat;
            mirrorNoteHandProp.SetActive(false);

            if (inv != null && inv.Has(CheatTool.LibraryRippedPage))
            {
                GameObject crib = GameObject.CreatePrimitive(PrimitiveType.Quad);
                crib.name = "FP_CribSheet";
                crib.transform.SetParent(mainCam.transform, false);
                crib.transform.localPosition = new Vector3(-0.22f, -0.55f, 0.30f);
                crib.transform.localScale = new Vector3(0.22f, 0.28f, 1f);
                Destroy(crib.GetComponent<Collider>());
                Material cm = new Material(lit);
                cm.SetTexture("_BaseMap", CreateFormulaPaperTexture(new Color(0.98f, 0.94f, 0.76f), new Color(0.16f, 0.18f, 0.36f)));
                crib.GetComponent<Renderer>().sharedMaterial = cm;
                cribSheetTr = crib.transform;
            }

            if (inv != null && inv.Has(CheatTool.ScienceLabUVInk))
            {
                GameObject uv = GameObject.CreatePrimitive(PrimitiveType.Quad);
                uv.name = "FP_UVWrist";
                uv.transform.SetParent(mainCam.transform, false);
                uv.transform.localPosition = new Vector3(-0.35f, -0.58f, 0.25f);
                uv.transform.localScale = new Vector3(0.24f, 0.12f, 1f);
                Destroy(uv.GetComponent<Collider>());
                Material uvm = new Material(lit);
                uvm.SetTexture("_BaseMap", CreateFormulaPaperTexture(new Color(0.10f, 0.06f, 0.22f), new Color(0.22f, 0.98f, 1.0f)));
                uvm.EnableKeyword("_EMISSION");
                uvm.SetColor("_EmissionColor", new Color(0.24f, 0.85f, 1.0f) * 1.4f);
                uv.GetComponent<Renderer>().sharedMaterial = uvm;

                GameObject lightGO = new GameObject("UV_GlowLight");
                lightGO.transform.SetParent(uv.transform, false);
                lightGO.transform.localPosition = new Vector3(0f, 0f, -0.15f);
                uvLight = lightGO.AddComponent<Light>();
                uvLight.type = LightType.Point;
                uvLight.color = new Color(0.55f, 0.25f, 1f);
                uvLight.intensity = 1.6f;
                uvLight.range = 1.1f;
                uvLight.enabled = false;
                uvWristTr = uv.transform;
            }

            if (inv != null && inv.Has(CheatTool.Class102WaterBottle))
            {
                GameObject bottle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bottle.name = "FP_CheatBottle";
                bottle.transform.SetParent(mainCam.transform, false);
                bottle.transform.localPosition = new Vector3(0.32f, -0.48f, 0.56f);
                bottle.transform.localScale = new Vector3(0.075f, 0.115f, 0.075f);
                Destroy(bottle.GetComponent<Collider>());
                Material bm = new Material(lit);
                bm.SetTexture("_BaseMap", CreateFormulaPaperTexture(new Color(0.76f, 0.92f, 0.98f), new Color(0.08f, 0.26f, 0.45f)));
                bottle.GetComponent<Renderer>().sharedMaterial = bm;
                bottleTr = bottle.transform;
            }
        }

        private void UpdateLiveExamSheetInk()
        {
            if (examPaperTex == null) return;
            // Lines on the sheet reflect answers WRITTEN, not answers correct - a page full of
            // confidently wrong answers still looks full. Only the report card knows the truth.
            int written = CountBlocks(b => b.IsInked);
            int targetLines = Mathf.RoundToInt((written / (float)ExamPaperDeal.BlockCount) * 14f);
            if (targetLines == lastDrawnInkLines) return;
            lastDrawnInkLines = targetLines;

            int w = examPaperTex.width, h = examPaperTex.height;
            Color paper = new Color(0.97f, 0.97f, 0.95f);
            Color rule  = new Color(0.78f, 0.86f, 0.96f);
            Color ink   = new Color(0.10f, 0.18f, 0.56f);
            Color hdr   = new Color(0.75f, 0.18f, 0.18f);

            Color[] px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = paper;

            for (int y = h - 34; y < h - 22; y++)
                for (int x = 22; x < w - 22; x++) px[y * w + x] = hdr;

            for (int line = 0; line < 14; line++)
            {
                int ly = h - 54 - line * 18;
                if (ly < 10) break;
                for (int x = 20; x < w - 20; x++) px[ly * w + x] = rule;

                if (line < targetLines)
                {
                    int endX = w - 26 - ((line * 19) % 44);
                    for (int x = 24; x < endX; x++)
                    {
                        if ((x / 18) % 5 == 0 && (x % 18) < 4) continue;
                        int wy = ly + 4 + Mathf.RoundToInt(Mathf.Sin(x * 0.45f + line) * 2.2f);
                        if (wy >= 0 && wy < h) px[wy * w + x] = ink;
                        if (wy + 1 < h) px[(wy + 1) * w + x] = ink;
                    }
                }
            }

            // Optional tiny blue ink blot on corner if PaperHasInkBlot (supports contextual washroom excuse!)
            if (PaperHasInkBlot)
            {
                for (int y = 26; y < 44; y++)
                    for (int x = w - 48; x < w - 28; x++)
                        if ((x - (w - 38)) * (x - (w - 38)) + (y - 35) * (y - 35) <= 64)
                            px[y * w + x] = new Color(0.12f, 0.22f, 0.62f);
            }

            examPaperTex.SetPixels(px);
            examPaperTex.Apply();
        }

        private static Texture2D CreateFormulaPaperTexture(Color bg, Color ink)
        {
            int w = 128, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool line = (y % 14 >= 6 && y % 14 <= 9) && x > 10 && x < w - 10 && ((x / 9 + y) % 4 != 0);
                    tex.SetPixel(x, y, line ? ink : bg);
                }
            tex.Apply();
            return tex;
        }

        // ==================== PLAN v3 RUNTIME SYSTEMS (SNEEZER, BRIBERY, TAP CODE, SPOT CHECK) ====================

        private void UpdatePlanV3ExamSystems(float dt)
        {
            CheatInventory inv = CheatInventory.Instance;
            DailyRunConfig cfg = GameFlowManager.Instance != null ? GameFlowManager.Instance.TodayConfig : null;
            if (inv == null) return;

            if (betrayalCooldown > 0f) betrayalCooldown -= dt;
            if (bribeRequestCooldown > 0f) bribeRequestCooldown -= dt;

            // 1. THE SNEEZER RHYTHM LOOP (2s 'snff... snff...' telegraph -> ACHOO! -> 5.2s distraction!)
            if (!string.IsNullOrEmpty(inv.SneezerSeat))
            {
                if (!sneezerTelegraphActive)
                {
                    sneezerCooldown -= dt;
                    if (sneezerCooldown <= 0f)
                    {
                        sneezerTelegraphActive = true;
                        sneezerTelegraphTimer = 2.0f;
                        AudioManager.Instance?.PlaySneezeTelegraph();
                        TriggerSeatNpcReaction(inv.SneezerSeat, StudentReactionPose.SneezeInhale, 2.0f);
                        DialogueUI.Instance?.ShowInnerThought(inv.SneezerName.ToUpper(), "*snff... snff...* (Sneeze incoming in 2 seconds — get ready!)", 2.0f);
                    }
                }
                else
                {
                    sneezerTelegraphTimer -= dt;
                    if (sneezerTelegraphTimer <= 0f)
                    {
                        sneezerTelegraphActive = false;
                        sneezerCooldown = Random.Range(22f, 28f);
                        Vector3 sp = StudentRegistry.GetDeskWorldPos(inv.SneezerSeat);
                        AudioManager.Instance?.PlaySneezeExplosion();
                        SchoolAtmosphereAndVFX.Instance?.BurstSneezeCloud(sp + Vector3.up * 1.15f);
                        TriggerSeatNpcReaction(inv.SneezerSeat, StudentReactionPose.SneezeExplode, 1.8f);
                        TriggerCameraShake(0.16f, 0.04f);
                        if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.UsedSneezeDistraction = true;
                        InvigilatorAI.Instance?.TriggerDistraction(sp, $"BLESS YOU, {inv.SneezerName.ToUpper()}! Here, take a tissue!", 5.2f);
                    }
                }
            }

            // 2. BRIBED DISTRACTION AUTO-CUE (Window Pass ~45s or Halfway Bell ~80s!)
            if (!string.IsNullOrEmpty(inv.BribedDistractionSeat) && !inv.BribedDistractionFired)
            {
                float triggerAt = inv.DistractionCue == DistractionCueKind.WindowPass ? 45f : 80f;
                if (examElapsed >= triggerAt)
                {
                    inv.MarkBribedDistractionFired();
                    Vector3 dp = StudentRegistry.GetDeskWorldPos(inv.BribedDistractionSeat);
                    AudioManager.Instance?.PlayPencilCaseCrash();
                    SchoolAtmosphereAndVFX.Instance?.BurstPaperConfetti(dp + Vector3.up * 1.1f);
                    TriggerSeatNpcReaction(inv.BribedDistractionSeat, StudentReactionPose.DistractionPanic, 4.5f);
                    InvigilatorAI.Instance?.TriggerDistraction(dp, $"{inv.BribedDistractionName.ToUpper()}!! SIT DOWN AND STOP CAUSING A SCENE!", 7.2f);
                }
            }

            // 3. SPOT CHECK DAILY NOTICE (80s mark: searches random desk!)
            if (cfg != null && cfg.HasNotice(DailyNoticeKind.SpotCheck) && !spotCheckFired && examElapsed >= 80f)
            {
                spotCheckFired = true;
                string spotSeat = cfg.SpotCheckTargetSeat;
                AudioManager.Instance?.PlayTeacherAlert();
                if (spotSeat == inv.AssignedSeatCode && inv.HasUnderDeskBook)
                {
                    inv.ConfiscateUnderDeskBook();
                    SuspicionPercent = Mathf.Clamp(SuspicionPercent + 25f, 0f, 100f);
                    DialogueUI.Instance?.ShowInnerThought("MR. STERLING", "What is this textbook doing under your desk?! Hand it over immediately!", 4.0f);
                }
                else if (spotSeat == inv.BribedAnswerSeat)
                {
                    DialogueUI.Instance?.ShowInnerThought("SPOT CHECK!", $"The Invigilator is spot-checking {inv.BribedAnswerName}'s desk!", 3.2f);
                    CheckBribedTargetBetrayal("the Spot Check");
                }
                else
                {
                    DialogueUI.Instance?.ShowInnerThought("SPOT CHECK!", $"Spot Check landed on Seat {spotSeat} — lucky break, your desk stayed clear!", 3.2f);
                }
            }

            // 4. TAP CODE AUDIBLE REPLY SEQUENCE (Count the taps by ear!)
            if (tapCodeListening)
            {
                tapCodeTimer -= dt;
                if (tapCodeTimer <= 0f)
                {
                    if (tapCodeRemainingTaps > 0)
                    {
                        AudioManager.Instance?.PlayPencilTap();
                        tapCodeRemainingTaps--;
                        tapCodeTimer = 0.42f;
                    }
                    else
                    {
                        tapCodeListening = false;
                    }
                }
            }
        }

        /// <summary>
        /// One gate for both ways of leaning on a bribed classmate. [G] and [T] are the same person
        /// taking the same risk, so they share the three favours and the cooldown between them.
        /// </summary>
        private bool CanAskBribedClassmate(CheatInventory inv)
        {
            if (inv == null || string.IsNullOrEmpty(inv.BribedAnswerSeat))
            {
                NeighborFeedbackText = "No classmate bribed! Check the Principal's Laptop during Prep.";
                return false;
            }
            if (inv.BribedTargetBetrayed)
            {
                NeighborFeedbackText = $"{inv.BribedAnswerName} already ratted you out and refuses to look your way!";
                return false;
            }
            if (inv.BribedAnswerUsesLeft <= 0)
            {
                NeighborFeedbackText = $"{inv.BribedAnswerName} already risked it 3 times — they are done helping you.";
                return false;
            }
            if (bribeRequestCooldown > 0f)
            {
                NeighborFeedbackText = $"{inv.BribedAnswerName} is still facing front — give it {Mathf.CeilToInt(bribeRequestCooldown)}s before asking again.";
                return false;
            }
            return true;
        }

        private void TryUseBribedGenius()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (!CanAskBribedClassmate(inv)) return;
            if (CurrentBlock == null) return;

            // Asking is the risk. They may turn you in instead of answering.
            if (BribedTargetBetraysOnRequest()) return;

            inv.ConsumeBribedAnswerUse();
            bribeRequestCooldown = BribeRequestCooldownSeconds;

            StudentProfile sp = StudentRegistry.Instance?.GetBySeat(inv.BribedAnswerSeat);
            TriggerSeatNpcReaction(inv.BribedAnswerSeat, StudentReactionPose.AnglePaperShow, 3.0f);

            if (sp != null && sp.TheoryId != ActiveDeal.TheoryId)
            {
                AudioManager.Instance?.PlayTeacherAlert();
                DialogueUI.Instance?.ShowInnerThought(inv.BribedAnswerName.ToUpper(), "Uh... my sheet is a DIFFERENT theory paper! Mixed Papers got us!", 3.8f);
                return;
            }

            AddUnwrittenMemory(ActiveBlockIndex, ExamPaperDeal.MarksPerBlock);
            if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.UsedGeniusAnswer = true;
            AudioManager.Instance?.PlayPickupSuccess();
            DialogueUI.Instance?.ShowInnerThought(
                inv.BribedAnswerName.ToUpper(),
                $"*Angles sheet toward you* Q{ActiveBlockIndex + 1} is \"{CurrentBlock.question.correctValue}\" ({inv.BribedAnswerUsesLeft} uses left)!",
                3.8f
            );
        }

        private void TryTriggerTapCode()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv == null || !inv.TapCodeEnabled)
            {
                NeighborFeedbackText = "No Tap Code agreed! Bribe a classmate & set Tap Code on the Principal's Laptop during Prep.";
                return;
            }
            if (!CanAskBribedClassmate(inv)) return;
            if (CurrentBlock == null || tapCodeListening) return;

            // Tapping at them is asking them, so it costs a favour and carries the same betrayal roll as [G].
            if (BribedTargetBetraysOnRequest()) return;

            inv.ConsumeBribedAnswerUse();
            bribeRequestCooldown = BribeRequestCooldownSeconds;

            DailyRunConfig cfg = GameFlowManager.Instance != null ? GameFlowManager.Instance.TodayConfig : null;
            float noiseMult = cfg != null ? cfg.NoiseRadiusMultiplier : 1f;

            AudioManager.Instance?.PlayPencilTap();
            InvigilatorAI.Instance?.NotifyNoiseHeard(assignedDeskPos, 5.2f * noiseMult);

            // Convert correct box A/B/C -> 1/2/3 (or inverted 3/2/1). Count by ear!
            int boxNum = CurrentBlock.question.playerBox == "A" ? 1 : (CurrentBlock.question.playerBox == "B" ? 2 : 3);
            tapCodeRemainingTaps = inv.TapCodeInverted ? (4 - boxNum) : boxNum;
            tapCodeTimer = 0.85f;
            tapCodeListening = true;
            string mapTxt = inv.TapCodeInverted ? "1=C, 2=B, 3=A" : "1=A, 2=B, 3=C";
            NeighborFeedbackText = $"Tapped Q{ActiveBlockIndex + 1}! LISTEN & COUNT {inv.BribedAnswerName}'s reply taps ({mapTxt})!";
        }

        private void CheckBribedTargetBetrayal(string triggerReason)
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv == null || string.IsNullOrEmpty(inv.BribedAnswerSeat) || inv.BribedTargetBetrayed || betrayalCooldown > 0f)
                return;
            StudentProfile sp = StudentRegistry.Instance?.GetBySeat(inv.BribedAnswerSeat);
            if (sp == null) return;

            betrayalCooldown = 25f;
            if (Random.value < sp.BetrayalRisk)
                FailRunToBetrayal(sp, $"FOLDED under {triggerReason}");
        }

        /// <summary>
        /// Rolled every time you lean on a bribed classmate, by paper or by tap.
        /// Returns true when they turned you in, in which case the run is already ending.
        /// </summary>
        private bool BribedTargetBetraysOnRequest()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv == null || string.IsNullOrEmpty(inv.BribedAnswerSeat) || inv.BribedTargetBetrayed) return false;

            StudentProfile sp = StudentRegistry.Instance?.GetBySeat(inv.BribedAnswerSeat);
            if (sp == null) return false;

            if (Random.value >= sp.RequestBetrayalRisk) return false;

            FailRunToBetrayal(sp, "PANICKED the moment you leaned on them");
            return true;
        }

        /// <summary>A betrayal is not a suspicion penalty. They point at you and the run is over.</summary>
        private void FailRunToBetrayal(StudentProfile sp, string how)
        {
            if (caughtSequenceRunning) return;

            CheatInventory.Instance?.MarkBribedTargetBetrayed();
            SuspicionPercent = 100f;
            peakSuspicion = 100f;
            if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.BetrayedByBribedClassmate = true;

            AudioManager.Instance?.PlayTeacherAlert();
            SchoolAtmosphereAndVFX.Instance?.BurstAngerSteam(
                StudentRegistry.GetDeskWorldPos(sp.SeatCode) + Vector3.up * 1.3f);
            DialogueUI.Instance?.ShowInnerThought(
                $"{sp.Name.ToUpperInvariant()} (BETRAYAL!)",
                $"{sp.Name} (Disciplinary {sp.DisciplinaryRating}/10) {how} and pointed RIGHT AT YOU!",
                3.2f,
                sp.VrmModelKey
            );

            StartCoroutine(RunCaughtDramaticRoutine(
                caughtWithMirrorNote: false,
                customBark: $"{sp.Name.ToUpperInvariant()} JUST TOLD ME EVERYTHING. STAND UP. YOUR EXAM IS OVER.",
                barkDelay: 1.55f));
        }

        private void TriggerSeatNpcReaction(string seatCode, StudentReactionPose pose, float dur)
        {
            if (string.IsNullOrEmpty(seatCode)) return;
            if (!activeSeatNpcs.TryGetValue(seatCode, out GameObject npc) || npc == null)
                npc = GameObject.Find($"NPC_ExamStudent_{seatCode}");
            if (npc == null) return;
            npc.GetComponent<AmbientNPCAnimator>()?.TriggerStudentReaction(pose, dur);
        }

        /// <summary>The chair sits this far in front of its desk, matching the scene's NPC placement.</summary>
        private const float SeatChairZOffset = 0.64f;

        private static Vector3 SeatChairWorldPos(string seatCode) =>
            StudentRegistry.GetDeskWorldPos(seatCode) + new Vector3(0f, 0f, -SeatChairZOffset);

        /// <summary>
        /// Every NPC_ExamStudent_* in the loaded scenes, keyed by the seat in its name.
        ///
        /// This walks the scene roots rather than calling GameObject.Find, because Find skips
        /// inactive objects and returns null without a word — which is indistinguishable from
        /// "the seating simply did not apply".
        /// </summary>
        private static Dictionary<string, GameObject> ResolveSeatNpcs()
        {
            var map = new Dictionary<string, GameObject>();
            const string prefix = "NPC_ExamStudent_";

            for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        string n = t.gameObject.name;
                        if (!n.StartsWith(prefix)) continue;
                        string code = n.Substring(prefix.Length);
                        if (!map.ContainsKey(code)) map[code] = t.gameObject;
                    }
                }
            }
            return map;
        }

        /// <summary>
        /// Seat the hall around wherever the player chose to sit on the Principal's laptop.
        ///
        /// There is one NPC fewer than there are desks, so exactly one chair is empty — the
        /// player's. Everyone keeps their own desk except the student whose desk the player took,
        /// and that one student moves into the chair the player vacated.
        /// </summary>
        private void ApplyExamHallSeating(string playerSeatCode)
        {
            // Restore any prior relocation first so retries or repeated swaps start from true scene positions.
            for (int i = movedSeatNpcs.Count - 1; i >= 0; i--)
                if (movedSeatNpcs[i].Key != null)
                    movedSeatNpcs[i].Key.transform.position = movedSeatNpcs[i].Value;
            movedSeatNpcs.Clear();
            activeSeatNpcs.Clear();

            Dictionary<string, GameObject> npcs = ResolveSeatNpcs();

            if (npcs.Count == 0)
            {
                Debug.LogWarning("[ExamPanic] Seating: found no NPC_ExamStudent_* objects, so the hall " +
                                 "cannot be re-seated. Re-run Exam Panic > Wire Complete Gameplay Systems into Scene.");
                return;
            }

            // Primary path: seat every 3D classmate strictly from StudentRegistry.Roster so 3D bodies,
            // portraits, NeighborPeekOverlayUI, SeatingChartUI, and TriggerSeatNpcReaction ALWAYS agree
            // regardless of how many seat swaps happened on the Principal's Laptop!
            StudentRegistry reg = StudentRegistry.Instance;
            if (reg != null && reg.Roster != null && reg.Roster.Count > 0)
            {
                int placedCount = 0;
                foreach (StudentProfile sp in reg.Roster)
                {
                    if (sp == null || sp.IsPlayerSeat || string.IsNullOrEmpty(sp.SceneNpcSeatCode)) continue;
                    if (!npcs.TryGetValue(sp.SceneNpcSeatCode, out GameObject npc) || npc == null) continue;

                    activeSeatNpcs[sp.SeatCode] = npc;
                    Vector3 targetPos = SeatChairWorldPos(sp.SeatCode);
                    if ((npc.transform.position - targetPos).sqrMagnitude > 0.0001f)
                    {
                        movedSeatNpcs.Add(new KeyValuePair<GameObject, Vector3>(npc, npc.transform.position));
                        npc.transform.position = targetPos;
                    }
                    placedCount++;
                }

                Debug.Log($"[ExamPanic] Seating: player at {playerSeatCode}; synced all {placedCount} classmates to StudentRegistry roster.");
                return;
            }

            // Fallback when StudentRegistry has not generated a roster yet (e.g. isolated debug jump).
            string naturallyEmptySeat = null;
            foreach (string code in StudentRegistry.SeatCodes)
                if (!npcs.ContainsKey(code)) { naturallyEmptySeat = code; break; }

            if (naturallyEmptySeat == null)
            {
                Debug.LogWarning("[ExamPanic] Seating: every desk already has an NPC, so there is no chair " +
                                 "free for the player. Check for a duplicate NPC_ExamStudent_* in the scene.");
                return;
            }

            foreach (var kv in npcs)
                activeSeatNpcs[kv.Key] = kv.Value;

            if (playerSeatCode == naturallyEmptySeat)
                return;

            if (!npcs.TryGetValue(playerSeatCode, out GameObject displaced) || displaced == null)
            {
                Debug.LogWarning($"[ExamPanic] Seating: no NPC_ExamStudent_{playerSeatCode} in the scene, so the " +
                                 $"desk the player took cannot be cleared. The player will sit inside a classmate.");
                return;
            }

            movedSeatNpcs.Add(new KeyValuePair<GameObject, Vector3>(displaced, displaced.transform.position));
            displaced.transform.position = SeatChairWorldPos(naturallyEmptySeat);
            activeSeatNpcs.Remove(playerSeatCode);
            activeSeatNpcs[naturallyEmptySeat] = displaced;

            Debug.Log($"[ExamPanic] Seating: player at {playerSeatCode}; moved {displaced.name} " +
                      $"to the free desk at {naturallyEmptySeat}.");
        }

        private void StartInvigilatorAI()
        {
            GameObject invObj = GameObject.Find("NPC_ExamHall_Invigilator");
            if (invObj == null) return;
            InvigilatorAI ai = invObj.GetComponent<InvigilatorAI>();
            if (ai == null) ai = invObj.AddComponent<InvigilatorAI>();
            ai.BeginExamPatrol(assignedDeskPos);
        }
    }
}
