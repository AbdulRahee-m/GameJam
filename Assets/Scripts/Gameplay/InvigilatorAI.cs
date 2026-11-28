using UnityEngine;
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
        CaughtFreeze
    }

    /// <summary>
    /// Exam Hall Invigilator Teacher AI:
    /// Patrols between desk aisles without clipping, performs telegraphed fake-out turns,
    /// reacts to cheating visibility & paper rustling, investigates Prank Alarm distractions,
    /// delivers a dramatic 50%-suspicion Desk Slam Warning, and catches cheaters at 100%!
    /// </summary>
    public class InvigilatorAI : MonoBehaviour
    {
        public static InvigilatorAI Instance { get; private set; }

        public float walkSpeed = 2.05f;
        public float runSpeed = 3.65f;
        public float visionHalfAngle = 62f;

        public InvigilatorState State { get; private set; } = InvigilatorState.PodiumScan;
        public bool IsDistracted => State == InvigilatorState.DistractedRun || State == InvigilatorState.DistractedInspect;
        public bool IsWatchingPlayer { get; private set; }
        public float WatchIntensity { get; private set; }

        private AmbientNPCAnimator npcAnim;
        private Vector3 startPos;
        private Quaternion startRot;
        private bool examActive;

        // Clean aisle-center waypoints inside Exam Hall (zero desk collisions!)
        // Desks sit at X = -4.2, -1.4, +1.4, +4.2 and Z = 42.8, 40.4, 38.2
        private readonly Vector3[] patrolWaypoints =
        {
            new Vector3( 0.00f, 0f, 44.30f), // Podium Front
            new Vector3(-2.80f, 0f, 44.10f), // West Aisle Top
            new Vector3(-2.80f, 0f, 37.10f), // West Aisle Back
            new Vector3( 0.00f, 0f, 37.10f), // Center Back
            new Vector3( 0.00f, 0f, 44.10f), // Center Aisle Front
            new Vector3( 2.80f, 0f, 44.10f), // East Aisle Top
            new Vector3( 2.80f, 0f, 37.10f), // East Aisle Back
            new Vector3( 0.00f, 0f, 37.10f)  // Return Center Back
        };

        private int wpIndex;
        private float stateTimer;
        private float fakeTurnCooldown;
        private Vector3 distractionTarget;
        private Vector3 playerDeskPos;
        private Vector3 warningStandPos;

        // Overhead 3D Billboard Alert Sign (?, !?, !!!)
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
            // Stand neatly in the nearest aisle beside player's desk for dramatic warning slam
            float aisleX = assignedDeskWorldPos.x < -2.5f ? -2.80f : 0.00f;
            warningStandPos = new Vector3(aisleX, 0f, assignedDeskWorldPos.z - 0.15f);

            transform.position = new Vector3(0f, 0f, 44.35f);
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            wpIndex = 1;
            fakeTurnCooldown = 14f;
            examActive = true;
            EnterState(InvigilatorState.PodiumScan, 4.5f);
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

        public void TriggerDistraction(Vector3 targetWorldPos)
        {
            if (!examActive || State == InvigilatorState.CaughtFreeze || State == InvigilatorState.WarningSlam)
                return;

            distractionTarget = new Vector3(targetWorldPos.x, 0f, Mathf.Clamp(targetWorldPos.z + 0.6f, 36.8f, 37.6f));
            EnterState(InvigilatorState.DistractedRun, 10f);
            DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "WHAT IS THAT RINGTONE?! Whose phone is in the back cabinet?!", 3.4f);
        }

        public void TriggerWarningDeskSlam()
        {
            if (!examActive || State == InvigilatorState.CaughtFreeze) return;
            EnterState(InvigilatorState.WarningMarch, 8f);
        }

        public void TriggerCaughtSequence()
        {
            if (!examActive) return;
            EnterState(InvigilatorState.CaughtFreeze, 5f);
            FacePoint(playerDeskPos, 999f);
        }

        public void NotifyNoiseHeard(Vector3 sourcePos, float radius)
        {
            if (!examActive || IsDistracted || State == InvigilatorState.WarningMarch ||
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

            stateTimer -= Time.deltaTime;
            if (fakeTurnCooldown > 0f) fakeTurnCooldown -= Time.deltaTime;

            UpdateVisionCheck();
            TickStateMachine();
            UpdateOverheadBillboard();
        }

        private void UpdateVisionCheck()
        {
            if (IsDistracted || State == InvigilatorState.CaughtFreeze)
            {
                IsWatchingPlayer = false;
                WatchIntensity = 0f;
                return;
            }

            Vector3 toPlayer = playerDeskPos - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (dist < 0.01f)
            {
                IsWatchingPlayer = true;
                WatchIntensity = 1f;
                return;
            }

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

        private void TickStateMachine()
        {
            switch (State)
            {
                case InvigilatorState.PodiumScan:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.IdlePodium);
                    float yaw = 180f + Mathf.Sin(Time.time * 0.9f) * 38f;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), Time.deltaTime * 3.5f);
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
                            EnterState(InvigilatorState.PodiumScan, Random.Range(4.2f, 6.0f));
                            break;
                        }
                    }

                    // 28% chance of comedic telegraphed fake-out turn mid-aisle!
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

                    // If she clearly spots active cheating, freeze and lock suspicious stare!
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
                    // Fair 0.85s visual warning before spinning around!
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.TelegraphFakeTurn);
                    UpdateAlertSign("...", new Color(1f, 0.92f, 0.45f));
                    if (stateTimer <= 0f)
                        EnterState(InvigilatorState.FakeTurnScan, 2.2f);
                    break;
                }

                case InvigilatorState.FakeTurnScan:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.SuspiciousLean);
                    FacePoint(playerDeskPos, 8.5f);
                    UpdateAlertSign("?", new Color(1f, 0.82f, 0.22f));
                    if (stateTimer <= 0f)
                        EnterState(InvigilatorState.AislePatrol, 10f);
                    break;
                }

                case InvigilatorState.SuspiciousStare:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.SuspiciousLean);
                    FacePoint(playerDeskPos, 7.5f);
                    UpdateAlertSign("!?", new Color(1f, 0.52f, 0.14f));

                    // Keep extending stare while player stays visibly cheating
                    if (ExamPhaseController.Instance != null && ExamPhaseController.Instance.IsVisiblyCheating)
                        stateTimer = Mathf.Max(stateTimer, 1.3f);

                    if (stateTimer <= 0f)
                        EnterState(InvigilatorState.AislePatrol, 10f);
                    break;
                }

                case InvigilatorState.WarningMarch:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.DistractedRun);
                    UpdateAlertSign("!", new Color(1f, 0.35f, 0.12f));
                    if (MoveToward(warningStandPos, runSpeed) || stateTimer <= 0f)
                    {
                        AudioManager.Instance?.PlayDeskSlam();
                        ExamPhaseController.Instance?.TriggerCameraShake(0.38f, 0.14f);
                        DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "HEY!! Eyes on YOUR OWN paper! That is your FIRST AND ONLY warning!", 3.6f);
                        EnterState(InvigilatorState.WarningSlam, 2.9f);
                    }
                    break;
                }

                case InvigilatorState.WarningSlam:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.WarningDeskSlam);
                    FacePoint(playerDeskPos, 10f);
                    UpdateAlertSign("!!", new Color(1f, 0.22f, 0.16f));
                    if (stateTimer <= 0f)
                        EnterState(InvigilatorState.AislePatrol, 10f);
                    break;
                }

                case InvigilatorState.DistractedRun:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.DistractedRun);
                    UpdateAlertSign("?!", new Color(0.30f, 0.86f, 1f));
                    if (MoveToward(distractionTarget, runSpeed) || stateTimer <= 0f)
                        EnterState(InvigilatorState.DistractedInspect, 7.2f);
                    break;
                }

                case InvigilatorState.DistractedInspect:
                {
                    // Faces South toward the back cabinet (away from player!) for 7.2 golden seconds!
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.SuspiciousLean);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 180f, 0f), Time.deltaTime * 6f);
                    UpdateAlertSign("?", new Color(0.30f, 0.86f, 1f));
                    if (stateTimer <= 0f)
                        EnterState(InvigilatorState.AislePatrol, 10f);
                    break;
                }

                case InvigilatorState.CaughtFreeze:
                {
                    npcAnim?.SetInvigilatorPose(InvigilatorPose.CaughtPointing);
                    FacePoint(playerDeskPos, 12f);
                    UpdateAlertSign("!!!", new Color(1f, 0.12f, 0.12f));
                    break;
                }
            }
        }

        private bool MoveToward(Vector3 dest, float speed)
        {
            Vector3 to = dest - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist <= 0.14f) return true;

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
                InvigilatorState.DistractedRun or InvigilatorState.DistractedInspect => "TEACHER: DISTRACTED! CHEAT NOW!",
                InvigilatorState.TelegraphFakeTurn => "TEACHER: ABOUT TO TURN AROUND...!",
                InvigilatorState.SuspiciousStare or InvigilatorState.FakeTurnScan => "TEACHER: WATCHING YOU — ACT INNOCENT!",
                InvigilatorState.WarningMarch or InvigilatorState.WarningSlam => "TEACHER: WARNING STRIKE — FREEZE!",
                InvigilatorState.CaughtFreeze => "TEACHER: CAUGHT RED-HANDED!!!",
                _ => IsWatchingPlayer ? "TEACHER: FACING YOUR DIRECTION" : "TEACHER: LOOKING AWAY (SAFE WINDOW)"
            };
        }

        public Color GetHudStatusColor()
        {
            return State switch
            {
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
