using UnityEngine;

namespace ExamPanic.Gameplay
{
    public enum WorldPropActionKind
    {
        InspectQuip,
        WaterFountainCalm,
        WashroomSinkSplash,
        HandDryerBlast,
        DartboardThrow,
        UkuleleStrum,
        BoomboxToggle,
        DeskLampToggle,
        BunsenBurnerToggle,
        AlarmClockRing,
        GrandfatherClockChime,
        ChessMove,
        FireAlarmTempt,
        CrtTvSmack,
        ReadBoardOrNote,
        MirrorPepTalk
    }

    /// <summary>
    /// Makes 35+ environmental props across Westwood Academy tactile, funny, and genuinely interactive
    /// without cluttering the screen with quest [!] markers (prompt pill appears cleanly on crosshair aim!).
    /// </summary>
    public class WorldPropInteractable : MonoBehaviour
    {
        public WorldPropActionKind actionKind = WorldPropActionKind.InspectQuip;
        public string promptLabel = "Inspect";
        public string speakerHeader = "YOU";
        [TextArea(2, 4)] public string primaryMessage = "";
        [TextArea(2, 4)] public string alternateMessage = "";

        private bool toggleState;
        private bool usedOnceBonus;
        private float cooldown;
        private int useCount;
        private GameObject flameVfxOrb;

        public string GetPrompt() => $"[E] {promptLabel}";

        public bool IsAvailable()
        {
            if (GameFlowManager.Instance == null) return false;
            GamePhase ph = GameFlowManager.Instance.CurrentPhase;
            if (ph == GamePhase.PrepPhase || ph == GamePhase.BellRush) return true;
            if (ph == GamePhase.ExamPhase && GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom)
            {
                return actionKind == WorldPropActionKind.WashroomSinkSplash ||
                       actionKind == WorldPropActionKind.HandDryerBlast ||
                       actionKind == WorldPropActionKind.InspectQuip;
            }
            return false;
        }

        private void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
            if (flameVfxOrb != null && flameVfxOrb.activeSelf)
            {
                float flicker = 0.92f + Mathf.Sin(Time.time * 28f) * 0.14f;
                flameVfxOrb.transform.localScale = new Vector3(0.06f * flicker, 0.12f * flicker, 0.06f * flicker);
            }
        }

