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
        WashroomCalmNerves
    }

    public class CheatInventory : MonoBehaviour
    {
        public static CheatInventory Instance { get; private set; }

        private readonly HashSet<CheatTool> unlocked = new HashSet<CheatTool>();

        public string AssignedSeatCode { get; private set; } = "B2";
        public int DistractionCharges { get; private set; }

        // Exact bound exam blocks (0..4) for truthful prep rewards!
        public int BottleBlockIndex { get; private set; } = -1;
        public int LibraryBlockIndex1 { get; private set; } = -1;
        public int LibraryBlockIndex2 { get; private set; } = -1;
        public bool HasMirror3Clue { get; private set; }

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
            OnInventoryChanged?.Invoke();
        }

        /// <summary>
        /// Instant "Sit the exam" starting kit: Seat B2 beside Maya & Kai,
        /// NO cabinet remote (so earning Kai's pencil-case favor matters!),
        /// and standard Mirror-2 washroom slip available!
        /// </summary>
        public void SetupInstantExamKit(ExamPaperDeal deal)
        {
            ResetAll("B2");
            unlocked.Add(CheatTool.SeatingChartSwapped);
            // Give player the library crib bound to Block 1 so Silent Hall noise choices matter too!
            if (deal != null)
            {
                unlocked.Add(CheatTool.LibraryRippedPage);
                LibraryBlockIndex1 = deal.LibraryBlockIndex1;
            }
            OnInventoryChanged?.Invoke();
        }

        public void ResetExamConsumablesOnly()
        {
            DistractionCharges = Has(CheatTool.LoungePrankRemote) ? 2 : 0;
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
                return c;
            }
        }

        public int MainObjectivesCompleted => FeaturedFavorsCompleted;
        public int TotalToolsUnlocked => unlocked.Count;
        public float SuspicionMultiplier => Has(CheatTool.WashroomCalmNerves) ? 0.75f : 1.0f;
    }
}
