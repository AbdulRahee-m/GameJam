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
        PetSchoolCat,           // Cute School Cat Easter Egg -> PetSchoolCat rhythm minigame + heart VFX!

        // APPEND ONLY BELOW THIS LINE.
        //
        // PrepInteractable.kind is a serialized field on 43 objects in SchoolGame.unity, and Unity
        // stores an enum as its integer index. Inserting a value in the middle silently repoints
        // every object after it — the library cart starts running the bottle puzzle, the cat runs
        // the bell-rush plant, and the whole school comes apart. Adding at the end is safe.
        WriteUVCrib             // Washroom Mirror 1 -> write the ink crib on your arm (needs today's theory!)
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

        // v6 Physical Library Returns Cart stacking state (resets each run!)
        private static int libraryBooksPlacedOnCart;
        private static readonly List<GameObject> spawnedCartBooks = new List<GameObject>();

        public static void ResetLibraryCartPlacements()
        {
            libraryBooksPlacedOnCart = 0;
            for (int i = 0; i < spawnedCartBooks.Count; i++)
                if (spawnedCartBooks[i] != null) Destroy(spawnedCartBooks[i]);
            spawnedCartBooks.Clear();
        }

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
                (PrepPuzzleUI.Instance == null || !PrepPuzzleUI.Instance.IsOpen) &&
                (AudioManager.Instance == null || !AudioManager.Instance.IsVoiceBusy))
            {
                if (kind == PrepInteractionKind.CopyClass102Bottle && Vector3.Distance(playerTr.position, transform.position) <= 3.2f)
                {
                    voiceProximityCooldown = 22f;
                    AudioManager.Instance?.PlayVoiceAt(AudioManager.Instance.voiceKaiBottleAsk, transform, VoicePriority.AmbientStare);
                }
                else if (kind == PrepInteractionKind.RipLibraryPage &&
                         (CheatInventory.Instance == null || !CheatInventory.Instance.Has(CheatTool.LibraryRippedPage)) &&
                         Vector3.Distance(playerTr.position, transform.position) <= 3.2f)
                {
                    voiceProximityCooldown = 22f;
                    AudioManager.Instance?.PlayVoiceAt(AudioManager.Instance.voiceLibraryAsk, transform, VoicePriority.AmbientStare);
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

        private bool IsPrepUVCribOnMirror2 =>
            kind == PrepInteractionKind.WashroomMirror2Slip &&
            GameFlowManager.Instance != null &&
            GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase &&
            CheatInventory.Instance != null &&
            CheatInventory.Instance.Has(CheatTool.ScienceLabUVInk) &&
            CheatInventory.Instance.KnowsTodaysTheory &&
            !CheatInventory.Instance.UVCribWritten;

        public float EffectiveHoldDuration => IsPrepUVCribOnMirror2 ? 0f : holdDuration;

        public bool IsMirrorSlip =>
            GameFlowManager.Instance != null &&
            GameFlowManager.Instance.CurrentPhase == GamePhase.ExamPhase &&
            (kind == PrepInteractionKind.WashroomMirror2Slip || kind == PrepInteractionKind.WashroomMirror3BonusSlip);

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
            {
                if (IsPrepUVCribOnMirror2) return true;
                return phase == GamePhase.ExamPhase && GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom &&
                       ExamPhaseController.Instance != null && ExamPhaseController.Instance.CanReadMirror2;
            }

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
                case PrepInteractionKind.WriteUVCrib:
                    // Mixing the ink is not the cheat. Knowing what to write with it is.
                    return inv.Has(CheatTool.ScienceLabUVInk) && inv.KnowsTodaysTheory && !inv.UVCribWritten;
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
                    return (PrincipalOfficeStealth.Instance == null || PrincipalOfficeStealth.Instance.CanAccessLaptopNow())
                        ? "[E] Open Principal's Seating & Favors Laptop"
                        : "[E] Principal's Laptop (Locked — Lure Principal Hale Outside First!)";
                case PrepInteractionKind.CopyClass102Bottle:
                    return "[E] Help Kai Open His Bottle";
                case PrepInteractionKind.RipLibraryPage:
                    if (inv != null && inv.Has(CheatTool.LibraryRippedPage))
                        return "[E] Trace Second Bookmark Clue";
                    if (inv != null && inv.HasCarriedBook)
                        return $"[E] Place Carried Book on Library Cart ({libraryBooksPlacedOnCart} of 2 placed)";
                    return "[E] Library Returns Cart (Carry a Shelf Book Here, or Sort)";
                case PrepInteractionKind.WashroomMirror2Slip:
                    if (IsPrepUVCribOnMirror2) return "[E] Write Today's Answers on Your Arm (UV Ink)";
                    return ExamPhaseController.Instance != null ? ExamPhaseController.Instance.GetMirror2Prompt() : "Hold [E] Read Slip Behind Mirror 2";
                case PrepInteractionKind.WashroomMirror3BonusSlip:
                    return ExamPhaseController.Instance != null ? ExamPhaseController.Instance.GetMirror3Prompt() : "Hold [E] Read Kai's Slip Behind Mirror 3";
                case PrepInteractionKind.ReturnToAssignedChair:
                    return "[E] Sit Back Down at Your Desk";
                case PrepInteractionKind.ReadExamSlip:
                    return "[E] Search Ms. Nair's Desk for Exam Slip";
                case PrepInteractionKind.TakeTheoryTextbook:
                {
                    if (string.IsNullOrEmpty(theoryId)) return "[E] Take a Textbook";
                    ExamTheory t = ExamTheoryBank.ById(theoryId);
                    string swap = inv != null && inv.HasCarriedBook ? " (Swap)" : "";
                    return $"[E] Take \"{t.bookTitle}\"{swap}";
                }
                case PrepInteractionKind.TakeTheoryNote:
                    return inv != null && inv.KnowsTodaysTheory
                        ? "[E] Tear Out Revision Notes"
                        : "[E] Tear Out Notes (Check Desk Slip First)";
                case PrepInteractionKind.StashSpotTextbook:
                    return GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase
                        ? "[E] Hide Textbook Behind Bin"
                        : "[E] Grab Hidden Textbook";
                case PrepInteractionKind.StashSpotNote:
                    return GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase
                        ? "[E] Tuck Notes Under Plant"
                        : "[E] Grab Hidden Notes";
                case PrepInteractionKind.ReadLoungeHints:
                    return "[E] Wipe Coffee-Stained Teacher Notes";
                case PrepInteractionKind.FindLostPhone:
                    return "[E] Search for the Lost Smartphone";
                case PrepInteractionKind.StashPhoneCistern:
                    return GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase
                        ? "[E] Hide Smartphone in Toilet Cistern"
                        : "[E] Use Hidden Bathroom Phone";
                case PrepInteractionKind.GrabCanteenIceCream:
                    return "[E] Stack Brain-Freeze Ice Cream";
                case PrepInteractionKind.BellRushPlantSpot:
                    return "[E] Plant Carried Items Under Desk";
                case PrepInteractionKind.WriteUVCrib:
                    return "[E] Write Today's Answers on Your Arm (UV Ink)";
                case PrepInteractionKind.PetSchoolCat:
                {
                    SchoolCatEasterEgg pet = GetComponent<SchoolCatEasterEgg>();
                    string kindWord = (pet != null && pet.isDog) ? "Play with" : "Pet and Feed";
                    return $"[E] {kindWord} {catName}";
                }
                case PrepInteractionKind.CraftScienceUVInk:
                    return "[E] Mix Invisible UV Ink";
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
                    if (PrincipalOfficeStealth.Instance != null && !PrincipalOfficeStealth.Instance.CanAccessLaptopNow())
                    {
                        PrincipalOfficeStealth.Instance.NotifyBlockedLaptopAttempt();
                        break;
                    }
                    SeatingChartUI.Instance?.Open(() => SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.6f));
                    break;
                case PrepInteractionKind.CopyClass102Bottle:
                    PrepPuzzleUI.Instance?.OpenKaiBottle();
                    break;
                case PrepInteractionKind.RipLibraryPage:
                    HandleLibraryCartInteraction();
                    break;
                case PrepInteractionKind.WashroomMirror2Slip:
                    if (IsPrepUVCribOnMirror2) DoWriteUVCrib();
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
                case PrepInteractionKind.WriteUVCrib:
                    DoWriteUVCrib();
                    break;
                case PrepInteractionKind.PetSchoolCat:
                    InteractiveCheatMiniUI.Instance?.Open(MiniPuzzleKind.PetSchoolCat, DoFinishPetCat, catName);
                    break;
                case PrepInteractionKind.CraftScienceUVInk:
                    InteractiveCheatMiniUI.Instance?.Open(MiniPuzzleKind.MixScienceUVInk, DoFinishUVInk);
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

        private void HandleLibraryCartInteraction()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv != null && !inv.Has(CheatTool.LibraryRippedPage) && inv.HasCarriedBook)
            {
                // Physical 3D Book Placement right onto the Library Returns Cart!
                string placedId = inv.CarriedBookTheoryId;
                ExamTheory placedTheory = ExamTheoryBank.ById(placedId);
                ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
                bool matchedToday = deal != null && placedId == deal.TheoryId && inv.KnowsTodaysTheory;

                inv.ClearCarriedBook();
                SpawnVisualBookOnCart(placedId, libraryBooksPlacedOnCart);
                libraryBooksPlacedOnCart++;

                AudioManager.Instance?.PlayPickupSuccess();
                SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.45f);

                if (libraryBooksPlacedOnCart >= 2 || matchedToday)
                {
                    int b1 = deal != null ? deal.LibraryBlockIndex1 : 0;
                    inv.UnlockLibraryReward(b1);
                    if (GameFlowManager.Instance != null) GameFlowManager.Instance.Ledger.SolvedLibraryCart = true;
                    AudioManager.Instance?.PlayVoiceLibraryThanks();

                    string rewardMsg = matchedToday
                        ? $"Placed \"{placedTheory?.bookTitle}\" right on the Returns Cart! Mrs. Vance slipped you the Library Bookmark Crib (press [1] in the exam)!"
                        : "Both textbooks stacked cleanly on the Returns Cart! Mrs. Vance handed you the Library Bookmark Crib (press [1] in the exam)!";
                    DialogueUI.Instance?.ShowInnerThought("MRS. VANCE", rewardMsg, 4.6f);
                    ObjectiveHUD.Instance?.ShowToast("Library Bookmark Crib unlocked! (Press [1] in Exam)", 3.6f);
                }
                else
                {
                    DialogueUI.Instance?.ShowInnerThought(
                        "YOU",
                        $"Stacked \"{placedTheory?.bookTitle}\" neatly on the cart ({libraryBooksPlacedOnCart} of 2). Grab one more book from the shelf behind me!",
                        3.6f);
                }
                return;
            }

            // Fallback / second bonus bookmark trace!
            PrepPuzzleUI.Instance?.OpenLibraryCart();
        }

        private void SpawnVisualBookOnCart(string placedTheoryId, int stackIndex)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            GameObject book = GameObject.CreatePrimitive(PrimitiveType.Cube);
            book.name = $"CartPlacedBook_{stackIndex}";
            Destroy(book.GetComponent<Collider>());

            Renderer[] rs = GetComponentsInChildren<Renderer>(false);
            Vector3 topPos = transform.position + Vector3.up * 0.25f;
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                topPos = new Vector3(b.center.x, b.max.y + 0.025f + stackIndex * 0.048f, b.center.z);
            }

            book.transform.position = topPos;
            book.transform.rotation = Quaternion.Euler(0f, 12f + stackIndex * 18f, 0f);
            book.transform.localScale = new Vector3(0.22f, 0.042f, 0.28f);

            Color col = new Color(0.86f, 0.70f, 0.16f);
            string low = (placedTheoryId ?? "").ToLowerInvariant();
            if (low.Contains("sock")) col = new Color(0.42f, 0.55f, 0.78f);
            else if (low.Contains("pigeon")) col = new Color(0.52f, 0.56f, 0.58f);
            else if (low.Contains("sand")) col = new Color(0.76f, 0.48f, 0.28f);
            else if (low.Contains("nap")) col = new Color(0.45f, 0.34f, 0.68f);

            Material m = new Material(lit);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            book.GetComponent<Renderer>().sharedMaterial = m;
            spawnedCartBooks.Add(book);
        }

        private void DoTakeBook()
        {
            string id = !string.IsNullOrEmpty(theoryId) ? theoryId : PickGrabbedTheoryId(977);
            if (string.IsNullOrEmpty(id)) return;

            CheatInventory.Instance?.CarryBook(id);
            ExamTheory grabbed = ExamTheoryBank.ById(id);
            AudioManager.Instance?.PlayPickupSuccess();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.4f);

            ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
            bool knows = CheatInventory.Instance != null && CheatInventory.Instance.KnowsTodaysTheory;
            bool isTodays = deal != null && id == deal.TheoryId;

            string line = knows && isTodays
                ? $"Holding \"{grabbed.bookTitle}\" — matches today's paper! Carry it to the Library Cart, hide it behind the Washroom Bin, or press [B] to read!"
                : knows
                    ? $"Holding \"{grabbed.bookTitle}\" (not today's subject, but great for placing on the Library Returns Cart!). Press [B] to skim."
                    : $"Holding \"{grabbed.bookTitle}\". Carry it to the glowing Library Cart, stash it in the washroom, or press [B] to read!";
            DialogueUI.Instance?.ShowInnerThought("YOU", line, 4.4f);
            FirstPersonCarryRig.Instance?.RefreshCarryVisuals();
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

        private static void ShuffleIndices(List<int> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private void DoFinishLoungeHints()
        {
            ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
            if (deal == null) return;

            CheatInventory inv = CheatInventory.Instance;

            // Questions you already have an answer for. Circling one of those spends the favour on
            // nothing — most visibly with the Principal's peek, which fills blocks 0 and 1 outright
            // at the bell, so a fixed Q1/Q2/Q3 hint was two thirds wasted for anyone who did both.
            HashSet<int> alreadyCovered = new HashSet<int>();
            if (inv != null)
            {
                if (inv.Has(CheatTool.PrincipalExamPeek)) { alreadyCovered.Add(0); alreadyCovered.Add(1); }
                if (inv.BottleBlockIndex >= 0) alreadyCovered.Add(inv.BottleBlockIndex);
                if (inv.LibraryBlockIndex1 >= 0) alreadyCovered.Add(inv.LibraryBlockIndex1);
                if (inv.LibraryBlockIndex2 >= 0) alreadyCovered.Add(inv.LibraryBlockIndex2);
            }

            // Seeded off the paper, so a Retry circles the same three rather than re-rolling.
            System.Random rng = new System.Random(deal.Seed ^ 0x10FE);

            List<int> open = new List<int>();
            List<int> spent = new List<int>();
            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
                (alreadyCovered.Contains(i) ? spent : open).Add(i);

            ShuffleIndices(open, rng);
            ShuffleIndices(spent, rng);
            open.AddRange(spent); // Only reached if fewer than three questions are still open.

            List<int> chosen = open.GetRange(0, Mathf.Min(3, open.Count));
            chosen.Sort(); // Read back in paper order, so "Q2" means the second question.

            List<string> hints = new List<string>();
            List<string> ids = new List<string>();
            foreach (int idx in chosen)
            {
                ExamQuestionItem q = deal.Blocks[idx].question;
                hints.Add($"Q{idx + 1} · {q.shapeWordTab} — \"{q.shortPrompt}\"");
                ids.Add(q.id);
            }
            inv?.AddLoungeHints(hints, ids);
            AudioManager.Instance?.PlayPickupSuccess();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.8f);
            DialogueUI.Instance?.ShowInnerThought(
                "LOUNGE GOSSIP & COFFEE NOTES",
                "She's definitely setting these three today:\n• " + string.Join("\n• ", hints) +
                "\nKept on your checklist, and starred in the Library textbook.",
                6.5f
            );
        }

        /// <summary>
        /// Washroom Mirror 1 during Prep. Mixing UV ink in the Science Lab only gets you a pen —
        /// this is where it becomes a cheat, and only if you read the slip and know what today's
        /// paper is about. Two questions, one look, and the ink is gone.
        /// </summary>
        private void DoWriteUVCrib()
        {
            ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
            CheatInventory inv = CheatInventory.Instance;
            if (deal == null || inv == null) return;

            System.Random rng = new System.Random(deal.Seed ^ 0x55AA);
            List<int> pool = new List<int>();
            for (int i = 0; i < ExamPaperDeal.BlockCount; i++) pool.Add(i);
            ShuffleIndices(pool, rng);

            List<int> chosen = pool.GetRange(0, Mathf.Min(2, pool.Count));
            chosen.Sort();
            inv.WriteUVCrib(chosen);

            AudioManager.Instance?.PlayPickupSuccess();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.9f);

            string list = string.Join(" and ", chosen.ConvertAll(i => $"Q{i + 1}"));
            DialogueUI.Instance?.ShowInnerThought(
                "YOU",
                $"Sleeve up, pen out. {list} go on the forearm in invisible ink.\n" +
                "Hold [2] at the desk to light it up — one look before it smudges.",
                5.2f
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
                string react = isDog
                    ? $"{catName} catches the treat mid-air and wags excitedly! Your nerves feel much calmer."
                    : $"{catName} curls softly around your shoes and purrs. Your exam jitters fade away.";
                if (count >= 3)
                    react = $"You befriended all three Westwood pets! You feel completely calm heading into the exam.";
                DialogueUI.Instance?.ShowInnerThought(catName.ToUpperInvariant(), react, 4.0f);
                ObjectiveHUD.Instance?.ShowToast($"Stress reduced ({count} of 3 campus pets befriended)", 3.2f);
            }
        }

        private void DoFinishUVInk()
        {
            CheatInventory.Instance?.Unlock(CheatTool.ScienceLabUVInk);
            AudioManager.Instance?.PlayPickupSuccess();
            SchoolAtmosphereAndVFX.Instance?.BurstSparkles(transform.position + Vector3.up * 0.7f);
            bool knows = CheatInventory.Instance != null && CheatInventory.Instance.KnowsTodaysTheory;
            string nextStep = knows
                ? "Perfect mix! Now head to a Washroom Mirror [E] to write today's answers on your arm in invisible ink."
                : "Perfect mix! Check Ms. Nair's desk slip in Class 102 for today's subject, then write your UV crib at a Washroom Mirror.";
            DialogueUI.Instance?.ShowInnerThought("YOU", nextStep, 4.8f);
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
            bool active = IsAvailable();

            // v6 Beacon Consistency Fixes:
            // 1) Principal's Laptop beacon ONLY lights up once Principal Hale is outside! (Before that, beacon sits on Principal Hale!)
            if (active && kind == PrepInteractionKind.OpenSeatingChart &&
                PrincipalOfficeStealth.Instance != null && !PrincipalOfficeStealth.Instance.CanAccessLaptopNow())
            {
                active = false;
            }

            // 2) Collapse 5 overlapping Library Shelf Book beacons into ONE single clean beacon!
            if (active && kind == PrepInteractionKind.TakeTheoryTextbook)
            {
                CheatInventory inv = CheatInventory.Instance;
                ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
                if (inv != null && inv.KnowsTodaysTheory && deal != null && !string.IsNullOrEmpty(deal.TheoryId))
                    active = (theoryId == deal.TheoryId);
                else
                    active = (gameObject.name.IndexOf("pigeon", System.StringComparison.OrdinalIgnoreCase) >= 0);
            }

            // 3) Avoid duplicate UV-crib beacons when both Mirror 1 (primary) and Mirror 2 (fallback) are available in Prep!
            if (active && IsPrepUVCribOnMirror2)
            {
                GameObject m1 = GameObject.Find("MirrorFrame_1");
                if (m1 != null && m1.GetComponent<PrepInteractable>() != null)
                    active = false;
            }

            beaconObj.SetActive(active);
            if (active)
                beaconBaseWorldPos = ComputeExactBeaconAnchorPos();
        }

        private Vector3 ComputeExactBeaconAnchorPos()
        {
            // Explicit shelf front-lip anchor for Library Theory Books so beacon NEVER clips upper shelf wood!
            if (kind == PrepInteractionKind.TakeTheoryTextbook)
                return transform.position + new Vector3(0.24f, 0.32f, 0f);

            // Explicit room-facing offset for wall-mounted Washroom Mirrors so beacon NEVER embeds inside the wall!
            if (kind == PrepInteractionKind.WashroomMirror2Slip ||
                kind == PrepInteractionKind.WashroomMirror3BonusSlip ||
                kind == PrepInteractionKind.WriteUVCrib)
                return transform.position + new Vector3(0f, 0.42f, 0.22f);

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
                    n.IndexOf("CrookedSlip", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("DropZone", System.StringComparison.OrdinalIgnoreCase) >= 0)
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