        public void Interact()
        {
            if (cooldown > 0f) return;
            cooldown = 0.75f;
            useCount++;
            Vector3 fxPos = transform.position + Vector3.up * 0.45f;

            switch (actionKind)
            {
                case WorldPropActionKind.WaterFountainCalm:
                {
                    AudioManager.Instance?.PlayWaterSplash();
                    SchoolAtmosphereAndVFX.Instance?.BurstInkSplash(fxPos);
                    if (!usedOnceBonus)
                    {
                        usedOnceBonus = true;
                        CheatInventory.Instance?.AddExplorationCalmBonus(0.05f);
                        DialogueUI.Instance?.ShowInnerThought("WATER FOUNTAIN", "Aah — ice-cold Westwood tap water! Your exam nerves steady slightly (-5% suspicion buildup!).", 3.6f);
                        ObjectiveHUD.Instance?.ShowToast("Hydrated! -5% exam stress buildup", 2.8f);
                    }
                    else
                    {
                        DialogueUI.Instance?.ShowInnerThought("WATER FOUNTAIN", "Already hydrated! Any more water and I'll need a Washroom Pass every two minutes.", 3.0f);
                    }
                    break;
                }

                case WorldPropActionKind.WashroomSinkSplash:
                {
                    AudioManager.Instance?.PlayWaterSplash();
                    SchoolAtmosphereAndVFX.Instance?.BurstInkSplash(fxPos);
                    if (!usedOnceBonus)
                    {
                        usedOnceBonus = true;
                        CheatInventory.Instance?.AddExplorationCalmBonus(0.08f);
                        DialogueUI.Instance?.ShowInnerThought("COLD SPLASH", "You splash cold water on your face and lock in! Heart rate drops (-8% suspicion buildup!).", 3.6f);
                        ObjectiveHUD.Instance?.ShowToast("Cool nerves! -8% exam stress buildup", 2.8f);
                    }
                    else
                    {
                        DialogueUI.Instance?.ShowInnerThought("WASHROOM SINK", "Face is already soaking wet — try not to drip on the exam paper!", 2.8f);
                    }
                    break;
                }

                case WorldPropActionKind.HandDryerBlast:
                {
                    cooldown = 3.2f;
                    AudioManager.Instance?.PlayHandDryerBlast();
                    SchoolAtmosphereAndVFX.Instance?.BurstSneezeCloud(transform.position + Vector3.down * 0.15f);
                    // Only show dryer caption if no higher-priority voice is currently speaking
                    if (AudioManager.Instance == null || !AudioManager.Instance.IsVoiceActuallyPlaying)
                        DialogueUI.Instance?.ShowInnerThought("HAND DRYER", "WHOOOOSH!! That jet dryer sounds like a Boeing 747 taking off!", 2.4f);

                    // Delay Chloe's reaction cleanly until AFTER the dryer blast peaks so audio & captions NEVER collide!
                    StopCoroutine(nameof(DelayedChloeDryerReaction));
                    StartCoroutine(nameof(DelayedChloeDryerReaction));
                    break;
                }

                case WorldPropActionKind.DartboardThrow:
                {
                    AudioManager.Instance?.PlayDartThud();
                    SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position);
                    string[] outcomes =
                    {
                        "BULLSEYE!! 50 points! Too bad darts aren't on today's Final Exam!",
                        "Triple-20! Surgical precision — hope my guesswork on Question 6 is this lucky.",
                        "Clunk... bounced straight off the metal wire. Let's pretend nobody saw that."
                    };
                    DialogueUI.Instance?.ShowInnerThought("DARTBOARD", outcomes[(useCount - 1) % outcomes.Length], 3.2f);
                    break;
                }

                case WorldPropActionKind.UkuleleStrum:
                {
                    AudioManager.Instance?.PlayUkuleleStrum();
                    SchoolAtmosphereAndVFX.Instance?.BurstSparkles(fxPos);
                    string msg = (useCount % 2 == 1)
                        ? "*Strums a warm Cmaj7 chord.* Instant beach vibes — almost forgot finals start in minutes!"
                        : "*Plays a dramatic panic riff!* Somebody sign me to a record label so I can skip finals!";
                    DialogueUI.Instance?.ShowInnerThought("STUDENT LOUNGE UKULELE", msg, 3.2f);
                    break;
                }

                case WorldPropActionKind.BoomboxToggle:
                {
                    toggleState = !toggleState;
                    AudioManager.Instance?.PlayDoorClick();
                    SchoolAtmosphereAndVFX.Instance?.BurstSparkles(fxPos);
                    DialogueUI.Instance?.ShowInnerThought("RETRO BOOMBOX",
                        toggleState ? "*CLICK!* Lo-fi study beats pumping softly — still won't magically teach you 12 weeks of lectures."
                                    : "*CLICK!* Boombox muted. Back to the sound of ticking clocks.", 3.2f);
                    break;
                }

                case WorldPropActionKind.DeskLampToggle:
                {
                    toggleState = !toggleState;
                    AudioManager.Instance?.PlayDoorClick();
                    GameObject glow = GameObject.Find("Lib_DeskLamp_Glow");
                    if (glow != null)
                    {
                        Light lt = glow.GetComponent<Light>();
                        if (lt != null) lt.enabled = !toggleState;
                    }
                    DialogueUI.Instance?.ShowInnerThought("LIBRARY DESK LAMP",
                        toggleState ? "*Click!* Desk lamp dimmed — peak stealth study ambiance."
                                    : "*Click!* Warm reading lamp back on!", 2.6f);
                    break;
                }

                case WorldPropActionKind.BunsenBurnerToggle:
                {
                    toggleState = !toggleState;
                    AudioManager.Instance?.PlayFlameIgnite();
                    if (flameVfxOrb == null)
                    {
                        flameVfxOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        flameVfxOrb.name = "BunsenBlueFlame";
                        Destroy(flameVfxOrb.GetComponent<Collider>());
                        flameVfxOrb.transform.SetParent(transform, false);
                        flameVfxOrb.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                        Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                        Material fm = new Material(sh);
                        Color blueFlame = new Color(0.28f, 0.76f, 1.0f, 0.92f);
                        if (fm.HasProperty("_BaseColor")) fm.SetColor("_BaseColor", blueFlame);
                        if (fm.HasProperty("_Color")) fm.SetColor("_Color", blueFlame);
                        flameVfxOrb.GetComponent<Renderer>().sharedMaterial = fm;
                    }
                    flameVfxOrb.SetActive(toggleState);
                    if (toggleState) SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.3f);
                    DialogueUI.Instance?.ShowInnerThought("BUNSEN BURNER",
                        toggleState ? "Crisp blue lab flame lit! Better turn it off before Dr. Sato notices."
                                    : "Gas valve shut safely. Safety goggles approved!", 3.0f);
                    break;
                }

                case WorldPropActionKind.AlarmClockRing:
                {
                    AudioManager.Instance?.PlayPrankAlarm();
                    SchoolAtmosphereAndVFX.Instance?.BurstSparkles(fxPos);
                    DialogueUI.Instance?.ShowInnerThought("TEACHER'S ALARM CLOCK", "BRRRRRING!! That nearly gave everyone in Room 102 a heart attack!", 3.2f);
                    GameObject eva = GameObject.Find("NPC_Class102_Cram2");
                    if (eva != null)
                        eva.GetComponent<NPCVoiceReactor>()?.TriggerExternalReaction("eva_class102", "Don't talk to me right now, I'm trying to memorize twelve chapters in four minutes!", true);
                    break;
                }

