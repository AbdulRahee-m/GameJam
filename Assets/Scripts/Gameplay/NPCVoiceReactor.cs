using UnityEngine;
using ExamPanic.NPC;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Brings EVERY character in Westwood Academy to life with:
    /// 1) Direct [E] talk banter + distinct spoken neural voice MP3 + Paper-Scrap Dialogue caption
    /// 2) Reactive Stare / Proximity triggers (e.g. staring at Chloe at the Washroom sink makes her spin
    ///    around angrily and shout "Ew! Pervert!! Get lost!", hovering behind Principal Margaret Hale's desk
    ///    draws a stern warning, and faculty in the Teacher's Room call you out!).
    /// 3) Smooth look-at turn toward the player + exaggerated AngryShout / FriendlyWave animation + VFX!
    /// </summary>
    public class NPCVoiceReactor : MonoBehaviour
    {
        [Header("Character Identity")]
        public string characterName = "Student";
        public string roleTitle = "Classmate";

        [Header("Voice Lines & Captions")]
        public string primaryVoiceKey = "";
        [TextArea(2, 4)] public string primaryLine = "Good luck on the exam!";
        public string secondaryVoiceKey = "";
        [TextArea(2, 4)] public string secondaryLine = "";

        [Header("Stare / Proximity Auto-Reaction")]
        public bool enableStareTrigger = false;
        public bool allowDuringWashroomPass = false;
        public bool isAngryReaction = false;
        public float stareDistance = 3.5f;
        public float stareSecondsRequired = 1.05f;
        public float stareCooldownSeconds = 11f;

        private Transform playerTr;
        private Camera mainCam;
        private AmbientNPCAnimator npcAnim;
        private Quaternion baseRotation;
        private float stareTimer;
        private float autoCooldown;
        private float talkDebounce;
        private float facePlayerTimer;
        private int interactionCount;

        private void Awake()
        {
            npcAnim = GetComponent<AmbientNPCAnimator>();
            baseRotation = transform.rotation;
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTr = p.transform;
            mainCam = Camera.main;
        }

        private bool IsPrincipalNpc =>
            gameObject.name == "NPC_Principal_Desk" ||
            (!string.IsNullOrEmpty(characterName) && characterName.IndexOf("Principal", System.StringComparison.OrdinalIgnoreCase) >= 0);

        private bool CanReceiveIceCream()
        {
            if (IsPrincipalNpc) return false;
            if (GameFlowManager.Instance == null || GameFlowManager.Instance.CurrentPhase != GamePhase.PrepPhase) return false;
            if (CheatInventory.Instance == null || !CheatInventory.Instance.HasIceCream || !string.IsNullOrEmpty(CheatInventory.Instance.SneezerSeat)) return false;
            string r = (roleTitle ?? "").ToLowerInvariant();
            if (r.Contains("head") || r.Contains("room 101") || r.Contains("room 102") || r.Contains("science lab")) return false;
            return true;
        }

        public string GetPrompt()
        {
            if (IsPrincipalNpc && GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase)
            {
                if (PrincipalOfficeStealth.Instance != null && PrincipalOfficeStealth.Instance.IsPrincipalOutside)
                    return $"[E] Talk to {characterName} (Already Outside!)";
                return $"[E] Talk to {characterName} (Convince Her to Step Outside)";
            }
            if (CanReceiveIceCream())
                return $"[E] Offer Brain-Freeze Ice Cream to {characterName} (Recruit Sneezer!)";
            return $"[E] Talk to {characterName} ({roleTitle})";
        }

        public bool CanTalkDirectly()
        {
            if (GameFlowManager.Instance == null) return false;
            GamePhase ph = GameFlowManager.Instance.CurrentPhase;
            if (ph == GamePhase.PrepPhase || ph == GamePhase.BellRush) return true;
            if (allowDuringWashroomPass && ph == GamePhase.ExamPhase &&
                GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom)
                return true;
            return false;
        }

        public void Interact()
        {
            if (talkDebounce > 0f) return;

            // v6 Principal's Office Stealth: Talk to Principal Margaret Hale to lure her outside!
            if (IsPrincipalNpc && GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase &&
                PrincipalOfficeStealth.Instance != null)
            {
                talkDebounce = 0.6f;
                PrincipalOfficeStealth.Instance.OpenPersuasionDialogue();
                return;
            }

            // v6 Physical Ice Cream Delivery: Hand carried cone straight to any classmate to recruit your Exam Sneezer!
            if (CanReceiveIceCream())
            {
                talkDebounce = 1.2f;
                string seat = "B4";
                if (StudentRegistry.Instance != null && StudentRegistry.Instance.Roster.Count > 0)
                {
                    foreach (var sp in StudentRegistry.Instance.Roster)
                    {
                        if (!sp.IsPlayerSeat && sp.Name.Equals(characterName, System.StringComparison.OrdinalIgnoreCase))
                        {
                            seat = sp.SeatCode;
                            break;
                        }
                    }
                }
                CheatInventory.Instance.RecruitSneezer(seat, characterName);
                AudioManager.Instance?.PlayPickupSuccess();
                SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 1.5f);
                if (npcAnim != null) npcAnim.TriggerStudentReaction(StudentReactionPose.FriendlyWave, 2.8f);
                DialogueUI.Instance?.ShowInnerThought(
                    characterName.ToUpperInvariant(),
                    "Whoa, triple-scoop brain freeze! *achoo!* Thanks—I'll definitely be sneezing through the whole exam!",
                    4.2f);
                ObjectiveHUD.Instance?.ShowToast($"{characterName} recruited as Exam Sneezer (sneezes every 24s)!", 3.4f);
                return;
            }

            talkDebounce = 1.4f;
            autoCooldown = Mathf.Max(autoCooldown, 6f);
            TriggerReaction(false);
        }

        public void TriggerExternalReaction(string voiceKey, string captionLine, bool angry)
        {
            autoCooldown = Mathf.Max(autoCooldown, 7f);
            facePlayerTimer = 3.2f;
            if (npcAnim != null)
                npcAnim.TriggerStudentReaction(angry ? StudentReactionPose.AngryShout : StudentReactionPose.FriendlyWave, 2.8f);

            Vector3 vfxPos = transform.position + Vector3.up * 1.68f;
            if (angry)
                SchoolAtmosphereAndVFX.Instance?.BurstAngerSteam(vfxPos);
            else
                SchoolAtmosphereAndVFX.Instance?.BurstSparkles(vfxPos);

            if (!AudioManager.Instance || !AudioManager.Instance.PlayNamedVoice(voiceKey))
                AudioManager.Instance?.PlayDialogueBlip();

            DialogueUI.Instance?.ShowInnerThought(characterName.ToUpperInvariant(), captionLine, 3.8f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (autoCooldown > 0f) autoCooldown -= dt;
            if (talkDebounce > 0f) talkDebounce -= dt;

            // Let PrincipalOfficeStealth smoothly control Principal Hale while she walks outside!
            if (IsPrincipalNpc && PrincipalOfficeStealth.Instance != null &&
                (PrincipalOfficeStealth.Instance.IsPrincipalOutside || PrincipalOfficeStealth.Instance.IsMovingPrincipal))
            {
                stareTimer = 0f;
                return;
            }

            // Smoothly turn toward the player when reacting, then return cleanly to original activity facing!
            if (facePlayerTimer > 0f && playerTr != null)
            {
                facePlayerTimer -= dt;
                Vector3 toPlayer = playerTr.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.04f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 8f);
                }
            }
            else if (Quaternion.Angle(transform.rotation, baseRotation) > 0.5f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, baseRotation, dt * 3.5f);
            }

            if (!enableStareTrigger || autoCooldown > 0f || !CanTalkDirectly())
            {
                stareTimer = 0f;
                return;
            }

            if (playerTr == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) playerTr = p.transform;
            }
            if (mainCam == null) mainCam = Camera.main;
            if (playerTr == null || mainCam == null) return;

            // Pause auto-stare triggers while a puzzle/UI owns focus
            if (GameFlowManager.Instance != null && !GameFlowManager.Instance.IsPlayerMovementAllowed())
            {
                stareTimer = 0f;
                return;
            }

            Vector3 npcChest = transform.position + Vector3.up * 1.25f;
            Vector3 fromCam = npcChest - mainCam.transform.position;
            float dist = fromCam.magnitude;

            if (dist <= stareDistance)
            {
                float dot = Vector3.Dot(mainCam.transform.forward, fromCam.normalized);
                // Trigger either when staring directly at them (dot > 0.68) OR crowding super close (< 1.55m)!
                if (dot >= 0.68f || dist <= 1.55f)
                {
                    stareTimer += dt;
                    if (stareTimer >= stareSecondsRequired)
                    {
                        stareTimer = 0f;
                        autoCooldown = stareCooldownSeconds;
                        TriggerReaction(true);
                    }
                }
                else
                {
                    stareTimer = Mathf.Max(0f, stareTimer - dt * 1.5f);
                }
            }
            else
            {
                stareTimer = 0f;
            }
        }

        private void TriggerReaction(bool fromStare)
        {
            interactionCount++;
            bool useSecond = interactionCount >= 2 && !string.IsNullOrEmpty(secondaryLine);

            string vKey = useSecond && !string.IsNullOrEmpty(secondaryVoiceKey) ? secondaryVoiceKey : primaryVoiceKey;
            string line = useSecond ? secondaryLine : primaryLine;

            facePlayerTimer = 3.6f;
            if (npcAnim != null)
            {
                StudentReactionPose pose = isAngryReaction ? StudentReactionPose.AngryShout : StudentReactionPose.FriendlyWave;
                npcAnim.TriggerStudentReaction(pose, 2.8f);
            }

            Vector3 vfxPos = transform.position + Vector3.up * 1.68f;
            if (isAngryReaction)
                SchoolAtmosphereAndVFX.Instance?.BurstAngerSteam(vfxPos);
            else
                SchoolAtmosphereAndVFX.Instance?.BurstSparkles(vfxPos);

            bool played = AudioManager.Instance != null && AudioManager.Instance.PlayNamedVoice(vKey);
            if (!played)
                AudioManager.Instance?.PlayDialogueBlip();

            string header = characterName.ToUpperInvariant();
            DialogueUI.Instance?.ShowInnerThought(header, line, 4.1f);

            if (fromStare && isAngryReaction)
                ObjectiveHUD.Instance?.ShowToast($"{characterName}: \"{line}\"", 3.0f);
        }
    }
}
