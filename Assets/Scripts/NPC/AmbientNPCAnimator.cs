using UnityEngine;

namespace ExamPanic.NPC
{
    public enum NPCActivity
    {
        OpenLockerSearch,
        PhoneCall,
        LibraryStudy,
        ClassroomCram,
        TeacherTyping,
        ExamSeatedWriting,
        ExamInvigilator,
        ChattingStand,
        BrowseShelf,
        ReadNoticeboard,
        LabInspect,
        WashHands,
        CoffeeBreak,
        LoungeRelaxSeated,
        PrincipalReview,
        NaturalWalk,
        StandingIdle
    }

    public enum InvigilatorPose
    {
        IdlePodium,
        PatrolWalking,
        TelegraphFakeTurn,
        SuspiciousLean,
        WarningDeskSlam,
        DistractedRun,
        DistractedConfused,
        CaughtPointing
    }

    public enum StudentReactionPose
    {
        None,
        SneezeInhale,
        SneezeExplode,
        DistractionPanic,
        AnglePaperShow,
        AngryShout,
        FriendlyWave
    }

    /// <summary>
    /// Expressive, exaggerated procedural Humanoid animator for ALL 27 VRM 1.0 school NPCs and the Invigilator!
    /// - Crisp, unmistakable Teacher Patrol prowl, Sherlock Suspicious Inspection lean, violent Desk Slam + wag,
    ///   frantic Distracted Sprint, Confused Head-Scratch inspect, and Ace-Attorney Caught Pointing!
    /// - Lively exaggerated student/faculty animations + Sneeze Telegraph/ACHOO, Bribed Distraction Panic, and Paper-Tipping!
    /// </summary>
    public class AmbientNPCAnimator : MonoBehaviour
    {
        public NPCActivity activity = NPCActivity.ExamSeatedWriting;
        public bool seated;
        public float phaseOffset;
        public float seatDropMeters = 0.36f;

        private InvigilatorPose invigilatorPose = InvigilatorPose.IdlePodium;
        private StudentReactionPose reactionPose = StudentReactionPose.None;
        private float reactionTimer;
        private float lookAwayTimer;
        private float lookAwayYaw;
        private float slamAnimTimer;
        private float seatBlend = -1f;

        public void SetSeatedAndActivity(bool isSeated, NPCActivity nextActivity)
        {
            seated = isSeated;
            activity = nextActivity;
        }

        public void SetLookAwayOverride(float duration, float yawDeg)
        {
            lookAwayTimer = duration;
            lookAwayYaw = yawDeg;
        }

        public void SetInvigilatorPose(InvigilatorPose pose)
        {
            if (pose == InvigilatorPose.WarningDeskSlam && invigilatorPose != InvigilatorPose.WarningDeskSlam)
                slamAnimTimer = 0f;
            invigilatorPose = pose;
        }

        public void TriggerStudentReaction(StudentReactionPose pose, float duration)
        {
            reactionPose = pose;
            reactionTimer = duration;
        }

        private Animator anim;
        private Transform hips, spine, chest, neck, head;
        private Transform lShoulder, rShoulder;
        private Transform lUpperArm, lLowerArm, lHand;
        private Transform rUpperArm, rLowerArm, rHand;
        private Transform lUpperLeg, lLowerLeg, lFoot;
        private Transform rUpperLeg, rLowerLeg, rFoot;

        private Quaternion bHips, bSpine, bChest, bNeck, bHead;
        private Quaternion bLSh, bRSh;
        private Quaternion bLUArm, bLLArm, bLHand, bRUArm, bRLArm, bRHand;
        private Quaternion bLULeg, bLLLeg, bLFoot, bRULeg, bRLLeg, bRFoot;
        private Vector3 bHipsPos;
        private bool initialized;

        private void Awake() => InitializeBones();
        private void Start() { if (!initialized) InitializeBones(); }

