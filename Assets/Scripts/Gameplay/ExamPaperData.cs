using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExamPanic.Gameplay
{
    public enum ExamScenarioKind
    {
        MixedPapers,
        SilentHall
    }

    public enum NeighborSourceSide
    {
        MayaRight,     // B3 (Maya) when at B2, or A2 (Sam) when at A1
        LeftNeighbor   // B1 (Kai) when at B2 (unavailable at A1 — wall!)
    }

    [Serializable]
    public class ExamQuestionItem
    {
        public string id;
        public string shapeWordTab;   // e.g. "Triangle · Diagram"
        public string shortPrompt;    // e.g. "3, 6, 12, ___"
        public string correctValue;   // e.g. "24"
        public string altA;
        public string altB;
        public string playerBox;      // "A", "B", or "C"
        public string neighborBox;    // "A", "B", or "C"
        public bool isSilentSection;  // Marked quiet section in Silent Hall
        public NeighborSourceSide primarySeatSource;
        public string clueText;       // Short truthful printed answer clue
    }

    [Serializable]
    public class ExamBlockState
    {
        public int blockIndex;        // 0..4 (each worth 20 marks)
        public ExamQuestionItem question;
        public float writtenMarks;    // 0..20 (actual score!)
        public float unwrittenMemory; // 0..(20 - writtenMarks)

        public float RemainingCapacity => Mathf.Max(0f, 20f - writtenMarks);
        public float RemainingMemorySpace => Mathf.Max(0f, RemainingCapacity - unwrittenMemory);
        public bool IsComplete => writtenMarks >= 19.99f;
    }

    /// <summary>
    /// Honest event ledger for the current run — every Report Card line is verified from real events.
    /// </summary>
    public class ExamEventLedger
    {
        public bool IsSchoolRun;
        public int RunSeed;
        public ExamScenarioKind Scenario;

        // Prep facts
        public bool SolvedKaiBottle;
        public bool BottleDryEarlyBonus;
        public int BottleBlockIndex = -1;
        public bool UsedBottleInk;

        public bool SolvedLibraryCart;
        public bool LibraryBonusSecondTrace;
        public int LibraryBlockIndex1 = -1;
        public int LibraryBlockIndex2 = -1;
        public bool UsedLibraryInk;

        public bool UsedPrincipalBonus;

        // Exam facts
        public float TimeToFirstInk = -1f;
        public bool HelpedKaiAtDesk;
        public int KaiRequestedBlock = -1;
        public bool UsedKaiDistraction;
        public bool TookWashroomPass;
        public bool ReadMirrorSlip1;
        public bool ReadMirrorSlip2;
        public bool ReturnedLateButClean;
        public float PassSecondsLeftOnReturn = -1f;
        public bool CaughtWithMirrorNote;
        public bool AbsentAtBell;
        public bool HandedInEarly;
        public int CloseCalls;
        public int TeacherWarnings;

        public string BuildTrueIncidentLine(bool passed, bool caught)
        {
            if (AbsentAtBell)
                return "Absent when papers were collected — never made it back from the corridor.";
            if (CaughtWithMirrorNote)
                return "Caught red-handed at the washroom mirror holding the unfolded answer slip.";
            if (caught)
                return "Pushed your luck one glance too far under the Invigilator's stare.";
            if (ReturnedLateButClean && passed)
                return "Overstayed the 30-second pass, hid the slip in time, and still passed!";
            if (TookWashroomPass && PassSecondsLeftOnReturn >= 0f && PassSecondsLeftOnReturn <= 4f)
                return $"Returned to your chair with {Mathf.CeilToInt(PassSecondsLeftOnReturn)}s left on the washroom pass!";
            if (UsedKaiDistraction && passed)
                return "Kai's pencil-case crash bought the exact opening that saved your exam.";
            if (UsedBottleInk && passed)
                return $"Kai's bottle label quietly saved Question {BottleBlockIndex + 1}.";
            if (UsedLibraryInk && passed)
                return $"The library bookmark tracing paid off on Question {LibraryBlockIndex1 + 1}.";
            if (HelpedKaiAtDesk && !UsedKaiDistraction)
                return "Helped Kai out mid-exam, but never even needed his pencil-case favor.";
            if (TookWashroomPass && !ReadMirrorSlip1)
                return "Took the washroom pass and came back empty-handed — pure nerve.";
            if (HandedInEarly && passed)
                return "Knew when to stop pushing your luck and handed the paper in cleanly.";
            return passed
                ? "Alternated sources cleanly from your seat and beat the clock."
                : "Ran short of verified answers before the final bell — try a riskier route next paper!";
        }
    }

    /// <summary>
    /// Deterministic seeded Exam Paper dealer.
    /// Deals 5 blocks (x20 marks = 100) from 6 authored questions, guaranteeing valid seated sources
    /// for both B2 and A1, plus truthful binding for Bottle, Library Crib, and Washroom Mirror Slips.
    /// </summary>
    public class ExamPaperDeal
    {
        public int Seed;
        public ExamScenarioKind Scenario;
        public ExamBlockState[] Blocks = new ExamBlockState[5];

        // Bound block indices (0..4) so every prep clue & mirror slip matches a REAL dealt question!
        public int BottleBlockIndex;
        public int LibraryBlockIndex1;
        public int LibraryBlockIndex2;
        public int MirrorSlip1BlockIndex;
        public int MirrorSlip2BlockIndex;

        // Prep puzzle deterministic variants bound to this seed
        public int BottleFoamPattern;  // 0 = early hiss after turn 1, 1 = late hiss after turn 2
        public int LibraryDealVariant; // 0 = Sequence (24), 1 = Quarter-Turn Angle (90°)

        public string ScenarioDisplayName => Scenario == ExamScenarioKind.MixedPapers ? "MIXED PAPERS" : "SILENT HALL";

        public static ExamPaperDeal Generate(int seed, ExamScenarioKind scenario, bool isSeatA1)
        {
            System.Random rng = new System.Random(seed);
            ExamPaperDeal deal = new ExamPaperDeal
            {
                Seed = seed,
                Scenario = scenario,
                BottleFoamPattern = rng.Next(0, 2),
                LibraryDealVariant = rng.Next(0, 2)
            };

            // 6 authored questions matching the worked examples in the build plan
            List<ExamQuestionItem> bank = new List<ExamQuestionItem>
            {
                new ExamQuestionItem
                {
                    id = "Q_SEQ",
                    shapeWordTab = "Triangle · Sequence",
                    shortPrompt = "3, 6, 12, ___",
                    correctValue = "24",
                    altA = "18",
                    altB = "36",
                    playerBox = "C",
                    neighborBox = "A",
                    clueText = "Triangles / 3, 6, 12 / 24"
                },
                new ExamQuestionItem
                {
                    id = "Q_ANGLE",
                    shapeWordTab = "Diamond · Angle",
                    shortPrompt = "Quarter-turn angle?",
                    correctValue = "90°",
                    altA = "45°",
                    altB = "180°",
                    playerBox = "B",
                    neighborBox = "C",
                    clueText = "Quarter-turn / 90°"
                },
                new ExamQuestionItem
                {
                    id = "Q_DIAG",
                    shapeWordTab = "Triangle · Diagram",
                    shortPrompt = "Missing circuit gate?",
                    correctValue = "AND",
                    altA = "NOR",
                    altB = "XOR",
                    playerBox = "A",
                    neighborBox = "B",
                    clueText = "Diagram / Gate = AND"
                },
                new ExamQuestionItem
                {
                    id = "Q_TABLE",
                    shapeWordTab = "Circle · Table",
                    shortPrompt = "Atomic mass of Mg?",
                    correctValue = "24.3",
                    altA = "12.0",
                    altB = "28.1",
                    playerBox = "B",
                    neighborBox = "A",
                    clueText = "Circle Table / Mg = 24.3"
                },
                new ExamQuestionItem
                {
                    id = "Q_FORM",
                    shapeWordTab = "Square · Formula",
                    shortPrompt = "Force = mass × ___",
                    correctValue = "a",
                    altA = "v²",
                    altB = "t",
                    playerBox = "C",
                    neighborBox = "B",
                    clueText = "Formula / F = m × a"
                },
                new ExamQuestionItem
                {
                    id = "Q_LOGIC",
                    shapeWordTab = "Star · Logic",
                    shortPrompt = "Prime after 13?",
                    correctValue = "17",
                    altA = "15",
                    altB = "19",
                    playerBox = "A",
                    neighborBox = "C",
                    clueText = "Star Logic / Prime = 17"
                }
            };

            // Keep both worked library questions (Q_SEQ and Q_ANGLE) guaranteed inside the 5 dealt blocks!
            ExamQuestionItem seqQ = bank[0];
            ExamQuestionItem angQ = bank[1];
            List<ExamQuestionItem> rest = bank.GetRange(2, bank.Count - 2);
            for (int i = rest.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (rest[i], rest[j]) = (rest[j], rest[i]);
            }

            // Pick 5 items: Block 0 is guaranteed friendly first teaching beat on MayaRight!
            List<ExamQuestionItem> chosen = new List<ExamQuestionItem> { seqQ, angQ, rest[0], rest[1], rest[2] };
            // Shuffle positions 1..4 for replay variety (keep Block 0 easy first read or rotate by variant)
            for (int i = 4; i > 1; i--)
            {
                int j = rng.Next(1, i + 1);
                (chosen[i], chosen[j]) = (chosen[j], chosen[i]);
            }

            for (int i = 0; i < 5; i++)
            {
                ExamQuestionItem q = chosen[i];
                // Block 0 is ALWAYS MayaRight (guaranteed first-10-seconds teaching beat!)
                // In MixedPapers at B2, Blocks 2 & 4 live on Kai's (Left) open sheet! At A1 (left wall), all blocks stay reachable on right neighbor!
                if (i == 0 || isSeatA1)
                    q.primarySeatSource = NeighborSourceSide.MayaRight;
                else if (scenario == ExamScenarioKind.MixedPapers)
                    q.primarySeatSource = (i == 2 || i == 4) ? NeighborSourceSide.LeftNeighbor : NeighborSourceSide.MayaRight;
                else
                    q.primarySeatSource = (i == 3) ? NeighborSourceSide.LeftNeighbor : NeighborSourceSide.MayaRight;

                // Silent Hall marks blocks 1 & 3 as Listening Section (paper rustle attracts wider teacher notice!)
                q.isSilentSection = (scenario == ExamScenarioKind.SilentHall) && (i == 1 || i == 3);

                deal.Blocks[i] = new ExamBlockState
                {
                    blockIndex = i,
                    question = q,
                    writtenMarks = 0f,
                    unwrittenMemory = 0f
                };
            }

            // Bind truthful rewards to exact dealt block indices!
            int seqIdx = FindBlockById(deal, "Q_SEQ");
            int angIdx = FindBlockById(deal, "Q_ANGLE");

            deal.LibraryBlockIndex1 = deal.LibraryDealVariant == 0 ? seqIdx : angIdx;
            deal.LibraryBlockIndex2 = deal.LibraryDealVariant == 0 ? angIdx : seqIdx;
            deal.BottleBlockIndex = 3; // Block 4 (e.g. "Kai's bottle saved question 4"!)
            if (deal.BottleBlockIndex == deal.LibraryBlockIndex1) deal.BottleBlockIndex = 2;

            deal.MirrorSlip1BlockIndex = 4; // Hard final block!
            deal.MirrorSlip2BlockIndex = 2; // Distinct second block on reverse / Mirror 3!
            if (deal.MirrorSlip2BlockIndex == deal.MirrorSlip1BlockIndex) deal.MirrorSlip2BlockIndex = 1;

            return deal;
        }

        private static int FindBlockById(ExamPaperDeal deal, string id)
        {
            for (int i = 0; i < deal.Blocks.Length; i++)
                if (deal.Blocks[i].question.id == id) return i;
            return 0;
        }

        public float TotalWrittenMarks
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < Blocks.Length; i++)
                    if (Blocks[i] != null) sum += Blocks[i].writtenMarks;
                return Mathf.Clamp(sum, 0f, 100f);
            }
        }
    }
}
