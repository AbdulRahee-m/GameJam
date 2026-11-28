using UnityEngine;

namespace ExamPanic.Gameplay
{
    public enum MusicMood
    {
        None,
        Corridor,
        RoomPrep,
        ExamWriting,
        ExamCheating
    }

    /// <summary>
    /// Full Dynamic Zone & State Audio Engine (WebGL-safe):
    /// - Smooth dual-deck music crossfader switching automatically between:
    ///   1) Corridor / Lobby upbeat school walk (bgmCorridor)
    ///   2) Inside-Room sneaky prep music (bgmRoomPrep) when entering any room
    ///   3) Exam focused writing groove (bgmExamWriting)
    ///   4) Exam active cheating / high suspicion / washroom pass stealth tension (bgmExamCheating)
    /// - Corridor student chatter ambience that fades out cleanly whenever you step inside a room!
    /// - Dedicated NPC voice channel with automatic music/ambience ducking so spoken ElevenLabs clips stay crystal clear!
    /// - Lightweight procedural fallback SFX for sound effects.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Dynamic Looping Music (Auto-Wired from Assets/Audio/Music/)")]
        public AudioClip bgmCorridor;
        public AudioClip bgmRoomPrep;
        public AudioClip bgmExamWriting;
        public AudioClip bgmExamCheating;

        [Header("Corridor Student Chatter Ambience (Auto-Wired from Assets/Audio/Ambience/)")]
        public AudioClip corridorStudentsAmbience;

        [Header("Spoken NPC Voice Clips (Auto-Wired from Assets/Audio/Voices/)")]
        public AudioClip voiceKaiBottleAsk;
        public AudioClip voiceKaiBottleThanks;
        public AudioClip voiceKaiExamFavor;
        public AudioClip voiceLibraryAsk;
        public AudioClip voiceLibraryThanks;
        public AudioClip voiceTeacherStart;
        public AudioClip voiceTeacherPass;
        public AudioClip voiceTeacherWarning;
        public AudioClip voiceTeacherOverdue;
        public AudioClip voiceTeacherCaught;

        [System.Serializable]
        public struct NamedVoiceClip
        {
            public string key;
            public AudioClip clip;
        }

        [Header("Full School Cast Voice Clips (Auto-Wired from Assets/Audio/Voices/)")]
        public System.Collections.Generic.List<NamedVoiceClip> castVoices = new System.Collections.Generic.List<NamedVoiceClip>();

        [Header("Optional Custom SFX Overrides (Procedural Fallbacks Active When Empty)")]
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

        [Header("Mix Volumes")]
        [Range(0f, 1f)] public float sfxVolume = 0.68f;
        [Range(0f, 1f)] public float musicVolume = 0.28f;
        [Range(0f, 1f)] public float corridorAmbienceVolume = 0.36f;
        [Range(0f, 1f)] public float voiceVolume = 0.96f;

        private AudioSource sfxSource;
        private AudioSource voiceSource;
        private AudioSource ambienceSource;
        private AudioSource bgmSourceA;
        private AudioSource bgmSourceB;
        private bool usingDeckA = true;
        private MusicMood currentMood = MusicMood.None;
        private float crossfadeT = 1f;
        private float cheatMusicHoldTimer;
        private float voiceDuckFactor = 1f;

        private Transform playerTransform;
        private AudioClip fbBell, fbBlip, fbSuccess, fbRip, fbRustle, fbAlert, fbSlam, fbPrank, fbHeart, fbWin, fbCaught;
        private AudioClip fbShoe, fbCrash, fbDoorClick, fbPhoneRing, fbSniff, fbSneeze, fbPencilTap, fbCatMeow, fbDogBark;
        private AudioClip fbUkulele, fbHandDryer, fbWaterSplash, fbClockChime, fbDartThud, fbFlameIgnite, fbDoorKnock;

        public MusicMood CurrentMood => currentMood;
        public bool IsPlayerInCorridorZone { get; private set; } = true;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            sfxSource      = CreateChannel(false);
            voiceSource    = CreateChannel(false);
            ambienceSource = CreateChannel(true);
            bgmSourceA     = CreateChannel(true);
            bgmSourceB     = CreateChannel(true);

            BuildProceduralFallbacks();
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTransform = p.transform;