        private void InitializeBones()
        {
            if (initialized) return;
            anim = GetComponentInChildren<Animator>();

            if (anim != null && anim.isHuman)
            {
                hips      = anim.GetBoneTransform(HumanBodyBones.Hips);
                spine     = anim.GetBoneTransform(HumanBodyBones.Spine);
                chest     = anim.GetBoneTransform(HumanBodyBones.Chest);
                neck      = anim.GetBoneTransform(HumanBodyBones.Neck);
                head      = anim.GetBoneTransform(HumanBodyBones.Head);
                lShoulder = anim.GetBoneTransform(HumanBodyBones.LeftShoulder);
                rShoulder = anim.GetBoneTransform(HumanBodyBones.RightShoulder);
                lUpperArm = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                lLowerArm = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                lHand     = anim.GetBoneTransform(HumanBodyBones.LeftHand);
                rUpperArm = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                rLowerArm = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                rHand     = anim.GetBoneTransform(HumanBodyBones.RightHand);
                lUpperLeg = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                lLowerLeg = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                lFoot     = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                rUpperLeg = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                rLowerLeg = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                rFoot     = anim.GetBoneTransform(HumanBodyBones.RightFoot);
                anim.enabled = false;
            }
            else
            {
                hips      = FindBone("Hips", "J_Bip_C_Hips");
                spine     = FindBone("Spine", "J_Bip_C_Spine");
                chest     = FindBone("Chest", "J_Bip_C_Chest", "UpperChest", "J_Bip_C_UpperChest");
                neck      = FindBone("Neck", "J_Bip_C_Neck");
                head      = FindBone("Head", "J_Bip_C_Head");
                lShoulder = FindBone("LeftShoulder", "J_Bip_L_Shoulder");
                rShoulder = FindBone("RightShoulder", "J_Bip_R_Shoulder");
                lUpperArm = FindBone("LeftUpperArm", "J_Bip_L_UpperArm");
                lLowerArm = FindBone("LeftLowerArm", "J_Bip_L_LowerArm");
                lHand     = FindBone("LeftHand", "J_Bip_L_Hand");
                rUpperArm = FindBone("RightUpperArm", "J_Bip_R_UpperArm");
                rLowerArm = FindBone("RightLowerArm", "J_Bip_R_LowerArm");
                rHand     = FindBone("RightHand", "J_Bip_R_Hand");
                lUpperLeg = FindBone("LeftUpperLeg", "J_Bip_L_UpperLeg");
                lLowerLeg = FindBone("LeftLowerLeg", "J_Bip_L_LowerLeg");
                lFoot     = FindBone("LeftFoot", "J_Bip_L_Foot");
                rUpperLeg = FindBone("RightUpperLeg", "J_Bip_R_UpperLeg");
                rLowerLeg = FindBone("RightLowerLeg", "J_Bip_R_LowerLeg");
                rFoot     = FindBone("RightFoot", "J_Bip_R_Foot");
            }

            if (hips != null)      { bHips = hips.localRotation; bHipsPos = hips.localPosition; }
            if (spine != null)     bSpine = spine.localRotation;
            if (chest != null)     bChest = chest.localRotation;
            if (neck != null)      bNeck = neck.localRotation;
            if (head != null)      bHead = head.localRotation;
            if (lShoulder != null) bLSh = lShoulder.localRotation;
            if (rShoulder != null) bRSh = rShoulder.localRotation;
            if (lUpperArm != null) bLUArm = lUpperArm.localRotation;
            if (lLowerArm != null) bLLArm = lLowerArm.localRotation;
            if (lHand != null)     bLHand = lHand.localRotation;
            if (rUpperArm != null) bRUArm = rUpperArm.localRotation;
            if (rLowerArm != null) bRLArm = rLowerArm.localRotation;
            if (rHand != null)     bRHand = rHand.localRotation;
            if (lUpperLeg != null) bLULeg = lUpperLeg.localRotation;
            if (lLowerLeg != null) bLLLeg = lLowerLeg.localRotation;
            if (lFoot != null)     bLFoot = lFoot.localRotation;
            if (rUpperLeg != null) bRULeg = rUpperLeg.localRotation;
            if (rLowerLeg != null) bRLLeg = rLowerLeg.localRotation;
            if (rFoot != null)     bRFoot = rFoot.localRotation;

            initialized = true;
            ApplyPose(phaseOffset);
        }

        private void LateUpdate()
        {
            if (!initialized) InitializeBones();
            float dt = Time.deltaTime;
            if (lookAwayTimer > 0f) lookAwayTimer = Mathf.Max(0f, lookAwayTimer - dt);
            if (reactionTimer > 0f)
            {
                reactionTimer -= dt;
                if (reactionTimer <= 0f) reactionPose = StudentReactionPose.None;
            }
            if (invigilatorPose == InvigilatorPose.WarningDeskSlam) slamAnimTimer += dt;
            if (seatBlend < 0f) seatBlend = seated ? 1f : 0f;
            float targetSeat = seated ? 1f : 0f;
            seatBlend = Mathf.MoveTowards(seatBlend, targetSeat, dt / 0.62f);
            ApplyPose(Time.time + phaseOffset);
        }

