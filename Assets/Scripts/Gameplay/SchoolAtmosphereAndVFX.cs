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
            go.transform.position = new Vector3(0f, 1.9f, 22f);
            ambientDustPS = go.AddComponent<ParticleSystem>();

            var main = ambientDustPS.main;
            main.playOnAwake = true;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 7.5f;
            main.startSpeed = 0.08f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.startColor = new Color(1.0f, 0.96f, 0.82f, 0.32f);
            main.maxParticles = 140;

            var shape = ambientDustPS.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(14f, 2.8f, 44f);

            var em = ambientDustPS.emission;
            em.rateOverTime = 16f;

            var vel = ambientDustPS.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.04f, 0.06f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);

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
