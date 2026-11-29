using UnityEngine;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// URP & WebGL-safe procedural particle effects manager:
    /// - Ambient sunlit dust motes floating in the school corridor & Exam Hall
    /// - Tactile gameplay bursts: Sparkles, Cat Hearts, Teacher Anger Steam, Sneeze Cloud, Paper Confetti, Ink Drops
    /// </summary>
    public class SchoolAtmosphereAndVFX : MonoBehaviour
    {
        public static SchoolAtmosphereAndVFX Instance { get; private set; }

        private Material softDotMat;
        private ParticleSystem burstPS;
        private ParticleSystem ambientDustPS;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildSharedParticleMaterial();
            BuildBurstEmitter();
            BuildAmbientDustMotes();
        }

        private void Start()
        {
            BuildCampusAtmosphericParticles();
        }

        private void BuildSharedParticleMaterial()
        {
            // Soft radial circle texture (32x32) so every particle looks clean & crisp in URP + WebGL!
            Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x - 15.5f) / 15.5f;
                    float dy = (y - 15.5f) / 15.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                     ?? Shader.Find("Universal Render Pipeline/Unlit")
                     ?? Shader.Find("Particles/Standard Unlit")
                     ?? Shader.Find("Sprites/Default")
                     ?? Shader.Find("UI/Default");
            if (sh == null)
            {
                softDotMat = new Material(Shader.Find("Hidden/InternalErrorShader"));
            }
            else
            {
                softDotMat = new Material(sh);
            }
            if (softDotMat.HasProperty("_BaseMap")) softDotMat.SetTexture("_BaseMap", tex);
            if (softDotMat.HasProperty("_MainTex")) softDotMat.SetTexture("_MainTex", tex);
            if (softDotMat.HasProperty("_Surface")) softDotMat.SetFloat("_Surface", 1f); // Transparent
            if (softDotMat.HasProperty("_SrcBlend")) softDotMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (softDotMat.HasProperty("_DstBlend")) softDotMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (softDotMat.HasProperty("_ZWrite")) softDotMat.SetInt("_ZWrite", 0);
            softDotMat.renderQueue = 3000;
        }

        private void BuildBurstEmitter()
        {
            GameObject go = new GameObject("VFX_BurstEmitter");
            go.transform.SetParent(transform, false);
            burstPS = go.AddComponent<ParticleSystem>();

            var main = burstPS.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.9f;
            main.startSpeed = 2.0f;
            main.startSize = 0.14f;
            main.gravityModifier = 0.15f;
            main.maxParticles = 300;

            var em = burstPS.emission;
            em.enabled = false;

            var colOverLife = burstPS.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = softDotMat;
            rend.renderMode = ParticleSystemRenderMode.Billboard;
        }

        private void BuildAmbientDustMotes()
        {
            GameObject go = new GameObject("VFX_SunlitDustMotes");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 2.0f, 20f);
            ambientDustPS = go.AddComponent<ParticleSystem>();

            var main = ambientDustPS.main;
            main.playOnAwake = true;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 8.5f;
            main.startSpeed = 0.06f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.032f, 0.072f);
            main.startColor = new Color(1.0f, 0.96f, 0.80f, 0.44f);
            main.maxParticles = 260;

            var shape = ambientDustPS.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(19f, 2.9f, 52f);

            var em = ambientDustPS.emission;
            em.rateOverTime = 28f;

            var colOverLife = ambientDustPS.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.96f, 0.82f), 0f), new GradientColorKey(new Color(1f, 0.98f, 0.90f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.22f), new GradientAlphaKey(0.45f, 0.78f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = g;

            var vel = ambientDustPS.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.025f, 0.025f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.055f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.025f, 0.025f);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = softDotMat;
        }

        /// <summary>
        /// v9 Lush Campus Atmosphere Particles (lightweight, WebGL-safe, zero GC):
        /// - Gentle espresso/tea steam rising from Lounge Kettle, Teachers' Kettle & Principal's Tea Set
        /// - Soft sunlit golden shimmer motes in Lobby Trophy Case, Library Sunbeams & Exam Hall
        /// - Subtle optical blue micro-glow motes rising from Science Lab UV Bench
        /// - Soft chalk dust motes near Class 102 & Exam Hall blackboards
        /// </summary>
        private void BuildCampusAtmosphericParticles()
        {
            // 1. Cozy rising steam wisps above hot kettles & tea sets
            SpawnAmbientEmitterAtTarget("Lounge_Kettle",    "VFX_LoungeKettleSteam",  new Vector3(0f, 0.26f, 0f), new Vector3(0.14f, 0.08f, 0.14f), new Color(1.0f, 0.98f, 0.95f, 0.28f), 6f,  0.22f, 0.06f, 0.14f, 2.2f);
            SpawnAmbientEmitterAtTarget("Teachers_Kettle",  "VFX_FacultyCoffeeSteam", new Vector3(0f, 0.26f, 0f), new Vector3(0.14f, 0.08f, 0.14f), new Color(1.0f, 0.97f, 0.92f, 0.28f), 6f,  0.24f, 0.06f, 0.14f, 2.2f);
            SpawnAmbientEmitterAtTarget("Principal_MidTea", "VFX_PrincipalTeaSteam",  new Vector3(0f, 0.22f, 0f), new Vector3(0.18f, 0.06f, 0.18f), new Color(1.0f, 0.98f, 0.94f, 0.24f), 5f,  0.18f, 0.05f, 0.12f, 2.0f);

            // 2. Subtle enchanted golden shimmer motes near Trophy Case & Library
            SpawnAmbientEmitterAtTarget("Trophy_Goblets",   "VFX_TrophyShimmer",      new Vector3(0f, 0.30f, 0f), new Vector3(1.1f, 0.9f, 0.6f),   new Color(1.0f, 0.88f, 0.48f, 0.45f), 5f,  0.07f, 0.03f, 0.06f, 3.4f);
            SpawnAmbientEmitterAtTarget("Lib_Encyclo",      "VFX_LibrarySunMotes",    new Vector3(0f, 0.85f, 0f), new Vector3(3.2f, 1.8f, 3.2f),   new Color(1.0f, 0.94f, 0.72f, 0.36f), 8f,  0.05f, 0.03f, 0.065f, 4.5f);

            // 3. Soft Science Lab luminous sky-blue optical motes
            SpawnAmbientEmitterAtTarget("Sci_Bench_3",      "VFX_ScienceLabMotes",    new Vector3(0f, 0.95f, 0f), new Vector3(1.8f, 1.1f, 1.4f),   new Color(0.45f, 0.82f, 1.0f, 0.42f), 7f,  0.10f, 0.025f, 0.055f, 3.2f);

            // 4. Gentle morning sunbeam motes inside Principal's Office, Class 102 & Exam Hall!
            SpawnAmbientEmitterAtPos(new Vector3(6.8f, 1.9f, 25.8f),  "VFX_PrincipalSunMotes", new Vector3(4.5f, 1.8f, 4.5f), new Color(1.0f, 0.95f, 0.78f, 0.38f), 9f,  0.04f, 0.03f, 0.065f, 5.0f);
            SpawnAmbientEmitterAtPos(new Vector3(6.2f, 1.9f, 12.2f),  "VFX_Class102ChalkMotes",new Vector3(4.8f, 1.8f, 4.6f), new Color(0.98f, 0.97f, 0.92f, 0.34f), 8f,  0.04f, 0.025f, 0.055f, 4.8f);
            SpawnAmbientEmitterAtPos(new Vector3(0.0f, 2.2f, 41.2f),  "VFX_ExamHallSunMotes",  new Vector3(9.5f, 2.0f, 7.5f), new Color(1.0f, 0.96f, 0.84f, 0.36f), 14f, 0.04f, 0.03f, 0.065f, 5.5f);
        }

        private void SpawnAmbientEmitterAtTarget(string objName, string vfxName, Vector3 offset, Vector3 boxScale, Color col,
            float rate, float riseSpeed, float minSize, float maxSize, float lifetime)
        {
            GameObject target = GameObject.Find(objName);
            if (target == null) return;
            SpawnAmbientEmitterAtPos(target.transform.position + offset, vfxName, boxScale, col, rate, riseSpeed, minSize, maxSize, lifetime);
        }

        private void SpawnAmbientEmitterAtPos(Vector3 worldPos, string vfxName, Vector3 boxScale, Color col,
            float rate, float riseSpeed, float minSize, float maxSize, float lifetime)
        {
            GameObject go = new GameObject(vfxName);
            go.transform.SetParent(transform, false);
            go.transform.position = worldPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.75f, lifetime * 1.15f);
            main.startSpeed = 0.01f;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = col;
            main.maxParticles = Mathf.Clamp(Mathf.CeilToInt(rate * lifetime * 1.4f), 12, 80);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxScale;

            var em = ps.emission;
            em.rateOverTime = rate;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
            vel.y = new ParticleSystem.MinMaxCurve(riseSpeed * 0.5f, riseSpeed * 1.2f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);

            var colOver = ps.colorOverLifetime;
            colOver.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(col, 0f), new GradientColorKey(col, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(col.a, 0.25f), new GradientAlphaKey(col.a * 0.7f, 0.75f), new GradientAlphaKey(0f, 1f) }
            );
            colOver.color = g;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = softDotMat;
        }

        public void EmitCustomBurst(Vector3 worldPos, Color col, int count, float speed, float size, float life, float upwardBias = 0.6f)
        {
            if (burstPS == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.7f + upwardBias;
                var p = new ParticleSystem.EmitParams
                {
                    position = worldPos + Random.insideUnitSphere * 0.14f,
                    velocity = dir.normalized * Random.Range(speed * 0.55f, speed * 1.15f),
                    startSize = Random.Range(size * 0.7f, size * 1.3f),
                    startLifetime = Random.Range(life * 0.75f, life * 1.25f),
                    startColor = col
                };
                burstPS.Emit(p, 1);
            }
        }

        public void BurstSparkles(Vector3 pos)       => EmitCustomBurst(pos, new Color(1.0f, 0.84f, 0.28f, 0.95f), 22, 1.8f, 0.14f, 0.85f, 0.8f);
        public void BurstHearts(Vector3 pos)         => EmitCustomBurst(pos, new Color(1.0f, 0.42f, 0.58f, 0.98f), 18, 1.35f, 0.16f, 1.15f, 1.2f);
        public void BurstAngerSteam(Vector3 pos)     => EmitCustomBurst(pos, new Color(0.98f, 0.28f, 0.20f, 0.92f), 24, 2.1f, 0.22f, 0.75f, 1.0f);
        public void BurstSneezeCloud(Vector3 pos)    => EmitCustomBurst(pos, new Color(0.84f, 0.96f, 1.0f, 0.85f), 32, 2.8f, 0.26f, 0.95f, 0.4f);
        public void BurstPaperConfetti(Vector3 pos)  => EmitCustomBurst(pos, new Color(0.98f, 0.95f, 0.82f, 0.95f), 26, 2.4f, 0.18f, 1.15f, 0.9f);
        public void BurstInkSplash(Vector3 pos)      => EmitCustomBurst(pos, new Color(0.18f, 0.42f, 0.88f, 0.95f), 14, 1.1f, 0.09f, 0.55f, 0.6f);
    }
}
