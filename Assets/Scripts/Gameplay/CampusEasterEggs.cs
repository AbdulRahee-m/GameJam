using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Westwood Academy Interactive Easter Eggs (v9):
    /// 1. Dramatic Pitch-Black Principal's Office Post-Laptop Blackout -> Sudden Flicker -> Evil Principal Hale Voice & Smirk -> Existing Sequence
    /// 2. Hallway Fire Alarm 3-Pull Emergency Strobe + Furious Principal Hale PA Shout
    /// 3. Washroom Very First Mirror (MirrorFrame_3, x=-3.65) Anime Pep Talk (zero overlap with Chloe at right-hand 3rd mirror!)
    /// </summary>
    public class CampusEasterEggs : MonoBehaviour
    {
        public static CampusEasterEggs Instance { get; private set; }

        public bool HasUsedPrincipalLaptopThisRun { get; private set; }
        public bool BlackoutTriggeredThisRun { get; private set; }
        public bool FireAlarmPulledThisRun { get; private set; }
        public bool MirrorPepTalkDoneThisRun { get; private set; }
        public bool IsBlackoutRunning => blackoutRunning;

        private Transform playerTr;
        private Camera playerCam;
        private float exitZoneDwellTimer;
        private float firstMirrorLookTimer;
        private float pepTalkCooldown;
        private bool blackoutRunning;
        private bool alarmStrobeRunning;

        // Saved ambient & post-exposure state for true pitch-black blackout + guaranteed safe restoration
        private bool ambientSaved;
        private Color savedSky, savedEquator, savedGround;
        private ColorAdjustments savedColorAdj;
        private float savedPostExposure;

        // First mirror from washroom door (MirrorFrame_3 at x = -3.65, z = 28.22; Chloe stands at far right 3rd mirror x = -6.15!)
        private static readonly Vector3 FirstMirrorWorldPos = new Vector3(-3.65f, 1.55f, 28.22f);

        private struct SavedLight
        {
            public Light light;
            public float intensity;
            public Color color;
        }

        private readonly List<SavedLight> activeBlackoutLights = new List<SavedLight>();
        private readonly List<SavedLight> activeAlarmLights = new List<SavedLight>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDisable()
        {
            RestoreFullBlackoutEnvironment();
            RestoreLights(activeAlarmLights);
        }

        public void ResetForNewRun()
        {
            StopAllCoroutines();
            RestoreFullBlackoutEnvironment();
            RestoreLights(activeAlarmLights);
            HasUsedPrincipalLaptopThisRun = false;
            BlackoutTriggeredThisRun = false;
            FireAlarmPulledThisRun = false;
            MirrorPepTalkDoneThisRun = false;
            exitZoneDwellTimer = 0f;
            firstMirrorLookTimer = 0f;
            pepTalkCooldown = 0f;
            blackoutRunning = false;
            alarmStrobeRunning = false;
        }

        /// <summary>
        /// Called by SeatingChartUI.Close() when the player finishes snooping on Principal Hale's laptop!
        /// Arms the Principal's Office return-path blackout easter egg so it fires ONLY when leaving, never early.
        /// </summary>
        public void NotifyPrincipalLaptopUsed()
        {
            HasUsedPrincipalLaptopThisRun = true;
        }

        private void Update()
        {
            if (pepTalkCooldown > 0f) pepTalkCooldown -= Time.deltaTime;

            if (GameFlowManager.Instance == null || GameFlowManager.Instance.CurrentPhase != GamePhase.PrepPhase) return;
            if (GameFlowManager.Instance.IsClockPaused || GameFlowManager.Instance.IsCursorNeededForUI()) return;

            if (playerTr == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null)
                {
                    playerTr = p.transform;
                    playerCam = p.GetComponentInChildren<Camera>();
                }
                if (playerTr == null) return;
            }

            Vector3 pos = playerTr.position;

            // 1. Principal's Office Post-Laptop Return-Path Dramatic Blackout Scare
            if (HasUsedPrincipalLaptopThisRun && !BlackoutTriggeredThisRun && !blackoutRunning)
            {
                bool principalOutside = PrincipalOfficeStealth.Instance == null || PrincipalOfficeStealth.Instance.IsPrincipalOutside;
                bool inReturnPath = principalOutside && pos.x >= 2.35f && pos.x <= 6.35f && pos.z >= 22.80f && pos.z <= 28.80f;
                if (inReturnPath)
                {
                    exitZoneDwellTimer += Time.deltaTime;
                    bool voiceClear = AudioManager.Instance == null || !AudioManager.Instance.IsVoiceActuallyPlaying;
                    if (exitZoneDwellTimer >= 0.22f && voiceClear)
                    {
                        BlackoutTriggeredThisRun = true;
                        StartCoroutine(RunDramaticPrincipalBlackoutRoutine(new Vector3(5.8f, 2.2f, 25.8f)));
                    }
                }
                else
                {
                    exitZoneDwellTimer = Mathf.Max(0f, exitZoneDwellTimer - Time.deltaTime * 2f);
                }
            }

            // 2. Washroom Very First Mirror (MirrorFrame_3 at x = -3.65) Auto Pep-Talk on close gaze!
            // Completely separated (2.5m east) from Chloe at the right-hand 3rd mirror (x = -6.15), and never overlaps voices!
            if (!MirrorPepTalkDoneThisRun && !blackoutRunning && pepTalkCooldown <= 0f && playerCam != null)
            {
                bool inFrontOfFirstMirror = pos.x >= -4.25f && pos.x <= -2.70f && pos.z >= 28.45f && pos.z <= 30.75f;
                if (inFrontOfFirstMirror)
                {
                    Vector3 toMirror = FirstMirrorWorldPos - playerCam.transform.position;
                    float dist = toMirror.magnitude;
                    float dot = dist > 0.05f ? Vector3.Dot(playerCam.transform.forward, toMirror / dist) : 0f;
                    bool voiceClear = (AudioManager.Instance == null || !AudioManager.Instance.IsVoiceBusy) &&
                                      (DialogueUI.Instance == null || !DialogueUI.Instance.IsAnyDialogueVisible);
                    if (dist <= 2.30f && dot >= 0.84f && voiceClear)
                    {
                        firstMirrorLookTimer += Time.deltaTime;
                        if (firstMirrorLookTimer >= 0.55f)
                        {
                            firstMirrorLookTimer = 0f;
                            TryTriggerMirrorPepTalk(FirstMirrorWorldPos);
                        }
                    }
                    else
                    {
                        firstMirrorLookTimer = Mathf.Max(0f, firstMirrorLookTimer - Time.deltaTime * 1.6f);
                    }
                }
                else
                {
                    firstMirrorLookTimer = 0f;
                }
            }
        }

        private void CaptureAmbientAndPostState()
        {
            if (!ambientSaved)
            {
                savedSky     = RenderSettings.ambientSkyColor;
                savedEquator = RenderSettings.ambientEquatorColor;
                savedGround  = RenderSettings.ambientGroundColor;
                ambientSaved = true;
            }
            if (savedColorAdj == null)
            {
                Volume vol = FindFirstObjectByType<Volume>();
                VolumeProfile prof = vol != null ? (vol.sharedProfile != null ? vol.sharedProfile : vol.profile) : null;
                if (prof != null && prof.TryGet<ColorAdjustments>(out var ca))
                {
                    savedColorAdj = ca;
                    savedPostExposure = ca.postExposure.value;
                }
            }
        }

        private void SetBlackoutDarkness(float darkness01, Color ambientTint)
        {
            if (ambientSaved)
            {
                RenderSettings.ambientSkyColor     = Color.Lerp(savedSky,     ambientTint, darkness01);
                RenderSettings.ambientEquatorColor = Color.Lerp(savedEquator, ambientTint * 0.8f, darkness01);
                RenderSettings.ambientGroundColor  = Color.Lerp(savedGround,  ambientTint * 0.5f, darkness01);
            }
            if (savedColorAdj != null)
            {
                savedColorAdj.postExposure.overrideState = true;
                savedColorAdj.postExposure.value = Mathf.Lerp(savedPostExposure, -2.55f, darkness01);
            }
        }

        private void RestoreFullBlackoutEnvironment()
        {
            RestoreLights(activeBlackoutLights);
            if (ambientSaved)
            {
                RenderSettings.ambientSkyColor     = savedSky;
                RenderSettings.ambientEquatorColor = savedEquator;
                RenderSettings.ambientGroundColor  = savedGround;
            }
            if (savedColorAdj != null)
            {
                savedColorAdj.postExposure.value = savedPostExposure;
            }
            AudioManager.Instance?.SetBlackoutAudioSilence(false);
        }

        private IEnumerator RunDramaticPrincipalBlackoutRoutine(Vector3 roomCenter)
        {
            blackoutRunning = true;
            CaptureNearbyLights(roomCenter, 12.5f, activeBlackoutLights);
            CaptureAmbientAndPostState();

            // 1. SUDDEN TOTAL PITCH-BLACK CUT + DEAD SILENCE + BREAKER THUD + HEARTBEAT!
            AudioManager.Instance?.StopAllVoices();
            AudioManager.Instance?.SetBlackoutAudioSilence(true);
            AudioManager.Instance?.PlayDeskSlam();
            SetLightsScale(activeBlackoutLights, 0.0f, Color.black);
            SetBlackoutDarkness(1.0f, new Color(0.015f, 0.015f, 0.025f));
            ExamPhaseController.Instance?.TriggerCameraShake(0.24f, 0.028f);

            yield return new WaitForSeconds(0.55f);
            AudioManager.Instance?.PlayHeartbeat();
            yield return new WaitForSeconds(0.65f);

            // 2. SUDDEN TENSE ELECTRICAL STUTTER FLICKER IN THE DARK!
            AudioManager.Instance?.PlayDoorClick();
            SetLightsScale(activeBlackoutLights, 0.42f, new Color(0.70f, 0.84f, 1.0f));
            SetBlackoutDarkness(0.55f, new Color(0.05f, 0.07f, 0.12f));
            yield return new WaitForSeconds(0.07f);

            SetLightsScale(activeBlackoutLights, 0.0f, Color.black);
            SetBlackoutDarkness(1.0f, new Color(0.015f, 0.015f, 0.025f));
            yield return new WaitForSeconds(0.14f);

            SetLightsScale(activeBlackoutLights, 0.24f, new Color(0.95f, 0.35f, 0.32f));
            SetBlackoutDarkness(0.70f, new Color(0.10f, 0.02f, 0.03f));
            yield return new WaitForSeconds(0.08f);

            SetLightsScale(activeBlackoutLights, 0.0f, Color.black);
            SetBlackoutDarkness(1.0f, new Color(0.015f, 0.015f, 0.025f));
            yield return new WaitForSeconds(0.28f);

            // 3. LIGHTS SURGE BACK WITH EERIE CRIMSON TINT + EVIL PRINCIPAL MARGARET HALE VOICE & SINISTER SMIRK!
            AudioManager.Instance?.PlayDoorClick();
            SetLightsScale(activeBlackoutLights, 0.58f, new Color(1.00f, 0.72f, 0.70f));
            SetBlackoutDarkness(0.32f, new Color(0.18f, 0.06f, 0.07f));
            ExamPhaseController.Instance?.TriggerCameraShake(0.32f, 0.024f);

            AudioManager.Instance?.PlayNamedVoice("principal_evil_blackout", VoicePriority.StoryAndEasterEgg);
            DialogueUI.Instance?.ShowDramaticBlackoutDialogue(
                "PRINCIPAL MARGARET HALE",
                "Oh... did you really think you'd be able to cheat your way out of my finals? How adorable... hehehe...",
                5.4f);

            yield return new WaitForSeconds(5.65f);

            // 4. REST OF THE SEQUENCE PLAYS CLEANLY: PLAYER FREAKS OUT -> FULL LIGHTS ON + PA BREAKER APOLOGY -> RELIEVED SIGH!
            SetLightsScale(activeBlackoutLights, 0.16f, new Color(0.55f, 0.72f, 0.98f));
            SetBlackoutDarkness(0.62f, new Color(0.04f, 0.05f, 0.09f));
            AudioManager.Instance?.PlayHeartbeat();

            AudioManager.Instance?.PlayPlayerVoice("player_blackout", VoicePriority.StoryAndEasterEgg);
            DialogueUI.Instance?.ShowInnerThought(
                "YOU",
                "Whoa—hello?! Why did the lights just die?! Please tell me that's just a bad fuse!",
                3.6f);

            yield return new WaitForSeconds(3.45f);

            // Lights snap back to 100% warm morning brightness!
            AudioManager.Instance?.PlayDoorClick();
            for (int f = 0; f < 3; f++)
            {
                SetLightsScale(activeBlackoutLights, f % 2 == 0 ? 0.96f : 0.30f, Color.white);
                SetBlackoutDarkness(f % 2 == 0 ? 0.0f : 0.45f, new Color(0.08f, 0.08f, 0.10f));
                yield return new WaitForSeconds(0.07f);
            }
            RestoreFullBlackoutEnvironment();

            yield return new WaitForSeconds(0.38f);
            AudioManager.Instance?.PlayNamedVoice("pa_blackout", VoicePriority.StoryAndEasterEgg);
            DialogueUI.Instance?.ShowInnerThought(
                "WESTWOOD PA INTERCOM",
                "Attention Westwood Academy. Sorry about the lights—maintenance tripped over the main breaker again. Carry on.",
                4.4f);
            ObjectiveHUD.Instance?.ShowToast("EASTER EGG: Principal's Office Blackout!", 3.4f);

            yield return new WaitForSeconds(4.75f);

            // Relieved comedic wrap-up (same Boy/Girl ElevenLabs voice actor!)
            if (GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase)
            {
                AudioManager.Instance?.PlayPlayerVoice("player_blackout_after", VoicePriority.StoryAndEasterEgg);
                DialogueUI.Instance?.ShowInnerThought(
                    "YOU",
                    "Okay... my heart just skipped an entire semester. Let's get out of here!",
                    3.4f);
            }

            blackoutRunning = false;
        }

        public void TriggerFireAlarmPrank(Vector3 alarmWorldPos)
        {
            FireAlarmPulledThisRun = true;
            if (!alarmStrobeRunning)
                StartCoroutine(RunFireAlarmStrobeRoutine(alarmWorldPos));
        }

        private IEnumerator RunFireAlarmStrobeRoutine(Vector3 alarmWorldPos)
        {
            alarmStrobeRunning = true;
            AudioManager.Instance?.PlayPrankAlarm();
            SchoolAtmosphereAndVFX.Instance?.BurstAngerSteam(alarmWorldPos + Vector3.up * 0.2f);

            CaptureNearbyLights(alarmWorldPos, 16f, activeAlarmLights);

            // Brief red emergency pulse across hallway lights
            yield return new WaitForSeconds(0.35f);
            AudioManager.Instance?.PlayNamedVoice("pa_firealarm", VoicePriority.StoryAndEasterEgg);
            DialogueUI.Instance?.ShowInnerThought(
                "PRINCIPAL MARGARET HALE (PA)",
                "WHO TOUCHED THAT FIRE ALARM?! Five minutes before finals?! Whoever pulled that is getting detention until graduation!",
                5.0f,
                "Victoria_Rubin");
            ObjectiveHUD.Instance?.ShowToast("EASTER EGG: Hallway Fire Alarm Pulled!", 3.5f);

            float elapsed = 0f;
            while (elapsed < 4.2f)
            {
                elapsed += Time.deltaTime;
                float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 11f);
                Color emergencyTint = Color.Lerp(new Color(1.0f, 0.92f, 0.90f), new Color(1.0f, 0.20f, 0.18f), pulse);
                SetLightsScale(activeAlarmLights, 0.85f + 0.35f * pulse, emergencyTint);
                yield return null;
            }

            RestoreLights(activeAlarmLights);
            alarmStrobeRunning = false;
        }

        /// <summary>Zero-overlap Mirror 1 Pep Talk trigger (guards against auto-gaze + [E] double-fire AND pauses Chloe!).</summary>
        public bool TryTriggerMirrorPepTalk(Vector3 mirrorPos)
        {
            if (pepTalkCooldown > 0f) return false;
            if (AudioManager.Instance != null && AudioManager.Instance.IsVoiceActuallyPlaying) return false;

            pepTalkCooldown = 5.8f;

            // Pause Washroom Chloe's auto-stare so she NEVER talks over or right after our First Mirror Pep Talk!
            GameObject chloe = GameObject.Find("NPC_Washroom_Sink");
            if (chloe != null)
                chloe.GetComponent<NPCVoiceReactor>()?.PauseAutoStare(7.2f);

            AudioManager.Instance?.PlayPlayerVoice("player_peptalk", VoicePriority.StoryAndEasterEgg);
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(mirrorPos + Vector3.up * 0.15f);

            DialogueUI.Instance?.ShowInnerThought(
                "YOU",
                "Look at yourself. Unprepared? Yes. Panicking? Slightly. Unstoppable? Absolutely. You got this!",
                4.8f);

            if (!MirrorPepTalkDoneThisRun)
            {
                MirrorPepTalkDoneThisRun = true;
                CheatInventory.Instance?.AddExplorationCalmBonus(0.10f);
                ObjectiveHUD.Instance?.ShowToast("EASTER EGG: Anime Pep Talk! (-10% Exam Stress)", 3.6f);
            }
            return true;
        }

        public void TriggerMirrorPepTalk(Vector3 mirrorPos) => TryTriggerMirrorPepTalk(mirrorPos);

        private static void CaptureNearbyLights(Vector3 center, float radius, List<SavedLight> dst)
        {
            RestoreLights(dst);
            Light[] all = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light l in all)
            {
                if (l == null || !l.enabled || l.type == LightType.Directional) continue;
                if (Vector3.Distance(l.transform.position, center) <= radius)
                {
                    dst.Add(new SavedLight { light = l, intensity = l.intensity, color = l.color });
                }
            }
        }

        private static void SetLightsScale(List<SavedLight> lights, float intensityScale, Color tint)
        {
            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i].light == null) continue;
                lights[i].light.intensity = lights[i].intensity * intensityScale;
                lights[i].light.color = tint;
            }
        }

        private static void RestoreLights(List<SavedLight> lights)
        {
            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i].light == null) continue;
                lights[i].light.intensity = lights[i].intensity;
                lights[i].light.color = lights[i].color;
            }
            lights.Clear();
        }
    }
}