                case WorldPropActionKind.GrandfatherClockChime:
                {
                    AudioManager.Instance?.PlayClockChime();
                    SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 1.4f);
                    float left = GameFlowManager.Instance != null ? GameFlowManager.Instance.PrepTimeRemaining : 0f;
                    int m = Mathf.FloorToInt(left / 60f);
                    int s = Mathf.FloorToInt(left % 60f);
                    DialogueUI.Instance?.ShowInnerThought("ANTIQUE GRANDFATHER CLOCK", $"*DOOOONG...* Only {m:00}:{s:00} left before the Prep Bell rings. Time is running out!", 3.4f);
                    break;
                }

                case WorldPropActionKind.ChessMove:
                {
                    AudioManager.Instance?.PlayPencilTap();
                    SchoolAtmosphereAndVFX.Instance?.BurstSparkles(fxPos);
                    string line = (useCount % 2 == 1)
                        ? "You slide the white knight to F3. Classic Sicilian defense — if only exams were chess!"
                        : "Checkmate in three... wait, someone glued the enemy king to the board!";
                    DialogueUI.Instance?.ShowInnerThought("CHESS SET", line, 3.1f);
                    break;
                }

                case WorldPropActionKind.FireAlarmTempt:
                {
                    if (useCount == 1)
                    {
                        AudioManager.Instance?.PlayPlayerVoice("player_alarm_warn", VoicePriority.NpcInteract);
                        DialogueUI.Instance?.ShowInnerThought("YOU", "Pull the fire alarm to cancel today's exam? Tempting... except Principal Hale has cameras everywhere!", 4.2f);
                    }
                    else if (useCount == 2)
                    {
                        AudioManager.Instance?.PlayDialogueBlip();
                        DialogueUI.Instance?.ShowInnerThought("YOU", "Seriously, one more tug and this whole corridor flashes red. My hand is literally on the handle...", 3.5f);
                    }
                    else
                    {
                        CampusEasterEggs.Instance?.TriggerFireAlarmPrank(transform.position);
                    }
                    break;
                }

                case WorldPropActionKind.MirrorPepTalk:
                {
                    if (CampusEasterEggs.Instance != null && CampusEasterEggs.Instance.TryTriggerMirrorPepTalk(transform.position))
                        cooldown = 5.6f;
                    break;
                }

                case WorldPropActionKind.CrtTvSmack:
                {
                    AudioManager.Instance?.PlayPaperRustle();
                    SchoolAtmosphereAndVFX.Instance?.BurstSparkles(fxPos);
                    DialogueUI.Instance?.ShowInnerThought("CLASSROOM CRT TV", "*BZZZZT!* Ancient 1998 VHS educational tape flickers to life: 'How To Study Properly — Chapter 1.' Too late for that!", 3.5f);
                    break;
                }

                case WorldPropActionKind.ReadBoardOrNote:
                {
                    AudioManager.Instance?.PlayPaperRustle();
                    string txt = !string.IsNullOrEmpty(primaryMessage) ? primaryMessage : "Important Westwood Academy exam notices pinned neatly on the board.";
                    if (GameFlowManager.Instance != null && GameFlowManager.Instance.TodayConfig != null && speakerHeader.Contains("NOTICE"))
                        txt = $"{GameFlowManager.Instance.TodayConfig.GetNoticeSummaryLine()}  ({GameFlowManager.Instance.TodayConfig.GetClosureSummaryLine()})";
                    DialogueUI.Instance?.ShowInnerThought(speakerHeader, txt, 4.0f);
                    break;
                }

                default:
                {
                    AudioManager.Instance?.PlayDialogueBlip();
                    string msg = (useCount % 2 == 0 && !string.IsNullOrEmpty(alternateMessage)) ? alternateMessage : primaryMessage;
                    if (string.IsNullOrEmpty(msg)) msg = $"You inspect the {promptLabel.ToLowerInvariant()}.";
                    DialogueUI.Instance?.ShowInnerThought(speakerHeader, msg, 3.2f);
                    break;
                }
            }
        }

        private System.Collections.IEnumerator DelayedChloeDryerReaction()
        {
            yield return new WaitForSeconds(1.15f);
            if (GameFlowManager.Instance == null || GameFlowManager.Instance.CurrentPhase != GamePhase.PrepPhase) yield break;
            if (AudioManager.Instance != null && AudioManager.Instance.IsVoiceBusy) yield break;
            GameObject chloe = GameObject.Find("NPC_Washroom_Sink");
            if (chloe != null && chloe.activeInHierarchy)
            {
                NPCVoiceReactor rx = chloe.GetComponent<NPCVoiceReactor>();
                rx?.TriggerExternalReaction("chloe_dryer", "Hey! Do you mind?! That hand dryer is WAY too loud!", true);
            }
        }
    }
}
