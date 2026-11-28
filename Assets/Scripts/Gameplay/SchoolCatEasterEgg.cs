using UnityEngine;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// True skeletal animator for our rigged 34-bone 3D cat prefab (Cat_Rigged.glb):
    /// - Paws stay 100% planted firmly on the floor (ZERO whole-object rotation or floating!).
    /// - Animates real Neck & Head bones (gentle curiosity nod + smooth head turn toward nearby player).
    /// - Animates all 4 Tail segments (tail1..tail4) in a silky natural feline swish wave.
    /// - Animates Chest/Belly breathing & joyful eating/nodding celebration + heart particles when fed!
    /// - Feeding each of the 3 school cats meaningfully reduces Exam Stress / Suspicion (-18% per cat, up to -54%)!
    /// </summary>
    public class SchoolCatEasterEgg : MonoBehaviour
    {
        public string catName = "Mochi";

        private Transform neckBone, headBone, chestBone, bellyBone;
        private readonly Transform[] tailBones = new Transform[4];
        private Quaternion bNeck, bHead, bChest, bBelly;
        private readonly Quaternion[] bTail = new Quaternion[4];
        private bool bonesBound;

        private Transform playerTr;
        private float happyTimer;
        private float meowCooldown;
        private float phase;
        private float curHeadYaw;

        private void Awake()
        {
            phase = Random.Range(0f, 6.28f);
            BindRiggedBones();
            EnsureInteractionTrigger();
        }

        private void Start()
        {
            if (!bonesBound) BindRiggedBones();
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTr = p.transform;
        }

        private void BindRiggedBones()
        {
            // Disable conflicting Animator/Animation component so our smooth bone controller drives Neck, Head & Tail cleanly!
            foreach (Animator a in GetComponentsInChildren<Animator>()) a.enabled = false;
            foreach (Animation a in GetComponentsInChildren<Animation>()) a.enabled = false;

            Transform[] all = GetComponentsInChildren<Transform>(true);
            foreach (Transform t in all)
            {
                string n = t.name;
                if (n == "Neck")  { neckBone = t;  bNeck = t.localRotation; }
                else if (n == "Head")  { headBone = t;  bHead = t.localRotation; }
                else if (n == "chest") { chestBone = t; bChest = t.localRotation; }
                else if (n == "belly") { bellyBone = t; bBelly = t.localRotation; }
                else if (n == "tail1") { tailBones[0] = t; bTail[0] = t.localRotation; }
                else if (n == "tail2") { tailBones[1] = t; bTail[1] = t.localRotation; }
                else if (n == "tail3") { tailBones[2] = t; bTail[2] = t.localRotation; }
                else if (n == "tail4") { tailBones[3] = t; bTail[3] = t.localRotation; }
            }
            bonesBound = headBone != null || tailBones[0] != null;
        }

        private void EnsureInteractionTrigger()
        {
            // Keep a solid body collider + comfortable trigger so player can't walk through the cat!
            BoxCollider solid = GetComponent<BoxCollider>();
            if (solid == null) solid = gameObject.AddComponent<BoxCollider>();
            solid.isTrigger = false;
            solid.center = new Vector3(0f, 0.22f, 0f);
            solid.size = new Vector3(0.32f, 0.42f, 0.52f);

            Transform trig = transform.Find("CatInteractTrigger");
            if (trig == null)
            {
                GameObject tg = new GameObject("CatInteractTrigger");
                tg.transform.SetParent(transform, false);
                BoxCollider tc = tg.AddComponent<BoxCollider>();
                tc.isTrigger = true;
                tc.center = new Vector3(0f, 0.30f, 0f);
                tc.size = new Vector3(1.1f, 0.8f, 1.1f);
            }
        }

        public void TriggerHappyReaction()
        {
            happyTimer = 3.2f;
            AudioManager.Instance?.PlayCatMeow();
            SchoolAtmosphereAndVFX.Instance?.BurstHearts(transform.position + Vector3.up * 0.55f);
        }

        private void LateUpdate()
        {
            if (!bonesBound) return;

            float t = Time.time + phase;
            float dt = Time.deltaTime;
            bool isHappy = happyTimer > 0f;
            if (isHappy) happyTimer -= dt;

            // 1. Subtle natural breathing on chest & belly (paws NEVER move off the floor!)
            float breath = Mathf.Sin(t * 2.4f);
            if (chestBone != null)
                chestBone.localRotation = bChest * Quaternion.Euler(breath * 2.2f, 0f, 0f);
            if (bellyBone != null)
                bellyBone.localRotation = bBelly * Quaternion.Euler(-breath * 1.5f, 0f, 0f);

            // 2. Smooth 4-segment articulated feline tail wave (faster excited wag when fed!)
            float tailSpeed = isHappy ? 7.2f : 2.2f;
            float tailAmp   = isHappy ? 22f  : 11f;
            for (int i = 0; i < 4; i++)
            {
                if (tailBones[i] == null) continue;
                float wave = Mathf.Sin(t * tailSpeed - i * 0.72f) * (tailAmp * (0.65f + i * 0.25f));
                float lift = Mathf.Cos(t * (tailSpeed * 0.5f) - i * 0.5f) * 5f;
                tailBones[i].localRotation = bTail[i] * Quaternion.Euler(lift, wave, 0f);
            }

            // 3. Natural head nodding & gentle look-toward-player (ONLY head & neck move — whole body stays grounded!)
            float targetYaw = Mathf.Sin(t * 0.65f) * 14f;
            float nodPitch  = isHappy
                ? Mathf.Sin(t * 8.5f) * 18f   // Joyful happy head nod when fed treats!
                : Mathf.Sin(t * 1.5f) * 6.5f; // Calm idle breathing nod

            if (playerTr != null)
            {
                Vector3 toP = playerTr.position - transform.position;
                toP.y = 0f;
                float dist = toP.magnitude;
                if (dist < 4.5f && dist > 0.2f)
                {
                    Vector3 localDir = transform.InverseTransformDirection(toP.normalized);
                    targetYaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg, -42f, 42f);

                    if (dist < 2.5f && meowCooldown <= 0f)
                    {
                        meowCooldown = 16f;
                        AudioManager.Instance?.PlayCatMeow();
                    }
                }
            }

            curHeadYaw = Mathf.Lerp(curHeadYaw, targetYaw, dt * 4.2f);
            if (neckBone != null)
                neckBone.localRotation = bNeck * Quaternion.Euler(nodPitch * 0.45f, curHeadYaw * 0.45f, 0f);
            if (headBone != null)
                headBone.localRotation = bHead * Quaternion.Euler(nodPitch * 0.75f, curHeadYaw * 0.55f, Mathf.Sin(t * 1.1f) * 3.5f);

            if (meowCooldown > 0f) meowCooldown -= dt;
        }
    }
}
