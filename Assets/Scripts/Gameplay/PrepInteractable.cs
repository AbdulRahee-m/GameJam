using UnityEngine;
using ExamPanic.NPC;

namespace ExamPanic.Gameplay
{
    public enum PrepInteractionKind
    {
        OpenSeatingChart,
        PeekPrincipalExam,
        DistractPrincipal,
        RipLibraryPage,
        CraftScienceUVInk,
        GrabLoungePrankRemote,
        CopyClass102Bottle,
        SplashWashroomWater,
        // Exam-time Washroom Pass Excursion interactables!
        WashroomMirror2Slip,
        WashroomMirror3BonusSlip,
        ReturnToAssignedChair,
        // Theory-of-the-day loop: read the slip, grab the matching book/note, hide it, retrieve it
        ReadExamSlip,        // Class 102 teacher's desk - reveals which theory today's paper uses
        TakeTheoryTextbook,  // Library shelf - blind grab unless you read the slip first
        TakeTheoryNote,      // Class 102 notepads - blind grab unless you read the slip first
        StashSpotTextbook,   // Washroom bin - stash in Prep, retrieve during the exam pass
        StashSpotNote        // Washroom plant - stash in Prep, retrieve during the exam pass
    }

    /// <summary>
    /// World [E] interactable covering:
    /// - School Run Featured Favors (Kai's Bottle in Class 102 + Library Returns Cart)
    /// - Exam-Time 30-Second Washroom Pass (Mirror 2 standard slip, Mirror 3 bonus slip, Assigned Chair reseat!)
    /// </summary>
    public class PrepInteractable : MonoBehaviour
    {
        public PrepInteractionKind kind;
        public string promptLabel = "Inspect";
        public float holdDuration = 0f;
        public Vector3 beaconOffset = new Vector3(0f, 0.55f, 0f);

        /// <summary>
        /// For the five library shelf books: which theory THIS copy covers. The spine is labelled,
        /// so a player who read the exam slip can pick deliberately; one who did not is choosing a
        /// title at random out of five.
        /// </summary>
        public string theoryId = "";

        public static float PrincipalDistractedTimer;

        private GameObject beaconObj;
        private Vector3 beaconBaseLocalPos;
        private Transform playerTr;
        private float voiceProximityCooldown;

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

        private void OnDestroy()
        {
            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged -= RefreshBeaconState;
        }

        private void Update()
        {
            if (voiceProximityCooldown > 0f) voiceProximityCooldown -= Time.deltaTime;

            if (beaconObj != null && beaconObj.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 3.2f) * 0.08f;
                beaconObj.transform.localPosition = beaconBaseLocalPos + new Vector3(0f, bob, 0f);
                beaconObj.transform.Rotate(Vector3.up, 75f * Time.deltaTime, Space.World);
            }

            // Speak automatically when player walks near Kai (Class 102) or Library Aide during Prep!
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

        public bool IsMirrorSlip => kind == PrepInteractionKind.WashroomMirror2Slip || kind == PrepInteractionKind.WashroomMirror3BonusSlip;

        public bool IsAvailable()
        {
            if (GameFlowManager.Instance == null) return false;
            GamePhase phase = GameFlowManager.Instance.CurrentPhase;

            // --- EXAM WASHROOM PASS EXCURSION INTERACTABLES ---
            if (kind == PrepInteractionKind.WashroomMirror2Slip)
            {
                return phase == GamePhase.ExamPhase &&
                       GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom &&
                       ExamPhaseController.Instance != null &&
                       ExamPhaseController.Instance.CanReadMirror2;
            }
            if (kind == PrepInteractionKind.WashroomMirror3BonusSlip)
            {
                return phase == GamePhase.ExamPhase &&
                       GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom &&
                       CheatInventory.Instance != null && CheatInventory.Instance.HasMirror3Clue &&
                       ExamPhaseController.Instance != null &&
                       ExamPhaseController.Instance.CanReadMirror3;
            }
            if (kind == PrepInteractionKind.ReturnToAssignedChair)
            {
                return phase == GamePhase.ExamPhase &&
                       (GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom ||
                        GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.ReturningToSeat);
            }

            // --- STASH SPOTS: stash during Prep, retrieve during the exam washroom pass ---
            if (kind == PrepInteractionKind.StashSpotTextbook || kind == PrepInteractionKind.StashSpotNote)
            {
                CheatInventory sInv = CheatInventory.Instance;
                if (sInv == null) return false;
                bool isBook = kind == PrepInteractionKind.StashSpotTextbook;

                if (phase == GamePhase.PrepPhase)
                    return isBook ? sInv.HasCarriedBook : sInv.HasCarriedNote;

                if (phase == GamePhase.ExamPhase &&
                    GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom)
                {
                    return isBook
                        ? sInv.HasStashedBook && !sInv.RetrievedStashedBook
                        : sInv.HasStashedNote && !sInv.RetrievedStashedNote;
                }
                return false;
            }

            // --- PREP PHASE FAVORS (Disabled during Rush & Exam!) ---
            if (phase != GamePhase.PrepPhase) return false;

            // Solo build features ONLY the two complete School Run favors so unbuilt stations never dispense free outclassing tools!
            if (kind == PrepInteractionKind.CopyClass102Bottle)
                return CheatInventory.Instance == null || !CheatInventory.Instance.Has(CheatTool.Class102WaterBottle);

            if (kind == PrepInteractionKind.RipLibraryPage)
            {
                if (CheatInventory.Instance == null || !CheatInventory.Instance.Has(CheatTool.LibraryRippedPage))
                    return true;
                // Keep clickable if bonus 2nd trace is still open before 25s chime!
                return !GameFlowManager.Instance.EarlyChimePassed && CheatInventory.Instance.LibraryBlockIndex2 < 0;
            }

            CheatInventory inv = CheatInventory.Instance;
            if (inv == null) return false;

            if (kind == PrepInteractionKind.ReadExamSlip)
                return !inv.KnowsTodaysTheory;

            // You may swap freely between the five shelf copies right up until you hide one;
            // once it is stashed or smuggled the shelf is closed. The copy already in your hands
            // is not offered again.
            if (kind == PrepInteractionKind.TakeTheoryTextbook)
            {
                if (inv.HasStashedBook || inv.HasUnderDeskBook) return false;
                if (!string.IsNullOrEmpty(theoryId) && inv.CarriedBookTheoryId == theoryId) return false;
                return true;
            }

            if (kind == PrepInteractionKind.TakeTheoryNote)
                return !inv.HasCarriedNote && !inv.HasStashedNote;

            return false;
        }

