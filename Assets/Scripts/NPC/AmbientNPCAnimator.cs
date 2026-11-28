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
        PrincipalReview
    }

    public enum InvigilatorPose
    {
        IdlePodium,
        PatrolWalking,
        TelegraphFakeTurn,
        SuspiciousLean,
        WarningDeskSlam,
        DistractedRun,
        CaughtPointing
    }

    /// <summary>
    /// Drives real rigged Humanoid 3D characters (VRM 1.0 / VRoid) with calibrated,
    /// zero-clipping posture & expressive multi-frequency animations across all 10 school zones.
    /// </summary>
    public class AmbientNPCAnimator : MonoBehaviour
    {
        public NPCActivity activity = NPCActivity.ExamSeatedWriting;
        public bool seated;
        public float phaseOffset;
        public float seatDropMeters = 0.36f;

        private InvigilatorPose invigilatorPose = InvigilatorPose.IdlePodium;
        private float lookAwayTimer;
        private float lookAwayYaw;
        private float slamAnimTimer;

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

        private void Awake()
        {
            InitializeBones();
        }

        private void Start()
        {
            if (!initialized) InitializeBones();
        }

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

            AttachActivityProps();

            initialized = true;
            ApplyPose(phaseOffset);
        }

        private void AttachActivityProps()
        {
            // No primitive props glued into hands — keeps all character hands clean and clip-free!
        }

        private void LateUpdate()
        {
            if (!initialized) InitializeBones();
            if (lookAwayTimer > 0f) lookAwayTimer = Mathf.Max(0f, lookAwayTimer - Time.deltaTime);
            if (invigilatorPose == InvigilatorPose.WarningDeskSlam) slamAnimTimer += Time.deltaTime;
            ApplyPose(Time.time + phaseOffset);
        }

        private void ApplyPose(float t)
        {
            float breath = Mathf.Sin(t * 2.0f) * 1.4f;
            float sway   = Mathf.Sin(t * 0.72f) * 2.2f;

            // Lower body: calibrated zero-clipping seated vs standing
            if (seated)
            {
                if (hips != null)
                {
                    hips.localPosition = bHipsPos + new Vector3(0f, -seatDropMeters, -0.02f);
                    hips.localRotation = bHips;
                }
                // Knees gently bent at 84 deg (clears desk front & chair front cleanly!)
                SetRot(lUpperLeg, bLULeg, -84f, 0f, -5f);
                SetRot(rUpperLeg, bRULeg, -84f, 0f,  5f);
                SetRot(lLowerLeg, bLLLeg,  84f, 0f,  0f);
                SetRot(rLowerLeg, bRLLeg,  84f, 0f,  0f);
                SetRot(lFoot,     bLFoot,   0f, 0f,  0f);
                SetRot(rFoot,     bRFoot,   0f, 0f,  0f);
            }
            else
            {
                if (hips != null)
                {
                    hips.localPosition = bHipsPos + new Vector3(Mathf.Sin(t * 0.65f) * 0.008f, 0f, 0f);
                    hips.localRotation = bHips * Quaternion.Euler(0f, sway * 0.45f, sway * 0.35f);
                }
                SetRot(lUpperLeg, bLULeg, 0f, 0f, -2.5f);
                SetRot(rUpperLeg, bRULeg, 0f, 0f,  2.5f);
                SetRot(lLowerLeg, bLLLeg, 0f, 0f,  0f);
                SetRot(rLowerLeg, bRLLeg, 0f, 0f,  0f);
            }

            // Neutralize shoulders slightly downward to avoid stiff T-pose shoulder peaks
            SetRot(lShoulder, bLSh, 0f, 0f,  4f);
            SetRot(rShoulder, bRSh, 0f, 0f, -4f);

            switch (activity)
            {
                case NPCActivity.OpenLockerSearch:
                    AnimateOpenLockerSearch(t, breath);
                    break;
                case NPCActivity.PhoneCall:
                    AnimatePhoneCall(t, breath);
                    break;
                case NPCActivity.LibraryStudy:
                    AnimateSeatedWriting(t, breath, 0.85f);
                    break;
                case NPCActivity.ClassroomCram:
                    AnimateSeatedWriting(t, breath, 1.35f);
                    break;
                case NPCActivity.TeacherTyping:
                    AnimateTyping(t, breath);
                    break;
                case NPCActivity.ExamSeatedWriting:
                    AnimateSeatedWriting(t, breath, 1.05f);
                    break;
                case NPCActivity.ExamInvigilator:
                    AnimateInvigilator(t, breath);
                    break;
                case NPCActivity.ChattingStand:
                    AnimateChatting(t, breath);
                    break;
                case NPCActivity.BrowseShelf:
                    AnimateBrowseShelf(t, breath);
                    break;
                case NPCActivity.ReadNoticeboard:
                    AnimateReadNoticeboard(t, breath);
                    break;
                case NPCActivity.LabInspect:
                    AnimateLabInspect(t, breath);
                    break;
                case NPCActivity.WashHands:
                    AnimateWashHands(t, breath);
                    break;
                case NPCActivity.CoffeeBreak:
                    AnimateCoffeeBreak(t, breath);
                    break;
                case NPCActivity.LoungeRelaxSeated:
                    AnimateLoungeRelax(t, breath);
                    break;
                case NPCActivity.PrincipalReview:
                    AnimatePrincipalReview(t, breath);
                    break;
            }
        }

        // Continuous organic searching inside an ALREADY-OPEN stocked locker (no robotic door slamming, zero clipping!)
        private void AnimateOpenLockerSearch(float t, float breath)
        {
            float scanH = Mathf.Sin(t * 0.95f) * 14f + Mathf.Sin(t * 2.1f) * 5f;
            float scanV = Mathf.Sin(t * 0.62f) * 9f;
            SetRot(spine, bSpine, 7f + breath * 0.4f, scanH * 0.25f, 0f);
            SetRot(chest, bChest, 4f, scanH * 0.2f, 0f);
            SetRot(head,  bHead,  6f + scanV * 0.5f, scanH * 0.85f, Mathf.Sin(t * 0.5f) * 4f);

            // Left arm relaxed naturally at side, slight bend (zero clipping into body!)
            SetRot(lUpperArm, bLUArm, 4f, 14f, 64f);
            SetRot(lLowerArm, bLLArm, 0f, 34f, 0f);

            // Right arm smoothly rummaging/checking books inside the open shelf space
            SetRot(rUpperArm, bRUArm, -6f + scanV * 0.5f, -44f + scanH * 0.45f, -42f + scanV * 0.4f);
            SetRot(rLowerArm, bRLArm, 0f, -48f - Mathf.Sin(t * 1.9f) * 10f, 0f);
            SetRot(rHand,     bRHand, Mathf.Sin(t * 2.7f) * 12f, 0f, 0f);
        }

        private void AnimatePhoneCall(float t, float breath)
        {
            // Relaxed standing conversational / looking-out-window animation (no phone stuck in hand!)
            float sway = Mathf.Sin(t * 0.8f);
            SetRot(spine, bSpine, breath * 0.45f, sway * 6f, 0f);
            SetRot(chest, bChest, 0f, sway * 4f, 0f);
            SetRot(head,  bHead,  Mathf.Sin(t * 1.4f) * 5f, Mathf.Sin(t * 0.65f) * 14f, sway * 3f);

            // Both arms relaxed naturally down with subtle casual conversational gesture
            SetRot(lUpperArm, bLUArm, 4f,  20f + Mathf.Sin(t * 1.8f) * 5f, 66f);
            SetRot(lLowerArm, bLLArm, 0f,  36f + Mathf.Sin(t * 2.1f) * 8f, 0f);
            SetRot(rUpperArm, bRUArm, 4f, -20f + Mathf.Cos(t * 1.6f) * 5f, -66f);
            SetRot(rLowerArm, bRLArm, 0f, -38f - Mathf.Cos(t * 1.9f) * 8f, 0f);
        }

        private void AnimateSeatedWriting(float t, float breath, float speed)
        {
            float st = t * speed;
            float glanceUp = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(st * 0.38f)), 5f);
            SetRot(spine, bSpine, 10f - glanceUp * 4f + breath * 0.3f, 0f, 0f);
            SetRot(chest, bChest, 4f, 0f, 0f);
            SetRot(head,  bHead,  20f - glanceUp * 16f, Mathf.Sin(st * 0.62f) * 8f, 0f);

            // Ergonomic writing arms hovering cleanly OVER desk surface (zero desk or ribcage clip!)
            float scribble = (1f - glanceUp) * Mathf.Sin(st * 6.0f) * 3.5f;
            SetRot(lUpperArm, bLUArm, 6f,  42f, 54f);
            SetRot(lLowerArm, bLLArm, -6f, 48f, 0f);
            SetRot(rUpperArm, bRUArm, 6f + scribble * 0.4f, -44f - Mathf.Cos(st * 3.8f) * 3.5f, -54f);
            SetRot(rLowerArm, bRLArm, -6f, -52f - scribble * 0.6f, 0f);
        }

        private void AnimateTyping(float t, float breath)
        {
            SetRot(spine, bSpine, 8f + breath * 0.3f, 0f, 0f);
            SetRot(chest, bChest, 3f, 0f, 0f);
            SetRot(head,  bHead,  14f + Mathf.Sin(t * 1.1f) * 3.5f, Mathf.Sin(t * 0.55f) * 7f, 0f);
            SetRot(lUpperArm, bLUArm, 6f + Mathf.Sin(t * 8.0f) * 2f,  42f, 56f);
            SetRot(lLowerArm, bLLArm, -6f, 52f, 0f);
            SetRot(rUpperArm, bRUArm, 6f + Mathf.Cos(t * 8.4f) * 2f, -42f, -56f);
            SetRot(rLowerArm, bRLArm, -6f, -52f, 0f);
        }

        private void AnimateInvigilator(float t, float breath)
        {
            switch (invigilatorPose)
            {
                case InvigilatorPose.PatrolWalking:
                {
                    float stride = Mathf.Sin(t * 6.4f);
                    float bob    = Mathf.Abs(Mathf.Cos(t * 6.4f)) * 0.032f;
                    if (hips != null)
                    {
                        hips.localPosition = bHipsPos + new Vector3(0f, bob, 0f);
                        hips.localRotation = bHips * Quaternion.Euler(0f, stride * 6f, stride * 2.5f);
                    }
                    // Exaggerated hawk-like march legs
                    SetRot(lUpperLeg, bLULeg,  stride * 28f, 0f, -2f);
                    SetRot(lLowerLeg, bLLLeg,  Mathf.Max(0f, -stride) * 32f, 0f, 0f);
                    SetRot(rUpperLeg, bRULeg, -stride * 28f, 0f,  2f);
                    SetRot(rLowerLeg, bRLLeg,  Mathf.Max(0f,  stride) * 32f, 0f, 0f);
                    // Stern arms clasped behind back + sweeping head radar
                    SetRot(spine, bSpine, 4f + breath * 0.3f, Mathf.Sin(t * 1.1f) * 8f, 0f);
                    SetRot(chest, bChest, 2f, Mathf.Sin(t * 1.1f) * 6f, 0f);
                    SetRot(head,  bHead,  6f, Mathf.Sin(t * 1.8f) * 34f, 0f);
                    SetRot(lUpperArm, bLUArm, -14f, -18f, 68f);
                    SetRot(lLowerArm, bLLArm,   0f,  52f,  0f);
                    SetRot(rUpperArm, bRUArm, -14f,  18f, -68f);
                    SetRot(rLowerArm, bRLArm,   0f, -52f,  0f);
                    break;
                }
                case InvigilatorPose.TelegraphFakeTurn:
                {
                    // Exaggerated 0.8s suspicious shoulder twitch right before whipping around!
                    float twitch = Mathf.Sin(t * 26f) * 6f;
                    SetRot(spine, bSpine, 8f, 22f + twitch, 0f);
                    SetRot(chest, bChest, 4f, 18f, 0f);
                    SetRot(head,  bHead,  -4f, 44f + twitch, 6f);
                    SetRot(lUpperArm, bLUArm, 4f,  20f, 62f);
                    SetRot(rUpperArm, bRUArm, 4f, -20f, -62f);
                    break;
                }
                case InvigilatorPose.SuspiciousLean:
                {
                    // Cartoonish forward squint-lean with hands on hips!
                    float sway = Mathf.Sin(t * 4.2f) * 3f;
                    SetRot(spine, bSpine, 20f + breath * 0.4f, sway, 0f);
                    SetRot(chest, bChest, 10f, 0f, 0f);
                    SetRot(head,  bHead, -14f, sway * 1.4f, 7f);
                    SetRot(lUpperArm, bLUArm,  6f,  24f, 48f);
                    SetRot(lLowerArm, bLLArm,  0f,  84f,  0f);
                    SetRot(rUpperArm, bRUArm,  6f, -24f, -48f);
                    SetRot(rLowerArm, bRLArm,  0f, -84f,  0f);
                    break;
                }
                case InvigilatorPose.WarningDeskSlam:
                {
                    // Dramatic raise & SLAM onto the desk, then aggressive finger-wag!
                    float slam = Mathf.Clamp01(slamAnimTimer / 0.35f);
                    float armRaise = slam < 0.45f ? Mathf.Lerp(0f, -68f, slam / 0.45f) : Mathf.Lerp(-68f, 24f, (slam - 0.45f) / 0.55f);
                    float wag = slam >= 1f ? Mathf.Sin(t * 16f) * 14f : 0f;
                    SetRot(spine, bSpine, 24f, 0f, 0f);
                    SetRot(chest, bChest, 10f, 0f, 0f);
                    SetRot(head,  bHead, -10f, wag * 0.4f, 0f);
                    SetRot(lUpperArm, bLUArm, 12f,  34f, 52f);
                    SetRot(lLowerArm, bLLArm,  0f,  70f,  0f);
                    SetRot(rUpperArm, bRUArm, armRaise, -48f, -38f + wag);
                    SetRot(rLowerArm, bRLArm, 0f, -34f - wag, 0f);
                    break;
                }
                case InvigilatorPose.DistractedRun:
                {
                    // Frantic brisk stomp toward the ringing back cabinet!
                    float stride = Mathf.Sin(t * 11.5f);
                    float bob    = Mathf.Abs(Mathf.Cos(t * 11.5f)) * 0.055f;
                    if (hips != null)
                    {
                        hips.localPosition = bHipsPos + new Vector3(0f, bob, 0f);
                        hips.localRotation = bHips * Quaternion.Euler(6f, stride * 8f, 0f);
                    }
                    SetRot(lUpperLeg, bLULeg,  stride * 38f, 0f, -2f);
                    SetRot(lLowerLeg, bLLLeg,  Mathf.Max(0f, -stride) * 48f, 0f, 0f);
                    SetRot(rUpperLeg, bRULeg, -stride * 38f, 0f,  2f);
                    SetRot(rLowerLeg, bRLLeg,  Mathf.Max(0f,  stride) * 48f, 0f, 0f);
                    SetRot(spine, bSpine, 14f, 0f, 0f);
                    SetRot(head,  bHead,  -4f, Mathf.Sin(t * 6f) * 20f, 0f);
                    SetRot(lUpperArm, bLUArm, -stride * 34f,  18f,  58f);
                    SetRot(lLowerArm, bLLArm,  0f,  68f,  0f);
                    SetRot(rUpperArm, bRUArm,  stride * 34f, -18f, -58f);
                    SetRot(rLowerArm, bRLArm,  0f, -68f,  0f);
                    break;
                }
                case InvigilatorPose.CaughtPointing:
                {
                    // Dramatic Ace-Attorney "CAUGHT RED-HANDED!" accusing finger point!
                    SetRot(spine, bSpine, 16f, -12f, 0f);
                    SetRot(chest, bChest,  8f, -10f, 0f);
                    SetRot(head,  bHead, -10f,  18f, 4f);
                    SetRot(lUpperArm, bLUArm,  8f,  24f,  46f);
                    SetRot(lLowerArm, bLLArm,  0f,  86f,   0f);
                    SetRot(rUpperArm, bRUArm, -8f, -72f, -12f);
                    SetRot(rLowerArm, bRLArm,  0f,  -8f,   0f);
                    break;
                }
                default:
                {
                    SetRot(spine, bSpine, breath * 0.4f, Mathf.Sin(t * 0.45f) * 14f, 0f);
                    SetRot(chest, bChest, 0f, Mathf.Sin(t * 0.45f) * 8f, 0f);
                    SetRot(head,  bHead,  4f + Mathf.Sin(t * 0.85f) * 3f, Mathf.Sin(t * 0.65f) * 34f, 0f);
                    SetRot(lUpperArm, bLUArm, 4f,  24f, 64f);
                    SetRot(lLowerArm, bLLArm, 0f,  46f, 0f);
                    SetRot(rUpperArm, bRUArm, 4f, -24f, -64f);
                    SetRot(rLowerArm, bRLArm, 0f, -46f, 0f);
                    break;
                }
            }
        }

        private void AnimateChatting(float t, float breath)
        {
            float talk = Mathf.Sin(t * 2.4f);
            SetRot(spine, bSpine, breath * 0.45f, Mathf.Sin(t * 0.6f) * 5f, 0f);
            SetRot(head,  bHead,  Mathf.Sin(t * 2.6f) * 6f, Mathf.Sin(t * 0.9f) * 8f, Mathf.Sin(t * 1.1f) * 4f);
            SetRot(lUpperArm, bLUArm, 4f,  26f + talk * 8f, 60f);
            SetRot(lLowerArm, bLLArm, 0f,  46f + talk * 12f, 0f);
            SetRot(rUpperArm, bRUArm, 4f, -26f + Mathf.Cos(t * 2.1f) * 8f, -60f);
            SetRot(rLowerArm, bRLArm, 0f, -46f - Mathf.Cos(t * 2.3f) * 12f, 0f);
        }

        private void AnimateBrowseShelf(float t, float breath)
        {
            float lookY = Mathf.Sin(t * 0.55f) * 18f;
            float lookX = Mathf.Sin(t * 0.4f) * 12f;
            SetRot(spine, bSpine, 4f + breath * 0.35f, lookY * 0.25f, 0f);
            SetRot(head,  bHead,  lookX, lookY, 0f);
            SetRot(lUpperArm, bLUArm, 4f,  18f, 66f);
            SetRot(lLowerArm, bLLArm, 0f,  36f, 0f);
            // Right hand raised gently inspecting book spines
            SetRot(rUpperArm, bRUArm, -8f + lookX * 0.4f, -36f, -46f);
            SetRot(rLowerArm, bRLArm, 0f, -54f + Mathf.Sin(t * 1.3f) * 8f, 0f);
        }

        private void AnimateReadNoticeboard(float t, float breath)
        {
            SetRot(spine, bSpine, 3f + breath * 0.35f, Mathf.Sin(t * 0.5f) * 4f, 0f);
            SetRot(head,  bHead,  -5f + Mathf.Sin(t * 0.8f) * 6f, Mathf.Sin(t * 0.65f) * 16f, 0f);
            // Thoughtful chin-reading pose (clean distance from face!)
            SetRot(lUpperArm, bLUArm, 4f,  22f, 64f);
            SetRot(lLowerArm, bLLArm, 0f,  48f, 0f);
            SetRot(rUpperArm, bRUArm, -12f, -34f, -54f);
            SetRot(rLowerArm, bRLArm, 0f,  -78f, 0f);
        }

        private void AnimateLabInspect(float t, float breath)
        {
            SetRot(spine, bSpine, 11f + breath * 0.35f, Mathf.Sin(t * 0.5f) * 4f, 0f);
            SetRot(head,  bHead,  18f + Mathf.Sin(t * 1.0f) * 4f, Mathf.Sin(t * 0.7f) * 12f, 0f);
            SetRot(lUpperArm, bLUArm, 6f,  38f, 56f);
            SetRot(lLowerArm, bLLArm, -6f, 52f + Mathf.Sin(t * 1.4f) * 6f, 0f);
            SetRot(rUpperArm, bRUArm, 6f, -40f, -54f);
            SetRot(rLowerArm, bRLArm, -6f, -56f + Mathf.Cos(t * 1.6f) * 8f, 0f);
        }

        private void AnimateWashHands(float t, float breath)
        {
            float rub = Mathf.Sin(t * 4.5f) * 6f;
            SetRot(spine, bSpine, 9f + breath * 0.3f, 0f, 0f);
            SetRot(head,  bHead,  10f + Mathf.Sin(t * 0.7f) * 8f, Mathf.Sin(t * 0.55f) * 8f, 0f);
            SetRot(lUpperArm, bLUArm, 6f,  36f, 58f);
            SetRot(lLowerArm, bLLArm, 0f,  58f + rub, 0f);
            SetRot(rUpperArm, bRUArm, 6f, -36f, -58f);
            SetRot(rLowerArm, bRLArm, 0f, -58f - rub, 0f);
        }

        private void AnimateCoffeeBreak(float t, float breath)
        {
            // Relaxed standing faculty break posture (no floating cup glued to hand!)
            SetRot(spine, bSpine, breath * 0.4f, Mathf.Sin(t * 0.45f) * 5f, 0f);
            SetRot(head,  bHead,  Mathf.Sin(t * 0.8f) * 4f, Mathf.Sin(t * 0.55f) * 16f, 0f);
            SetRot(lUpperArm, bLUArm, 4f,  20f, 66f);
            SetRot(lLowerArm, bLLArm, 0f,  42f, 0f);
            SetRot(rUpperArm, bRUArm, 4f, -20f, -66f);
            SetRot(rLowerArm, bRLArm, 0f, -42f, 0f);
        }

        private void AnimateLoungeRelax(float t, float breath)
        {
            SetRot(spine, bSpine, -4f + breath * 0.4f, Mathf.Sin(t * 0.4f) * 4f, 0f);
            SetRot(head,  bHead,  4f + Mathf.Sin(t * 0.9f) * 4f, Mathf.Sin(t * 0.55f) * 14f, Mathf.Sin(t * 0.4f) * 4f);
            SetRot(lUpperArm, bLUArm, 8f,  26f, 58f);
            SetRot(lLowerArm, bLLArm, 0f,  46f, 0f);
            SetRot(rUpperArm, bRUArm, 8f, -26f, -58f);
            SetRot(rLowerArm, bRLArm, 0f, -46f, 0f);
        }

        private void AnimatePrincipalReview(float t, float breath)
        {
            if (lookAwayTimer > 0f)
            {
                // Exaggerated distracted turn toward the side coffee table!
                SetRot(spine, bSpine, 5f, lookAwayYaw * 0.45f, 0f);
                SetRot(chest, bChest, 3f, lookAwayYaw * 0.30f, 0f);
                SetRot(head,  bHead,  2f, lookAwayYaw * 0.70f, 6f);
                SetRot(lUpperArm, bLUArm, 6f,  26f,  60f);
                SetRot(lLowerArm, bLLArm, 0f,  48f,   0f);
                SetRot(rUpperArm, bRUArm, 6f, -26f, -60f);
                SetRot(rLowerArm, bRLArm, 0f, -48f,   0f);
                return;
            }

            SetRot(spine, bSpine, 7f + breath * 0.35f, Mathf.Sin(t * 0.4f) * 4f, 0f);
            SetRot(head,  bHead,  14f + Mathf.Sin(t * 0.75f) * 6f, Mathf.Sin(t * 0.5f) * 14f, 0f);
            SetRot(lUpperArm, bLUArm, 6f,  38f, 56f);
            SetRot(lLowerArm, bLLArm, -4f, 50f, 0f);
            SetRot(rUpperArm, bRUArm, 6f, -38f, -56f);
            SetRot(rLowerArm, bRLArm, -4f, -52f + Mathf.Sin(t * 1.4f) * 6f, 0f);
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
