using UnityEngine;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Animates real imported 3D cat prefabs (Mochi the Ginger Tabby, Shadow the Tuxedo Loaf, Biscuit the Siamese Kitten):
    /// - Plays any embedded GLB Animation/Animator clips automatically if present
    /// - Drives organic breathing, subtle idle weight-shift, smooth head/body curiosity turn toward nearby player,
    ///   occasional soft meow, and an adorable joyful bounce + spin + heart particles when petted/fed!
    /// </summary>
    public class SchoolCatEasterEgg : MonoBehaviour
    {
        public string catName = "Mochi";
        public Color coatColor = new Color(0.88f, 0.54f, 0.22f);
        public Color accentColor = new Color(0.98f, 0.94f, 0.86f);

        private Transform visualRoot;
        private Vector3 baseVisualPos;
        private Vector3 baseVisualScale = Vector3.one;
        private Quaternion baseRootRot;
        private Transform playerTr;
        private float happyHopTimer;
        private float meowCooldown;
        private float phase;
        private float patrolTimer;

        private void Awake()
        {
            phase = Random.Range(0f, 6.28f);
            baseRootRot = transform.rotation;

            // Find the imported 3D cat model child (placed by ExamPanicGameplaySetup)
            visualRoot = transform.Find("CatModelRoot");
            if (visualRoot == null && transform.childCount > 0)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform c = transform.GetChild(i);
                    if (c.name != "ObjectiveBeacon") { visualRoot = c; break; }
                }
            }

            if (visualRoot != null)
            {
                baseVisualPos = visualRoot.localPosition;
                baseVisualScale = visualRoot.localScale;

                // Auto-play any embedded legacy Animation clips on the imported GLB
                Animation legacyAnim = visualRoot.GetComponentInChildren<Animation>();
                if (legacyAnim != null && legacyAnim.clip != null)
                {
                    legacyAnim.wrapMode = WrapMode.Loop;
                    legacyAnim.Play();
                }
            }

            // Ensure comfortable interaction collider
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc == null) bc = gameObject.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, 0.28f, 0f);
            bc.size = new Vector3(0.95f, 0.68f, 0.95f);
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTr = p.transform;
        }

        public void TriggerHappyReaction()
        {
            happyHopTimer = 2.0f;
            AudioManager.Instance?.PlayCatMeow();
            SchoolAtmosphereAndVFX.Instance?.BurstHearts(transform.position + Vector3.up * 0.55f);
        }

        private void Update()
        {
            float t = Time.time + phase;
            float dt = Time.deltaTime;

            if (visualRoot != null)
            {
                // Natural rhythmic cat breathing (gentle ribcage rise + subtle width expansion)
                float breath = Mathf.Sin(t * 2.6f);
                float scaleY = 1f + breath * 0.028f;
                float scaleXZ = 1f - breath * 0.012f;

                // Subtle playful sway / purr shiver
                float purrTilt = Mathf.Sin(t * 1.4f) * 1.8f;
                float hopY = 0f;
                float spinY = 0f;

                if (happyHopTimer > 0f)
                {
                    happyHopTimer -= dt;
                    float p = Mathf.Clamp01(happyHopTimer / 2.0f);
                    hopY = Mathf.Abs(Mathf.Sin(happyHopTimer * 9.5f)) * 0.16f * p;
                    spinY = Mathf.Sin(happyHopTimer * 7.5f) * 18f * p;
                    scaleY += Mathf.Abs(Mathf.Sin(happyHopTimer * 9.5f)) * 0.06f * p;
                }

                visualRoot.localPosition = baseVisualPos + new Vector3(0f, hopY, 0f);
                visualRoot.localScale = new Vector3(
                    baseVisualScale.x * scaleXZ,
                    baseVisualScale.y * scaleY,
                    baseVisualScale.z * scaleXZ
                );
                visualRoot.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.8f) * 1.2f, spinY, purrTilt);
            }

            // Smoothly turn curiously toward the player when they walk nearby + soft meow
            if (playerTr != null)
            {
                Vector3 toP = playerTr.position - transform.position;
                toP.y = 0f;
                float dist = toP.magnitude;
                if (dist < 4.2f && dist > 0.25f)
                {
                    Quaternion lookAtPlayer = Quaternion.LookRotation(toP.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, lookAtPlayer, dt * 2.6f);

                    if (dist < 2.6f && meowCooldown <= 0f)
                    {
                        meowCooldown = 15f;
                        AudioManager.Instance?.PlayCatMeow();
                    }
                }
                else
                {
                    // Gentle idle curiosity glance back to resting angle
                    patrolTimer += dt;
                    Quaternion idleRot = baseRootRot * Quaternion.Euler(0f, Mathf.Sin(patrolTimer * 0.45f) * 14f, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, idleRot, dt * 1.2f);
                }
            }

            if (meowCooldown > 0f) meowCooldown -= dt;
        }
    }
}