        /// <summary>
        /// Which theory's book/note the player actually picks up. Reading the teacher's desk slip
        /// first means you grab the right one; grabbing blind is a seeded gamble across all five
        /// theories, which is exactly the mistake the slip exists to prevent.
        /// </summary>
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
            if (kind == PrepInteractionKind.CopyClass102Bottle)
                return "[E] Talk to Kai — Open Shaken Revision Bottle ([4] Reward)";
            if (kind == PrepInteractionKind.RipLibraryPage)
                return CheatInventory.Instance != null && CheatInventory.Instance.Has(CheatTool.LibraryRippedPage)
                    ? "[E] Library Returns Cart — Trace Bonus 2nd Block (4s)"
                    : "[E] Library Returns Cart — Order 3 Books ([1] Crib Reward)";
            if (kind == PrepInteractionKind.WashroomMirror2Slip)
                return ExamPhaseController.Instance != null ? ExamPhaseController.Instance.GetMirror2Prompt() : "Hold [E] Read Folded Slip Behind Mirror 2";
            if (kind == PrepInteractionKind.WashroomMirror3BonusSlip)
                return ExamPhaseController.Instance != null ? ExamPhaseController.Instance.GetMirror3Prompt() : "Hold [E] Read Kai's Bonus Slip Behind Mirror 3";
            if (kind == PrepInteractionKind.ReturnToAssignedChair)
                return "[E] Sit Back Down at Your Exam Desk (End Washroom Pass)";

            CheatInventory inv = CheatInventory.Instance;

            if (kind == PrepInteractionKind.ReadExamSlip)
                return "Hold [E] Read the Exam Slip on the Teacher's Desk (Today's Paper)";

            if (kind == PrepInteractionKind.TakeTheoryTextbook)
            {
                if (string.IsNullOrEmpty(theoryId))
                    return "[E] Grab a Textbook (you have NO idea which paper it is!)";

                ExamTheory t = ExamTheoryBank.ById(theoryId);
                string swap = inv != null && inv.HasCarriedBook ? " (swap)" : "";
                return $"[E] Take \"{t.bookTitle}\" — {t.professor}{swap}";
            }

            if (kind == PrepInteractionKind.TakeTheoryNote)
                return inv != null && inv.KnowsTodaysTheory
                    ? "[E] Take the Notes for Today's Paper"
                    : "[E] Grab Some Notes (you have NO idea which paper it is!)";

            if (kind == PrepInteractionKind.StashSpotTextbook)
                return GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase
                    ? "[E] Hide the Textbook Behind the Bin"
                    : "[E] Pull the Hidden Textbook Out from Behind the Bin";

            if (kind == PrepInteractionKind.StashSpotNote)
                return GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase
                    ? "[E] Tuck the Notes Under the Plant Pot"
                    : "[E] Pull the Hidden Notes Out from Under the Plant Pot";

            return $"[E] {promptLabel}";
        }

        public bool CanStartHold() => IsAvailable();

