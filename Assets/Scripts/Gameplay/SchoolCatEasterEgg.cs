using UnityEngine;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Cute animated procedural 3D School Cat Easter Egg (Mochi, Shadow, Biscuit)!
    /// Idle breathing, twitching ears, wagging tail, blinking eyes, head tracking toward player,
    /// happy hop + heart particles + soft meow when fed treats via InteractiveCheatMiniUI.
    /// </summary>
    public class SchoolCatEasterEgg : MonoBehaviour
    {
        public string catName = "Mochi";
        public Color coatColor = new Color(0.88f, 0.54f, 0.22f);
        public Color accentColor = new Color(0.98f, 0.94f, 0.86f);

        private Transform headTr;
        private Transform tailTr;
        private Transform earL, earR;
        private Transform bodyRoot;
        private Transform playerTr;
        private float happyHopTimer;
        private float meowCooldown;
        private float phase;

        private void Awake()
        {
            phase = Random.Range(0f, 6.28f);
            BuildProceduralCatMesh();
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTr = p.transform;
        }

        public void TriggerHappyReaction()
        {
            happyHopTimer = 1.6f;
            AudioManager.Instance?.PlayCatMeow();
            SchoolAtmosphereAndVFX.Instance?.BurstHearts(transform.position + Vector3.up * 0.55f);
        }

        private void Update()
        {
            float t = Time.time + phase;

            // Gentle breathing & happy celebration hop!
            if (bodyRoot != null)
            {
                float hop = 0f;
                if (happyHopTimer > 0f)
                {
                    happyHopTimer -= Time.deltaTime;
                    hop = Mathf.Abs(Mathf.Sin(happyHopTimer * 10f)) * 0.14f;
                }
                float breath = 1f + Mathf.Sin(t * 3.1f) * 0.025f;
                bodyRoot.localPosition = new Vector3(0f, hop, 0f);
                bodyRoot.localScale = new Vector3(1f, breath, 1f);
            }

            // Expressive tail swish
            if (tailTr != null)
            {
                float speed = happyHopTimer > 0f ? 11f : 2.6f;
                tailTr.localRotation = Quaternion.Euler(-28f, Mathf.Sin(t * speed) * 28f, 0f);
            }

            // Occasional ear twitch
            float twitch = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.2f)), 14f) * 18f;
            if (earL != null) earL.localRotation = Quaternion.Euler(0f, 0f, 16f + twitch);
            if (earR != null) earR.localRotation = Quaternion.Euler(0f, 0f, -16f - twitch * 0.5f);

            // Track player gently when nearby + occasional soft meow
            if (headTr != null && playerTr != null)
            {
                Vector3 toP = playerTr.position - transform.position;
                float dist = toP.magnitude;
                if (dist < 4.5f)
                {
                    Vector3 localDir = transform.InverseTransformDirection(toP.normalized);
                    float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg, -48f, 48f);
                    headTr.localRotation = Quaternion.Slerp(headTr.localRotation, Quaternion.Euler(-8f, yaw, 0f), Time.deltaTime * 5f);

                    if (dist < 2.6f && meowCooldown <= 0f)
                    {
                        meowCooldown = 14f;
                        AudioManager.Instance?.PlayCatMeow();
                    }
                }
                else
                {
                    headTr.localRotation = Quaternion.Slerp(headTr.localRotation, Quaternion.Euler(4f, Mathf.Sin(t * 0.7f) * 14f, 0f), Time.deltaTime * 3f);
                }
            }

            if (meowCooldown > 0f) meowCooldown -= Time.deltaTime;
        }

        private void BuildProceduralCatMesh()
        {
            if (transform.Find("CatBodyRoot") != null) return;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mCoat = new Material(lit); mCoat.SetColor("_BaseColor", coatColor);
            Material mAcc  = new Material(lit); mAcc.SetColor("_BaseColor", accentColor);
            Material mEye  = new Material(lit); mEye.SetColor("_BaseColor", new Color(0.12f, 0.85f, 0.42f));
            mEye.EnableKeyword("_EMISSION"); mEye.SetColor("_EmissionColor", new Color(0.15f, 0.75f, 0.35f) * 0.5f);
            Material mNose = new Material(lit); mNose.SetColor("_BaseColor", new Color(0.95f, 0.56f, 0.62f));

            GameObject root = new GameObject("CatBodyRoot");
            root.transform.SetParent(transform, false);
            bodyRoot = root.transform;

            // Cozy loafed torso
            MakePart(root.transform, "Torso", PrimitiveType.Capsule, new Vector3(0f, 0.18f, 0f), new Vector3(0.24f, 0.22f, 0.32f), Quaternion.Euler(90f, 0f, 0f), mCoat);
            // Chest fluff patch
            MakePart(root.transform, "ChestFluff", PrimitiveType.Sphere, new Vector3(0f, 0.16f, 0.16f), new Vector3(0.16f, 0.15f, 0.14f), Quaternion.identity, mAcc);

            // 4 Paws
            MakePart(root.transform, "PawFL", PrimitiveType.Sphere, new Vector3(-0.08f, 0.05f,  0.14f), new Vector3(0.08f, 0.07f, 0.10f), Quaternion.identity, mAcc);
            MakePart(root.transform, "PawFR", PrimitiveType.Sphere, new Vector3( 0.08f, 0.05f,  0.14f), new Vector3(0.08f, 0.07f, 0.10f), Quaternion.identity, mAcc);
            MakePart(root.transform, "PawBL", PrimitiveType.Sphere, new Vector3(-0.09f, 0.06f, -0.14f), new Vector3(0.09f, 0.08f, 0.11f), Quaternion.identity, mCoat);
            MakePart(root.transform, "PawBR", PrimitiveType.Sphere, new Vector3( 0.09f, 0.06f, -0.14f), new Vector3(0.09f, 0.08f, 0.11f), Quaternion.identity, mCoat);

            // Articulated Head
            GameObject hPivot = new GameObject("HeadPivot");
            hPivot.transform.SetParent(root.transform, false);
            hPivot.transform.localPosition = new Vector3(0f, 0.30f, 0.17f);
            headTr = hPivot.transform;

            MakePart(hPivot.transform, "Head", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.20f, 0.21f), Quaternion.identity, mCoat);
            MakePart(hPivot.transform, "Muzzle", PrimitiveType.Sphere, new Vector3(0f, -0.025f, 0.09f), new Vector3(0.10f, 0.07f, 0.07f), Quaternion.identity, mAcc);
            MakePart(hPivot.transform, "Nose", PrimitiveType.Sphere, new Vector3(0f, -0.005f, 0.12f), new Vector3(0.032f, 0.024f, 0.024f), Quaternion.identity, mNose);
            MakePart(hPivot.transform, "EyeL", PrimitiveType.Sphere, new Vector3(-0.055f, 0.03f, 0.095f), new Vector3(0.035f, 0.042f, 0.022f), Quaternion.identity, mEye);
            MakePart(hPivot.transform, "EyeR", PrimitiveType.Sphere, new Vector3( 0.055f, 0.03f, 0.095f), new Vector3(0.035f, 0.042f, 0.022f), Quaternion.identity, mEye);

            // Ears
            earL = MakePart(hPivot.transform, "EarL", PrimitiveType.Cube, new Vector3(-0.075f, 0.10f, 0.0f), new Vector3(0.055f, 0.08f, 0.045f), Quaternion.Euler(0f, 0f, 16f), mCoat).transform;
            earR = MakePart(hPivot.transform, "EarR", PrimitiveType.Cube, new Vector3( 0.075f, 0.10f, 0.0f), new Vector3(0.055f, 0.08f, 0.045f), Quaternion.Euler(0f, 0f, -16f), mCoat).transform;

            // Articulated Tail
            GameObject tPivot = new GameObject("TailPivot");
            tPivot.transform.SetParent(root.transform, false);
            tPivot.transform.localPosition = new Vector3(0f, 0.22f, -0.20f);
            tailTr = tPivot.transform;
            MakePart(tPivot.transform, "Tail", PrimitiveType.Capsule, new Vector3(0f, 0.14f, -0.06f), new Vector3(0.05f, 0.16f, 0.05f), Quaternion.Euler(-28f, 0f, 0f), mCoat);

            // Interaction trigger collider
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc == null) bc = gameObject.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, 0.26f, 0f);
            bc.size = new Vector3(0.85f, 0.65f, 0.95f);
        }

        private static GameObject MakePart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject p = GameObject.CreatePrimitive(type);
            p.name = name;
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            p.transform.localRotation = rot;
            Destroy(p.GetComponent<Collider>());
            p.GetComponent<Renderer>().sharedMaterial = mat;
            return p;
        }
    }
}
