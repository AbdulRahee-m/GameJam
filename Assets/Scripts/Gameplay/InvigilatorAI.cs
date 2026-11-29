using UnityEngine;
using ExamPanic.Interaction;
using ExamPanic.NPC;

namespace ExamPanic.Gameplay
{
    public enum InvigilatorState
    {
        PodiumScan,
        AislePatrol,
        TelegraphFakeTurn,
        FakeTurnScan,
        SuspiciousStare,
        WarningMarch,
        WarningSlam,
        DistractedRun,
        DistractedInspect,
        OverdueCorridorMarch,
        OverdueWashroomInspect,
        OverdueReturnToHall,
        CaughtFreeze
    }

    /// <summary>
    /// Exam Hall Invigilator Teacher AI:
    /// - Classroom Patrol, Telegraphed Fake-Out Turns, Noise Detection, Warning Slam & Distractions
    /// - 30-Second Washroom Pass Overdue Physical Search:
    ///   Walks real corridor markers with audible heel footsteps -> clicks Washroom door open ->
    ///   checks real moving player with Physics.Raycast occlusion (closed cubicle walls genuinely block sight!) ->
    ///   0.7s unobstructed dwell with exposed note = Caught; stowed = Warning + Back to Desk!
    /// </summary>
    public class InvigilatorAI : MonoBehaviour
    {
        public static InvigilatorAI Instance { get; private set; }

        public float walkSpeed = 2.05f;
        public float runSpeed = 3.55f;
        public float visionHalfAngle = 62f;

        public InvigilatorState State { get; private set; } = InvigilatorState.PodiumScan;
        public bool IsDistracted => State == InvigilatorState.DistractedRun || State == InvigilatorState.DistractedInspect;
        public bool IsInCorridorSearch => State == InvigilatorState.OverdueCorridorMarch ||
                                          State == InvigilatorState.OverdueWashroomInspect ||
                                          State == InvigilatorState.OverdueReturnToHall;
        public bool IsWatchingPlayer { get; private set; }
        public float WatchIntensity { get; private set; }

        private AmbientNPCAnimator npcAnim;
        private Vector3 startPos;
        private Quaternion startRot;
        private bool examActive;

        private readonly Vector3[] patrolWaypoints =
        {
            new Vector3( 0.00f, 0f, 44.30f),
            new Vector3(-2.80f, 0f, 44.10f),
            new Vector3(-2.80f, 0f, 37.10f),
            new Vector3( 0.00f, 0f, 37.10f),
            new Vector3( 0.00f, 0f, 44.10f),
            new Vector3( 2.80f, 0f, 44.10f),
            new Vector3( 2.80f, 0f, 37.10f),
            new Vector3( 0.00f, 0f, 37.10f)
        };

        // Authored corridor route for Overdue Washroom Pass search (zero wall clipping & never blocks narrow doorway!)
        private readonly Vector3[] overdueSearchRoute =
        {
            new Vector3( 0.00f, 0f, 36.80f), // Exam Hall Inside Door
            new Vector3( 0.00f, 0f, 35.10f), // Corridor North
            new Vector3( 0.00f, 0f, 32.10f), // Corridor outside Washroom
            new Vector3(-1.45f, 0f, 32.10f), // Washroom Doorstep (door click — keeps exit lane wide open!)
            new Vector3(-1.55f, 0f, 32.45f)  // Offset beside open doorway looking cleanly into Washroom without blocking!
        };

        private int wpIndex;
        private int searchWpIndex;
        private int returnWpIndex;
        private float stateTimer;
        private float fakeTurnCooldown;
        private float footstepTimer;
        private float exposedDwellTimer;
        private float cleanSightTimer;
        private bool washroomDoorOpenedForSearch;
        private bool searchFoundCleanHandled;
        private Transform searchPlayerTarget;

        private Vector3 distractionTarget;
        private Vector3 playerDeskPos;
        private Vector3 warningStandPos;