        private void ApplyPose(float t)
        {
            float breath = Mathf.Sin(t * 2.4f) * 2.2f;
            float sway   = Mathf.Sin(t * 1.1f) * 3.8f;
            if (seatBlend < 0f) seatBlend = seated ? 1f : 0f;
            float sb = seatBlend * seatBlend * (3f - 2f * seatBlend); // Smooth cubic stand-up/sit-down transition

            // Reset legs / hips baseline with smooth stand-up / sit-down interpolation
            if (sb > 0.001f)
            {
                float standPush = Mathf.Sin(sb * Mathf.PI); // Subtle forward push while rising or sitting
                if (hips != null)
                {
                    hips.localPosition = bHipsPos + new Vector3(0f, -seatDropMeters * sb, -0.02f * sb + 0.05f * standPush);
                    hips.localRotation = bHips * Quaternion.Euler(8f * standPush, 0f, 0f);
                }
                SetRot(lUpperLeg, bLULeg, -84f * sb, 0f, -5f * sb - 3f * (1f - sb));
                SetRot(rUpperLeg, bRULeg, -84f * sb, 0f,  5f * sb + 3f * (1f - sb));
                SetRot(lLowerLeg, bLLLeg,  84f * sb, 0f,  0f);
                SetRot(rLowerLeg, bRLLeg,  84f * sb, 0f,  0f);
                SetRot(lFoot,     bLFoot,   0f,      0f,  0f);
                SetRot(rFoot,     bRFoot,   0f,      0f,  0f);
            }
            else
            {
                if (hips != null)
                {
                    hips.localPosition = bHipsPos + new Vector3(Mathf.Sin(t * 0.9f) * 0.014f, Mathf.Abs(Mathf.Sin(t * 1.8f)) * 0.008f, 0f);
                    hips.localRotation = bHips * Quaternion.Euler(0f, sway * 0.65f, sway * 0.45f);
                }
                SetRot(lUpperLeg, bLULeg, 0f, 0f, -3f);
                SetRot(rUpperLeg, bRULeg, 0f, 0f,  3f);
                SetRot(lLowerLeg, bLLLeg, 0f, 0f,  0f);
                SetRot(rLowerLeg, bRLLeg, 0f, 0f,  0f);
                SetRot(lFoot,     bLFoot, 0f, 0f,  0f);
                SetRot(rFoot,     bRFoot, 0f, 0f,  0f);
            }

            SetRot(lShoulder, bLSh, 0f, 0f,  5f);
            SetRot(rShoulder, bRSh, 0f, 0f, -5f);
            SetRot(neck,      bNeck, 0f, 0f, 0f);

            // While transitioning between seated and standing (standing up / sitting down), animate realistic torso push-off!
            if (sb > 0.02f && sb < 0.98f)
            {
                float push = Mathf.Sin(sb * Mathf.PI);
                SetRot(spine, bSpine, 16f * push + breath * 0.3f, 0f, 0f);
                SetRot(chest, bChest,  6f * push, 0f, 0f);
                SetRot(head,  bHead,  -8f * push, 0f, 0f);
                SetRot(lUpperArm, bLUArm, 14f * push,  24f * push,  62f - 12f * push);
                SetRot(lLowerArm, bLLArm, 0f,  36f * push + 16f, 0f);
                SetRot(rUpperArm, bRUArm, 14f * push, -24f * push, -62f + 12f * push);
                SetRot(rLowerArm, bRLArm, 0f, -36f * push - 16f, 0f);
                return;
            }

            // Exaggerated student reaction overrides (Sneeze, Bribed Distraction, Paper Tip!)
            if (reactionPose != StudentReactionPose.None && activity != NPCActivity.ExamInvigilator)
            {
                AnimateStudentReaction(t);
                return;
            }

            switch (activity)
            {
                case NPCActivity.OpenLockerSearch:   AnimateOpenLockerSearch(t, breath); break;
                case NPCActivity.PhoneCall:          AnimatePhoneCall(t, breath); break;
                case NPCActivity.LibraryStudy:       AnimateSeatedWriting(t, breath, 1.0f); break;
                case NPCActivity.ClassroomCram:      AnimateSeatedWriting(t, breath, 1.65f); break;
                case NPCActivity.TeacherTyping:      AnimateTyping(t, breath); break;
                case NPCActivity.ExamSeatedWriting:  AnimateSeatedWriting(t, breath, 1.25f); break;
                case NPCActivity.ExamInvigilator:    AnimateInvigilator(t, breath); break;
                case NPCActivity.ChattingStand:      AnimateChatting(t, breath); break;
                case NPCActivity.BrowseShelf:        AnimateBrowseShelf(t, breath); break;
                case NPCActivity.ReadNoticeboard:    AnimateReadNoticeboard(t, breath); break;
                case NPCActivity.LabInspect:         AnimateLabInspect(t, breath); break;
                case NPCActivity.WashHands:          AnimateWashHands(t, breath); break;
                case NPCActivity.CoffeeBreak:        AnimateCoffeeBreak(t, breath); break;
                case NPCActivity.LoungeRelaxSeated:  AnimateLoungeRelax(t, breath); break;
                case NPCActivity.PrincipalReview:    AnimatePrincipalReview(t, breath); break;
                case NPCActivity.NaturalWalk:        AnimateNaturalWalk(t, breath); break;
                case NPCActivity.StandingIdle:       AnimateStandingIdle(t, breath); break;
            }
        }

        private void AnimateStudentReaction(float t)
        {
            switch (reactionPose)
            {
                case StudentReactionPose.SneezeInhale:
                {
                    // Dramatic cartoon "snff... snff... AAAAAH-" head thrown back, shoulders hiked!
                    float shake = Mathf.Sin(t * 28f) * 4f;
                    SetRot(spine, bSpine, -18f, 0f, shake * 0.4f);
                    SetRot(chest, bChest, -14f, 0f, 0f);
                    SetRot(head,  bHead,  -36f, shake, 0f);
                    SetRot(lShoulder, bLSh, 0f, 0f, -14f);
                    SetRot(rShoulder, bRSh, 0f, 0f,  14f);
                    SetRot(lUpperArm, bLUArm, -20f, 45f, 32f);
                    SetRot(lLowerArm, bLLArm, 0f, 75f, 0f);
                    SetRot(rUpperArm, bRUArm, -20f, -45f, -32f);
                    SetRot(rLowerArm, bRLArm, 0f, -75f, 0f);
                    break;
                }
                case StudentReactionPose.SneezeExplode:
                {
                    // Explosive forward "ACHOO!!" whip!
                    SetRot(spine, bSpine, 38f, 0f, 0f);
                    SetRot(chest, bChest, 20f, 0f, 0f);
                    SetRot(head,  bHead,  42f, Mathf.Sin(t * 22f) * 8f, 0f);
                    SetRot(lUpperArm, bLUArm, 24f, 55f, 20f);
                    SetRot(lLowerArm, bLLArm, 0f, 20f, 0f);
                    SetRot(rUpperArm, bRUArm, 24f, -55f, -20f);
                    SetRot(rLowerArm, bRLArm, 0f, -20f, 0f);
                    break;
                }
                case StudentReactionPose.DistractionPanic:
                {
                    // Wild comic arms-flailing commotion ("OH NO MY PENCIL CASE!!")
                    float wave = Mathf.Sin(t * 14f);
                    if (hips != null && seated)
                        hips.localPosition = bHipsPos + new Vector3(0f, -seatDropMeters * 0.35f, -0.02f); // Half-stands up!
                    SetRot(spine, bSpine, -8f, wave * 18f, wave * 8f);
                    SetRot(chest, bChest, -4f, wave * 14f, 0f);
                    SetRot(head,  bHead, -14f, -wave * 24f, 0f);
                    SetRot(lUpperArm, bLUArm, -48f + wave * 34f, 22f, -28f);
                    SetRot(lLowerArm, bLLArm, 0f, 38f + wave * 25f, 0f);
                    SetRot(rUpperArm, bRUArm, -48f - wave * 34f, -22f, 28f);
                    SetRot(rLowerArm, bRLArm, 0f, -38f + wave * 25f, 0f);
                    break;
                }
                case StudentReactionPose.AnglePaperShow:
                {
                    // Sneakily leans sideways & pushes sheet toward the player!
                    SetRot(spine, bSpine, 12f, -22f, -12f);
                    SetRot(chest, bChest, 6f, -16f, -6f);
                    SetRot(head,  bHead, 10f, 28f, 0f);
                    SetRot(lUpperArm, bLUArm, 10f, 52f, 44f);
                    SetRot(lLowerArm, bLLArm, 0f, 34f, 0f);
                    SetRot(rUpperArm, bRUArm, 12f, -22f, -52f);
                    SetRot(rLowerArm, bRLArm, 0f, -58f, 0f);
                    break;
                }
                case StudentReactionPose.AngryShout:
                {
                    // Indignant shout & shooing gesture (e.g. Chloe in Washroom / strict faculty!)
                    float shake = Mathf.Sin(t * 16f);
                    SetRot(spine, bSpine, 10f, shake * 8f, 0f);
                    SetRot(chest, bChest, 8f, shake * 6f, 0f);
                    SetRot(head,  bHead,  6f, shake * 14f, 0f);
                    SetRot(lUpperArm, bLUArm, -28f + shake * 16f, 18f, 34f);
                    SetRot(lLowerArm, bLLArm, 0f, 58f, 0f);
                    SetRot(rUpperArm, bRUArm, -54f - shake * 22f, -24f, -24f);
                    SetRot(rLowerArm, bRLArm, 0f, -26f + shake * 18f, 0f);
                    break;
                }
                case StudentReactionPose.FriendlyWave:
                {
                    // Lively student chat / wave gesture when spoken to
                    float wave = Mathf.Sin(t * 9.5f);
                    SetRot(spine, bSpine, 4f, wave * 4f, 0f);
                    SetRot(chest, bChest, 2f, wave * 3f, 0f);
                    SetRot(head,  bHead, -4f, wave * 8f, wave * 4f);
                    SetRot(lUpperArm, bLUArm, 4f, 0f, 64f);
                    SetRot(lLowerArm, bLLArm, 0f, 14f, 0f);
                    SetRot(rUpperArm, bRUArm, -36f, -12f, -38f + wave * 12f);
                    SetRot(rLowerArm, bRLArm, 0f, -52f + wave * 24f, 0f);
                    break;
                }
            }
        }

