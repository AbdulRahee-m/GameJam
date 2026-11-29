using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExamPanic.Gameplay
{
    public enum CheatTool
    {
        SeatingChartSwapped,
        PrincipalExamPeek,
        LibraryRippedPage,
        ScienceLabUVInk,
        LoungePrankRemote,
        Class102WaterBottle,
        WashroomCalmNerves,
        BribedGenius,       // Paid off a smart classmate; press [G] mid-exam so they angle their paper
        RecruitedSneezer,   // Gave a student ice cream; telegraphed sneezes every 22-28s distract teacher
        BribedDistractor,   // Paid a loud classmate to cause a scene on your chosen cue
        TapCodeAgreed,      // Agreed tap code mapping with a bribed neighbour ([T] mid-exam)
        BathroomPhoneStashed,
        PlacedDesksMirror,
        LoungeHintsRead
    }

    public class CheatInventory : MonoBehaviour
    {
        public static CheatInventory Instance { get; private set; }

        private readonly HashSet<CheatTool> unlocked = new HashSet<CheatTool>();

        public string AssignedSeatCode { get; private set; } = "B2";
        public int DistractionCharges { get; private set; }

        // Lunch money budget for bribes & canteen ice cream (re-seeded each day)
        public int LunchMoney { get; private set; } = 35;

        // Exact bound exam blocks (0..BlockCount-1) for truthful prep rewards
        public int BottleBlockIndex { get; private set; } = -1;
        public int LibraryBlockIndex1 { get; private set; } = -1;
        public int LibraryBlockIndex2 { get; private set; } = -1;
        public bool HasMirror3Clue { get; private set; }

        // ===================== THEORY OF THE DAY =====================
        public bool KnowsTodaysTheory { get; private set; }
        public string CarriedBookTheoryId { get; private set; } = "";
        public string CarriedNoteTheoryId { get; private set; } = "";
        public string StashedBookTheoryId { get; private set; } = "";
        public string StashedNoteTheoryId { get; private set; } = "";
        public string UnderDeskBookTheoryId { get; private set; } = "";
        public bool BookPlantedDuringRush { get; private set; } // Immune to Bag Sweep!
        public bool RetrievedStashedBook { get; private set; }
        public bool RetrievedStashedNote { get; private set; }

        public bool HasUnderDeskBook => !string.IsNullOrEmpty(UnderDeskBookTheoryId);
        public bool HasCarriedBook   => !string.IsNullOrEmpty(CarriedBookTheoryId);
        public bool HasCarriedNote   => !string.IsNullOrEmpty(CarriedNoteTheoryId);
        public bool HasStashedBook   => !string.IsNullOrEmpty(StashedBookTheoryId);
        public bool HasStashedNote   => !string.IsNullOrEmpty(StashedNoteTheoryId);

        /// <summary>Today's dealt theory, or empty before a paper exists.</summary>
        public string TodaysTheoryId =>
            GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentDeal != null
                ? GameFlowManager.Instance.CurrentDeal.TheoryId
                : "";

        public bool CarriedBookMatchesToday => HasCarriedBook && CarriedBookTheoryId == TodaysTheoryId;
        public bool CarriedNoteMatchesToday => HasCarriedNote && CarriedNoteTheoryId == TodaysTheoryId;

        // ===================== PLAN v3: SOCIAL CHEATS & BETRAYAL =====================
        public string BribedAnswerSeat { get; private set; } = "";
        public string BribedAnswerName { get; private set; } = "";
        public int BribedAnswerUsesLeft { get; private set; }
        public bool BribedTargetBetrayed { get; private set; }

        public string BribedDistractionSeat { get; private set; } = "";
        public string BribedDistractionName { get; private set; } = "";
        public DistractionCueKind DistractionCue { get; private set; } = DistractionCueKind.None;
        public bool BribedDistractionFired { get; private set; }

        // ===================== CARRY SLOTS =====================
        // You can be holding a textbook, a note, the lost phone and an ice cream at once. Only one
        // is in your hands at a time, and [Q] cycles between them; interactions act on that one.

        public enum CarrySlotKind { None, Book, Note, Phone, IceCream }

        public CarrySlotKind ActiveCarrySlot { get; private set; } = CarrySlotKind.None;

        public bool HoldsSlot(CarrySlotKind slot) => slot switch
        {
            CarrySlotKind.Book     => HasCarriedBook,
            CarrySlotKind.Note     => HasCarriedNote,
            CarrySlotKind.Phone    => HasCarriedPhone,
            CarrySlotKind.IceCream => HasIceCream && string.IsNullOrEmpty(SneezerSeat),
            _ => false
        };

        public int CarriedSlotCount
        {
            get
            {
                int n = 0;
                if (HoldsSlot(CarrySlotKind.Book)) n++;
                if (HoldsSlot(CarrySlotKind.Note)) n++;
                if (HoldsSlot(CarrySlotKind.Phone)) n++;
                if (HoldsSlot(CarrySlotKind.IceCream)) n++;
                return n;
            }
        }

        private static readonly CarrySlotKind[] SlotOrder =
        {
            CarrySlotKind.Book, CarrySlotKind.Note, CarrySlotKind.Phone, CarrySlotKind.IceCream
        };

        /// <summary>Move to the next thing actually in your hands. Safe to call with nothing held.</summary>
        public void CycleCarrySlot()
        {
            int start = System.Array.IndexOf(SlotOrder, ActiveCarrySlot);
            for (int step = 1; step <= SlotOrder.Length; step++)
            {
                CarrySlotKind candidate = SlotOrder[(start + step + SlotOrder.Length) % SlotOrder.Length];
                if (HoldsSlot(candidate)) { ActiveCarrySlot = candidate; OnInventoryChanged?.Invoke(); return; }
            }
            ActiveCarrySlot = CarrySlotKind.None;
            OnInventoryChanged?.Invoke();
        }

        /// <summary>Keeps the active slot pointing at something real after a pickup or a hand-off.</summary>
        public void ValidateCarrySlot(CarrySlotKind preferred = CarrySlotKind.None)
        {
            if (preferred != CarrySlotKind.None && HoldsSlot(preferred)) { ActiveCarrySlot = preferred; return; }
            if (HoldsSlot(ActiveCarrySlot)) return;

            foreach (CarrySlotKind s in SlotOrder)
                if (HoldsSlot(s)) { ActiveCarrySlot = s; return; }

            ActiveCarrySlot = CarrySlotKind.None;
        }

        // ===================== ONE-SHOT EXAM CONSUMABLES =====================
        // The crib sheet, the UV crib and the under-desk textbook are each good for exactly one
        // look. Unlimited holds made them strictly better than every risky method in the game.

        public bool CribSheetSpent { get; private set; }
        public bool UVCribSpent { get; private set; }
        public bool UnderDeskBookSpent { get; private set; }

        public void SpendCribSheet()     { CribSheetSpent = true;     OnInventoryChanged?.Invoke(); }
        public void SpendUVCrib()        { UVCribSpent = true;        OnInventoryChanged?.Invoke(); }
        public void SpendUnderDeskBook() { UnderDeskBookSpent = true; OnInventoryChanged?.Invoke(); }

        // ===================== UV CRIB WRITTEN ON YOUR ARM =====================
        // Crafting the ink is not enough. You have to know what today's paper is about, and you
        // have to get to a washroom mirror during Prep to actually write anything down.

        public bool UVCribWritten { get; private set; }
        public List<int> UVCribBlocks { get; private set; } = new List<int>();

        public void WriteUVCrib(List<int> blockIndices)
        {
            UVCribWritten = true;
            UVCribBlocks.Clear();
            if (blockIndices != null) UVCribBlocks.AddRange(blockIndices);
            OnInventoryChanged?.Invoke();
        }

        public bool HasIceCream { get; private set; }
        public string SneezerSeat { get; private set; } = "";
        public string SneezerName { get; private set; } = "";

        // Tap code: inverted = false (1=A, 2=B, 3=C), inverted = true (1=C, 2=B, 3=A)
        public bool TapCodeEnabled { get; private set; }
        public bool TapCodeInverted { get; private set; }

        // ===================== PLAN v3: BATHROOM PHONE =====================
        public bool HasCarriedPhone { get; private set; }
        public bool HasStashedPhone { get; private set; }
        public bool PhoneConfiscatedAtDoor { get; private set; }
        public int PhoneBatteryAnswersLeft { get; private set; } = 3;

        // ===================== PLAN v3: COMPACT DESK MIRRORS (UP TO 2) =====================
        public List<string> PlacedMirrorSeats { get; private set; } = new List<string>();

        /// <summary>Mirrors already read. One angle, one answer — you cannot keep staring at it.</summary>
        public HashSet<string> SpentMirrorSeats { get; private set; } = new HashSet<string>();

        public bool MirrorSeatSpent(string seatCode) => SpentMirrorSeats.Contains(seatCode);

        public void SpendMirrorSeat(string seatCode)
        {
            if (string.IsNullOrEmpty(seatCode)) return;
            SpentMirrorSeats.Add(seatCode);
            OnInventoryChanged?.Invoke();
        }

        /// <summary>Mirrors still worth looking into: placed, not confiscated, not already read.</summary>
        public List<string> UsableMirrorSeats
        {
            get
            {
                List<string> list = new List<string>();
                foreach (string s in PlacedMirrorSeats)
                    if (!SpentMirrorSeats.Contains(s) && !ConfiscatedMirrorSeats.Contains(s)) list.Add(s);
                return list;
            }
        }
        public List<string> ConfiscatedMirrorSeats { get; private set; } = new List<string>();

        // ===================== PLAN v3: LOUNGE HINTS & CATS EASTER EGG =====================
        /// <summary>One readable line per circled question, kept so the HUD can show them all run.</summary>
        public List<string> LoungeHints { get; private set; } = new List<string>();

        /// <summary>The ids behind those lines, so the textbook can mark the pages she circled.</summary>
        public HashSet<string> LoungeHintQuestionIds { get; private set; } = new HashSet<string>();
        public HashSet<string> CatsFedThisRun { get; private set; } = new HashSet<string>();
        public int CatsFedCount => CatsFedThisRun.Count;
        public float ExplorationCalmBonus { get; private set; }

        public bool UnderDeskBookMatches(string todaysTheoryId) => HasUnderDeskBook && UnderDeskBookTheoryId == todaysTheoryId;
        public bool StashedBookMatches(string todaysTheoryId)   => HasStashedBook && StashedBookTheoryId == todaysTheoryId;
        public bool StashedNoteMatches(string todaysTheoryId)   => HasStashedNote && StashedNoteTheoryId == todaysTheoryId;

        public event Action<CheatTool> OnToolUnlocked;
        public event Action OnInventoryChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        public void ResetAll(string startingSeat = "B2")
        {
            unlocked.Clear();
            AssignedSeatCode = startingSeat;
            DistractionCharges = 0;
            LunchMoney = 35;

            BottleBlockIndex = -1;
            LibraryBlockIndex1 = -1;
            LibraryBlockIndex2 = -1;
            HasMirror3Clue = false;

            KnowsTodaysTheory = false;
            CarriedBookTheoryId = "";
            CarriedNoteTheoryId = "";
            StashedBookTheoryId = "";
            UnderDeskBookTheoryId = "";
            BookPlantedDuringRush = false;
            StashedNoteTheoryId = "";
            RetrievedStashedBook = false;
            RetrievedStashedNote = false;

            BribedAnswerSeat = "";
            BribedAnswerName = "";
            BribedAnswerUsesLeft = 0;
            BribedTargetBetrayed = false;

            BribedDistractionSeat = "";
            BribedDistractionName = "";
            DistractionCue = DistractionCueKind.None;
            BribedDistractionFired = false;

            HasIceCream = false;
            SneezerSeat = "";
            SneezerName = "";

            TapCodeEnabled = false;
            TapCodeInverted = false;

            HasCarriedPhone = false;
            HasStashedPhone = false;
            PhoneConfiscatedAtDoor = false;
            PhoneBatteryAnswersLeft = 3;

            PlacedMirrorSeats.Clear();
            SpentMirrorSeats.Clear();
            ConfiscatedMirrorSeats.Clear();
            LoungeHints.Clear();
            LoungeHintQuestionIds.Clear();
            ActiveCarrySlot = CarrySlotKind.None;
            CribSheetSpent = false;
            UVCribSpent = false;
            UnderDeskBookSpent = false;
            UVCribWritten = false;
            UVCribBlocks.Clear();
            CatsFedThisRun.Clear();
            ExplorationCalmBonus = 0f;

            OnInventoryChanged?.Invoke();
        }

        public void SetupInstantExamKit(ExamPaperDeal deal)
        {
            ResetAll("B2");
            unlocked.Add(CheatTool.SeatingChartSwapped);
            if (deal != null)
            {
                unlocked.Add(CheatTool.LibraryRippedPage);
                LibraryBlockIndex1 = deal.LibraryBlockIndex1;
                KnowsTodaysTheory = true;
                StashedNoteTheoryId = deal.TheoryId;
            }
            OnInventoryChanged?.Invoke();
        }

        public void ResetExamConsumablesOnly()
        {
            DistractionCharges = Has(CheatTool.LoungePrankRemote) ? 2 : 0;
            RetrievedStashedBook = false;
            RetrievedStashedNote = false;
            BribedTargetBetrayed = false;
            BribedDistractionFired = false;
            BribedAnswerUsesLeft = string.IsNullOrEmpty(BribedAnswerSeat) ? 0 : 3;
            PhoneBatteryAnswersLeft = 3;
            CribSheetSpent = false;
            UVCribSpent = false;
            UnderDeskBookSpent = false;
            SpentMirrorSeats.Clear();
            ConfiscatedMirrorSeats.Clear();
        }

        public bool Has(CheatTool tool) => unlocked.Contains(tool);

        public bool Unlock(CheatTool tool)
        {
            if (!unlocked.Add(tool)) return false;
            if (tool == CheatTool.LoungePrankRemote) DistractionCharges = 2;
            OnToolUnlocked?.Invoke(tool);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void SetAssignedSeat(string seatCode)
        {
            if (string.IsNullOrEmpty(seatCode)) return;
            AssignedSeatCode = seatCode;
            unlocked.Add(CheatTool.SeatingChartSwapped);
            OnInventoryChanged?.Invoke();
        }

        /// <summary>
        /// Keeps bribed classmate, sneezer, and desk-mirror seat codes synced when the player
        /// swaps desks with a classmate (moving that classmate into oldPlayerSeat).
        /// </summary>
        public void RemapSeatOnPlayerSwap(string oldPlayerSeat, string newPlayerSeat)
        {
            if (string.IsNullOrEmpty(oldPlayerSeat) || string.IsNullOrEmpty(newPlayerSeat) || oldPlayerSeat == newPlayerSeat)
                return;

            if (BribedAnswerSeat == newPlayerSeat) BribedAnswerSeat = oldPlayerSeat;
            if (BribedDistractionSeat == newPlayerSeat) BribedDistractionSeat = oldPlayerSeat;
            if (SneezerSeat == newPlayerSeat) SneezerSeat = oldPlayerSeat;

            int mirrorIdx = PlacedMirrorSeats.IndexOf(newPlayerSeat);
            if (mirrorIdx >= 0)
            {
                ExamDeskMirrors.Remove(newPlayerSeat);
                if (!PlacedMirrorSeats.Contains(oldPlayerSeat))
                {
                    PlacedMirrorSeats[mirrorIdx] = oldPlayerSeat;
                    ExamDeskMirrors.Place(oldPlayerSeat);
                }
                else
                {
                    PlacedMirrorSeats.RemoveAt(mirrorIdx);
                }
            }
            OnInventoryChanged?.Invoke();
        }

        public bool SpendMoney(int cost)
        {
            if (LunchMoney < cost) return false;
            LunchMoney -= cost;
            OnInventoryChanged?.Invoke();
            return true;
        }

        // ===================== THEORY & STASH ACTIONS =====================

        public void LearnTodaysTheory()
        {
            if (KnowsTodaysTheory) return;
            KnowsTodaysTheory = true;
            OnInventoryChanged?.Invoke();
        }

        public void CarryBook(string theoryId)
        {
            if (string.IsNullOrEmpty(theoryId)) return;
            CarriedBookTheoryId = theoryId;
            ValidateCarrySlot(CarrySlotKind.Book);
            OnInventoryChanged?.Invoke();
        }

        public void CarryNote(string theoryId)
        {
            if (string.IsNullOrEmpty(theoryId)) return;
            CarriedNoteTheoryId = theoryId;
            ValidateCarrySlot(CarrySlotKind.Note);
            OnInventoryChanged?.Invoke();
        }

        public bool StashCarriedBook()
        {
            if (!HasCarriedBook) return false;
            StashedBookTheoryId = CarriedBookTheoryId;
            CarriedBookTheoryId = "";
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool StashCarriedNote()
        {
            if (!HasCarriedNote) return false;
            StashedNoteTheoryId = CarriedNoteTheoryId;
            CarriedNoteTheoryId = "";
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>Plant carried book/note during the 35s Bell Rush — immune to Bag Sweep!</summary>
        public bool PlantDuringBellRush()
        {
            bool planted = false;
            if (HasCarriedBook)
            {
                UnderDeskBookTheoryId = CarriedBookTheoryId;
                CarriedBookTheoryId = "";
                BookPlantedDuringRush = true;
                planted = true;
            }
            if (HasCarriedNote)
            {
                StashedNoteTheoryId = CarriedNoteTheoryId;
                CarriedNoteTheoryId = "";
                planted = true;
            }
            if (planted) OnInventoryChanged?.Invoke();
            return planted;
        }

        /// <summary>
        /// Called when entering Exam Hall. On Bag Sweep days, anything still CARRIED is confiscated!
        /// Items stashed in Washroom or planted during Bell Rush survive cleanly.
        /// </summary>
        public string SmuggleCarriedItemsIntoExam(bool isBagSweep)
        {
            List<string> seized = new List<string>();

            if (isBagSweep)
            {
                if (HasCarriedBook)
                {
                    CarriedBookTheoryId = "";
                    seized.Add("textbook");
                }
                if (HasCarriedPhone)
                {
                    HasCarriedPhone = false;
                    PhoneConfiscatedAtDoor = true;
                    seized.Add("smuggled phone");
                }
            }
            else
            {
                if (HasCarriedBook)
                {
                    UnderDeskBookTheoryId = CarriedBookTheoryId;
                    CarriedBookTheoryId = "";
                }
            }

            OnInventoryChanged?.Invoke();
            return seized.Count > 0 ? string.Join(" and ", seized) : "";
        }

        public void SmuggleCarriedBookToDesk()
        {
            bool bagSweep = GameFlowManager.Instance != null &&
                            GameFlowManager.Instance.TodayConfig != null &&
                            GameFlowManager.Instance.TodayConfig.HasNotice(DailyNoticeKind.BagSweep);
            SmuggleCarriedItemsIntoExam(bagSweep);
        }

        public void MarkBookRetrieved() { RetrievedStashedBook = true; OnInventoryChanged?.Invoke(); }
        public void MarkNoteRetrieved() { RetrievedStashedNote = true; OnInventoryChanged?.Invoke(); }
        public void ConfiscateUnderDeskBook() { UnderDeskBookTheoryId = ""; OnInventoryChanged?.Invoke(); }
        public void ClearCarriedBook()
        {
            if (string.IsNullOrEmpty(CarriedBookTheoryId)) return;
            CarriedBookTheoryId = "";
            OnInventoryChanged?.Invoke();
        }

        // ===================== PHONE ACTIONS =====================
        public void PickUpLostPhone()
        {
            HasCarriedPhone = true;
            ValidateCarrySlot(CarrySlotKind.Phone);
            OnInventoryChanged?.Invoke();
        }

        public bool StashPhoneInCistern()
        {
            if (!HasCarriedPhone) return false;
            HasCarriedPhone = false;
            HasStashedPhone = true;
            PhoneBatteryAnswersLeft = 3;
            Unlock(CheatTool.BathroomPhoneStashed);
            return true;
        }

        public bool ConsumePhoneBattery()
        {
            if (PhoneBatteryAnswersLeft <= 0) return false;
            PhoneBatteryAnswersLeft--;
            OnInventoryChanged?.Invoke();
            return true;
        }

        // ===================== SOCIAL CHEATS (BRIBE / DISTRACTION / SNEEZER / TAP CODE) =====================
        public void SetBribedAnswerTarget(string seat, string name)
        {
            BribedAnswerSeat = seat;
            BribedAnswerName = name;
            BribedAnswerUsesLeft = 3;
            BribedTargetBetrayed = false;
            Unlock(CheatTool.BribedGenius);
        }

        public bool ConsumeBribedAnswerUse()
        {
            if (BribedAnswerUsesLeft <= 0 || BribedTargetBetrayed) return false;
            BribedAnswerUsesLeft--;
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void MarkBribedTargetBetrayed()
        {
            BribedTargetBetrayed = true;
            BribedAnswerUsesLeft = 0;
            OnInventoryChanged?.Invoke();
        }

        public void SetBribedDistraction(string seat, string name, DistractionCueKind cue)
        {
            BribedDistractionSeat = seat;
            BribedDistractionName = name;
            DistractionCue = cue;
            BribedDistractionFired = false;
            Unlock(CheatTool.BribedDistractor);
        }

        public void MarkBribedDistractionFired()
        {
            BribedDistractionFired = true;
            OnInventoryChanged?.Invoke();
        }

        public void AcquireIceCream()
        {
            HasIceCream = true;
            ValidateCarrySlot(CarrySlotKind.IceCream);
            OnInventoryChanged?.Invoke();
        }

        public void RecruitSneezer(string seat, string name)
        {
            HasIceCream = false;
            SneezerSeat = seat;
            SneezerName = name;
            Unlock(CheatTool.RecruitedSneezer);
        }

        public void SetTapCode(bool inverted)
        {
            TapCodeEnabled = true;
            TapCodeInverted = inverted;
            Unlock(CheatTool.TapCodeAgreed);
        }

        // ===================== MIRRORS, LOUNGE HINTS, CATS =====================
        public bool ToggleMirrorOnSeat(string seatCode)
        {
            if (PlacedMirrorSeats.Contains(seatCode))
            {
                PlacedMirrorSeats.Remove(seatCode);
                OnInventoryChanged?.Invoke();
                return true;
            }
            if (PlacedMirrorSeats.Count >= 2 || seatCode == AssignedSeatCode) return false;
            PlacedMirrorSeats.Add(seatCode);
            Unlock(CheatTool.PlacedDesksMirror);
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void ConfiscateMirror(string seatCode)
        {
            if (PlacedMirrorSeats.Remove(seatCode))
            {
                ConfiscatedMirrorSeats.Add(seatCode);
                ExamDeskMirrors.Remove(seatCode);
                OnInventoryChanged?.Invoke();
            }
        }

        public void AddLoungeHints(List<string> hints, List<string> questionIds = null)
        {
            LoungeHints.Clear();
            if (hints != null) LoungeHints.AddRange(hints);

            LoungeHintQuestionIds.Clear();
            if (questionIds != null)
                foreach (string qid in questionIds)
                    if (!string.IsNullOrEmpty(qid)) LoungeHintQuestionIds.Add(qid);

            Unlock(CheatTool.LoungeHintsRead);
        }

        public bool IsCircledByTeacher(string questionId) =>
            !string.IsNullOrEmpty(questionId) && LoungeHintQuestionIds.Contains(questionId);

        public bool FeedCat(string catName)
        {
            if (!CatsFedThisRun.Add(catName)) return false;
            PermanentRecord.RecordCatFed();
            OnInventoryChanged?.Invoke();
            return true;
        }

        // ===================== LEGACY PREP FAVOR REWARDS =====================
        public void UnlockBottleReward(int blockIdx, bool earnedDryEarlyMirror3Clue)
        {
            BottleBlockIndex = blockIdx;
            if (earnedDryEarlyMirror3Clue) HasMirror3Clue = true;
            Unlock(CheatTool.Class102WaterBottle);
        }

        public void UnlockLibraryReward(int blockIdx1)
        {
            LibraryBlockIndex1 = blockIdx1;
            Unlock(CheatTool.LibraryRippedPage);
        }

        public void UnlockLibrarySecondBlock(int blockIdx2)
        {
            LibraryBlockIndex2 = blockIdx2;
            OnInventoryChanged?.Invoke();
        }

        public bool ConsumeDistractionCharge()
        {
            if (DistractionCharges <= 0) return false;
            DistractionCharges--;
            OnInventoryChanged?.Invoke();
            return true;
        }

        public int Count => unlocked.Count;

        public int FeaturedFavorsCompleted
        {
            get
            {
                int n = 0;
                if (Has(CheatTool.Class102WaterBottle)) n++;
                if (Has(CheatTool.LibraryRippedPage)) n++;
                if (Has(CheatTool.BribedGenius)) n++;
                if (Has(CheatTool.RecruitedSneezer)) n++;
                if (Has(CheatTool.BathroomPhoneStashed)) n++;
                if (Has(CheatTool.LoungeHintsRead)) n++;
                return n;
            }
        }

        public void AddExplorationCalmBonus(float fraction)
        {
            ExplorationCalmBonus = Mathf.Clamp(ExplorationCalmBonus + Mathf.Max(0f, fraction), 0f, 0.25f);
            OnInventoryChanged?.Invoke();
        }

        /// <summary>Calm nerves + each fed School Pet + water fountain/sink splash reduces Exam Stress / Suspicion!</summary>
        public float SuspicionMultiplier
        {
            get
            {
                float m = Has(CheatTool.WashroomCalmNerves) ? 0.72f : 1.0f;
                if (CatsFedCount > 0)
                    m *= Mathf.Max(0.45f, 1.0f - CatsFedCount * 0.18f);
                if (ExplorationCalmBonus > 0.001f)
                    m *= Mathf.Max(0.75f, 1.0f - ExplorationCalmBonus);
                return Mathf.Max(0.35f, m);
            }
        }
    }
}
