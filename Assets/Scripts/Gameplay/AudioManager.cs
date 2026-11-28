using UnityEngine;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Modular Audio Manager with drag-and-drop AudioClip Inspector slots
    /// plus lightweight WebGL-safe procedural fallback SFX (including corridor heels,
    /// pencil-case crash, door click, paper rustle, bell, and heartbeat).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Assign Your Real Audio Clips Later (Optional — Procedural Fallbacks Active When Empty)")]
        public AudioClip schoolBellSFX;
        public AudioClip dialogueBlipSFX;
        public AudioClip pickupSuccessSFX;
        public AudioClip pageRipSFX;
        public AudioClip paperRustleSFX;
        public AudioClip teacherAlertSFX;
        public AudioClip deskSlamSFX;
        public AudioClip prankAlarmSFX;
        public AudioClip heartbeatSFX;
        public AudioClip examWinSFX;
        public AudioClip caughtBuzzerSFX;
        public AudioClip shoeFootstepSFX;
        public AudioClip pencilCaseCrashSFX;
        public AudioClip doorClickSFX;

        [Header("Optional Background Music")]
        public AudioClip prepMusicBGM;
        public AudioClip examTenseBGM;

        [Range(0f, 1f)] public float sfxVolume = 0.72f;
        [Range(0f, 1f)] public float bgmVolume = 0.35f;

        private AudioSource sfxSource;
        private AudioSource bgmSource;

        private AudioClip fbBell, fbBlip, fbSuccess, fbRip, fbRustle, fbAlert, fbSlam, fbPrank, fbHeart, fbWin, fbCaught;
        private AudioClip fbShoe, fbCrash, fbDoorClick;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;

            BuildProceduralFallbacks();
        }

        public void PlayBGM(bool isExamPhase)
        {
            AudioClip clip = isExamPhase ? examTenseBGM : prepMusicBGM;
            if (clip == null) { bgmSource.Stop(); return; }
            if (bgmSource.clip == clip && bgmSource.isPlaying) return;
            bgmSource.clip = clip;
            bgmSource.volume = bgmVolume;
            bgmSource.Play();
        }

        public void StopBGM() => bgmSource.Stop();

        public void PlayBell()            => PlaySFX(schoolBellSFX,      fbBell,      0.85f);
        public void PlayDialogueBlip()    => PlaySFX(dialogueBlipSFX,    fbBlip,      0.22f);
        public void PlayPickupSuccess()   => PlaySFX(pickupSuccessSFX,   fbSuccess,   0.70f);
        public void PlayPageRip()         => PlaySFX(pageRipSFX,         fbRip,       0.75f);
        public void PlayPaperRustle()     => PlaySFX(paperRustleSFX,     fbRustle,    0.35f);
        public void PlayTeacherAlert()    => PlaySFX(teacherAlertSFX,    fbAlert,     0.75f);
        public void PlayDeskSlam()        => PlaySFX(deskSlamSFX,        fbSlam,      0.92f);
        public void PlayPrankAlarm()      => PlaySFX(prankAlarmSFX,      fbPrank,     0.80f);
        public void PlayHeartbeat()       => PlaySFX(heartbeatSFX,       fbHeart,     0.55f);
        public void PlayWin()             => PlaySFX(examWinSFX,         fbWin,       0.85f);
        public void PlayCaught()          => PlaySFX(caughtBuzzerSFX,    fbCaught,    0.90f);
        public void PlayShoeStep(float vol = 0.72f) => PlaySFX(shoeFootstepSFX, fbShoe, vol);
        public void PlayPencilCaseCrash() => PlaySFX(pencilCaseCrashSFX, fbCrash,     0.95f);
        public void PlayDoorClick()       => PlaySFX(doorClickSFX,       fbDoorClick, 0.78f);

        private void PlaySFX(AudioClip custom, AudioClip fallback, float scale)
        {
            AudioClip clip = custom != null ? custom : fallback;
            if (clip != null && sfxSource != null)
                sfxSource.PlayOneShot(clip, sfxVolume * scale);
        }

        private void BuildProceduralFallbacks()
        {
            fbBlip    = CreateTone("FB_Blip",    0.045f, (t, d) => Mathf.Sin(t * 2f * Mathf.PI * 660f) * (1f - t / d) * 0.35f);
            fbSuccess = CreateTone("FB_Success", 0.38f,  (t, d) =>
            {
                float f = t < 0.14f ? 523.25f : (t < 0.26f ? 659.25f : 783.99f);
                return Mathf.Sin(t * 2f * Mathf.PI * f) * Mathf.Clamp01(1f - (t / d) * 0.8f) * 0.45f;
            });
            fbBell    = CreateTone("FB_Bell",    1.35f,  (t, d) =>
            {
                float ring = Mathf.Sin(t * 2f * Mathf.PI * 1050f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 1580f) * 0.35f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 18f);
                return ring * pulse * Mathf.Clamp01(1f - t / d) * 0.55f;
            });
            fbRip     = CreateTone("FB_Rip",     0.28f,  (t, d) =>
            {
                float n = Mathf.PerlinNoise(t * 1800f, 0.3f) * 2f - 1f;
                return n * Mathf.Sin((t / d) * Mathf.PI) * 0.65f;
            });
            fbRustle  = CreateTone("FB_Rustle",  0.14f,  (t, d) =>
            {
                float n = Mathf.PerlinNoise(t * 1200f, 1.7f) * 2f - 1f;
                return n * (1f - t / d) * 0.30f;
            });
            fbAlert   = CreateTone("FB_Alert",   0.32f,  (t, d) =>
            {
                float f = Mathf.Lerp(540f, 960f, t / d);
                return Mathf.Sign(Mathf.Sin(t * 2f * Mathf.PI * f)) * (1f - t / d) * 0.25f;
            });
            fbSlam    = CreateTone("FB_Slam",    0.30f,  (t, d) =>
            {
                float thump = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(145f, 42f, t / d));
                float crack = (Mathf.PerlinNoise(t * 2400f, 0.8f) * 2f - 1f) * Mathf.Exp(-t * 22f);
                return thump * Mathf.Exp(-t * 10f) * 0.85f + crack * 0.45f;
            });
            fbPrank   = CreateTone("FB_Prank",   0.85f,  (t, d) =>
            {
                float chirp = Mathf.Floor(t * 10f) % 2f == 0f ? 880f : 1180f;
                return Mathf.Sin(t * 2f * Mathf.PI * chirp) * 0.40f * Mathf.Clamp01(1f - t / d);
            });
            fbHeart   = CreateTone("FB_Heart",   0.26f,  (t, d) =>
            {
                float beat1 = Mathf.Exp(-Mathf.Pow((t - 0.05f) * 32f, 2f));
                float beat2 = Mathf.Exp(-Mathf.Pow((t - 0.16f) * 36f, 2f)) * 0.72f;
                return Mathf.Sin(t * 2f * Mathf.PI * 62f) * (beat1 + beat2) * 0.75f;
            });
            fbWin     = CreateTone("FB_Win",     0.72f,  (t, d) =>
            {
                float f = t < 0.16f ? 523.25f : (t < 0.32f ? 659.25f : (t < 0.48f ? 783.99f : 1046.5f));
                return Mathf.Sin(t * 2f * Mathf.PI * f) * Mathf.Clamp01(1.1f - t / d) * 0.45f;
            });
            fbCaught  = CreateTone("FB_Caught",  0.75f,  (t, d) =>
            {
                float f = Mathf.Lerp(260f, 110f, t / d);
                return Mathf.Clamp(Mathf.Sin(t * 2f * Mathf.PI * f) * 2.2f, -1f, 1f) * (1f - t / d) * 0.40f;
            });
            fbShoe    = CreateTone("FB_Shoe",    0.09f,  (t, d) =>
            {
                float click = Mathf.Sin(t * 2f * Mathf.PI * 720f) * Mathf.Exp(-t * 52f) * 0.65f;
                float heel  = (Mathf.PerlinNoise(t * 3200f, 2.1f) * 2f - 1f) * Mathf.Exp(-t * 38f) * 0.55f;
                return click + heel;
            });
            fbCrash   = CreateTone("FB_Crash",   0.46f,  (t, d) =>
            {
                float clatter = (Mathf.PerlinNoise(t * 4100f, 0.4f) * 2f - 1f) * Mathf.Exp(-t * 7f) * 0.75f;
                float ping = Mathf.Sin(t * 2f * Mathf.PI * (920f + Mathf.Sin(t * 80f) * 240f)) * Mathf.Exp(-t * 11f) * 0.45f;
                return clatter + ping;
            });
            fbDoorClick = CreateTone("FB_DoorClick", 0.12f, (t, d) =>
            {
                float latch = Mathf.Sin(t * 2f * Mathf.PI * 380f) * Mathf.Exp(-t * 34f) * 0.70f;
                float clack = Mathf.Sin((t - 0.04f) * 2f * Mathf.PI * 640f) * (t > 0.04f ? Mathf.Exp(-(t - 0.04f) * 44f) : 0f) * 0.65f;
                return latch + clack;
            });
        }

        private static AudioClip CreateTone(string name, float duration, System.Func<float, float, float> sampleFn)
        {
            const int sr = 22050;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
                data[i] = Mathf.Clamp(sampleFn(i / (float)sr, duration), -1f, 1f);

            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
