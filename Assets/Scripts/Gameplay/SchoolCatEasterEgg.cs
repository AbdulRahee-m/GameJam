using UnityEngine;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Drives official ithappy "Animals FREE" animated prefabs (2 Cats + 1 Dog across the school):
    /// - Uses the native Kitty.controller & Dog.controller BlendTree parameters ("Vert" & "State"):
    ///     Vert=0          -> Native Idle animation
    ///     Vert=1, State=0 -> Native Walk animation (short cozy stroll around home spot!)
    ///     Vert=1, State=1 -> Native Happy Run/Excited celebration when petted & fed!
    /// - Plays soft Cat Meow or playful Dog Bark when approached or fed, emits Heart VFX,
    ///   and feeding each pet reduces Exam Stress / Suspicion (-18% per pet, up to -54% for all 3!).
    /// </summary>
    public class SchoolCatEasterEgg : MonoBehaviour
    {
        public string catName = "Mochi";
        public bool isDog;
        public float wanderRadius = 0.85f;

        private Animator petAnimator;
        private Transform playerTr;
        private Vector3 homePos;
        private Vector3 walkTarget;
        private bool isWalking;
        private float wanderTimer;
        private float happyTimer;
        private float soundCooldown;
        private float currentVert;
        private float currentState;

        private bool snappedToGround;
        private float lockedGroundY;
        private int groundSnapFrames;

        private static readonly int HashVert  = Animator.StringToHash("Vert");
        private static readonly int HashState = Animator.StringToHash("State");

        private void Awake()
        {
            homePos = transform.position;
            walkTarget = homePos;
            wanderTimer = Random.Range(4f, 9f);
            petAnimator = GetComponentInChildren<Animator>();
            if (petAnimator != null)
            {
                petAnimator.enabled = true;
                petAnimator.applyRootMotion = false;
            }
            EnsureColliders();
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTr = p.transform;
            lockedGroundY = SampleFloorHeight(transform.position);
            transform.position = new Vector3(transform.position.x, lockedGroundY, transform.position.z);
            homePos = transform.position;
            walkTarget = homePos;
        }

        private void LateUpdate()
        {
            // Wait 2 frames so ithappy Idle animation evaluates real skeletal pose, then bake exact skinned paw height!
            if (!snappedToGround)
            {
                groundSnapFrames++;
                if (groundSnapFrames >= 2)
                {
                    SnapAnimatedPawsFlushToFloor();
                    snappedToGround = true;
                }
            }
        }

        private float SampleFloorHeight(Vector3 around)
        {
            Ray ray = new Ray(new Vector3(around.x, 1.2f, around.z), Vector3.down);
            RaycastHit[] hits = Physics.RaycastAll(ray, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = 0f;
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform ht = hits[i].collider.transform;
                if (ht == transform || ht.IsChildOf(transform)) continue;
                string n = ht.name.ToLowerInvariant();
                if (n.Contains("floor") || n.Contains("rug") || n.Contains("carpet"))
                {
                    if (!found || hits[i].point.y > bestY)
                    {
                        bestY = hits[i].point.y;
                        found = true;
                    }
                }
            }
            return found ? bestY : 0.015f;
        }

        private void SnapAnimatedPawsFlushToFloor()
        {
            if (transform.childCount == 0) return;
            Transform modelChild = null;
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform c = transform.GetChild(i);
                if (c.name != "PetInteractTrigger") { modelChild = c; break; }
            }
            if (modelChild == null) return;

            float groundY = SampleFloorHeight(transform.position);
            lockedGroundY = groundY;
            transform.position = new Vector3(transform.position.x, groundY, transform.position.z);
            homePos.y = groundY;
            walkTarget.y = groundY;

            // Measure TRUE animated paw world Y via BakeMesh on SkinnedMeshRenderer!
            float minWorldY = float.MaxValue;
            SkinnedMeshRenderer[] smrs = modelChild.GetComponentsInChildren<SkinnedMeshRenderer>(false);
            if (smrs.Length > 0)
            {
                Mesh baked = new Mesh();
                for (int i = 0; i < smrs.Length; i++)
                {
                    smrs[i].BakeMesh(baked);
                    Vector3[] verts = baked.vertices;
                    Transform t = smrs[i].transform;
                    for (int v = 0; v < verts.Length; v++)
                    {
                        // BakeMesh writes vertices in local space with scale already baked into vertices; convert cleanly to world!
                        Vector3 wp = t.TransformPoint(new Vector3(
                            verts[v].x / Mathf.Max(0.0001f, t.lossyScale.x),
                            verts[v].y / Mathf.Max(0.0001f, t.lossyScale.y),
                            verts[v].z / Mathf.Max(0.0001f, t.lossyScale.z)
                        ));
                        if (wp.y < minWorldY) minWorldY = wp.y;
                    }
                }
                Destroy(baked);
            }
            else
            {
                Renderer[] rs = modelChild.GetComponentsInChildren<Renderer>(false);
                for (int i = 0; i < rs.Length; i++)
                    if (rs[i].bounds.min.y < minWorldY) minWorldY = rs[i].bounds.min.y;
            }

            if (minWorldY < float.MaxValue * 0.5f)
            {
                float deltaY = groundY - minWorldY;
                modelChild.position += new Vector3(0f, deltaY, 0f);
            }
        }

        private void EnsureColliders()
        {
            BoxCollider solid = GetComponent<BoxCollider>();
            if (solid == null) solid = gameObject.AddComponent<BoxCollider>();
            solid.isTrigger = false;
            solid.center = new Vector3(0f, isDog ? 0.30f : 0.22f, 0f);
            solid.size = isDog ? new Vector3(0.38f, 0.56f, 0.65f) : new Vector3(0.30f, 0.42f, 0.50f);

            Transform trig = transform.Find("PetInteractTrigger");
            if (trig == null)
            {
                GameObject tg = new GameObject("PetInteractTrigger");
                tg.transform.SetParent(transform, false);
                BoxCollider tc = tg.AddComponent<BoxCollider>();
                tc.isTrigger = true;
                tc.center = new Vector3(0f, 0.35f, 0f);
                tc.size = new Vector3(1.25f, 0.90f, 1.25f);
            }
        }

        public void TriggerHappyReaction()
        {
            happyTimer = 2.8f;
            isWalking = false;
            PlayPetVoice();
            SchoolAtmosphereAndVFX.Instance?.BurstHearts(transform.position + Vector3.up * (isDog ? 0.72f : 0.52f));
        }

        private void PlayPetVoice()
        {
            if (isDog) AudioManager.Instance?.PlayDogBark();
            else AudioManager.Instance?.PlayCatMeow();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (soundCooldown > 0f) soundCooldown -= dt;

            float targetVert = 0f;
            float targetState = 0f;

            // 1. Joyful celebration right after being fed treats!
            if (happyTimer > 0f)
            {
                happyTimer -= dt;
                targetVert = 1f;
                targetState = 1f; // Native Run / excited prance animation!
                if (playerTr != null) FacePosition(playerTr.position, dt * 6f);
            }
            else
            {
                // 2. Check if player is right beside the pet -> pause gently & look at them!
                bool playerClose = false;
                if (playerTr != null)
                {
                    float dist = Vector3.Distance(playerTr.position, transform.position);
                    if (dist < 2.8f)
                    {
                        playerClose = true;
                        isWalking = false;
                        FacePosition(playerTr.position, dt * 4.5f);
                        if (soundCooldown <= 0f)
                        {
                            soundCooldown = 14f;
                            PlayPetVoice();
                        }
                    }
                }

                // 3. Occasional gentle natural stroll within tight safe room radius!
                if (!playerClose)
                {
                    if (!isWalking)
                    {
                        wanderTimer -= dt;
                        if (wanderTimer <= 0f)
                        {
                            Vector2 rnd = Random.insideUnitCircle * wanderRadius;
                            walkTarget = new Vector3(homePos.x + rnd.x, homePos.y, homePos.z + rnd.y);
                            isWalking = true;
                        }
                    }
                    else
                    {
                        Vector3 to = walkTarget - transform.position;
                        to.y = 0f;
                        if (to.magnitude <= 0.08f)
                        {
                            isWalking = false;
                            wanderTimer = Random.Range(5f, 11f);
                        }
                        else
                        {
                            targetVert = 1f;
                            targetState = 0f; // Native Walk animation!
                            float speed = isDog ? 0.65f : 0.50f;
                            transform.position += to.normalized * (speed * dt);
                            FacePosition(walkTarget, dt * 5f);
                        }
                    }
                }
            }

            // Smoothly drive ithappy native BlendTree parameters (Idle <-> Walk <-> Happy Run!)
            if (petAnimator != null && petAnimator.runtimeAnimatorController != null)
            {
                currentVert  = Mathf.MoveTowards(currentVert,  targetVert,  dt * 3.5f);
                currentState = Mathf.MoveTowards(currentState, targetState, dt * 3.5f);
                petAnimator.SetFloat(HashVert,  currentVert);
                petAnimator.SetFloat(HashState, currentState);
            }
        }

        private void FacePosition(Vector3 worldPos, float speed)
        {
            Vector3 dir = worldPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(speed));
        }
    }
}
