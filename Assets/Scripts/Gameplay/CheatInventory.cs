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
        // Methods carried over from the original 48-hour plan
        BribedGenius,      // paid off the smartest student; they answer for you mid-exam
        RecruitedSneezer   // recruited a student to sneeze on cue, distracting the invigilator
    }

    public class CheatInventory : MonoBehaviour
    {
        public static CheatInventory Instance { get; private set; }

        private readonly HashSet<CheatTool> unlocked = new HashSet<CheatTool>();

        public string AssignedSeatCode { get; private set; } = "B2";
        public int DistractionCharges { get; private set; }

        // Exact bound exam blocks (0..BlockCount-1) for truthful prep rewards!
        public int BottleBlockIndex { get; private set; } = -1;
        public int LibraryBlockIndex1 { get; private set; } = -1;
        public int LibraryBlockIndex2 { get; private set; } = -1;
        public bool HasMirror3Clue { get; private set; }

        // ===================== THEORY OF THE DAY =====================
        // Each run is ONE theory. The teacher's desk slip reveals which. Only the textbook and
        // note belonging to THAT theory are worth carrying, stashing, and retrieving.

        /// <summary>True once the player has read the exam slip on the Class 102 teacher's desk.</summary>
        public bool KnowsTodaysTheory { get; private set; }

        /// <summary>Theory id of the book currently in hand (empty if none). May be the WRONG theory!</summary>
        public string CarriedBookTheoryId { get; private set; } = "";
        public string CarriedNoteTheoryId { get; private set; } = "";

        /// <summary>Theory id of what is hidden in the washroom, retrievable during the exam pass.</summary>
        public string StashedBookTheoryId { get; private set; } = "";
        public string StashedNoteTheoryId { get; private set; } = "";

        /// <summary>
        /// Theory id of the book taped under the exam desk. You get this by simply still CARRYING
        /// the book when the bell rings instead of stashing it in the washroom: fast to reach in
        /// your seat, but reading it there is in full view of the invigilator.
        /// </summary>
        public string UnderDeskBookTheoryId { get; private set; } = "";

        public bool RetrievedStashedBook { get; private set; }
        public bool RetrievedStashedNote { get; private set; }

        public bool HasUnderDeskBook => !string.IsNullOrEmpty(UnderDeskBookTheoryId);

        public bool HasCarriedBook => !string.IsNullOrEmpty(CarriedBookTheoryId);
        public bool HasCarriedNote => !string.IsNullOrEmpty(CarriedNoteTheoryId);
        public bool HasStashedBook => !string.IsNullOrEmpty(StashedBookTheoryId);
        public bool HasStashedNote => !string.IsNullOrEmpty(StashedNoteTheoryId);

        /// <summary>
        /// Called as the exam begins: a book still in your hands gets smuggled in and taped under
        /// the desk. Stash it in the washroom instead and this stays empty - that is the whole
        /// risk trade, decided before the bell rather than during the exam.
        /// </summary>
        public void SmuggleCarriedBookToDesk()
        {
            if (!HasCarriedBook) return;
            UnderDeskBookTheoryId = CarriedBookTheoryId;
            CarriedBookTheoryId = "";
            OnInventoryChanged?.Invoke();
        }

        public bool UnderDeskBookMatches(string todaysTheoryId) =>
            HasUnderDeskBook && UnderDeskBookTheoryId == todaysTheoryId;

        public bool StashedBookMatches(string todaysTheoryId) =>
            HasStashedBook && StashedBookTheoryId == todaysTheoryId;
        public bool StashedNoteMatches(string todaysTheoryId) =>
            HasStashedNote && StashedNoteTheoryId == todaysTheoryId;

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
            BottleBlockIndex = -1;
            LibraryBlockIndex1 = -1;
            LibraryBlockIndex2 = -1;
            HasMirror3Clue = false;

            KnowsTodaysTheory = false;
            CarriedBookTheoryId = "";
            CarriedNoteTheoryId = "";
            StashedBookTheoryId = "";
            UnderDeskBookTheoryId = "";
            StashedNoteTheoryId = "";
            RetrievedStashedBook = false;
            RetrievedStashedNote = false;

            OnInventoryChanged?.Invoke();
        }

        /// <summary>
        /// Instant "Sit the exam" starting kit: Seat B2 beside Maya and Kai, NO cabinet remote
        /// (so earning Kai's pencil-case favor matters), and standard Mirror-2 washroom slip.
        /// The instant run skips Prep entirely, so the player is handed the theory knowledge and a
        /// correctly stashed note - otherwise those systems would be dead weight in this mode.
        /// </summary>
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
            OnInventoryChanged?.Invoke();
        }

        public bool Has(CheatTool tool) => unlocked.Contains(tool);

        public bool Unlock(CheatTool tool)
        {
            if (!unlocked.Add(tool)) return false;

            if (tool == CheatTool.SeatingChartSwapped)
                AssignedSeatCode = "B2";
            else if (tool == CheatTool.LoungePrankRemote)
                DistractionCharges = 2;

            OnToolUnlocked?.Invoke(tool);
            OnInventoryChanged?.Invoke();
            return true;
        }

        // ===================== THEORY ACTIONS =====================

        /// <summary>Reading the teacher's desk slip reveals which theory today's paper is drawn from.</summary>
        public void LearnTodaysTheory()
        {
            if (KnowsTodaysTheory) return;
            KnowsTodaysTheory = true;
            OnInventoryChanged?.Invoke();
        }

        /// <summary>Pick up a textbook. theoryId may NOT be today's - picking wrong is a real failure state.</summary>
        public void CarryBook(string theoryId)
        {
            CarriedBookTheoryId = theoryId ?? "";
            OnInventoryChanged?.Invoke();
        }

        public void CarryNote(string theoryId)
        {
            CarriedNoteTheoryId = theoryId ?? "";
            OnInventoryChanged?.Invoke();
        }

        /// <summary>Hide the carried book at a washroom spot. Returns false if nothing is carried.</summary>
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

        public void MarkBookRetrieved()
        {
            RetrievedStashedBook = true;
            OnInventoryChanged?.Invoke();
        }

        public void MarkNoteRetrieved()
        {
            RetrievedStashedNote = true;
            OnInventoryChanged?.Invoke();
        }

        public void UnlockBottleReward(int blockIdx, bool dryEarlyMirror3Clue)
        {
            BottleBlockIndex = blockIdx;
            if (dryEarlyMirror3Clue) HasMirror3Clue = true;
            if (!unlocked.Contains(CheatTool.Class102WaterBottle))
            {
                unlocked.Add(CheatTool.Class102WaterBottle);
                OnToolUnlocked?.Invoke(CheatTool.Class102WaterBottle);
            }
            OnInventoryChanged?.Invoke();
        }

        public void UnlockLibraryReward(int blockIdx1)
        {
            LibraryBlockIndex1 = blockIdx1;
            if (!unlocked.Contains(CheatTool.LibraryRippedPage))
            {
                unlocked.Add(CheatTool.LibraryRippedPage);
                OnToolUnlocked?.Invoke(CheatTool.LibraryRippedPage);
            }
            OnInventoryChanged?.Invoke();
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

        public int FeaturedFavorsCompleted
        {
            get
            {
                int c = 0;
                if (Has(CheatTool.Class102WaterBottle)) c++;
                if (Has(CheatTool.LibraryRippedPage))   c++;
                if (Has(CheatTool.BribedGenius))        c++;
                if (Has(CheatTool.RecruitedSneezer))    c++;
                if (HasStashedBook)                     c++;
                if (HasStashedNote)                     c++;
                return c;
            }
        }

        public int MainObjectivesCompleted => FeaturedFavorsCompleted;
        public int TotalToolsUnlocked => unlocked.Count;
        public float SuspicionMultiplier => Has(CheatTool.WashroomCalmNerves) ? 0.75f : 1.0f;
    }
}