        // ==================== EXAGGERATED TEACHER / INVIGILATOR ANIMATIONS ====================

        private void AnimateInvigilator(float t, float breath)
        {
            switch (invigilatorPose)
            {
                case InvigilatorPose.PatrolWalking:
                {
                    // Natural, confident stern human walk gait (proper VRM bone axes — zero chicken-wing or inverted knees!):
                    // Negative X swings thigh FORWARD; Positive X bends knee BACKWARD during swing-through lift!
                    float phase  = t * 6.0f;
                    float stride = Mathf.Sin(phase);
                    float liftL  = Mathf.Max(0f,  Mathf.Cos(phase));
                    float liftR  = Mathf.Max(0f, -Mathf.Cos(phase));
                    float bob    = Mathf.Abs(Mathf.Sin(phase)) * 0.026f;

                    if (hips != null)
                    {
                        hips.localPosition = bHipsPos + new Vector3(0f, bob, 0f);
                        hips.localRotation = bHips * Quaternion.Euler(2f, stride * 5f, 0f);
                    }

                    // Clean bipedal leg stride (thigh forward = -X, trailing knee bend = +X)
                    SetRot(lUpperLeg, bLULeg, -stride * 28f, 0f, -2f);
                    SetRot(lLowerLeg, bLLLeg,  liftL * 42f + 4f, 0f, 0f);
                    SetRot(lFoot,     bLFoot,  stride * 12f, 0f, 0f);
                    SetRot(rUpperLeg, bRULeg,  stride * 28f, 0f,  2f);
                    SetRot(rLowerLeg, bRLLeg,  liftR * 42f + 4f, 0f, 0f);
                    SetRot(rFoot,     bRFoot, -stride * 12f, 0f, 0f);

                    // Upright stern torso + calm hawk-eye radar head sweep
                    SetRot(spine, bSpine, 4f + breath * 0.3f, -stride * 5f, 0f);
                    SetRot(chest, bChest, 2f, -stride * 4f, 0f);
                    SetRot(head,  bHead,  4f, Mathf.Sin(t * 1.6f) * 28f, 0f);

                    // Natural opposite arm swing composed AFTER dropping arms from T-pose (zero weird twist!)
                    if (lUpperArm != null)
                        lUpperArm.localRotation = bLUArm * Quaternion.Euler(stride * 24f, 0f, 0f) * Quaternion.Euler(0f, 0f, 68f);
                    SetRot(lLowerArm, bLLArm, 0f, 18f + Mathf.Max(0f, -stride) * 16f, 0f);
                    if (rUpperArm != null)
                        rUpperArm.localRotation = bRUArm * Quaternion.Euler(-stride * 24f, 0f, 0f) * Quaternion.Euler(0f, 0f, -68f);
                    SetRot(rLowerArm, bRLArm, 0f, -18f - Mathf.Max(0f, stride) * 16f, 0f);
                    break;
                }

                case InvigilatorPose.TelegraphFakeTurn:
                {
                    // Dramatic comic freeze-frame shoulder hunch + sharp neck twitch right before 180 whip-turn!
                    float twitch = Mathf.Sin(t * 34f) * 10f;
                    if (hips != null)
                        hips.localPosition = bHipsPos + new Vector3(0f, -0.04f, 0f);
                    SetRot(lShoulder, bLSh, 0f, 0f, -12f);
                    SetRot(rShoulder, bRSh, 0f, 0f,  12f);
                    SetRot(spine, bSpine, 12f, 30f + twitch * 0.5f, 0f);
                    SetRot(chest, bChest, 6f,  26f, 0f);
                    SetRot(head,  bHead, -8f,  58f + twitch, 10f);
                    SetRot(lUpperArm, bLUArm, 8f,  26f,  54f);
                    SetRot(lLowerArm, bLLArm, 0f,  62f,   0f);
                    SetRot(rUpperArm, bRUArm, 8f, -26f, -54f);
                    SetRot(rLowerArm, bRLArm, 0f, -62f,   0f);
                    break;
                }

                case InvigilatorPose.SuspiciousLean:
                {
                    // Exaggerated Sherlock-Holmes forward squint-lean, hands on hips, peering intently left & right!
                    float scan = Mathf.Sin(t * 3.8f);
                    if (hips != null)
                        hips.localPosition = bHipsPos + new Vector3(0f, -0.06f, 0.04f);
                    SetRot(lUpperLeg, bLULeg, -12f, 0f, -6f);
                    SetRot(rUpperLeg, bRULeg, -12f, 0f,  6f);
                    SetRot(lLowerLeg, bLLLeg,  16f, 0f,  0f);
                    SetRot(rLowerLeg, bRLLeg,  16f, 0f,  0f);

                    SetRot(spine, bSpine, 28f + breath * 0.5f, scan * 12f, 0f);
                    SetRot(chest, bChest, 14f, scan * 8f, 0f);
                    SetRot(head,  bHead, -24f, scan * 22f, 10f * Mathf.Sign(scan));
                    // Hands firmly planted on hips, elbows flared dramatically!
                    SetRot(lUpperArm, bLUArm, 10f,  30f,  42f);
                    SetRot(lLowerArm, bLLArm,  0f,  98f,   0f);
                    SetRot(rUpperArm, bRUArm, 10f, -30f, -42f);
                    SetRot(rLowerArm, bRLArm,  0f, -98f,   0f);
                    break;
                }

                case InvigilatorPose.WarningDeskSlam:
                {
                    // Huge overhead wind-up -> violent SLAM onto desk -> furious rapid finger-wagging!
                    float slam = Mathf.Clamp01(slamAnimTimer / 0.36f);
                    float armPitch = slam < 0.42f
                        ? Mathf.Lerp(0f, -108f, slam / 0.42f)
                        : Mathf.Lerp(-108f, 32f, (slam - 0.42f) / 0.58f);
                    float lunge = slam < 0.42f ? -6f : 34f;
                    float wag = slam >= 1f ? Mathf.Sin(t * 22f) * 20f : 0f;

                    if (hips != null)
                        hips.localPosition = bHipsPos + new Vector3(0f, slam >= 0.45f ? -0.08f : 0.03f, 0f);
                    SetRot(spine, bSpine, lunge, 0f, 0f);
                    SetRot(chest, bChest, 14f, 0f, 0f);
                    SetRot(head,  bHead, -16f, wag * 0.55f, 0f);
                    SetRot(lUpperArm, bLUArm, 16f,  38f,  46f);
                    SetRot(lLowerArm, bLLArm,  0f,  84f,   0f);
                    SetRot(rUpperArm, bRUArm, armPitch, -56f, -26f + wag);
                    SetRot(rLowerArm, bRLArm,  0f, -26f - wag * 1.1f, 0f);
                    break;
                }

                case InvigilatorPose.DistractedRun:
                {
                    // Brisk natural jog/hurry toward commotion (proper VRM axes!)
                    float phase  = t * 10.5f;
                    float stride = Mathf.Sin(phase);
                    float liftL  = Mathf.Max(0f,  Mathf.Cos(phase));
                    float liftR  = Mathf.Max(0f, -Mathf.Cos(phase));
                    float bob    = Mathf.Abs(Mathf.Sin(phase)) * 0.048f;
                    if (hips != null)
                    {
                        hips.localPosition = bHipsPos + new Vector3(0f, bob, 0f);
                        hips.localRotation = bHips * Quaternion.Euler(8f, stride * 8f, 0f);
                    }
                    SetRot(lUpperLeg, bLULeg, -stride * 42f, 0f, -2f);
                    SetRot(lLowerLeg, bLLLeg,  liftL * 62f + 8f, 0f, 0f);
                    SetRot(rUpperLeg, bRULeg,  stride * 42f, 0f,  2f);
                    SetRot(rLowerLeg, bRLLeg,  liftR * 62f + 8f, 0f, 0f);

                    SetRot(spine, bSpine, 12f, -stride * 8f, 0f);
                    SetRot(chest, bChest, 6f, -stride * 6f, 0f);
                    SetRot(head,  bHead, -6f, Mathf.Sin(t * 5f) * 18f, 0f);
                    if (lUpperArm != null)
                        lUpperArm.localRotation = bLUArm * Quaternion.Euler(stride * 42f, 0f, 0f) * Quaternion.Euler(0f, 0f, 64f);
                    SetRot(lLowerArm, bLLArm, 0f, 68f, 0f);
                    if (rUpperArm != null)
                        rUpperArm.localRotation = bRUArm * Quaternion.Euler(-stride * 42f, 0f, 0f) * Quaternion.Euler(0f, 0f, -64f);
                    SetRot(rLowerArm, bRLArm, 0f, -68f, 0f);
                    break;
                }

                case InvigilatorPose.DistractedConfused:
                {
                    // Dramatic confused double-take: left hand on hip, right hand scratching head looking side-to-side!
                    float look = Mathf.Sin(t * 2.8f);
                    SetRot(spine, bSpine, 10f, look * 18f, 6f);
                    SetRot(chest, bChest, 6f, look * 12f, 0f);
                    SetRot(head,  bHead, -6f, look * 38f, 12f);
                    SetRot(lUpperArm, bLUArm,  8f,  26f,  44f);
                    SetRot(lLowerArm, bLLArm,  0f,  92f,   0f);
                    SetRot(rUpperArm, bRUArm, -56f, -24f, -18f);
                    SetRot(rLowerArm, bRLArm,  0f, -112f + Mathf.Sin(t * 12f) * 10f, 0f);
                    break;
                }

                case InvigilatorPose.CaughtPointing:
                {
                    // Full Ace-Attorney "CAUGHT RED-HANDED!!" accusing lunge + dramatic vibrating finger!
                    float pulse = Mathf.Sin(t * 24f) * 3.5f;
                    if (hips != null)
                        hips.localPosition = bHipsPos + new Vector3(0f, -0.05f, 0.08f);
                    SetRot(spine, bSpine, 24f, -18f, 0f);
                    SetRot(chest, bChest, 12f, -14f, 0f);
                    SetRot(head,  bHead, -16f,  28f, 6f);
                    SetRot(lUpperArm, bLUArm, 10f,  28f,  42f);
                    SetRot(lLowerArm, bLLArm,  0f,  96f,   0f);
                    SetRot(rUpperArm, bRUArm, -12f + pulse, -84f, -6f);
                    SetRot(rLowerArm, bRLArm,  0f,  -4f,   0f);
                    break;
                }

                default: // IdlePodium
                {
                    float radar = Mathf.Sin(t * 0.85f);
                    SetRot(spine, bSpine, 3f + breath * 0.5f, radar * 20f, 0f);
                    SetRot(chest, bChest, 2f, radar * 14f, 0f);
                    SetRot(head,  bHead,  6f + Mathf.Sin(t * 1.4f) * 5f, radar * 46f, 0f);
                    SetRot(lUpperArm, bLUArm, 6f,  28f,  58f);
                    SetRot(lLowerArm, bLLArm, 0f,  64f,   0f);
                    SetRot(rUpperArm, bRUArm, 6f, -28f, -58f);
                    SetRot(rLowerArm, bRLArm, 0f, -64f,   0f);
                    break;
                }
            }
        }

