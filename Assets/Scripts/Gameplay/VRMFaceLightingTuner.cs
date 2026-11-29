using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// v8 Visual Depth, Lighting & VRM Face Clarity Engine:
    /// - Prevents pale VRM MToon10 anime faces (especially Principal Margaret Hale!) from blowing out flat white
    ///   by tuning MToon10 GI equalization, shade color depth, and emission clamping at runtime.
    /// - Spawns soft radial contact shadow discs beneath every NPC and School Pet so characters feel physically
    ///   grounded with real 3D depth on both PC and WebGL.
    /// - Ensures ACES Tonemapping, controlled Bloom, subtle Vignette, and balanced exposure are always active!
    /// </summary>
    public class VRMFaceLightingTuner : MonoBehaviour
    {
        public static VRMFaceLightingTuner Instance { get; private set; }

        private Material sharedShadowMat;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            EnsureBalancedPostProcessingVolume();
            TuneAllNpcVrmMaterialsAndContactShadows();
            AttachPetContactShadows();
        }

        private void EnsureBalancedPostProcessingVolume()
        {
            // Ensure Main Camera has Post Processing enabled
            if (Camera.main != null)
            {
                var camData = Camera.main.GetUniversalAdditionalCameraData();
                if (camData != null) camData.renderPostProcessing = true;
            }

            // Use existing scene Global Volume if present, otherwise create a clean runtime Westwood Post Volume
            Volume existing = FindFirstObjectByType<Volume>();
            if (existing != null && existing.isGlobal && existing.sharedProfile != null)
                return;

            GameObject volGO = new GameObject("Westwood_GlobalPostVolume");
            volGO.transform.SetParent(transform, false);
            Volume vol = volGO.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;

            VolumeProfile prof = ScriptableObject.CreateInstance<VolumeProfile>();

            // 1. Filmic ACES Tonemapping — stops bright highlights & white faces from clipping flat!
            Tonemapping tone = prof.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            // 2. Warm bright morning exposure & crisp depth (not gloomy, never blown out white!)
            ColorAdjustments ca = prof.Add<ColorAdjustments>(true);
            ca.postExposure.overrideState = true;
            ca.postExposure.value = 0.12f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 8f;
            ca.saturation.overrideState = true;
            ca.saturation.value = 7f;

            // 3. Soft warm morning sunbeam glow (never washing out skin!)
            Bloom bloom = prof.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.35f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.10f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.48f;

            // 4. Very light framing vignette
            Vignette vig = prof.Add<Vignette>(true);
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.10f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.42f;

            vol.profile = prof;
        }

        private void TuneAllNpcVrmMaterialsAndContactShadows()
        {
            GameObject npcRoot = GameObject.Find("School_Human_NPCs");
            if (npcRoot == null) return;

            int tunedMats = 0;
            for (int i = 0; i < npcRoot.transform.childCount; i++)
            {
                Transform npc = npcRoot.transform.GetChild(i);
                if (npc == null) continue;

                // Tune every VRM MToon10 material on this NPC so facial features, eyelids, nose, and hair read crisply!
                Renderer[] rends = npc.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in rends)
                {
                    if (r == null) continue;
                    Material[] mats = r.materials; // Runtime instance materials (never corrupts .vrm asset!)
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        if (mat == null || mat.shader == null) continue;
                        string shName = mat.shader.name;
                        if (shName.IndexOf("MToon", System.StringComparison.OrdinalIgnoreCase) < 0 &&
                            shName.IndexOf("VRM", System.StringComparison.OrdinalIgnoreCase) < 0)
                            continue;

                        // Lower GI Equalization so directional & ceiling lights actually sculpt shadows on the face!
                        if (mat.HasProperty("_GiEqualization"))
                            mat.SetFloat("_GiEqualization", 0.20f);
                        if (mat.HasProperty("_GiEqualizationFactor"))
                            mat.SetFloat("_GiEqualizationFactor", 0.20f);

                        // Gentle shading contrast so anime faces never wash into flat featureless white
                        if (mat.HasProperty("_ShadingToonyFactor"))
                            mat.SetFloat("_ShadingToonyFactor", 0.72f);
                        if (mat.HasProperty("_ShadingShiftFactor"))
                            mat.SetFloat("_ShadingShiftFactor", -0.06f);
                        if (mat.HasProperty("_ShadeToony"))
                            mat.SetFloat("_ShadeToony", 0.72f);
                        if (mat.HasProperty("_ShadeShift"))
                            mat.SetFloat("_ShadeShift", -0.06f);

                        // Slightly rein in overly bright white lit color (especially Victoria_Rubin / Principal Hale!)
                        if (mat.HasProperty("_Color"))
                        {
                            Color c = mat.GetColor("_Color");
                            float lum = (c.r + c.g + c.b) / 3f;
                            if (lum > 0.85f)
                            {
                                c.r *= 0.88f; c.g *= 0.87f; c.b *= 0.87f;
                                mat.SetColor("_Color", c);
                            }
                        }

                        // Ensure ShadeColor actually creates warm-cool shadow contrast instead of matching LitColor
                        if (mat.HasProperty("_ShadeColor"))
                        {
                            Color sc = mat.GetColor("_ShadeColor");
                            float sLum = (sc.r + sc.g + sc.b) / 3f;
                            if (sLum > 0.72f)
                            {
                                sc.r *= 0.72f; sc.g *= 0.68f; sc.b *= 0.74f;
                                mat.SetColor("_ShadeColor", sc);
                            }
                        }

                        // Clamp self-glowing emission on faces/hair
                        if (mat.HasProperty("_EmissionColor"))
                        {
                            Color em = mat.GetColor("_EmissionColor");
                            if (em.maxColorComponent > 0.15f)
                                mat.SetColor("_EmissionColor", em * 0.25f);
                        }

                        tunedMats++;
                    }
                }

                // Add soft grounded contact shadow disc beneath every NPC
                AttachContactShadow(npc, 0.74f, 0.016f);
            }

            Debug.Log($"[VRMFaceLightingTuner] Tuned {tunedMats} VRM MToon materials for crisp face shading & grounded contact shadows.");
        }

        private void AttachPetContactShadows()
        {
            SchoolCatEasterEgg[] pets = FindObjectsByType<SchoolCatEasterEgg>(FindObjectsSortMode.None);
            foreach (var pet in pets)
            {
                if (pet == null) continue;
                float size = pet.isDog ? 0.72f : 0.48f;
                AttachContactShadow(pet.transform, size, 0.008f);
            }
        }

        private void AttachContactShadow(Transform target, float diameter, float yOffset)
        {
            if (target.Find("SoftContactShadow") != null) return;
            EnsureSharedShadowMaterial();
            if (sharedShadowMat == null) return;

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Quad);
            disc.name = "SoftContactShadow";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(target, false);
            disc.transform.localPosition = new Vector3(0f, yOffset, 0f);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = new Vector3(diameter, diameter, 1f);

            Renderer r = disc.GetComponent<Renderer>();
            r.sharedMaterial = sharedShadowMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void EnsureSharedShadowMaterial()
        {
            if (sharedShadowMat != null) return;

            const int sz = 64;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x - (sz - 1) * 0.5f) / (sz * 0.5f);
                    float ny = (y - (sz - 1) * 0.5f) / (sz * 0.5f);
                    float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny));
                    float a = Mathf.Pow(1f - d, 2.2f) * 0.42f;
                    tex.SetPixel(x, y, new Color(0.05f, 0.08f, 0.14f, a));
                }
            }
            tex.Apply();

            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return;
            sharedShadowMat = new Material(sh);
            if (sharedShadowMat.HasProperty("_MainTex")) sharedShadowMat.SetTexture("_MainTex", tex);
            if (sharedShadowMat.HasProperty("_BaseMap")) sharedShadowMat.SetTexture("_BaseMap", tex);
            sharedShadowMat.color = Color.white;
        }
    }
}