            if (corridorStudentsAmbience != null)
            {
                ambienceSource.clip = corridorStudentsAmbience;
                ambienceSource.volume = 0f;
                ambienceSource.Play();
            }
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }

            float dt = Time.unscaledDeltaTime;

            // 1. Voice ducking: smoothly duck music & corridor chatter while an NPC speaks!
            float targetDuck = (voiceSource != null && voiceSource.isPlaying) ? 0.45f : 1.0f;
            voiceDuckFactor = Mathf.MoveTowards(voiceDuckFactor, targetDuck, dt * 3.5f);

            // 2. Determine live spatial zone (Corridor/Lobby vs Inside a Room!)
            bool inCorridor = IsPositionInCorridorOrLobby(playerTransform != null ? playerTransform.position : Vector3.zero);
            IsPlayerInCorridorZone = inCorridor;

            // 3. Determine desired dynamic MusicMood & Corridor Ambience level!
            GamePhase phase = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentPhase : GamePhase.StartMenu;
            MusicMood desiredMood = MusicMood.Corridor;
            float targetAmbience = 0f;

            if (phase == GamePhase.StartMenu || phase == GamePhase.IntroCutscene || phase == GamePhase.OpeningDialogue)
            {
                desiredMood = MusicMood.Corridor;
                targetAmbience = corridorAmbienceVolume * 0.65f;
            }
            else if (phase == GamePhase.PrepPhase || phase == GamePhase.BellRush)
            {
                if (inCorridor)
                {
                    desiredMood = MusicMood.Corridor;
                    targetAmbience = corridorAmbienceVolume;
                }
                else
                {
                    // Stepped INSIDE a room (Class 102, Library, Washroom, Teacher's Room, etc.) ->
                    // Corridor student chatter disappears & sneaky room prep music fades in!
                    desiredMood = MusicMood.RoomPrep;
                    targetAmbience = 0f;
                }
            }
            else if (phase == GamePhase.SeatingCutscene)
            {
                desiredMood = MusicMood.ExamWriting;
                targetAmbience = 0f;
            }
            else if (phase == GamePhase.ExamPhase)
            {
                targetAmbience = 0f;
                ExamPhaseController ex = ExamPhaseController.Instance;
                bool cheatingNow = ex != null && (ex.IsVisiblyCheating || ex.CurrentAction == ExamAction.WaterBottle ||
                                                  ex.SuspicionPercent >= 32f || ex.IsAway);
                if (cheatingNow) cheatMusicHoldTimer = 2.4f;
                else if (cheatMusicHoldTimer > 0f) cheatMusicHoldTimer -= dt;

                desiredMood = cheatMusicHoldTimer > 0f ? MusicMood.ExamCheating : MusicMood.ExamWriting;
            }
            else if (phase == GamePhase.GameOver)
            {
                desiredMood = MusicMood.None;
                targetAmbience = 0f;
            }

            // 4. Trigger smooth music crossfade when mood changes
            if (desiredMood != currentMood)
                SwitchMusicMood(desiredMood);

            // 5. Update dual-deck crossfade volumes + corridor ambience fade
            if (crossfadeT < 1f)
                crossfadeT = Mathf.MoveTowards(crossfadeT, 1f, dt * 0.95f);

            AudioSource activeDeck   = usingDeckA ? bgmSourceA : bgmSourceB;
            AudioSource inactiveDeck = usingDeckA ? bgmSourceB : bgmSourceA;

            float moodBoost = currentMood == MusicMood.ExamCheating ? 1.18f : 1.0f;
            float targetBgmVol = (currentMood == MusicMood.None ? 0f : musicVolume * moodBoost) * voiceDuckFactor;

            if (activeDeck != null)
                activeDeck.volume = Mathf.Lerp(0f, targetBgmVol, crossfadeT);
            if (inactiveDeck != null)
            {
                inactiveDeck.volume = Mathf.Lerp(inactiveDeck.volume, 0f, dt * 2.2f);
                if (inactiveDeck.volume <= 0.004f && inactiveDeck.isPlaying)
                    inactiveDeck.Stop();
            }

            if (ambienceSource != null && corridorStudentsAmbience != null)
            {
                if (!ambienceSource.isPlaying && targetAmbience > 0.01f) ambienceSource.Play();
                ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume, targetAmbience * voiceDuckFactor, dt * 0.65f);
            }
        }

        private void SwitchMusicMood(MusicMood next)
        {
            currentMood = next;
            AudioClip clip = next switch
            {
                MusicMood.Corridor     => bgmCorridor,
                MusicMood.RoomPrep     => bgmRoomPrep,
                MusicMood.ExamWriting  => bgmExamWriting,
                MusicMood.ExamCheating => bgmExamCheating,
                _ => null
            };

            if (clip == null)
            {
                crossfadeT = 0f;
                return;
            }

            AudioSource currentActive = usingDeckA ? bgmSourceA : bgmSourceB;
            if (currentActive.clip == clip && currentActive.isPlaying) return;

            usingDeckA = !usingDeckA;
            AudioSource nextDeck = usingDeckA ? bgmSourceA : bgmSourceB;
            nextDeck.clip = clip;
            nextDeck.volume = 0f;
            nextDeck.Play();
            crossfadeT = 0f;
        }

        public static bool IsPositionInCorridorOrLobby(Vector3 p)
        {
            if (p.z < 0.1f) return true; // Main Lobby
            if (p.z >= 36.0f) return false; // Inside Exam Hall
            return p.x >= -2.25f && p.x <= 2.25f; // Main Corridor width [-2.2, +2.2]
        }

        // Legacy compatibility calls
        public void PlayBGM(bool isExamPhase) { /* Driven automatically by live zone & state in Update() */ }
        public void StopBGM() => SwitchMusicMood(MusicMood.None);

        // ==================== SPOKEN NPC VOICE CLIPS ====================

        public void PlayVoice(AudioClip clip)
        {
            if (clip == null || voiceSource == null) return;
            voiceSource.Stop();
            voiceSource.clip = clip;
            voiceSource.volume = voiceVolume;
            voiceSource.Play();
        }

        public bool PlayNamedVoice(string key)
        {
            if (string.IsNullOrEmpty(key) || castVoices == null) return false;
            for (int i = 0; i < castVoices.Count; i++)
            {
                if (string.Equals(castVoices[i].key, key, System.StringComparison.OrdinalIgnoreCase) && castVoices[i].clip != null)
                {
                    PlayVoice(castVoices[i].clip);
                    return true;
                }
            }
            return false;
        }

        public void PlayVoiceKaiBottleAsk()    => PlayVoice(voiceKaiBottleAsk);
        public void PlayVoiceKaiBottleThanks() => PlayVoice(voiceKaiBottleThanks);
        public void PlayVoiceKaiExamFavor()    => PlayVoice(voiceKaiExamFavor);
        public void PlayVoiceLibraryAsk()      => PlayVoice(voiceLibraryAsk);
        public void PlayVoiceLibraryThanks()   => PlayVoice(voiceLibraryThanks);
        public void PlayVoiceTeacherStart()    => PlayVoice(voiceTeacherStart);
        public void PlayVoiceTeacherPass()     => PlayVoice(voiceTeacherPass);
        public void PlayVoiceTeacherWarning()  => PlayVoice(voiceTeacherWarning);
        public void PlayVoiceTeacherOverdue()  => PlayVoice(voiceTeacherOverdue);
        public void PlayVoiceTeacherCaught()   => PlayVoice(voiceTeacherCaught);
        public void PlayVoiceSterlingRush()    => PlayNamedVoice("sterling_rush");
        public void PlayVoiceMayaWhisper()     => PlayNamedVoice("maya_whisper");

        // ==================== SFX ====================

        public void PlayBell()                    => PlaySFX(schoolBellSFX,      fbBell,      0.85f);
        public void PlayDialogueBlip()            => PlaySFX(dialogueBlipSFX,    fbBlip,      0.20f);
        public void PlayPickupSuccess()           => PlaySFX(pickupSuccessSFX,   fbSuccess,   0.70f);
        public void PlayPageRip()                 => PlaySFX(pageRipSFX,         fbRip,       0.75f);
        public void PlayPaperRustle()             => PlaySFX(paperRustleSFX,     fbRustle,    0.35f);
        public void PlayTeacherAlert()            => PlaySFX(teacherAlertSFX,    fbAlert,     0.72f);
        public void PlayDeskSlam()                => PlaySFX(deskSlamSFX,        fbSlam,      0.90f);
        public void PlayPrankAlarm()              => PlaySFX(prankAlarmSFX,      fbPrank,     0.78f);
        public void PlayHeartbeat()               => PlaySFX(heartbeatSFX,       fbHeart,     0.55f);
        public void PlayWin()                     => PlaySFX(examWinSFX,         fbWin,       0.85f);
        public void PlayCaught()                  => PlaySFX(caughtBuzzerSFX,    fbCaught,    0.85f);
        public void PlayShoeStep(float vol = 0.72f) => PlaySFX(shoeFootstepSFX,  fbShoe,      vol);
        public void PlayPencilCaseCrash()         => PlaySFX(pencilCaseCrashSFX, fbCrash,     0.92f);
        public void PlayDoorClick()               => PlaySFX(doorClickSFX,       fbDoorClick, 0.78f);
        public void PlayPhoneRing(float vol = 0.7f)=> PlaySFX(null,              fbPhoneRing, vol);
        public void PlaySneezeTelegraph()         => PlaySFX(null,               fbSniff,     0.72f);
        public void PlaySneezeExplosion()         => PlaySFX(null,               fbSneeze,    0.96f);
        public void PlayPencilTap()               => PlaySFX(null,               fbPencilTap, 0.65f);
        public void PlayCatMeow()                 => PlaySFX(null,               fbCatMeow,   0.62f);
        public void PlayDogBark()                 => PlaySFX(null,               fbDogBark,   0.68f);
        public void PlayUkuleleStrum()            => PlaySFX(null,               fbUkulele,     0.65f);
        public void PlayHandDryerBlast()          => PlaySFX(null,               fbHandDryer,   0.78f);
        public void PlayWaterSplash()             => PlaySFX(null,               fbWaterSplash, 0.65f);
        public void PlayClockChime()              => PlaySFX(null,               fbClockChime,  0.75f);
        public void PlayDartThud()                => PlaySFX(null,               fbDartThud,    0.72f);
        public void PlayFlameIgnite()             => PlaySFX(null,               fbFlameIgnite, 0.62f);
        public void PlayDoorKnock()               => PlaySFX(null,               fbDoorKnock,   0.82f);

        private void PlaySFX(AudioClip custom, AudioClip fallback, float scale)
        {
            AudioClip clip = custom != null ? custom : fallback;
            if (clip != null && sfxSource != null)
                sfxSource.PlayOneShot(clip, sfxVolume * scale);
        }

        private AudioSource CreateChannel(bool loop)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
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
            fbPhoneRing = CreateTone("FB_PhoneRing", 0.36f, (t, d) =>
            {
                float f1 = Mathf.Sin(t * 2f * Mathf.PI * 980f);
                float f2 = Mathf.Sin(t * 2f * Mathf.PI * 1320f);
                float warble = 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 22f);
                return (f1 * 0.5f + f2 * 0.4f) * warble * Mathf.Clamp01(1f - t / d) * 0.72f;
            });
            fbSniff = CreateTone("FB_Sniff", 0.32f, (t, d) =>
            {
                float n = Mathf.PerlinNoise(t * 2600f, 3.1f) * 2f - 1f;
                float env = Mathf.Sin((t / d) * Mathf.PI);
                return n * env * 0.42f;
            });
            fbSneeze = CreateTone("FB_Sneeze", 0.52f, (t, d) =>
            {
                float n = Mathf.PerlinNoise(t * 3400f, 5.2f) * 2f - 1f;
                float burst = t < 0.12f ? (t / 0.12f) : Mathf.Exp(-(t - 0.12f) * 7.5f);
                float vocal = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(480f, 180f, t / d)) * 0.45f;
                return (n * 0.75f + vocal) * burst * 0.90f;
            });
            fbPencilTap = CreateTone("FB_PencilTap", 0.055f, (t, d) =>
            {
                float wood = Mathf.Sin(t * 2f * Mathf.PI * 1450f) * Mathf.Exp(-t * 80f);
                return wood * 0.72f;
            });
            fbCatMeow = CreateTone("FB_CatMeow", 0.44f, (t, d) =>
            {
                float p = t / d;
                float pitch = p < 0.35f ? Mathf.Lerp(560f, 840f, p / 0.35f) : Mathf.Lerp(840f, 470f, (p - 0.35f) / 0.65f);
                float env = Mathf.Sin(p * Mathf.PI);
                return (Mathf.Sin(t * 2f * Mathf.PI * pitch) * 0.65f + Mathf.Sin(t * 2f * Mathf.PI * pitch * 2f) * 0.25f) * env * 0.48f;
            });
            fbDogBark = CreateTone("FB_DogBark", 0.34f, (t, d) =>
            {
                // Playful double "woof-woof!"
                float env1 = t < 0.13f ? Mathf.Sin((t / 0.13f) * Mathf.PI) : 0f;
                float env2 = (t >= 0.18f && t < 0.32f) ? Mathf.Sin(((t - 0.18f) / 0.14f) * Mathf.PI) : 0f;
                float f = Mathf.Lerp(320f, 165f, (t % 0.16f) / 0.16f);
                float tone = Mathf.Sin(t * 2f * Mathf.PI * f) * 0.65f + (Mathf.PerlinNoise(t * 1400f, 0.7f) * 2f - 1f) * 0.25f;
                return tone * (env1 + env2 * 0.9f) * 0.62f;
            });
            fbUkulele = CreateTone("FB_Ukulele", 0.78f, (t, d) =>
            {
                // Warm C-major-7 acoustic ukulele arpeggio (G4 - C4 - E4 - B4)
                float s1 = Mathf.Sin(t * 2f * Mathf.PI * 392.0f) * Mathf.Exp(-t * 5.2f);
                float s2 = t > 0.05f ? Mathf.Sin((t - 0.05f) * 2f * Mathf.PI * 261.6f) * Mathf.Exp(-(t - 0.05f) * 4.6f) : 0f;
                float s3 = t > 0.10f ? Mathf.Sin((t - 0.10f) * 2f * Mathf.PI * 329.6f) * Mathf.Exp(-(t - 0.10f) * 4.4f) : 0f;
                float s4 = t > 0.15f ? Mathf.Sin((t - 0.15f) * 2f * Mathf.PI * 493.9f) * Mathf.Exp(-(t - 0.15f) * 4.0f) : 0f;
                return (s1 + s2 + s3 + s4) * 0.26f;
            });
            fbHandDryer = CreateTone("FB_HandDryer", 1.10f, (t, d) =>
            {
                float env = t < 0.12f ? (t / 0.12f) : (t > 0.85f ? Mathf.Clamp01((d - t) / 0.25f) : 1f);
                float rush = (Mathf.PerlinNoise(t * 4600f, 1.3f) * 2f - 1f) * 0.62f;
                float motor = Mathf.Sin(t * 2f * Mathf.PI * 195f) * 0.22f + Mathf.Sin(t * 2f * Mathf.PI * 390f) * 0.14f;
                return (rush + motor) * env * 0.72f;
            });
            fbWaterSplash = CreateTone("FB_WaterSplash", 0.52f, (t, d) =>
            {
                float env = Mathf.Sin((t / d) * Mathf.PI);
                float n = (Mathf.PerlinNoise(t * 3200f, 4.1f) * 2f - 1f) * 0.55f;
                float drip = Mathf.Sin(t * 2f * Mathf.PI * (640f + Mathf.Sin(t * 42f) * 280f)) * 0.28f;
                return (n + drip) * env * 0.65f;
            });
            fbClockChime = CreateTone("FB_ClockChime", 1.45f, (t, d) =>
            {
                float b1 = Mathf.Sin(t * 2f * Mathf.PI * 220f) * Mathf.Exp(-t * 2.1f) * 0.58f;
                float b2 = Mathf.Sin(t * 2f * Mathf.PI * 440f) * Mathf.Exp(-t * 3.0f) * 0.28f;
                float b3 = Mathf.Sin(t * 2f * Mathf.PI * 660f) * Mathf.Exp(-t * 4.5f) * 0.16f;
                return (b1 + b2 + b3);
            });
            fbDartThud = CreateTone("FB_DartThud", 0.16f, (t, d) =>
            {
                float thud = Mathf.Sin(t * 2f * Mathf.PI * Mathf.Lerp(210f, 70f, t / d)) * Mathf.Exp(-t * 28f);
                float ping = t > 0.04f ? Mathf.Sin((t - 0.04f) * 2f * Mathf.PI * 1120f) * Mathf.Exp(-(t - 0.04f) * 24f) * 0.35f : 0f;
                return (thud * 0.78f + ping);
            });
            fbFlameIgnite = CreateTone("FB_FlameIgnite", 0.38f, (t, d) =>
            {
                float env = Mathf.Sin((t / d) * Mathf.PI);
                float hiss = (Mathf.PerlinNoise(t * 3900f, 2.7f) * 2f - 1f) * 0.58f;
                float pop = Mathf.Sin(t * 2f * Mathf.PI * 140f) * Mathf.Exp(-t * 18f) * 0.45f;
                return (hiss * env + pop) * 0.70f;
            });
            fbDoorKnock = CreateTone("FB_DoorKnock", 0.52f, (t, d) =>
            {
                // Crisp triple wooden knock-knock-knock!
                float k1 = Mathf.Exp(-Mathf.Pow((t - 0.06f) * 48f, 2f));
                float k2 = Mathf.Exp(-Mathf.Pow((t - 0.22f) * 48f, 2f));
                float k3 = Mathf.Exp(-Mathf.Pow((t - 0.38f) * 48f, 2f));
                float wood = Mathf.Sin(t * 2f * Mathf.PI * 195f) * 0.65f + Mathf.Sin(t * 2f * Mathf.PI * 410f) * 0.35f;
                return wood * (k1 + k2 + k3) * 0.82f;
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