        // ==================== LIVELY EXAGGERATED STUDENT & FACULTY ANIMATIONS ====================

        private void AnimateOpenLockerSearch(float t, float breath)
        {
            float scanH = Mathf.Sin(t * 1.35f) * 22f + Mathf.Sin(t * 2.9f) * 8f;
            float scanV = Mathf.Sin(t * 0.95f) * 14f;
            SetRot(spine, bSpine, 11f + breath * 0.5f, scanH * 0.35f, 0f);
            SetRot(chest, bChest, 6f, scanH * 0.25f, 0f);
            SetRot(head,  bHead,  8f + scanV * 0.6f, scanH * 0.95f, Mathf.Sin(t * 0.8f) * 6f);
            SetRot(lUpperArm, bLUArm, 6f, 18f, 62f);
            SetRot(lLowerArm, bLLArm, 0f, 40f, 0f);
            SetRot(rUpperArm, bRUArm, -14f + scanV * 0.7f, -48f + scanH * 0.55f, -38f + scanV * 0.5f);
            SetRot(rLowerArm, bRLArm, 0f, -54f - Mathf.Sin(t * 2.8f) * 18f, 0f);
            SetRot(rHand,     bRHand, Mathf.Sin(t * 4.2f) * 20f, 0f, 0f);
        }

