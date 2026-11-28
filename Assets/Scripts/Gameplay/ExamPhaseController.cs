using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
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
        ActInnocent
    }

    /// <summary>
    /// Phase 2 (2-Minute Seated Exam) Controller:
    /// Seats player at assigned desk (A1 or rigged B2 next to Topper Maya),
    /// renders animated 3D desk/hand cheat props (live ink exam sheet, scribbling pen,
    /// pocket crib sheet, glowing UV ink wrist light, water bottle),
    /// drives exaggerated leaning/cheating animations, Brain Memory Buffer, and Suspicion/Caught loop.
    /// </summary>
    public class ExamPhaseController : MonoBehaviour
    {
        public static ExamPhaseController Instance { get; private set; }

        public float ExamScorePercent { get; private set; }
        public float MemoryBuffer { get; private set; } // 0..1 charged by peeking/reading cheats!
        public float SuspicionPercent { get; private set; }
        public ExamAction CurrentAction { get; private set; } = ExamAction.Idle;
        public bool IsVisiblyCheating =>
            CurrentAction == ExamAction.PeekingLeft ||
            CurrentAction == ExamAction.PeekingRight ||
            CurrentAction == ExamAction.CribSheet ||
            CurrentAction == ExamAction.UVPenlight;

        private bool examRunning;
        private bool caughtSequenceRunning;
        private bool warningTriggered;
        private int warningCount;
        private int timesPeeked;
        private int closeCalls;
        private float peakSuspicion;
        private ExamAction lastFrameAction;

        private Transform playerTransform;
        private CharacterController playerCC;
        private Camera mainCam;
        private Vector3 baseSeatCamPos;
        private Vector3 assignedDeskPos;
        private bool sittingNextToMaya;

        // Seated free-look angles & smooth exaggerated lean/zoom offsets
        private float lookYaw;
        private float lookPitch = 14f;
        private float curLeanX;
        private float curRollZ;
        private float curFov = 60f;
        private float shakeTimer;
        private float shakeAmp;
        private float heartbeatTimer;
        private float rustleCooldown;
        private float bottleWatchTimer;

        // 3D Tactile Desk & Hand Props
        private GameObject examPropsRoot;
        private Texture2D examPaperTex;
        private int lastDrawnInkLines;
        private Transform pencilTr;
        private Transform cribSheetTr;
        private Transform uvWristTr;
        private Light uvLight;
        private Transform bottleTr;

        // Seat swap backup if player rigged Seat B2
        private GameObject swappedOutNpc;
        private Vector3 swappedNpcOrigPos;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        public void BeginExam(string seatCode)
        {
            GameObject pObj = GameObject.FindWithTag("Player");
            if (pObj == null) return;
            playerTransform = pObj.transform;
            playerCC = pObj.GetComponent<CharacterController>();
            mainCam = pObj.GetComponentInChildren<Camera>();

            sittingNextToMaya = seatCode == "B2";
            assignedDeskPos = sittingNextToMaya
                ? new Vector3(-1.4f, 0f, 40.4f)   // Seat B2 (Maya is at B3 = +1.4, 40.4!)
                : new Vector3(-4.2f, 0f, 42.8f);  // Default Seat A1

            // If player rigged Seat B2, move NPC_ExamStudent_B2 to Seat A1 cleanly so nobody overlaps!
            SwapSeatNpcIfNeeded(sittingNextToMaya);

            // Reset stats
            CheatInventory inv = CheatInventory.Instance;
            ExamScorePercent = (inv != null && inv.Has(CheatTool.PrincipalExamPeek)) ? 25f : 0f;
            MemoryBuffer = (inv != null && inv.Has(CheatTool.PrincipalExamPeek)) ? 0.35f : 0f;
            SuspicionPercent = 0f;
            warningTriggered = false;
            warningCount = 0;
            timesPeeked = 0;
            closeCalls = 0;
            peakSuspicion = 0f;
            bottleWatchTimer = 0f;
            caughtSequenceRunning = false;
            CurrentAction = ExamAction.Idle;
            lastFrameAction = ExamAction.Idle;

            // Seat player neatly on the chair behind assignedDeskPos
            if (playerCC != null) playerCC.enabled = false;
            playerTransform.position = new Vector3(assignedDeskPos.x, 0f, assignedDeskPos.z - 0.62f);
            playerTransform.rotation = Quaternion.identity;

            lookYaw = 0f;
            lookPitch = 16f;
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

            // Lock mouse cursor on Desktop (on WebGL click re-locks cleanly)
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            BuildFirstPersonDeskAndCheatProps();
            StartInvigilatorAI();

            examRunning = true;
        }

        public void CleanupExamState()
        {
            examRunning = false;
            caughtSequenceRunning = false;
            if (examPropsRoot != null) Destroy(examPropsRoot);
            if (examPaperTex != null) Destroy(examPaperTex);
            if (InvigilatorAI.Instance != null) InvigilatorAI.Instance.StopExamPatrol();
            if (swappedOutNpc != null)
            {
                swappedOutNpc.transform.position = swappedNpcOrigPos;
                swappedOutNpc = null;
            }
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
            CompleteExam(passed: ExamScorePercent >= 60f, caught: false);
        }

        private void Update()
        {
            if (!examRunning || caughtSequenceRunning) return;

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            // Allow click to lock pointer smoothly in WebGL/Desktop
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            HandleSeatedLook(mouse);
            HandleExamInput(kb, mouse);
            SimulateCheatingAndSuspicion();
            AnimateCameraAndDeskProps();
            UpdateLiveExamSheetInk();
        }

        private void HandleSeatedLook(Mouse mouse)
        {
            if (mouse == null || Cursor.lockState != CursorLockMode.Locked) return;
            Vector2 d = mouse.delta.ReadValue();
            d.x = Mathf.Clamp(d.x, -70f, 70f);
            d.y = Mathf.Clamp(d.y, -70f, 70f);

            lookYaw   = Mathf.Clamp(lookYaw + d.x * 0.14f, -82f, 82f);
            lookPitch = Mathf.Clamp(lookPitch - d.y * 0.14f, -42f, 56f);
        }

        private void HandleExamInput(Keyboard kb, Mouse mouse)
        {
            CheatInventory inv = CheatInventory.Instance;

            // One-shot [3] Back-Cabinet Prank Distraction!
            if (kb != null && kb.digit3Key.wasPressedThisFrame && inv != null && inv.ConsumeDistractionCharge())
            {
                AudioManager.Instance?.PlayPrankAlarm();
                TriggerCameraShake(0.18f, 0.04f);
                InvigilatorAI.Instance?.TriggerDistraction(new Vector3(-3.8f, 0f, 36.6f));
            }

            ExamAction next = ExamAction.Idle;

            if (kb != null && (kb.sKey.isPressed || (mouse != null && mouse.rightButton.isPressed)))
                next = ExamAction.ActInnocent;
            else if (kb != null && kb.digit1Key.isPressed && inv != null && inv.Has(CheatTool.LibraryRippedPage))
                next = ExamAction.CribSheet;
            else if (kb != null && kb.digit2Key.isPressed && inv != null && inv.Has(CheatTool.ScienceLabUVInk))
                next = ExamAction.UVPenlight;
            else if (kb != null && kb.digit4Key.isPressed && inv != null && inv.Has(CheatTool.Class102WaterBottle))
                next = ExamAction.WaterBottle;
            else if (kb != null && (kb.aKey.isPressed || kb.qKey.isPressed))
                next = ExamAction.PeekingLeft;
            else if (kb != null && (kb.dKey.isPressed || kb.eKey.isPressed))
                next = ExamAction.PeekingRight;
            else if ((kb != null && kb.spaceKey.isPressed) || (mouse != null && mouse.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked))
                next = ExamAction.Writing;

            // Count transitions for stats + close-call detection + rustle sound
            if (next != lastFrameAction)
            {
                bool startedCheat = next == ExamAction.PeekingLeft || next == ExamAction.PeekingRight ||
                                    next == ExamAction.CribSheet || next == ExamAction.UVPenlight ||
                                    next == ExamAction.WaterBottle;
                if (startedCheat) timesPeeked++;

                if (next == ExamAction.CribSheet)
                {
                    AudioManager.Instance?.PlayPaperRustle();
                    InvigilatorAI.Instance?.NotifyNoiseHeard(assignedDeskPos, 5.0f);
                }

                // Close call! Hid right while teacher was actively staring!
                bool hidFromCheat = (lastFrameAction == ExamAction.CribSheet || lastFrameAction == ExamAction.PeekingLeft || lastFrameAction == ExamAction.PeekingRight) &&
                                    (next == ExamAction.Writing || next == ExamAction.ActInnocent || next == ExamAction.Idle);
                if (hidFromCheat && InvigilatorAI.Instance != null && InvigilatorAI.Instance.IsWatchingPlayer && SuspicionPercent >= 35f)
                    closeCalls++;

                lastFrameAction = next;
            }

            CurrentAction = next;
        }

        private void SimulateCheatingAndSuspicion()
        {
            float dt = Time.deltaTime;
            InvigilatorAI ai = InvigilatorAI.Instance;
            bool watched = ai != null && ai.IsWatchingPlayer;
            float watchMult = ai != null ? Mathf.Max(0.45f, ai.WatchIntensity) : 0.5f;
            float calmMult = CheatInventory.Instance != null ? CheatInventory.Instance.SuspicionMultiplier : 1.0f;

            // 1. Score & Memory Buffer Progression
            switch (CurrentAction)
            {
                case ExamAction.Writing:
                {
                    if (MemoryBuffer > 0.01f)
                    {
                        float burn = Mathf.Min(MemoryBuffer, dt * 0.22f);
                        MemoryBuffer -= burn;
                        ExamScorePercent += dt * 6.8f; // Super fast writing while Memory Buffer has cheated answers!
                    }
                    else
                    {
                        ExamScorePercent += dt * 1.35f; // Slow guessing when brain is empty!
                    }
                    break;
                }

                case ExamAction.PeekingRight:
                {
                    // If seated at B2, Maya (99% GPA) is immediately to our RIGHT (B3)!
                    float gain = sittingNextToMaya ? 0.34f : 0.14f;
                    MemoryBuffer = Mathf.Clamp01(MemoryBuffer + dt * gain);
                    ExamScorePercent += dt * (sittingNextToMaya ? 2.4f : 0.7f);
                    break;
                }

                case ExamAction.PeekingLeft:
                {
                    float gain = sittingNextToMaya ? 0.14f : 0.06f; // Left of A1 is empty wall!
                    MemoryBuffer = Mathf.Clamp01(MemoryBuffer + dt * gain);
                    ExamScorePercent += dt * (sittingNextToMaya ? 0.8f : 0.2f);
                    break;
                }

                case ExamAction.CribSheet:
                {
                    MemoryBuffer = Mathf.Clamp01(MemoryBuffer + dt * 0.32f);
                    ExamScorePercent += dt * 2.2f;
                    rustleCooldown -= dt;
                    if (rustleCooldown <= 0f)
                    {
                        rustleCooldown = 1.6f;
                        AudioManager.Instance?.PlayPaperRustle();
                        ai?.NotifyNoiseHeard(assignedDeskPos, 4.8f);
                    }
                    break;
                }

                case ExamAction.UVPenlight:
                {
                    MemoryBuffer = Mathf.Clamp01(MemoryBuffer + dt * 0.24f);
                    ExamScorePercent += dt * 1.6f;
                    break;
                }

                case ExamAction.WaterBottle:
                {
                    MemoryBuffer = Mathf.Clamp01(MemoryBuffer + dt * 0.17f);
                    ExamScorePercent += dt * 1.1f;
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
                        suspDelta = 48f * watchMult * calmMult;
                        break;
                    case ExamAction.PeekingLeft:
                    case ExamAction.PeekingRight:
                        suspDelta = 36f * watchMult * calmMult;
                        break;
                    case ExamAction.UVPenlight:
                        // Silent & subtle — only dangerous when teacher is close (< 4.2m)!
                        float dist = Vector3.Distance(ai.transform.position, assignedDeskPos);
                        suspDelta = (dist < 4.2f ? 22f : 6f) * watchMult * calmMult;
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

            // Heartbeat thump when Suspicion >= 42%
            if (SuspicionPercent >= 42f)
            {
                heartbeatTimer -= dt;
                if (heartbeatTimer <= 0f)
                {
                    heartbeatTimer = Mathf.Lerp(0.85f, 0.34f, (SuspicionPercent - 42f) / 58f);
                    AudioManager.Instance?.PlayHeartbeat();
                }
            }

            // 3. 50% First Warning Desk-Slam Strike!
            if (!warningTriggered && SuspicionPercent >= 50f)
            {
                warningTriggered = true;
                warningCount++;
                ai?.TriggerWarningDeskSlam();
            }

            // 4. Win or Caught Check
            if (SuspicionPercent >= 100f)
            {
                StartCoroutine(RunCaughtDramaticRoutine());
            }
            else if (ExamScorePercent >= 100f)
            {
                ExamScorePercent = 100f;
                CompleteExam(passed: true, caught: false);
            }
        }

        private IEnumerator RunCaughtDramaticRoutine()
        {
            caughtSequenceRunning = true;
            AudioManager.Instance?.PlayCaught();
            TriggerCameraShake(0.65f, 0.22f);
            InvigilatorAI.Instance?.TriggerCaughtSequence();

            DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "CAUGHT RED-HANDED!! HAND OVER THAT EXAM PAPER RIGHT NOW!!", 2.2f);

            // Dramatic snap-zoom toward the accusing Invigilator!
            float t = 0f;
            Quaternion startRot = mainCam != null ? mainCam.transform.rotation : Quaternion.identity;
            while (t < 1.35f)
            {
                t += Time.deltaTime;
                if (mainCam != null && InvigilatorAI.Instance != null)
                {
                    Vector3 facePos = InvigilatorAI.Instance.transform.position + Vector3.up * 1.48f;
                    Quaternion targetRot = Quaternion.LookRotation((facePos - mainCam.transform.position).normalized, Vector3.up);
                    mainCam.transform.rotation = Quaternion.Slerp(startRot, targetRot, Mathf.Clamp01(t * 2.8f));
                    mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, 36f, Time.deltaTime * 4f);
                }
                yield return null;
            }

            CompleteExam(passed: false, caught: true);
        }

        private void CompleteExam(bool passed, bool caught)
        {
            examRunning = false;
            InvigilatorAI.Instance?.StopExamPatrol();

            ExamRunSummary summary = new ExamRunSummary
            {
                Passed = passed,
                CaughtRedHanded = caught,
                MissedLateBell = false,
                FinalScorePercent = ExamScorePercent,
                ExamTimeLeft = GameFlowManager.Instance != null ? GameFlowManager.Instance.ExamTimeRemaining : 0f,
                ToolsGathered = CheatInventory.Instance != null ? CheatInventory.Instance.MainObjectivesCompleted : 0,
                TeacherWarnings = warningCount,
                TimesPeeked = timesPeeked,
                CloseCalls = closeCalls,
                PeakSuspicion = peakSuspicion
            };

            GameFlowManager.Instance?.FinishExam(summary);
        }

        private void AnimateCameraAndDeskProps()
        {
            if (mainCam == null) return;
            float dt = Time.deltaTime;

            // Exaggerated camera lean, roll & zoom targets!
            float targetLeanX = CurrentAction == ExamAction.PeekingLeft  ? -0.62f :
                                CurrentAction == ExamAction.PeekingRight ?  0.62f : 0f;
            float targetRollZ = CurrentAction == ExamAction.PeekingLeft  ?  15f :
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

            // Exaggerated scribbling pencil on desk
            if (pencilTr != null)
            {
                if (CurrentAction == ExamAction.Writing)
                {
                    float speed = MemoryBuffer > 0.05f ? 28f : 11f;
                    float sx = Mathf.Sin(Time.time * speed) * 0.055f;
                    float sz = Mathf.Cos(Time.time * speed * 0.6f) * 0.025f;
                    pencilTr.localPosition = Vector3.Lerp(pencilTr.localPosition, new Vector3(0.05f + sx, 0.85f, 0.02f + sz), dt * 20f);
                    pencilTr.localRotation = Quaternion.Euler(48f + Mathf.Sin(Time.time * speed) * 8f, -18f, -24f);
                }
                else
                {
                    pencilTr.localPosition = Vector3.Lerp(pencilTr.localPosition, new Vector3(0.24f, 0.80f, -0.04f), dt * 12f);
                    pencilTr.localRotation = Quaternion.Euler(90f, 15f, 0f);
                }
            }

            // Exaggerated Pocket Crib Sheet whip-up / slam-hide!
            if (cribSheetTr != null)
            {
                Vector3 cribTarget = CurrentAction == ExamAction.CribSheet
                    ? new Vector3(-0.18f, -0.14f, 0.44f)
                    : new Vector3(-0.22f, -0.55f, 0.30f);
                cribSheetTr.localPosition = Vector3.Lerp(cribSheetTr.localPosition, cribTarget, dt * 18f);
                cribSheetTr.localRotation = Quaternion.Euler(CurrentAction == ExamAction.CribSheet ? -12f : 45f, 10f, 4f);
            }

            // Exaggerated UV Penlight & Neon Wrist Reveal!
            if (uvWristTr != null)
            {
                bool activeUV = CurrentAction == ExamAction.UVPenlight;
                Vector3 uvTarget = activeUV
                    ? new Vector3(-0.14f, -0.18f, 0.40f)
                    : new Vector3(-0.35f, -0.58f, 0.25f);
                uvWristTr.localPosition = Vector3.Lerp(uvWristTr.localPosition, uvTarget, dt * 16f);
                if (uvLight != null) uvLight.enabled = activeUV;
            }

            // Subtle Water-Bottle sip & label squint!
            if (bottleTr != null)
            {
                bool activeBottle = CurrentAction == ExamAction.WaterBottle;
                Vector3 bTarget = activeBottle
                    ? new Vector3(0.18f, -0.10f, 0.42f)
                    : new Vector3(0.32f, -0.48f, 0.56f);
                bottleTr.localPosition = Vector3.Lerp(bottleTr.localPosition, bTarget, dt * 13f);
                bottleTr.localRotation = Quaternion.Euler(activeBottle ? -18f : 0f, activeBottle ? -35f : 0f, activeBottle ? 12f : 0f);
            }
        }

        private void BuildFirstPersonDeskAndCheatProps()
        {
            if (examPropsRoot != null) Destroy(examPropsRoot);
            examPropsRoot = new GameObject("ExamFP_Props");
            examPropsRoot.transform.position = assignedDeskPos;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // 1. Live Ink-Filling 3D Exam Sheet resting flush on top of player's desk!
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

            // 2. 3D Wooden Yellow Pencil!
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

            // Camera-parented hand props (whip smoothly into view!)
            if (mainCam == null) return;
            CheatInventory inv = CheatInventory.Instance;

            // 3. Pocket Ripped Crib Sheet ([1])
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

            // 4. Glowing UV Formula Strip + Violet Light ([2])
            if (inv != null && inv.Has(CheatTool.ScienceLabUVInk))
            {
                GameObject uv = GameObject.CreatePrimitive(PrimitiveType.Quad);
                uv.name = "FP_UVWrist";
                uv.transform.SetParent(mainCam.transform, false);
                uv.transform.localPosition = new Vector3(-0.35f, -0.58f, 0.25f);
                uv.transform.localScale = new Vector3(0.24f, 0.12f, 1f);
                Destroy(uv.GetComponent<Collider>());
                Material uvm = new Material(lit);
                Texture2D uvTex = CreateFormulaPaperTexture(new Color(0.10f, 0.06f, 0.22f), new Color(0.22f, 0.98f, 1.0f));
                uvm.SetTexture("_BaseMap", uvTex);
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

            // 5. Clear Water Bottle with Micro-Formula Label ([4])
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
            int targetLines = Mathf.RoundToInt((ExamScorePercent / 100f) * 14f);
            if (targetLines == lastDrawnInkLines) return;
            lastDrawnInkLines = targetLines;

            int w = examPaperTex.width, h = examPaperTex.height;
            Color paper = new Color(0.97f, 0.97f, 0.95f);
            Color rule  = new Color(0.78f, 0.86f, 0.96f);
            Color ink   = new Color(0.10f, 0.18f, 0.56f);
            Color hdr   = new Color(0.75f, 0.18f, 0.18f);

            Color[] px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = paper;

            // Top red header bar
            for (int y = h - 34; y < h - 22; y++)
                for (int x = 22; x < w - 22; x++) px[y * w + x] = hdr;

            // Ruled lines + dynamic ink writing filling top-to-bottom!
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
                        if ((x / 18) % 5 == 0 && (x % 18) < 4) continue; // natural word spaces
                        int wy = ly + 4 + Mathf.RoundToInt(Mathf.Sin(x * 0.45f + line) * 2.2f);
                        if (wy >= 0 && wy < h) px[wy * w + x] = ink;
                        if (wy + 1 < h) px[(wy + 1) * w + x] = ink;
                    }
                }
            }

            examPaperTex.SetPixels(px);
            examPaperTex.Apply();
        }

        private static Texture2D CreateFormulaPaperTexture(Color bg, Color ink)
        {
            int w = 128, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool line = (y % 14 >= 6 && y % 14 <= 9) && x > 10 && x < w - 10 && ((x / 9 + y) % 4 != 0);
                    tex.SetPixel(x, y, line ? ink : bg);
                }
            }
            tex.Apply();
            return tex;
        }

        private void SwapSeatNpcIfNeeded(bool moveB2ToA1)
        {
            if (!moveB2ToA1) return;
            GameObject b2Npc = GameObject.Find("NPC_ExamStudent_B2");
            if (b2Npc != null)
            {
                swappedOutNpc = b2Npc;
                swappedNpcOrigPos = b2Npc.transform.position;
                // Move Alex cleanly into Seat A1 (-4.2, 0, 42.16)
                b2Npc.transform.position = new Vector3(-4.2f, 0f, 42.16f);
            }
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