        public void CompleteInteraction()
        {
            if (!IsAvailable()) return;

            switch (kind)
            {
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
                    DoReadExamSlip();
                    break;

                case PrepInteractionKind.TakeTheoryTextbook:
                    DoTakeBook();
                    break;

                case PrepInteractionKind.TakeTheoryNote:
                    DoTakeNote();
                    break;

                case PrepInteractionKind.StashSpotTextbook:
                    DoStashSpot(true);
                    break;

                case PrepInteractionKind.StashSpotNote:
                    DoStashSpot(false);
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
            DialogueUI.Instance?.ShowInnerThought(
                "EXAM SLIP",
                $"{deal.Theory.slipLine}\n\nSo THAT is today's paper. Now find \"{deal.Theory.bookTitle}\" and hide it before the bell!",
                6.0f
            );
        }

        private void DoTakeBook()
        {
            // Shelf copies name their own theory; anything else falls back to a blind grab.
            string id = !string.IsNullOrEmpty(theoryId) ? theoryId : PickGrabbedTheoryId(977);
            if (string.IsNullOrEmpty(id)) return;

            CheatInventory.Instance?.CarryBook(id);
            ExamTheory grabbed = ExamTheoryBank.ById(id);

            AudioManager.Instance?.PlayPickupSuccess();

            // Open it right away so the player actually reads what they picked up. The book states
            // the facts in prose and never marks an answer - that part is on them.
            TheoryBookReader.Instance?.Open(id, atDesk: false);

            ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
            bool knows = CheatInventory.Instance != null && CheatInventory.Instance.KnowsTodaysTheory;
            bool isTodays = deal != null && id == deal.TheoryId;

            string line;
            if (knows && isTodays)
                line = $"\"{grabbed.bookTitle}\" - that is today's paper. Read it, remember what matters, then hide it before the bell.";
            else if (knows)
                line = $"\"{grabbed.bookTitle}\"... that is not today's subject. Useful reading, wrong exam.";
            else
                line = $"Pulled \"{grabbed.bookTitle}\" off the shelf. No idea if it matches today's paper - I never checked the slip.";

            DialogueUI.Instance?.ShowInnerThought("YOU", line, 4.6f);
        }

        private void DoTakeNote()
        {
            string id = PickGrabbedTheoryId(1301);
            if (string.IsNullOrEmpty(id)) return;

            CheatInventory.Instance?.CarryNote(id);
            ExamTheory grabbed = ExamTheoryBank.ById(id);
            bool blind = CheatInventory.Instance == null || !CheatInventory.Instance.KnowsTodaysTheory;

            AudioManager.Instance?.PlayPickupSuccess();
            DialogueUI.Instance?.ShowInnerThought(
                "YOU",
                blind
                    ? $"Pocketed the \"{grabbed.noteTitle}\". Could be the right paper. Could be worthless."
                    : $"The \"{grabbed.noteTitle}\" - that matches today's paper. Stash it!",
                4.2f
            );
        }

        private void DoStashSpot(bool isBook)
        {
            CheatInventory inv = CheatInventory.Instance;
            GameFlowManager flow = GameFlowManager.Instance;
            if (inv == null || flow == null) return;

            // --- PREP: hide what you are carrying ---
            if (flow.CurrentPhase == GamePhase.PrepPhase)
            {
                string carried = isBook ? inv.CarriedBookTheoryId : inv.CarriedNoteTheoryId;
                bool stashed = isBook ? inv.StashCarriedBook() : inv.StashCarriedNote();
                if (!stashed) return;

                string todays = flow.CurrentDeal != null ? flow.CurrentDeal.TheoryId : "";
                bool correct = carried == todays;

                if (isBook)
                {
                    if (correct) flow.Ledger.StashedCorrectBook = true;
                    else flow.Ledger.StashedWrongBook = true;
                }
                else if (correct)
                {
                    flow.Ledger.StashedCorrectNote = true;
                }

                AudioManager.Instance?.PlayPickupSuccess();
                DialogueUI.Instance?.ShowInnerThought(
                    "YOU",
                    isBook
                        ? "Textbook hidden. If I can talk my way to a washroom pass mid-exam, it is mine."
                        : "Notes tucked away. Thirty seconds of washroom pass should be enough to read them.",
                    4.0f
                );
                return;
            }

            // --- EXAM (washroom pass): retrieve what you hid ---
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

        private void BuildFloatingBeacon()
        {
            beaconObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beaconObj.name = "ObjectiveBeacon";
            beaconObj.transform.SetParent(transform, false);

            Renderer[] rends = GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                beaconObj.transform.position = new Vector3(b.center.x, b.max.y + 0.30f, b.center.z);
            }
            else
            {
                beaconObj.transform.localPosition = beaconOffset;
            }

            Vector3 lossy = transform.lossyScale;
            beaconObj.transform.localScale = new Vector3(
                0.14f / Mathf.Max(0.01f, Mathf.Abs(lossy.x)),
                0.14f / Mathf.Max(0.01f, Mathf.Abs(lossy.y)),
                0.14f / Mathf.Max(0.01f, Mathf.Abs(lossy.z))
            );
            beaconObj.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            beaconBaseLocalPos = beaconObj.transform.localPosition;

            Destroy(beaconObj.GetComponent<Collider>());

            Renderer r = beaconObj.GetComponent<Renderer>();
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(urp);
            Color col = kind == PrepInteractionKind.ReturnToAssignedChair ? new Color(0.28f, 0.96f, 0.54f) :
                        IsMirrorSlip ? new Color(0.32f, 0.86f, 1.0f) :
                                       new Color(1.0f, 0.82f, 0.20f);
            m.SetColor("_BaseColor", col);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", col * 1.55f);
            r.sharedMaterial = m;
        }
    }
}
