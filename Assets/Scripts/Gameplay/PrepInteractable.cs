using System.Collections.Generic;
using UnityEngine;
using ExamPanic.NPC;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    public enum PrepInteractionKind
    {
        OpenSeatingChart,       // Principal's Laptop -> 2-tab Register + 4x3 Seating Grid + Mirrors
        PeekPrincipalExam,
        DistractPrincipal,
        RipLibraryPage,         // Library Returns Cart puzzle
        CraftScienceUVInk,      // Science Lab UV Penlight interactive micro-puzzle
        GrabLoungePrankRemote,
        CopyClass102Bottle,     // Kai's Shaken Bottle puzzle
        SplashWashroomWater,
        // Exam-time Washroom Pass Excursion interactables
        WashroomMirror2Slip,
        WashroomMirror3BonusSlip,
        ReturnToAssignedChair,
        // Theory-of-the-day loop
        ReadExamSlip,           // Class 102 teacher's desk -> DeskPaperShuffle puzzle
        TakeTheoryTextbook,     // 5 Library shelf books -> physical choice + [B] 3D reader
        TakeTheoryNote,         // Class 102 notepads -> PerforatedNoteTear rhythm puzzle
        StashSpotTextbook,      // Washroom bin -> stash in Prep, retrieve in Exam pass
        StashSpotNote,          // Washroom plant -> stash in Prep, retrieve in Exam pass
        // Plan v3 + User Requests
        ReadLoungeHints,        // Teachers' Room coffee desk -> LoungeCoffeeHints puzzle (3 real hints!)
        FindLostPhone,          // Rotating spawn (Lounge/Locker/Class102) -> LostPhoneSearch puzzle
        StashPhoneCistern,      // Washroom Toilet_1 -> stash phone in Prep, open BathroomPhoneUI in Exam pass!
        GrabCanteenIceCream,    // Student Lounge snack table -> IceCreamScoop puzzle (for Sneezer!)
        BellRushPlantSpot,      // Exam Hall radiator/desk during 35s Bell Rush -> plant immune to Bag Sweep!
        PetSchoolCat            // Cute School Cat Easter Egg -> PetSchoolCat rhythm minigame + heart VFX!
    }

    public class PrepInteractable : MonoBehaviour
    {
        public PrepInteractionKind kind;
        public string promptLabel = "Inspect";
        public float holdDuration = 0f;
        public Vector3 beaconOffset = new Vector3(0f, 0.55f, 0f);
        public string theoryId = "";
        public PhoneSpawnSpot phoneSpotTag = PhoneSpawnSpot.LoungeSofaCushion;
        public string catName = "Mochi";

        public static float PrincipalDistractedTimer;

        private const float UniformBeaconWorldSize = 0.22f;
        private const float UniformBeaconClearance = 0.24f;
        private static Transform sharedBeaconRoot;

        private GameObject beaconObj;
        private Vector3 beaconBaseWorldPos;
        private bool trackDynamicBounds;
        private Transform playerTr;
        private float voiceProximityCooldown;

        private static Transform GetSharedBeaconRoot()
        {
            if (sharedBeaconRoot == null)
            {
                GameObject root = GameObject.Find("ObjectiveBeacons_Root");
                if (root == null) root = new GameObject("ObjectiveBeacons_Root");
                root.transform.position = Vector3.zero;
                root.transform.rotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;
                sharedBeaconRoot = root.transform;
            }
            return sharedBeaconRoot;
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTr = p.transform;
            BuildFloatingBeacon();
            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged += RefreshBeaconState;
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.OnPhaseChanged += _ => RefreshBeaconState();
                GameFlowManager.Instance.OnExamSubstateChanged += _ => RefreshBeaconState();
            }
            RefreshBeaconState();
        }

        private void OnDisable()
        {
            if (beaconObj != null) beaconObj.SetActive(false);
        }

        private void OnDestroy()
        {
            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged -= RefreshBeaconState;
            if (beaconObj != null)
                Destroy(beaconObj);
        }

        private void Update()
        {
            if (voiceProximityCooldown > 0f) voiceProximityCooldown -= Time.deltaTime;

            if (voiceProximityCooldown <= 0f && playerTr != null && IsAvailable() &&
                GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase &&
                (PrepPuzzleUI.Instance == null || !PrepPuzzleUI.Instance.IsOpen))
            {
                if (kind == PrepInteractionKind.CopyClass102Bottle && Vector3.Distance(playerTr.position, transform.position) <= 3.6f)
                {
                    voiceProximityCooldown = 20f;
                    AudioManager.Instance?.PlayVoiceKaiBottleAsk();
                }
                else if (kind == PrepInteractionKind.RipLibraryPage &&
                         (CheatInventory.Instance == null || !CheatInventory.Instance.Has(CheatTool.LibraryRippedPage)) &&
                         Vector3.Distance(playerTr.position, transform.position) <= 3.6f)
                {
                    voiceProximityCooldown = 20f;
                    AudioManager.Instance?.PlayVoiceLibraryAsk();
                }
            }
        }

        private void LateUpdate()
        {
            if (beaconObj == null || !beaconObj.activeSelf) return;

            // Keep exact uniform +0.24m vertical clearance above moving pets/NPCs as well as static props!
            if (trackDynamicBounds)
                beaconBaseWorldPos = ComputeExactBeaconAnchorPos();

            float bob = Mathf.Sin(Time.time * 2.3f) * 0.022f;
            beaconObj.transform.position = beaconBaseWorldPos + new Vector3(0f, bob, 0f);
            beaconObj.transform.localScale = new Vector3(UniformBeaconWorldSize, UniformBeaconWorldSize, 1f);

            // World-space Y billboard (NEVER sheared by non-uniform parent scale!)
            if (Camera.main != null)
            {
                Vector3 toCam = Camera.main.transform.position - beaconObj.transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.001f)
                    beaconObj.transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }
        }

        public bool IsMirrorSlip => kind == PrepInteractionKind.WashroomMirror2Slip || kind == PrepInteractionKind.WashroomMirror3BonusSlip;

        public bool IsAvailable()
        {
            if (GameFlowManager.Instance == null) return false;
            GamePhase phase = GameFlowManager.Instance.CurrentPhase;
            CheatInventory inv = CheatInventory.Instance;

            // --- SCHOOL CATS: Available anytime during Prep or Bell Rush! ---
            if (kind == PrepInteractionKind.PetSchoolCat)
                return (phase == GamePhase.PrepPhase || phase == GamePhase.BellRush) && (inv == null || !inv.CatsFedThisRun.Contains(catName));

            // --- BELL RUSH PLANTING (35s): Immune to Bag Sweep! ---
            if (kind == PrepInteractionKind.BellRushPlantSpot)
                return phase == GamePhase.BellRush && inv != null && (inv.HasCarriedBook || inv.HasCarriedNote);

            // --- EXAM WASHROOM PASS EXCURSION INTERACTABLES ---
            if (kind == PrepInteractionKind.WashroomMirror2Slip)
                return phase == GamePhase.ExamPhase && GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom &&
                       ExamPhaseController.Instance != null && ExamPhaseController.Instance.CanReadMirror2;

            if (kind == PrepInteractionKind.WashroomMirror3BonusSlip)
                return phase == GamePhase.ExamPhase && GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom &&
                       inv != null && inv.HasMirror3Clue && ExamPhaseController.Instance != null && ExamPhaseController.Instance.CanReadMirror3;

            if (kind == PrepInteractionKind.ReturnToAssignedChair)
                return phase == GamePhase.ExamPhase &&
                       (GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom ||
                        GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.ReturningToSeat);

            // --- WASHROOM PHONE CISTERN ---
            if (kind == PrepInteractionKind.StashPhoneCistern)
            {
                if (inv == null) return false;
                if (phase == GamePhase.PrepPhase) return inv.HasCarriedPhone;
                if (phase == GamePhase.ExamPhase && GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom)
                    return inv.HasStashedPhone && inv.PhoneBatteryAnswersLeft > 0;
                return false;
            }

            // --- STASH SPOTS: stash during Prep, retrieve during Exam Washroom Pass ---
            if (kind == PrepInteractionKind.StashSpotTextbook || kind == PrepInteractionKind.StashSpotNote)
            {
                if (inv == null) return false;
                bool isBook = kind == PrepInteractionKind.StashSpotTextbook;
                if (phase == GamePhase.PrepPhase)
                    return isBook ? inv.HasCarriedBook : inv.HasCarriedNote;
                if (phase == GamePhase.ExamPhase && GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom)
                    return isBook ? inv.HasStashedBook && !inv.RetrievedStashedBook : inv.HasStashedNote && !inv.RetrievedStashedNote;
                return false;
            }

            // --- PREP PHASE ONLY BELOW ---
            if (phase != GamePhase.PrepPhase || inv == null) return false;

            switch (kind)
            {
                case PrepInteractionKind.OpenSeatingChart:
                    return true; // Always reopenable during Prep to plan bribes, seats, and mirrors!
                case PrepInteractionKind.CopyClass102Bottle:
                    return !inv.Has(CheatTool.Class102WaterBottle);
                case PrepInteractionKind.RipLibraryPage:
                    return !inv.Has(CheatTool.LibraryRippedPage) || (!GameFlowManager.Instance.EarlyChimePassed && inv.LibraryBlockIndex2 < 0);
                case PrepInteractionKind.ReadExamSlip:
                    return !inv.KnowsTodaysTheory;
                case PrepInteractionKind.TakeTheoryTextbook:
                    if (inv.HasStashedBook || inv.HasUnderDeskBook) return false;
                    if (!string.IsNullOrEmpty(theoryId) && inv.CarriedBookTheoryId == theoryId) return false;
                    return true;
                case PrepInteractionKind.TakeTheoryNote:
                    return !inv.HasCarriedNote && !inv.HasStashedNote;
                case PrepInteractionKind.ReadLoungeHints:
                    return !inv.Has(CheatTool.LoungeHintsRead);
                case PrepInteractionKind.FindLostPhone:
                    if (inv.HasCarriedPhone || inv.HasStashedPhone) return false;
                    return GameFlowManager.Instance.TodayConfig == null || GameFlowManager.Instance.TodayConfig.PhoneSpot == phoneSpotTag;
                case PrepInteractionKind.GrabCanteenIceCream:
                    return !inv.HasIceCream && string.IsNullOrEmpty(inv.SneezerSeat);
                case PrepInteractionKind.CraftScienceUVInk:
                    return !inv.Has(CheatTool.ScienceLabUVInk);
                default:
                    return false;
            }
        }

        private string PickGrabbedTheoryId(int salt)
        {
            ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
            if (deal == null) return "";
            if (CheatInventory.Instance != null && CheatInventory.Instance.KnowsTodaysTheory)
                return deal.TheoryId;
            System.Random rng = new System.Random(deal.Seed + salt);
            return ExamTheoryBank.All[rng.Next(0, ExamTheoryBank.All.Count)].id;
        }

        public string GetPrompt()
        {
            CheatInventory inv = CheatInventory.Instance;
            switch (kind)
            {
                case PrepInteractionKind.OpenSeatingChart:
                    return "[E] Open Principal's Laptop (Student Register, Bribes, Seating & Mirrors)";
                case PrepInteractionKind.CopyClass102Bottle:
                    return "[E] Talk to Kai — Open Shaken Revision Bottle Puzzle ([4])";
                case PrepInteractionKind.RipLibraryPage:
                    return inv != null && inv.Has(CheatTool.LibraryRippedPage)
                        ? "[E] Library Returns Cart — Trace Bonus 2nd Block (4s)"
                        : "[E] Library Returns Cart — Order 3 Books Puzzle ([1])";
                case PrepInteractionKind.WashroomMirror2Slip:
                    return ExamPhaseController.Instance != null ? ExamPhaseController.Instance.GetMirror2Prompt() : "Hold [E] Read Slip Behind Mirror 2";
                case PrepInteractionKind.WashroomMirror3BonusSlip:
                    return ExamPhaseController.Instance != null ? ExamPhaseController.Instance.GetMirror3Prompt() : "Hold [E] Read Kai's Slip Behind Mirror 3";
                case PrepInteractionKind.ReturnToAssignedChair:
                    return "[E] Sit Back Down at Your Exam Desk (End Washroom Pass)";
                case PrepInteractionKind.ReadExamSlip:
                    return "[E] Search Teacher's Desk Clutter for Today's Exam Slip (Puzzle)";
                case PrepInteractionKind.TakeTheoryTextbook:
                {
                    if (string.IsNullOrEmpty(theoryId)) return "[E] Grab a Textbook (Blind Guess!)";
                    ExamTheory t = ExamTheoryBank.ById(theoryId);
                    string swap = inv != null && inv.HasCarriedBook ? " (swap)" : "";
                    return $"[E] Take \"{t.bookTitle}\" — {t.professor}{swap}";
                }
                case PrepInteractionKind.TakeTheoryNote:
                    return inv != null && inv.KnowsTodaysTheory
                        ? "[E] Tear Out Revision Notes for Today's Paper (Timing Puzzle)"
                        : "[E] Tear Out Random Notes (Check Exam Slip First!)";
                case PrepInteractionKind.StashSpotTextbook:
                    return GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase
                        ? "[E] Hide Textbook Behind Washroom Bin"
                        : "[E] Retrieve Hidden Textbook Behind Bin";
                case PrepInteractionKind.StashSpotNote:
                    return GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase
                        ? "[E] Tuck Notes Under Washroom Plant"
                        : "[E] Retrieve Hidden Notes Under Plant";
                case PrepInteractionKind.ReadLoungeHints:
                    return "[E] Inspect Teachers' Lounge Coffee-Stained Notes (Puzzle -> 3 Hints!)";
                case PrepInteractionKind.FindLostPhone:
                    return "[E] Search Hiding Spot for the Lost Smartphone (Puzzle)";
                case PrepInteractionKind.StashPhoneCistern:
                    return GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase
                        ? "[E] Hide Smartphone Inside Toilet Cistern (Safe from Bag Sweep!)"
                        : "[E] Pull Out Hidden Bathroom Phone (Ads & Calls Warning!)";
                case PrepInteractionKind.GrabCanteenIceCream:
                    return "[E] Scoop Brain-Freeze Ice Cream for the Sneezer (Rhythm Puzzle)";
                case PrepInteractionKind.BellRushPlantSpot:
                    return "[E] Plant Carried Book/Notes Under Desk (IMMUNE to Bag Sweep!)";
                case PrepInteractionKind.PetSchoolCat:
                {
                    SchoolCatEasterEgg pet = GetComponent<SchoolCatEasterEgg>();
                    string species = (pet != null && pet.isDog) ? "School Dog" : "School Cat";
                    return $"[E] Pet & Feed {species} '{catName}' (Reduces Stress!)";
                }
                case PrepInteractionKind.CraftScienceUVInk:
                    return "[E] Mix Invisible UV Ink Formula (Timing Puzzle -> [2] Penlight)";
                default:
                    return $"[E] {promptLabel}";
            }
        }

        public bool CanStartHold() => IsAvailable();

        public void CompleteInteraction()
        {
            if (!IsAvailable()) return;

            switch (kind)
            {
                case PrepInteractionKind.OpenSeatingChart:
                    SeatingChartUI.Instance?.Open(() => SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.6f));
                    break;
                case PrepInteractionKind.CopyClass102Bottle:
                    PrepPuzzleUI.Instance?.OpenKaiBottle();
                    break;
                case PrepInteractionKind.RipLibraryPage:
                    PrepPuzzleUI.Instance?.OpenLibraryCart();
                    break;
                case PrepInteractionKind.ReturnToAssignedChair:
                    ExamPhaseController.Instance?.ReseatFromWashroomPass();
                    break;
                case PrepInteractionKind.ReadExamSlip:
                    InteractiveCheatMiniUI.Instance?.Open(MiniPuzzleKind.DeskPaperShuffle, DoReadExamSlip);
                    break;
                case PrepInteractionKind.TakeTheoryTextbook:
                    DoTakeBook();
                    break;
                case PrepInteractionKind.TakeTheoryNote:
                    InteractiveCheatMiniUI.Instance?.Open(MiniPuzzleKind.PerforatedNoteTear, DoTakeNote);
                    break;
                case PrepInteractionKind.StashSpotTextbook:
                    DoStashSpot(true);
                    break;
                case PrepInteractionKind.StashSpotNote:
                    DoStashSpot(false);
                    break;
                case PrepInteractionKind.ReadLoungeHints:
                    InteractiveCheatMiniUI.Instance?.Open(MiniPuzzleKind.LoungeCoffeeHints, DoFinishLoungeHints);
                    break;
                case PrepInteractionKind.FindLostPhone:
                    InteractiveCheatMiniUI.Instance?.Open(MiniPuzzleKind.LostPhoneSearch, DoFinishFindPhone);
                    break;
                case PrepInteractionKind.StashPhoneCistern:
                    DoPhoneCistern();
                    break;
                case PrepInteractionKind.GrabCanteenIceCream:
                    InteractiveCheatMiniUI.Instance?.Open(MiniPuzzleKind.IceCreamScoop, DoFinishIceCream);
                    break;
                case PrepInteractionKind.BellRushPlantSpot:
                    DoBellRushPlant();
                    break;
                case PrepInteractionKind.PetSchoolCat:
                    InteractiveCheatMiniUI.Instance?.Open(MiniPuzzleKind.PetSchoolCat, DoFinishPetCat, catName);
                    break;
                case PrepInteractionKind.CraftScienceUVInk:
                    InteractiveCheatMiniUI.Instance?.Open(MiniPuzzleKind.PerforatedNoteTear, DoFinishUVInk);
                    break;
            }

            RefreshBeaconState();
        }

        private void DoReadExamSlip()
        {
            ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
            if (deal == null || deal.Theory == null) return;

            CheatInventory.Instance?.LearnTodaysTheory();
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.Ledger.ReadExamSlip = true;
                GameFlowManager.Instance.Ledger.TheoryId = deal.TheoryId;
                GameFlowManager.Instance.Ledger.TheoryDisplayName = deal.TheoryDisplayName;
            }

            AudioManager.Instance?.PlayPickupSuccess();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.85f);
            DialogueUI.Instance?.ShowInnerThought(
                "EXAM SLIP",
                $"{deal.Theory.slipLine}\n\nFound it! Now grab \"{deal.Theory.bookTitle}\" in the Library or check the Teachers' Lounge for question hints!",
                5.6f
            );
        }

        private void DoTakeBook()
        {
            string id = !string.IsNullOrEmpty(theoryId) ? theoryId : PickGrabbedTheoryId(977);
            if (string.IsNullOrEmpty(id)) return;

            CheatInventory.Instance?.CarryBook(id);
            ExamTheory grabbed = ExamTheoryBank.ById(id);
            AudioManager.Instance?.PlayPickupSuccess();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.4f);
            TheoryBookReader.Instance?.Open(id, atDesk: false);

            ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
            bool knows = CheatInventory.Instance != null && CheatInventory.Instance.KnowsTodaysTheory;
            bool isTodays = deal != null && id == deal.TheoryId;

            string line = knows && isTodays
                ? $"\"{grabbed.bookTitle}\" — matches today's paper! Read it now, stash it in the washroom, or plant it during the Bell Rush!"
                : knows
                    ? $"\"{grabbed.bookTitle}\"... wait, that is NOT today's subject!"
                    : $"Grabbed \"{grabbed.bookTitle}\". Hope it matches today's paper — I never checked the Exam Slip!";
            DialogueUI.Instance?.ShowInnerThought("YOU", line, 4.6f);
        }

        private void DoTakeNote()
        {
            string id = PickGrabbedTheoryId(1301);
            if (string.IsNullOrEmpty(id)) return;
            CheatInventory.Instance?.CarryNote(id);
            ExamTheory grabbed = ExamTheoryBank.ById(id);
            bool blind = CheatInventory.Instance == null || !CheatInventory.Instance.KnowsTodaysTheory;

            AudioManager.Instance?.PlayPageRip();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.6f);
            DialogueUI.Instance?.ShowInnerThought(
                "YOU",
                blind ? $"Tore out \"{grabbed.noteTitle}\". Blind guess — could be right or useless!"
                      : $"Clean tear! \"{grabbed.noteTitle}\" matches today's paper — stash it in the washroom or plant during Bell Rush!",
                4.2f
            );
        }

        private void DoFinishLoungeHints()
        {
            ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
            if (deal == null) return;

            List<string> hints = new List<string>();
            for (int i = 0; i < Mathf.Min(3, ExamPaperDeal.BlockCount); i++)
            {
                ExamQuestionItem q = deal.Blocks[i].question;
                hints.Add($"Q{i + 1} ({q.shapeWordTab}): Teacher circled \"{q.shortPrompt}\"");
            }
            CheatInventory.Instance?.AddLoungeHints(hints);
            AudioManager.Instance?.PlayPickupSuccess();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.8f);
            DialogueUI.Instance?.ShowInnerThought(
                "LOUNGE GOSSIP & COFFEE NOTES",
                "She's definitely setting these three today:\n• " + string.Join("\n• ", hints) + "\nStudy those pages hardest in the Library!",
                6.5f
            );
        }

        private void DoFinishFindPhone()
        {
            CheatInventory.Instance?.PickUpLostPhone();
            AudioManager.Instance?.PlayPickupSuccess();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.6f);
            DialogueUI.Instance?.ShowInnerThought(
                "YOU",
                "JACKPOT — found the lost smartphone! Hide it inside the Washroom Toilet Cistern before the bell (or Bag Sweep will seize it)!",
                4.8f
            );
        }

        private void DoPhoneCistern()
        {
            CheatInventory inv = CheatInventory.Instance;
            GameFlowManager flow = GameFlowManager.Instance;
            if (inv == null || flow == null) return;

            if (flow.CurrentPhase == GamePhase.PrepPhase)
            {
                if (inv.StashPhoneInCistern())
                {
                    AudioManager.Instance?.PlayPickupSuccess();
                    SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.7f);
                    DialogueUI.Instance?.ShowInnerThought("YOU", "Phone wrapped in plastic and hidden inside the cistern! Pull it out during your Washroom Pass — watch out for ads & calls!", 4.5f);
                }
            }
            else if (flow.CurrentPhase == GamePhase.ExamPhase)
            {
                BathroomPhoneUI.Instance?.Open();
            }
        }

        private void DoFinishIceCream()
        {
            CheatInventory.Instance?.AcquireIceCream();
            AudioManager.Instance?.PlayPickupSuccess();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.7f);
            DialogueUI.Instance?.ShowInnerThought(
                "YOU",
                "Got Brain-Freeze Ice Cream! Open the Principal's Laptop (Tab 1) to pick which classmate to feed it to — they'll sneeze every 24s in the exam!",
                5.0f
            );
        }

        private void DoBellRushPlant()
        {
            if (CheatInventory.Instance != null && CheatInventory.Instance.PlantDuringBellRush())
            {
                AudioManager.Instance?.PlayPickupSuccess();
                SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.7f);
                DialogueUI.Instance?.ShowInnerThought("YOU", "Planted cleanly during the Bell Rush — 100% IMMUNE to Bag Sweep! Now get inside before the 35s bell!", 4.0f);
            }
        }

        private void DoFinishPetCat()
        {
            SchoolCatEasterEgg pet = GetComponent<SchoolCatEasterEgg>();
            pet?.TriggerHappyReaction();
            bool isDog = pet != null && pet.isDog;
            if (CheatInventory.Instance != null && CheatInventory.Instance.FeedCat(catName))
            {
                int count = CheatInventory.Instance.CatsFedCount;
                int pct = count * 18;
                string react = isDog ? "wags excitedly and barks happily!" : "purrs loudly and rubs against your ankles!";
                string extra = count >= 3
                    ? $"ALL 3 SCHOOL PETS FED (2 Cats + 1 Dog)! Stress massively reduced (-{pct}% exam suspicion buildup) · 'Best Friend of Animals' unlocked!"
                    : $"{catName} {react} Stress reduced (-{pct}% exam suspicion buildup · {count}/3 pets fed)!";
                DialogueUI.Instance?.ShowInnerThought($"{(isDog ? "DOG" : "CAT")} · {catName.ToUpper()}", extra, 4.4f);
                ObjectiveHUD.Instance?.ShowToast($"Stress reduced! (-{pct}% suspicion · {count}/3 pets fed)", 3.5f);
            }
        }

        private void DoFinishUVInk()
        {
            CheatInventory.Instance?.Unlock(CheatTool.ScienceLabUVInk);
            AudioManager.Instance?.PlayPickupSuccess();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.7f);
            DialogueUI.Instance?.ShowInnerThought("YOU", "Mixed the invisible UV ink! Hold [2] during the exam for a silent UV penlight glow!", 4.2f);
        }

        private void DoStashSpot(bool isBook)
        {
            CheatInventory inv = CheatInventory.Instance;
            GameFlowManager flow = GameFlowManager.Instance;
            if (inv == null || flow == null) return;

            if (flow.CurrentPhase == GamePhase.PrepPhase)
            {
                string carried = isBook ? inv.CarriedBookTheoryId : inv.CarriedNoteTheoryId;
                bool stashed = isBook ? inv.StashCarriedBook() : inv.StashCarriedNote();
                if (!stashed) return;

                string todays = flow.CurrentDeal != null ? flow.CurrentDeal.TheoryId : "";
                bool correct = carried == todays;
                if (isBook) { if (correct) flow.Ledger.StashedCorrectBook = true; else flow.Ledger.StashedWrongBook = true; }
                else if (correct) flow.Ledger.StashedCorrectNote = true;

                AudioManager.Instance?.PlayPickupSuccess();
                SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.6f);
                DialogueUI.Instance?.ShowInnerThought(
                    "YOU",
                    isBook ? "Textbook hidden behind the bin! Retrieve it during your 30s Washroom Pass."
                           : "Notes tucked under the plant! Retrieve them during your 30s Washroom Pass.",
                    4.0f
                );
                return;
            }

            if (flow.CurrentPhase == GamePhase.ExamPhase && ExamPhaseController.Instance != null)
            {
                if (isBook) ExamPhaseController.Instance.RetrieveStashedBook();
                else ExamPhaseController.Instance.RetrieveStashedNote();
            }
        }

        public void RefreshBeaconState()
        {
            if (beaconObj == null) return;
            beaconObj.SetActive(IsAvailable());
        }

        private Vector3 ComputeExactBeaconAnchorPos()
        {
            Renderer[] rends = GetComponentsInChildren<Renderer>(false);
            bool hasBounds = false;
            Bounds combined = new Bounds(transform.position, Vector3.zero);

            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                if (r == null || !r.enabled) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                string n = r.gameObject.name;
                if (n.IndexOf("Beacon", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("SpineLabel", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("CrookedSlip", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                if (!hasBounds)
                {
                    combined = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }
            }

            if (hasBounds)
                return new Vector3(combined.center.x, combined.max.y + UniformBeaconClearance, combined.center.z);

            return transform.position + new Vector3(0f, UniformBeaconClearance, 0f);
        }

        private void BuildFloatingBeacon()
        {
            // Spawn strictly under an UNSCALED world root so EVERY [!] diamond across the entire school
            // has the EXACT same 22cm x 22cm world size and EXACT same +24cm vertical clearance (zero stretching!).
            beaconObj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            beaconObj.name = $"ObjectiveBeacon_{gameObject.name}";
            beaconObj.transform.SetParent(GetSharedBeaconRoot(), false);

            trackDynamicBounds = (kind == PrepInteractionKind.PetSchoolCat ||
                                  GetComponent<AmbientNPCAnimator>() != null ||
                                  GetComponentInChildren<Animator>() != null);

            beaconBaseWorldPos = ComputeExactBeaconAnchorPos();
            beaconObj.transform.position = beaconBaseWorldPos;
            beaconObj.transform.rotation = Quaternion.identity;
            beaconObj.transform.localScale = new Vector3(UniformBeaconWorldSize, UniformBeaconWorldSize, 1f);
            Destroy(beaconObj.GetComponent<Collider>());

            Renderer r = beaconObj.GetComponent<Renderer>();
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material m = new Material(sh);
            Texture2D tex = AcademyUIArt.GetObjectiveDiamondTexture();
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            Color tint = kind == PrepInteractionKind.PetSchoolCat ? new Color(1f, 0.90f, 0.92f, 0.98f) : Color.white;
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
