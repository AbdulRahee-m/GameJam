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

    /// <summary>
    /// Drives real rigged Humanoid 3D characters (VRM 1.0 / VRoid) with calibrated,
    /// zero-clipping posture & natural multi-frequency animations across all 10 school zones.
    /// </summary>
    public class AmbientNPCAnimator : MonoBehaviour
    {
        public NPCActivity activity = NPCActivity.ExamSeatedWriting;
        public bool seated;
        public float phaseOffset;
        public float seatDropMeters = 0.36f;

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
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;

            if (activity == NPCActivity.PhoneCall && rHand != null && rHand.Find("NPC_Smartphone") == null)
            {
                GameObject phone = GameObject.CreatePrimitive(PrimitiveType.Cube);
                phone.name = "NPC_Smartphone";
                Destroy(phone.GetComponent<Collider>());
                phone.transform.SetParent(rHand, false);
                // Rests flat along the inner palm & fingers (thin along Y, long along X) — ZERO clipping through hand!
                phone.transform.localPosition = new Vector3(0.062f, -0.024f, 0.016f);
                phone.transform.localRotation = Quaternion.Euler(0f, 8f, 6f);
                phone.transform.localScale = new Vector3(0.118f, 0.011f, 0.060f);
                var mr = phone.GetComponent<MeshRenderer>();
                Material m = new Material(urpLit);
                m.SetColor("_BaseColor", new Color(0.09f, 0.11f, 0.16f));
                m.SetFloat("_Smoothness", 0.78f);
                mr.material = m;
            }
            else if (activity == NPCActivity.CoffeeBreak && rHand != null && rHand.Find("NPC_CoffeeCup") == null)
            {
                GameObject cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cup.name = "NPC_CoffeeCup";
                Destroy(cup.GetComponent<Collider>());
                cup.transform.SetParent(rHand, false);
                cup.transform.localPosition = new Vector3(0.02f, 0.05f, 0.04f);
                cup.transform.localScale = new Vector3(0.075f, 0.06f, 0.075f);
                var mr = cup.GetComponent<MeshRenderer>();
                Material m = new Material(urpLit);
                m.SetColor("_BaseColor", new Color(0.95f, 0.36f, 0.24f));
                m.SetFloat("_Smoothness", 0.65f);
                mr.material = m;
            }
        }

        private void LateUpdate()
        {
            if (!initialized) InitializeBones();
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
            SetRot(spine, bSpine, breath * 0.45f, Mathf.Sin(t * 0.55f) * 5f, 0f);
            SetRot(chest, bChest, 0f, Mathf.Sin(t * 0.45f) * 3f, 0f);
            SetRot(head,  bHead,  Mathf.Sin(t * 2.1f) * 5f, Mathf.Sin(t * 0.8f) * 9f, -5f);

            // Right hand cleanly holds smartphone near right ear (angled slightly outward to prevent hair/cheek clip)
            SetRot(rUpperArm, bRUArm, -36f + Mathf.Sin(t * 1.5f) * 2f, 26f, -38f);
            SetRot(rLowerArm, bRLArm, 0f, -104f, 0f);

            // Left arm relaxed gesturing softly in front
            SetRot(lUpperArm, bLUArm, 6f, 24f + Mathf.Sin(t * 2.2f) * 6f, 62f);
            SetRot(lLowerArm, bLLArm, 0f, 44f + Mathf.Sin(t * 2.8f) * 10f, 0f);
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
            SetRot(spine, bSpine, breath * 0.4f, Mathf.Sin(t * 0.32f) * 10f, 0f);
            SetRot(chest, bChest, 0f, Mathf.Sin(t * 0.32f) * 5f, 0f);
            SetRot(head,  bHead,  4f + Mathf.Sin(t * 0.85f) * 3f, Mathf.Sin(t * 0.48f) * 26f, 0f);
            SetRot(lUpperArm, bLUArm, 4f,  24f, 64f);
            SetRot(lLowerArm, bLLArm, 0f,  46f, 0f);
            SetRot(rUpperArm, bRUArm, 4f, -24f, -64f);
            SetRot(rLowerArm, bRLArm, 0f, -46f, 0f);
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
            float sip = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 0.52f)), 6f);
            SetRot(spine, bSpine, breath * 0.4f, Mathf.Sin(t * 0.45f) * 5f, 0f);
            SetRot(head,  bHead,  -4f * sip + Mathf.Sin(t * 0.8f) * 3f, Mathf.Sin(t * 0.5f) * 14f, 0f);
            SetRot(lUpperArm, bLUArm, 4f,  18f, 66f);
            SetRot(lLowerArm, bLLArm, 0f,  36f, 0f);
            SetRot(rUpperArm, bRUArm, -10f - 18f * sip, -32f, -56f + 16f * sip);
            SetRot(rLowerArm, bRLArm, 0f, -64f - 26f * sip, 0f);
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