        private GameObject alertSignRoot;
        private TextMesh alertTextMesh;

        private void Awake()
        {
            Instance = this;
            npcAnim = GetComponent<AmbientNPCAnimator>();
            startPos = transform.position;
            startRot = transform.rotation;
            BuildOverheadAlertSign();
        }

        public void BeginExamPatrol(Vector3 assignedDeskWorldPos)
        {
            playerDeskPos = assignedDeskWorldPos;
            float aisleX = assignedDeskWorldPos.x < -2.5f ? -2.80f : (assignedDeskWorldPos.x > 2.5f ? 2.80f : 0.00f);
            warningStandPos = new Vector3(aisleX, 0f, assignedDeskWorldPos.z - 0.15f);

            // Substitute Invigilator Daily Notice: faster, more erratic patrol!
            bool isSub = GameFlowManager.Instance != null &&
                         GameFlowManager.Instance.TodayConfig != null &&
                         GameFlowManager.Instance.TodayConfig.HasNotice(DailyNoticeKind.SubstituteInvigilator);
            walkSpeed = isSub ? 2.65f : 2.10f;
            runSpeed  = isSub ? 4.05f : 3.55f;

            transform.position = new Vector3(0f, 0f, 44.35f);
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            wpIndex = 1;
            fakeTurnCooldown = isSub ? 9.5f : 14f;
            examActive = true;
            // Guaranteed safe first glance: start facing slightly toward the blackboard!
            transform.rotation = Quaternion.Euler(0f, 20f, 0f);
            EnterState(InvigilatorState.PodiumScan, isSub ? 3.8f : 5.5f);
        }

        public void StopExamPatrol()
        {
            examActive = false;
            IsWatchingPlayer = false;
            WatchIntensity = 0f;
            transform.position = startPos;
            transform.rotation = startRot;
            npcAnim?.SetInvigilatorPose(InvigilatorPose.IdlePodium);
            UpdateAlertSign("", Color.clear);
        }

