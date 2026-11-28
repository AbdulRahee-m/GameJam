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

        public string AssignedSeatCode { get; private set; } = "A1";
        public int DistractionCharges { get; private set; }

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

        public void ResetAll()
        {
            unlocked.Clear();
            AssignedSeatCode = "A1";
            DistractionCharges = 0;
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

        public bool ConsumeDistractionCharge()
        {
            if (DistractionCharges <= 0) return false;
            DistractionCharges--;
            OnInventoryChanged?.Invoke();
            return true;
        }

        public int MainObjectivesCompleted
        {
            get
            {
                int c = 0;
                if (Has(CheatTool.SeatingChartSwapped)) c++;
                if (Has(CheatTool.PrincipalExamPeek))   c++;
                if (Has(CheatTool.LibraryRippedPage))   c++;
                if (Has(CheatTool.ScienceLabUVInk))     c++;
                if (Has(CheatTool.LoungePrankRemote))   c++;
                if (Has(CheatTool.Class102WaterBottle)) c++;
                return c;
            }
        }

        public int TotalToolsUnlocked => unlocked.Count;

        public float SuspicionMultiplier => Has(CheatTool.WashroomCalmNerves) ? 0.75f : 1.0f;
    }
}