        private void AnimatePhoneCall(float t, float breath)
        {
            float sway = Mathf.Sin(t * 1.25f);
            SetRot(spine, bSpine, breath * 0.6f, sway * 11f, sway * 4f);
            SetRot(chest, bChest, 0f, sway * 8f, 0f);
            SetRot(head,  bHead,  Mathf.Sin(t * 2.2f) * 9f, Mathf.Sin(t * 1.1f) * 22f, sway * 6f);
            SetRot(lUpperArm, bLUArm, 6f,  26f + Mathf.Sin(t * 2.6f) * 12f, 60f);
            SetRot(lLowerArm, bLLArm, 0f,  46f + Mathf.Sin(t * 3.1f) * 16f, 0f);
            SetRot(rUpperArm, bRUArm, -36f, -38f, -34f); // Hand raised near ear!
            SetRot(rLowerArm, bRLArm, 0f, -104f + Mathf.Sin(t * 2.4f) * 6f, 0f);
        }

        private void AnimateSeatedWriting(float t, float breath, float speed)
        {
            float st = t * speed;
            // Exaggerated lively writing + periodic head-lift & stretch/glance!
            float glanceUp = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(st * 0.45f)), 4f);
            float scribble = (1f - glanceUp) * Mathf.Sin(st * 8.5f) * 6.5f;
            SetRot(spine, bSpine, 14f - glanceUp * 10f + breath * 0.4f, Mathf.Sin(st * 0.5f) * 4f, 0f);
            SetRot(chest, bChest, 6f - glanceUp * 4f, 0f, 0f);
            SetRot(head,  bHead,  24f - glanceUp * 26f, Mathf.Sin(st * 0.9f) * 14f, glanceUp * 5f);