        /// <summary>
        /// Steps Mr. Sterling cleanly clear of the player's exit aisle when granting the 30s Washroom Pass
        /// so he never stands directly in front of the player's camera or blocks the aisle!
        /// </summary>
        public void ClearPlayerExitAisle(Vector3 playerStandPos)
        {
            if (!examActive || IsInCorridorSearch) return;
            float dist = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z),
                                          new Vector3(playerStandPos.x, 0f, playerStandPos.z));
            if (dist < 2.2f)
            {
                // Shift gently toward front podium side away from the player's standing lane
                float safeX = playerStandPos.x < 0f ? 1.85f : -1.85f;
                transform.position = new Vector3(safeX, 0f, Mathf.Max(43.2f, transform.position.z));
                EnterState(InvigilatorState.PodiumScan, 4.5f);
            }
        }

        public void StartOverdueWashroomSearch(Transform player)
        {
            if (!examActive || State == InvigilatorState.CaughtFreeze) return;
            searchPlayerTarget = player;
            searchWpIndex = 0;
            exposedDwellTimer = 0f;
            cleanSightTimer = 0f;
            washroomDoorOpenedForSearch = false;
            searchFoundCleanHandled = false;
            footstepTimer = 0.2f;
            EnterState(InvigilatorState.OverdueCorridorMarch, 20f);
        }

        public void ResumePatrolAfterExcursion()
        {
            if (!examActive || State == InvigilatorState.CaughtFreeze) return;
            if (IsInCorridorSearch)
            {
                // Snap/return cleanly back inside Exam Hall podium if player beat her to the chair!
                if (transform.position.z < 36.2f)
                {
                    transform.position = new Vector3(0f, 0f, 43.8f);
                    transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                }
                EnterState(InvigilatorState.PodiumScan, 4.0f);
            }
        }

        public float DistractionTimeRemaining => IsDistracted ? Mathf.Max(0f, stateTimer) : 0f;

        public void TriggerDistraction(Vector3 targetWorldPos, string bark, float inspectDuration = 6.5f)
        {
            if (!examActive || State == InvigilatorState.CaughtFreeze || State == InvigilatorState.WarningSlam || IsInCorridorSearch)
                return;

            // Stacking two distractions (e.g., Sneezer + Bribed Distraction / Prank Remote) extends her
            // away window to 10+ seconds — enabling the Front-Desk Answer-Key Heist!
            if (IsDistracted)
            {
                stateTimer = Mathf.Min(15f, stateTimer + inspectDuration * 0.85f);
                if (!string.IsNullOrEmpty(bark))
                    DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", bark + " (DISTRACTION STACKED!)", 3.2f);
                return;
            }

            distractionTarget = new Vector3(Mathf.Clamp(targetWorldPos.x, -4.4f, 4.4f), 0f, Mathf.Clamp(targetWorldPos.z + 0.5f, 36.8f, 43.2f));
            EnterState(InvigilatorState.DistractedRun, Mathf.Max(8f, inspectDuration + 2.5f));
            pendingDistractInspectDuration = inspectDuration;
            if (!string.IsNullOrEmpty(bark))
                DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", bark, 3.4f);
        }

        private float pendingDistractInspectDuration = 6.8f;

        public void TriggerWarningDeskSlam()
        {
            if (!examActive || State == InvigilatorState.CaughtFreeze || IsInCorridorSearch) return;
            EnterState(InvigilatorState.WarningMarch, 8f);
        }

        public void TriggerCaughtSequence()
        {
            if (!examActive) return;
            EnterState(InvigilatorState.CaughtFreeze, 5f);
            Vector3 lookPt = searchPlayerTarget != null && IsInCorridorSearch ? searchPlayerTarget.position : playerDeskPos;
            FacePoint(lookPt, 999f);
        }

        public void NotifyNoiseHeard(Vector3 sourcePos, float radius)
        {
            if (!examActive || IsDistracted || IsInCorridorSearch || State == InvigilatorState.WarningMarch ||
                State == InvigilatorState.WarningSlam || State == InvigilatorState.CaughtFreeze)
                return;

            if (Vector3.Distance(transform.position, sourcePos) <= radius)
            {
                if (State == InvigilatorState.AislePatrol || State == InvigilatorState.PodiumScan)
                {
                    AudioManager.Instance?.PlayTeacherAlert();
                    EnterState(InvigilatorState.SuspiciousStare, 2.8f);
                }
            }
        }

        private void Update()
        {
            if (!examActive) return;
            if (GameFlowManager.Instance != null && GameFlowManager.Instance.IsClockPaused) return;

            stateTimer -= Time.deltaTime;
            if (fakeTurnCooldown > 0f) fakeTurnCooldown -= Time.deltaTime;

            if (!IsInCorridorSearch) UpdateDeskVisionCheck();
            TickStateMachine();
            UpdateOverheadBillboard();
        }

        private void UpdateDeskVisionCheck()
        {
            if (IsDistracted || State == InvigilatorState.CaughtFreeze ||
                (ExamPhaseController.Instance != null && ExamPhaseController.Instance.IsAway))
            {
                IsWatchingPlayer = false;
                WatchIntensity = 0f;
                return;
            }

            Vector3 toPlayer = playerDeskPos - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (dist < 0.01f) { IsWatchingPlayer = true; WatchIntensity = 1f; return; }

            float angle = Vector3.Angle(transform.forward, toPlayer.normalized);
            float effectiveHalfAngle = dist < 2.6f ? 88f : visionHalfAngle;

            if (angle <= effectiveHalfAngle && dist <= 12.5f)
            {
                IsWatchingPlayer = true;
                float distFactor = Mathf.Clamp01(1.25f - (dist / 12.5f));
                float angleFactor = Mathf.Clamp01(1f - (angle / effectiveHalfAngle) * 0.45f);
                WatchIntensity = Mathf.Clamp01(distFactor * angleFactor);
            }
            else
            {
                IsWatchingPlayer = false;
                WatchIntensity = 0f;
            }
        }

        /// <summary>
        /// Real occluded Physics.Raycast check outside class!
        /// Solid walls and closed washroom/cubicle doors genuinely block sight!
        /// </summary>
        private bool HasUnobstructedSightToMovingPlayer()
        {
            if (searchPlayerTarget == null) return false;
            Vector3 eyePos = transform.position + Vector3.up * 1.52f;
            Vector3 targetPos = searchPlayerTarget.position + Vector3.up * 1.38f;
            Vector3 dir = targetPos - eyePos;
            float dist = dir.magnitude;
            if (dist > 11.5f) return false;

            if (Physics.Raycast(eyePos, dir.normalized, out RaycastHit hit, dist - 0.25f, ~0, QueryTriggerInteraction.Ignore))
            {
                // If hit belongs to the player, we see them; if it hits a wall or closed cubicle door, sight is BLOCKED!
                if (!hit.collider.CompareTag("Player") && hit.collider.GetComponentInParent<ExamPanic.Player.PlayerController>() == null)
                    return false;
            }
            return true;
        }

        private void TickStateMachine()
        {
            switch (State)
            {
                case InvigilatorState.PodiumScan:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.IdlePodium);
                    // First 3s of podium scan: glance at blackboard (safe opening window!), then scan room!
                    float targetYaw = stateTimer > 2.8f ? 10f : (180f + Mathf.Sin(Time.time * 0.9f) * 38f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, targetYaw, 0f), Time.deltaTime * 3.0f);
                    UpdateAlertSign(IsWatchingPlayer && ExamPhaseController.Instance != null && ExamPhaseController.Instance.IsVisiblyCheating ? "?" : "", new Color(1f, 0.85f, 0.22f));

                    if (stateTimer <= 0f)
                        EnterState(InvigilatorState.AislePatrol, 12f);
                    break;
                }

                case InvigilatorState.AislePatrol:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.PatrolWalking);
                    Vector3 target = patrolWaypoints[wpIndex];
                    if (MoveToward(target, walkSpeed))
                    {
                        wpIndex = (wpIndex + 1) % patrolWaypoints.Length;
                        if (wpIndex == 1)
                        {
                            EnterState(InvigilatorState.PodiumScan, Random.Range(4.2f, 5.8f));
                            break;
                        }
                    }

                    if (fakeTurnCooldown <= 0f && Mathf.Abs(transform.position.z - 40.5f) < 1.2f)
                    {
                        fakeTurnCooldown = Random.Range(13f, 20f);
                        if (Random.value < 0.55f)
                        {
                            AudioManager.Instance?.PlayDialogueBlip();
                            EnterState(InvigilatorState.TelegraphFakeTurn, 0.85f);
                            break;
                        }
                    }

                    if (IsWatchingPlayer && ExamPhaseController.Instance != null && ExamPhaseController.Instance.IsVisiblyCheating)
                    {
                        AudioManager.Instance?.PlayTeacherAlert();
                        EnterState(InvigilatorState.SuspiciousStare, 2.6f);
                        break;
                    }

                    UpdateAlertSign("", Color.clear);
                    break;
                }

                case InvigilatorState.TelegraphFakeTurn:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.TelegraphFakeTurn);
                    UpdateAlertSign("...", new Color(1f, 0.92f, 0.45f));
                    if (stateTimer <= 0f) EnterState(InvigilatorState.FakeTurnScan, 2.2f);
                    break;
                }

                case InvigilatorState.FakeTurnScan:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.SuspiciousLean);
                    FacePoint(playerDeskPos, 8.5f);
                    UpdateAlertSign("?", new Color(1f, 0.82f, 0.22f));
                    if (stateTimer <= 0f) EnterState(InvigilatorState.AislePatrol, 10f);
                    break;
                }

                case InvigilatorState.SuspiciousStare:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.SuspiciousLean);
                    FacePoint(playerDeskPos, 7.5f);
                    UpdateAlertSign("!?", new Color(1f, 0.52f, 0.14f));
                    if (ExamPhaseController.Instance != null && ExamPhaseController.Instance.IsVisiblyCheating)
                        stateTimer = Mathf.Max(stateTimer, 1.3f);
                    if (stateTimer <= 0f) EnterState(InvigilatorState.AislePatrol, 10f);
                    break;
                }

                case InvigilatorState.WarningMarch:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.DistractedRun);
                    UpdateAlertSign("!", new Color(1f, 0.35f, 0.12f));
                    if (MoveToward(warningStandPos, runSpeed) || stateTimer <= 0f)
                    {
                        AudioManager.Instance?.PlayDeskSlam();
                        AudioManager.Instance?.PlayVoiceTeacherWarning();
                        SchoolAtmosphereAndVFX.Instance?.BurstAngerSteam(transform.position + Vector3.up * 1.9f);
                        ExamPhaseController.Instance?.TriggerCameraShake(0.38f, 0.14f);
                        DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "HEY!! Eyes on YOUR OWN paper! That is your ONLY warning!", 3.6f);
                        EnterState(InvigilatorState.WarningSlam, 2.9f);
                    }
                    break;
                }

                case InvigilatorState.WarningSlam:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.WarningDeskSlam);
                    FacePoint(playerDeskPos, 10f);
                    UpdateAlertSign("!!", new Color(1f, 0.22f, 0.16f));
                    if (stateTimer <= 0f) EnterState(InvigilatorState.AislePatrol, 10f);
                    break;
                }

                case InvigilatorState.DistractedRun:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.DistractedRun);
                    UpdateAlertSign("?!", new Color(0.30f, 0.86f, 1f));
                    if (MoveToward(distractionTarget, runSpeed) || stateTimer <= 0f)
                        EnterState(InvigilatorState.DistractedInspect, pendingDistractInspectDuration);
                    break;
                }

                case InvigilatorState.DistractedInspect:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.DistractedConfused);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 180f, 0f), Time.deltaTime * 6f);
                    UpdateAlertSign("?", new Color(0.30f, 0.86f, 1f));
                    if (stateTimer <= 0f) EnterState(InvigilatorState.AislePatrol, 10f);
                    break;
                }

                // ==================== OVERDUE 30s PASS PHYSICAL CORRIDOR SEARCH ====================
                case InvigilatorState.OverdueCorridorMarch:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.PatrolWalking);
                    UpdateAlertSign("!", new Color(1f, 0.42f, 0.16f));

                    // Audible approaching corridor shoes!
                    footstepTimer -= Time.deltaTime;
                    if (footstepTimer <= 0f)
                    {
                        footstepTimer = 0.42f;
                        float dist = searchPlayerTarget != null ? Vector3.Distance(transform.position, searchPlayerTarget.position) : 6f;
                        float vol = Mathf.Clamp(1.05f - dist / 14f, 0.22f, 0.95f);
                        AudioManager.Instance?.PlayShoeStep(vol);
                    }

                    Vector3 wp = overdueSearchRoute[searchWpIndex];
                    if (MoveToward(wp, 2.85f))
                    {
                        // When reaching washroom doorstep, click door open & announce arrival before detection!
                        if (searchWpIndex == 3 && !washroomDoorOpenedForSearch)
                        {
                            washroomDoorOpenedForSearch = true;
                            AudioManager.Instance?.PlayDoorClick();
                            AudioManager.Instance?.PlayVoiceTeacherOverdue();
                            OpenWashroomDoorForSearch();
                            DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "*DOOR CLICKS OPEN* \"Are you in here?! Your 30 seconds are UP!\"", 3.0f);
                        }

                        searchWpIndex++;
                        if (searchWpIndex >= overdueSearchRoute.Length)
                        {
                            EnterState(InvigilatorState.OverdueWashroomInspect, 6.0f);
                            break;
                        }
                    }
                    break;
                }

                case InvigilatorState.OverdueWashroomInspect:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.SuspiciousLean);
                    UpdateAlertSign("!?", new Color(1f, 0.28f, 0.14f));
                    if (searchPlayerTarget != null) FacePoint(searchPlayerTarget.position, 6f);

                    bool canSee = HasUnobstructedSightToMovingPlayer();
                    if (canSee && ExamPhaseController.Instance != null)
                    {
                        if (ExamPhaseController.Instance.IsHoldingExposedMirrorNote ||
                            ExamPhaseController.Instance.IsPhoneOutInWashroom)
                        {
                            // 0.7s readable dwell of unobstructed sight while holding an unfolded
                            // mirror note OR the stashed phone -> CAUGHT! (The handler tells them apart.)
                            exposedDwellTimer += Time.deltaTime;
                            UpdateAlertSign("!!!", new Color(1f, 0.10f, 0.10f));
                            if (exposedDwellTimer >= 0.70f)
                            {
                                ExamPhaseController.Instance.OnTeacherFoundInWashroom(noteWasExposed: true);
                                break;
                            }
                        }
                        else if (!searchFoundCleanHandled)
                        {
                            // Note was stowed! Clean recovery after 0.6s -> warning + back to desk!
                            cleanSightTimer += Time.deltaTime;
                            if (cleanSightTimer >= 0.65f)
                            {
                                searchFoundCleanHandled = true;
                                ExamPhaseController.Instance.OnTeacherFoundInWashroom(noteWasExposed: false);
                                returnWpIndex = Mathf.Max(0, overdueSearchRoute.Length - 2);
                                EnterState(InvigilatorState.OverdueReturnToHall, 14f);
                                break;
                            }
                        }
                    }
                    else
                    {
                        exposedDwellTimer = Mathf.Max(0f, exposedDwellTimer - Time.deltaTime * 0.5f);
                    }

                    if (stateTimer <= 0f)
                    {
                        returnWpIndex = Mathf.Max(0, overdueSearchRoute.Length - 2);
                        EnterState(InvigilatorState.OverdueReturnToHall, 14f);
                    }
                    break;
                }

                case InvigilatorState.OverdueReturnToHall:
                {
                    // Walk cleanly BACK along corridor waypoints in reverse — ZERO diagonal wall clipping!
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.PatrolWalking);
                    UpdateAlertSign("", Color.clear);
                    Vector3 target = returnWpIndex >= 0 ? overdueSearchRoute[returnWpIndex] : new Vector3(0f, 0f, 38.2f);
                    if (MoveToward(target, 2.65f))
                    {
                        returnWpIndex--;
                        if (returnWpIndex < -1)
                            EnterState(InvigilatorState.PodiumScan, 4.0f);
                    }
                    else if (stateTimer <= 0f)
                    {
                        transform.position = new Vector3(0f, 0f, 44.5f);
                        EnterState(InvigilatorState.PodiumScan, 4.0f);
                    }
                    break;
                }

                case InvigilatorState.CaughtFreeze:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.CaughtPointing);
                    Vector3 pt = searchPlayerTarget != null && transform.position.z < 36.2f ? searchPlayerTarget.position : playerDeskPos;
                    FacePoint(pt, 12f);
                    UpdateAlertSign("!!!", new Color(1f, 0.12f, 0.12f));
                    break;
                }
            }
        }

        private void OpenWashroomDoorForSearch()
        {
            DoorInteractable[] doors = FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None);
            foreach (var d in doors)
            {
                if (d.gameObject.name.IndexOf("Washroom", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    d.roomLabel.IndexOf("Restroom", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    d.ForceOpen();
                }
            }
        }

        private bool MoveToward(Vector3 dest, float speed)
        {
            Vector3 to = dest - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist <= 0.15f) return true;

            Vector3 dir = to / dist;
            transform.position += dir * (speed * Time.deltaTime);
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 7f);
            return false;
        }

        private void FacePoint(Vector3 pt, float turnSpeed)
        {
            Vector3 to = pt - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.001f) return;
            Quaternion targetRot = Quaternion.LookRotation(to.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(Time.deltaTime * turnSpeed));
        }

        private void EnterState(InvigilatorState next, float duration)
        {
            State = next;
            stateTimer = duration;
        }

        public string GetHudStatusLabel()
        {
            return State switch
            {
                InvigilatorState.OverdueCorridorMarch => "TEACHER: SHOES IN CORRIDOR — HEADING TO WASHROOM!",
                InvigilatorState.OverdueWashroomInspect => "TEACHER: CHECKING THE WASHROOM — HIDE THE NOTE!",
                InvigilatorState.OverdueReturnToHall => "TEACHER: RETURNING TO EXAM HALL — GET TO YOUR CHAIR!",
                InvigilatorState.DistractedRun or InvigilatorState.DistractedInspect => "TEACHER: DISTRACTED! CHEAT NOW!",
                InvigilatorState.TelegraphFakeTurn => "TEACHER: ABOUT TO TURN AROUND...!",
                InvigilatorState.SuspiciousStare or InvigilatorState.FakeTurnScan => "TEACHER: WATCHING YOU — COVER [S]!",
                InvigilatorState.WarningMarch or InvigilatorState.WarningSlam => "TEACHER: WARNING SLAM — FREEZE!",
                InvigilatorState.CaughtFreeze => "TEACHER: CAUGHT RED-HANDED!!!",
                _ => IsWatchingPlayer ? "TEACHER: FACING YOUR DIRECTION" : "TEACHER: LOOKING AWAY (SAFE WINDOW)"
            };
        }

        public Color GetHudStatusColor()
        {
            return State switch
            {
                InvigilatorState.OverdueCorridorMarch or InvigilatorState.OverdueWashroomInspect => new Color(1f, 0.25f, 0.22f),
                InvigilatorState.DistractedRun or InvigilatorState.DistractedInspect => new Color(0.35f, 0.96f, 0.58f),
                InvigilatorState.TelegraphFakeTurn => new Color(1f, 0.88f, 0.25f),
                InvigilatorState.SuspiciousStare or InvigilatorState.FakeTurnScan => new Color(1f, 0.55f, 0.18f),
                InvigilatorState.WarningMarch or InvigilatorState.WarningSlam or InvigilatorState.CaughtFreeze => new Color(1f, 0.22f, 0.22f),
                _ => IsWatchingPlayer ? new Color(1f, 0.80f, 0.35f) : new Color(0.55f, 0.94f, 0.68f)
            };
        }

        private void BuildOverheadAlertSign()
        {
            alertSignRoot = new GameObject("TeacherAlertSign");
            alertSignRoot.transform.SetParent(transform, false);
            alertSignRoot.transform.localPosition = new Vector3(0f, 2.15f, 0f);

            alertTextMesh = alertSignRoot.AddComponent<TextMesh>();
            alertTextMesh.text = "";
            alertTextMesh.fontSize = 64;
            alertTextMesh.characterSize = 0.085f;
            alertTextMesh.anchor = TextAnchor.MiddleCenter;
            alertTextMesh.alignment = TextAlignment.Center;
            alertTextMesh.fontStyle = FontStyle.Bold;
        }

        private void UpdateAlertSign(string sym, Color col)
        {
            if (alertTextMesh == null) return;
            alertTextMesh.text = sym;
            alertTextMesh.color = col;
        }

        private void UpdateOverheadBillboard()
        {
            if (alertSignRoot == null || Camera.main == null) return;
            alertSignRoot.transform.LookAt(Camera.main.transform);
            alertSignRoot.transform.Rotate(0f, 180f, 0f);
            float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 8f);
            alertSignRoot.transform.localScale = Vector3.one * pulse;
        }
    }
}