            SetRot(lUpperArm, bLUArm, 8f,  44f, 52f);
            SetRot(lLowerArm, bLLArm, -6f, 52f, 0f);
            SetRot(rUpperArm, bRUArm, 8f + scribble * 0.6f, -46f - Mathf.Cos(st * 5.2f) * 6f, -50f);
            SetRot(rLowerArm, bRLArm, -6f, -54f - scribble * 1.1f, 0f);
        }

        private void AnimateTyping(float t, float breath)
        {
            SetRot(spine, bSpine, 11f + breath * 0.45f, Mathf.Sin(t * 0.7f) * 4f, 0f);
            SetRot(chest, bChest, 5f, 0f, 0f);
            SetRot(head,  bHead,  16f + Mathf.Sin(t * 1.9f) * 6f, Mathf.Sin(t * 0.85f) * 12f, 0f);
            SetRot(lUpperArm, bLUArm, 6f + Mathf.Sin(t * 12.0f) * 5f,  44f, 54f);
            SetRot(lLowerArm, bLLArm, -6f, 56f + Mathf.Sin(t * 13f) * 6f, 0f);
            SetRot(rUpperArm, bRUArm, 6f + Mathf.Cos(t * 12.5f) * 5f, -44f, -54f);
            SetRot(rLowerArm, bRLArm, -6f, -56f - Mathf.Cos(t * 13.5f) * 6f, 0f);
        }

        private void AnimateChatting(float t, float breath)
        {
            float talk = Mathf.Sin(t * 3.8f);
            float laugh = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 1.1f)), 6f);
            SetRot(spine, bSpine, breath * 0.6f - laugh * 8f, Mathf.Sin(t * 1.1f) * 10f, talk * 3f);
            SetRot(chest, bChest, -laugh * 6f, Mathf.Sin(t * 1.1f) * 6f, 0f);
            SetRot(head,  bHead,  Mathf.Sin(t * 4.2f) * 10f - laugh * 12f, Mathf.Sin(t * 1.4f) * 16f, Mathf.Sin(t * 1.8f) * 8f);
            SetRot(lUpperArm, bLUArm, -4f + talk * 12f,  34f + talk * 14f, 52f);
            SetRot(lLowerArm, bLLArm, 0f,  58f + talk * 22f, 0f);
            SetRot(rUpperArm, bRUArm, -4f - Mathf.Cos(t * 3.4f) * 12f, -34f + Mathf.Cos(t * 3.2f) * 14f, -52f);
            SetRot(rLowerArm, bRLArm, 0f, -58f - Mathf.Cos(t * 3.6f) * 22f, 0f);
        }

        private void AnimateBrowseShelf(float t, float breath)
        {
            float lookY = Mathf.Sin(t * 0.85f) * 28f;
            float lookX = Mathf.Sin(t * 0.65f) * 18f;
            SetRot(spine, bSpine, 6f + breath * 0.45f, lookY * 0.35f, 0f);
            SetRot(head,  bHead,  lookX, lookY, 0f);
            SetRot(lUpperArm, bLUArm, 6f,  20f, 64f);
            SetRot(lLowerArm, bLLArm, 0f,  42f, 0f);
            SetRot(rUpperArm, bRUArm, -16f + lookX * 0.6f, -42f, -40f);
            SetRot(rLowerArm, bRLArm, 0f, -64f + Mathf.Sin(t * 2.1f) * 16f, 0f);
        }

        private void AnimateReadNoticeboard(float t, float breath)
        {
            SetRot(spine, bSpine, 5f + breath * 0.45f, Mathf.Sin(t * 0.8f) * 8f, 0f);
            SetRot(head,  bHead,  -8f + Mathf.Sin(t * 1.3f) * 10f, Mathf.Sin(t * 0.95f) * 26f, 0f);
            SetRot(lUpperArm, bLUArm, 6f,  24f, 62f);
            SetRot(lLowerArm, bLLArm, 0f,  54f, 0f);
            SetRot(rUpperArm, bRUArm, -18f, -38f, -48f);
            SetRot(rLowerArm, bRLArm, 0f, -88f + Mathf.Sin(t * 1.8f) * 8f, 0f);
        }

        private void AnimateLabInspect(float t, float breath)
        {
            SetRot(spine, bSpine, 15f + breath * 0.45f, Mathf.Sin(t * 0.85f) * 8f, 0f);
            SetRot(head,  bHead,  22f + Mathf.Sin(t * 1.6f) * 8f, Mathf.Sin(t * 1.1f) * 18f, 0f);
            SetRot(lUpperArm, bLUArm, 8f,  42f, 52f);
            SetRot(lLowerArm, bLLArm, -6f, 58f + Mathf.Sin(t * 2.2f) * 12f, 0f);
            SetRot(rUpperArm, bRUArm, 8f, -44f, -50f);
            SetRot(rLowerArm, bRLArm, -6f, -62f + Mathf.Cos(t * 2.5f) * 14f, 0f);
        }

        private void AnimateWashHands(float t, float breath)
        {
            float rub = Mathf.Sin(t * 6.5f) * 12f;
            SetRot(spine, bSpine, 14f + breath * 0.4f, 0f, 0f);
            SetRot(head,  bHead,  14f + Mathf.Sin(t * 1.1f) * 12f, Mathf.Sin(t * 0.85f) * 14f, 0f);
            SetRot(lUpperArm, bLUArm, 8f,  38f, 54f);
            SetRot(lLowerArm, bLLArm, 0f,  66f + rub, 0f);
            SetRot(rUpperArm, bRUArm, 8f, -38f, -54f);
            SetRot(rLowerArm, bRLArm, 0f, -66f - rub, 0f);
        }

        private void AnimateCoffeeBreak(float t, float breath)
        {
            float sip = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.7f)), 4f);
            SetRot(spine, bSpine, breath * 0.5f, Mathf.Sin(t * 0.7f) * 9f, 0f);
            SetRot(head,  bHead,  -sip * 12f + Mathf.Sin(t * 1.2f) * 6f, Mathf.Sin(t * 0.8f) * 24f, 0f);
            SetRot(lUpperArm, bLUArm, 6f,  24f, 62f);
            SetRot(lLowerArm, bLLArm, 0f,  52f, 0f);
            SetRot(rUpperArm, bRUArm, -6f - sip * 24f, -30f, -52f + sip * 16f);
            SetRot(rLowerArm, bRLArm, 0f, -54f - sip * 44f, 0f);
        }

        private void AnimateLoungeRelax(float t, float breath)
        {
            SetRot(spine, bSpine, -6f + breath * 0.6f, Mathf.Sin(t * 0.7f) * 8f, 0f);
            SetRot(head,  bHead,  6f + Mathf.Sin(t * 1.3f) * 8f, Mathf.Sin(t * 0.85f) * 22f, Mathf.Sin(t * 0.6f) * 7f);
            SetRot(lUpperArm, bLUArm, 10f,  28f, 56f);
            SetRot(lLowerArm, bLLArm, 0f,  50f, 0f);
            SetRot(rUpperArm, bRUArm, 10f, -28f, -56f);
            SetRot(rLowerArm, bRLArm, 0f, -50f, 0f);
        }

        private void AnimatePrincipalReview(float t, float breath)
        {
            if (lookAwayTimer > 0f)
            {
                SetRot(spine, bSpine, 8f, lookAwayYaw * 0.55f, 0f);
                SetRot(chest, bChest, 5f, lookAwayYaw * 0.35f, 0f);
                SetRot(head,  bHead,  4f, lookAwayYaw * 0.80f, 8f);
                SetRot(lUpperArm, bLUArm, 8f,  28f,  58f);
                SetRot(lLowerArm, bLLArm, 0f,  52f,   0f);
                SetRot(rUpperArm, bRUArm, 8f, -28f, -58f);
                SetRot(rLowerArm, bRLArm, 0f, -52f,   0f);
                return;
            }

            SetRot(spine, bSpine, 10f + breath * 0.45f, Mathf.Sin(t * 0.65f) * 8f, 0f);
            SetRot(head,  bHead,  18f + Mathf.Sin(t * 1.1f) * 9f, Mathf.Sin(t * 0.8f) * 22f, 0f);
            SetRot(lUpperArm, bLUArm, 8f,  42f, 52f);
            SetRot(lLowerArm, bLLArm, -4f, 56f, 0f);
            SetRot(rUpperArm, bRUArm, 8f, -42f, -52f);
            SetRot(rLowerArm, bRLArm, -4f, -58f + Mathf.Sin(t * 2.1f) * 12f, 0f);
        }

        private void AnimateNaturalWalk(float t, float breath)
        {
            // Realistic upright walk cycle: natural stride, trailing knee flexion, counter-swinging arms, steady head
            float w = t * 6.8f;
            float s = Mathf.Sin(w);
            float c = Mathf.Cos(w);

            if (hips != null)
            {
                float bob = Mathf.Abs(s) * 0.026f;
                float sideShift = c * 0.016f;
                hips.localPosition = bHipsPos + new Vector3(sideShift, bob, 0f);
                hips.localRotation = bHips * Quaternion.Euler(2f, -s * 5.5f, c * 2.2f);
            }

            // Left & right legs swing smoothly; knees bend ONLY forward-trailing (never hyperextending backwards)
            float lSwing = s * 28f;
            float rSwing = -s * 28f;
            float lKnee = Mathf.Max(0f, c) * 38f + Mathf.Max(0f, s) * 8f;
            float rKnee = Mathf.Max(0f, -c) * 38f + Mathf.Max(0f, -s) * 8f;

            SetRot(lUpperLeg, bLULeg, lSwing, 0f, -2.5f);
            SetRot(rUpperLeg, bRULeg, rSwing, 0f,  2.5f);
            SetRot(lLowerLeg, bLLLeg, lKnee,  0f,  0f);
            SetRot(rLowerLeg, bRLLeg, rKnee,  0f,  0f);
            SetRot(lFoot,     bLFoot, -lSwing * 0.25f, 0f, 0f);
            SetRot(rFoot,     bRFoot, -rSwing * 0.25f, 0f, 0f);

            // Upright torso counter-rotates smoothly with shoulders
            SetRot(spine, bSpine, 4f + breath * 0.25f, s * 4.5f, -c * 1.6f);
            SetRot(chest, bChest, 1f, s * 3.0f, 0f);
            SetRot(head,  bHead, -2f + Mathf.Sin(t * 1.4f) * 3f, Mathf.Sin(t * 0.9f) * 6f, 0f);

            // Opposing arm swing (left arm forward when right leg forward)
            SetRot(lUpperArm, bLUArm, -s * 22f,  6f,  68f);
            SetRot(lLowerArm, bLLArm, 0f, 18f + Mathf.Max(0f, -s) * 18f, 0f);
            SetRot(rUpperArm, bRUArm,  s * 22f, -6f, -68f);
            SetRot(rLowerArm, bRLArm, 0f, -18f - Mathf.Max(0f, s) * 18f, 0f);
        }

        private void AnimateStandingIdle(float t, float breath)
        {
            SetRot(spine, bSpine, 2f + breath * 0.45f, Mathf.Sin(t * 0.7f) * 6f, 0f);
            SetRot(chest, bChest, 1f, Mathf.Sin(t * 0.7f) * 4f, 0f);
            SetRot(head,  bHead,  Mathf.Sin(t * 1.1f) * 5f, Mathf.Sin(t * 0.9f) * 24f, 0f);
            SetRot(lUpperArm, bLUArm, 6f,  20f,  66f);
            SetRot(lLowerArm, bLLArm, 0f,  34f,  0f);
            SetRot(rUpperArm, bRUArm, 6f, -20f, -66f);
            SetRot(rLowerArm, bRLArm, 0f, -34f,  0f);
        }

        private static void SetRot(Transform tr, Quaternion bind, float x, float y, float z)
        {
            if (tr != null) tr.localRotation = bind * Quaternion.Euler(x, y, z);
        }

        private Transform FindBone(params string[] names)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>())
            {
                foreach (string n in names)
                    if (t.name.Equals(n, System.StringComparison.OrdinalIgnoreCase) || t.name.Contains(n))
                        return t;
            }
            return null;
        }
    }
}
