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
        LeftNeighbor   // B1 (Kai) when at B2 (unavailable at A1 - wall!)
    }

    [Serializable]
    public class ExamQuestionItem
    {
        public string id;
        public string shapeWordTab;   // e.g. "Curve - Constant"
        public string shortPrompt;    // e.g. "Bananstein Curvature Constant?"
        public string correctValue;   // e.g. "0.84 peels"
        public string altA;
        public string altB;
        public string playerBox;      // "A", "B", or "C"
        public string neighborBox;    // "A", "B", or "C"
        public bool isSilentSection;  // Marked quiet section in Silent Hall
        public NeighborSourceSide primarySeatSource;
        public string clueText;       // Short truthful printed answer clue

        /// <summary>
        /// The textbook passage covering this topic. It states the fact plainly, buried in prose,
        /// but never names a box letter. The player has to read it, hold the fact in their head,
        /// and tick the matching option themselves - the book grants no mechanical confirmation.
        /// </summary>
        public string bookPassage;

        /// <summary>
        /// Questions live in a cached static bank, and dealing mutates per-run fields
        /// (primarySeatSource, isSilentSection). Always deal clones or the bank rots.
        /// </summary>
        public ExamQuestionItem Clone()
        {
            return (ExamQuestionItem)MemberwiseClone();
        }

        public static readonly string[] Boxes = { "A", "B", "C" };

        /// <summary>
        /// What is printed in a given answer box on the PLAYER'S sheet. The correct value sits in
        /// playerBox; the two distractors fill the remaining boxes in A/B/C order. The neighbour's
        /// sheet puts the correct value in neighborBox instead, which is why copying a box LETTER
        /// off someone else's paper is useless - you have to read their actual answer.
        /// </summary>
        public string PlayerOptionForBox(string box)
        {
            if (box == playerBox) return correctValue;

            string firstOther = null;
            for (int i = 0; i < Boxes.Length; i++)
            {
                if (Boxes[i] == playerBox) continue;
                if (firstOther == null) { firstOther = Boxes[i]; continue; }
                return box == firstOther ? altA : altB;
            }
            return box == firstOther ? altA : altB;
        }
    }

    [Serializable]
    public class ExamBlockState
    {
        public int blockIndex;        // 0..BlockCount-1 (each worth MarksPerBlock)
        public ExamQuestionItem question;

        /// <summary>Marks actually earned: full marks for a correctly inked answer, otherwise zero.</summary>
        public float writtenMarks;

        /// <summary>
        /// How sure you are of this answer, 0..MarksPerBlock, built up by peeking or by a prepared
        /// source. At full confidence the paper UI confirms which box is right. It does NOT score
        /// anything on its own - you still have to tick a box and ink it.
        /// </summary>
        public float unwrittenMemory;

        /// <summary>Box ticked in the exam paper UI ("A"/"B"/"C"), or empty if unanswered.</summary>
        public string selectedBox = "";

        /// <summary>Box actually written on the sheet. Set only when a [SPACE] write completes.</summary>
        public string inkedBox = "";

        /// <summary>0..1 progress of the current [SPACE] write. Resets if interrupted.</summary>
        public float inkProgress;

        public float RemainingMemorySpace => Mathf.Max(0f, ExamPaperDeal.MarksPerBlock - unwrittenMemory);

        /// <summary>Peeked or sourced enough to be certain - the paper UI marks the right box.</summary>
        public bool IsAnswerKnown => unwrittenMemory >= ExamPaperDeal.MarksPerBlock * 0.95f;

        public bool HasSelection => !string.IsNullOrEmpty(selectedBox);
        public bool IsInked => !string.IsNullOrEmpty(inkedBox);

        /// <summary>A block is done once something is inked - right or wrong.</summary>
        public bool IsComplete => IsInked;

        public bool IsCorrect => IsInked && question != null && inkedBox == question.playerBox;

        /// <summary>True when a selection is ticked but not yet committed to the sheet.</summary>
        public bool NeedsWriting => HasSelection && !IsInked;

        public void CommitInk()
        {
            if (!HasSelection) return;
            inkedBox = selectedBox;
            inkProgress = 0f;
            writtenMarks = IsCorrect ? ExamPaperDeal.MarksPerBlock : 0f;
        }
    }

    /// <summary>
    /// How a prepared resource reached the player. Every dealt block has exactly one
    /// prepared route; peeking at a neighbour is the universal (risky) fallback.
    /// </summary>
    public enum PreparedSourceKind
    {
        None,
        KaiBottle,
        LibraryCrib,
        MirrorSlip,
        StashedTextbook,
        StashedNote
    }

    /// <summary>
    /// Honest event ledger for the current run - every Report Card line is verified from real events.
    /// </summary>
    public class ExamEventLedger
    {
        public bool IsSchoolRun;
        public int RunSeed;
        public ExamScenarioKind Scenario;

        // Theory-of-the-day facts
        public string TheoryId;
        public string TheoryDisplayName;
        public bool ReadExamSlip;          // learned today's theory from the teacher's desk
        public bool StashedCorrectBook;    // stashed the textbook matching today's theory
        public bool StashedWrongBook;      // stashed a book for the wrong theory (comedy!)
        public bool StashedCorrectNote;
        public bool UsedStashedBook;
        public bool UsedStashedNote;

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
        public bool BribedTheGenius;
        public bool RecruitedSneezer;

        // Exam facts
        public float TimeToFirstInk = -1f;
        public bool HelpedKaiAtDesk;
        public int KaiRequestedBlock = -1;
        public bool UsedKaiDistraction;
        public bool UsedSneezeDistraction;
        public bool UsedGeniusAnswer;

        /// <summary>A bribed classmate turned you in. Ends the run wherever it happens.</summary>
        public bool BetrayedByBribedClassmate;

        /// <summary>Found in the washroom with the phone out when the pass ran out.</summary>
        public bool CaughtWithPhone;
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
                return "Absent when papers were collected - never made it back from the corridor.";
            if (BetrayedByBribedClassmate)
                return "A classmate you bribed folded and reported you straight to the Invigilator.";
            if (CaughtWithPhone)
                return "Overstayed the washroom pass and got caught red-handed holding a smartphone.";
            if (CaughtWithMirrorNote)
                return "Caught red-handed at the washroom mirror holding the unfolded answer slip.";
            if (caught)
                return "Pushed your luck one glance too far under the Invigilator's stare.";
            if (StashedWrongBook && !StashedCorrectBook)
                return $"Hid the wrong textbook entirely - today's paper was {TheoryDisplayName}.";
            if (!ReadExamSlip && !passed)
                return "Never checked the teacher's desk slip, so you prepared for the wrong subject.";
            if (ReturnedLateButClean && passed)
                return "Overstayed the 30-second pass, hid the slip in time, and still passed!";
            if (TookWashroomPass && PassSecondsLeftOnReturn >= 0f && PassSecondsLeftOnReturn <= 4f)
                return $"Returned to your chair with {Mathf.CeilToInt(PassSecondsLeftOnReturn)}s left on the washroom pass!";
            if (UsedStashedBook && passed)
                return $"The textbook you taped under the desk carried you through {TheoryDisplayName}.";
            if (UsedGeniusAnswer && passed)
                return "The bribe paid for itself - the genius answered everything that mattered.";
            if (UsedSneezeDistraction && passed)
                return "A single well-timed sneeze bought the window that saved your paper.";
            if (UsedKaiDistraction && passed)
                return "Kai's pencil-case crash bought the exact opening that saved your exam.";
            if (UsedBottleInk && passed)
                return $"Kai's bottle label quietly saved Question {BottleBlockIndex + 1}.";
            if (UsedLibraryInk && passed)
                return $"The library bookmark tracing paid off on Question {LibraryBlockIndex1 + 1}.";
            if (HelpedKaiAtDesk && !UsedKaiDistraction)
                return "Helped Kai out mid-exam, but never even needed his pencil-case favor.";
            if (TookWashroomPass && !ReadMirrorSlip1)
                return "Took the washroom pass and came back empty-handed - pure nerve.";
            if (HandedInEarly && passed)
                return "Knew when to stop pushing your luck and handed the paper in cleanly.";
            return passed
                ? "Alternated sources cleanly from your seat and beat the clock."
                : "Ran short of verified answers before the final bell - try a riskier route next paper!";
        }
    }

    /// <summary>
    /// Deterministic seeded Exam Paper dealer.
    ///
    /// Each run picks ONE theory from the seed and deals 8 of that theory's 10 questions
    /// across 8 blocks worth 12.5 marks each (100 total). Every block is bound to exactly
    /// one prepared source, so a fully prepared player has a legitimate route to 100 and an
    /// unprepared one must peek for all of it.
    /// </summary>
    public class ExamPaperDeal
    {
        public const int BlockCount = 8;
        public const float MarksPerBlock = 100f / BlockCount; // 12.5

        // ==================== GRADING ====================
        // One home for the whole grade curve. The HUD preview, the report card and the Permanent
        // Record all read these, so they cannot drift apart.
        //
        // Every boundary except the fail ceiling sits on a whole-question total, so the gap to the
        // next grade always reads as "one more answer" rather than an arbitrary percentage:
        //
        //   3 of 8 = 37.5  F        6 of 8 = 75.0  B
        //   4 of 8 = 50.0  C        7 of 8 = 87.5  A
        //   5 of 8 = 62.5  B        8 of 8 = 100   S (clean) / A (with a warning)

        /// <summary>This many marks or fewer is an F. You must beat it, not match it.</summary>
        public const float FailCeilingMarks = 45f;

        public const float GradeBMinMarks = 62.5f;  // 5 of 8
        public const float GradeAMinMarks = 87.5f;  // 7 of 8
        public const float GradeSMinMarks = 99.9f;  // all 8, and not a single warning

        public static bool IsPassingScore(float marks) => marks > FailCeilingMarks;

        /// <summary>
        /// The letter for a score on its own terms. Getting caught, missing the bell or being absent
        /// is an F regardless of marks, and those are decided by the caller.
        /// </summary>
        public static string GradeLetterForScore(float marks, int warnings)
        {
            if (!IsPassingScore(marks)) return "F";
            if (marks >= GradeSMinMarks && warnings == 0) return "S";
            if (marks >= GradeAMinMarks) return "A";
            if (marks >= GradeBMinMarks) return "B";
            return "C";
        }

        /// <summary>Marks still needed to climb out of an F. Always at least 1.</summary>
        public static int MarksNeededToPass(float marks) =>
            Mathf.Max(1, Mathf.FloorToInt(FailCeilingMarks - marks) + 1);

        public int Seed;
        public ExamScenarioKind Scenario;
        public ExamBlockState[] Blocks = new ExamBlockState[BlockCount];

        public ExamTheory Theory;
        public string TheoryId => Theory != null ? Theory.id : "";
        public string TheoryDisplayName => Theory != null ? Theory.displayName : "UNKNOWN PAPER";

        // Bound block indices so every prep clue, slip and stash matches a REAL dealt question!
        public int BottleBlockIndex;
        public int LibraryBlockIndex1;
        public int LibraryBlockIndex2;
        public int MirrorSlip1BlockIndex;
        public int MirrorSlip2BlockIndex;
        public int BookBlockIndex1;   // stashed textbook covers two questions
        public int BookBlockIndex2;
        public int NoteBlockIndex;    // stashed note covers one

        // Prep puzzle deterministic variants bound to this seed
        public int BottleFoamPattern;  // 0 = early hiss after turn 1, 1 = late hiss after turn 2
        public int LibraryDealVariant; // 0 / 1 presentation variant

        public string ScenarioDisplayName => Scenario == ExamScenarioKind.MixedPapers ? "MIXED PAPERS" : "SILENT HALL";

        /// <summary>
        /// Deal a paper. <paramref name="forceTheoryId"/> pins the theory when the caller has
        /// already decided it — the run picks once per exam day so that re-dealing the same seed
        /// (a Retry, or the regeneration at the bell) always reproduces the same paper.
        /// </summary>
        public static ExamPaperDeal Generate(int seed, ExamScenarioKind scenario, bool isSeatA1,
                                             string forceTheoryId = null)
        {
            System.Random rng = new System.Random(seed);

            // Drawn either way, so pinning the theory never shifts the question shuffle below it.
            ExamTheory theory = ExamTheoryBank.All[rng.Next(0, ExamTheoryBank.All.Count)];
            if (!string.IsNullOrEmpty(forceTheoryId))
            {
                ExamTheory forced = ExamTheoryBank.ById(forceTheoryId);
                if (forced != null) theory = forced;
            }

            ExamPaperDeal deal = new ExamPaperDeal
            {
                Seed = seed,
                Scenario = scenario,
                Theory = theory,
                BottleFoamPattern = rng.Next(0, 2),
                LibraryDealVariant = rng.Next(0, 2)
            };

            // Clone the theory's 10 questions, shuffle, and deal the first BlockCount of them.
            List<ExamQuestionItem> pool = new List<ExamQuestionItem>(theory.questions.Length);
            foreach (ExamQuestionItem src in theory.questions) pool.Add(src.Clone());
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            for (int i = 0; i < BlockCount; i++)
            {
                ExamQuestionItem q = pool[i];

                // Block 0 is ALWAYS MayaRight (guaranteed first-10-seconds teaching beat!)
                // At A1 the left side is a wall, so everything stays on the right neighbour.
                if (i == 0 || isSeatA1)
                    q.primarySeatSource = NeighborSourceSide.MayaRight;
                else if (scenario == ExamScenarioKind.MixedPapers)
                    q.primarySeatSource = (i % 2 == 0) ? NeighborSourceSide.LeftNeighbor : NeighborSourceSide.MayaRight;
                else
                    q.primarySeatSource = (i == 3 || i == 6) ? NeighborSourceSide.LeftNeighbor : NeighborSourceSide.MayaRight;

                // Silent Hall marks a third of the paper as Listening Section
                // (paper rustle attracts wider teacher notice!)
                q.isSilentSection = (scenario == ExamScenarioKind.SilentHall) && (i == 1 || i == 4 || i == 7);

                deal.Blocks[i] = new ExamBlockState
                {
                    blockIndex = i,
                    question = q,
                    writtenMarks = 0f,
                    unwrittenMemory = 0f
                };
            }

            // Give every block exactly one prepared route by dealing a shuffled index pool.
            List<int> slots = new List<int>(BlockCount);
            for (int i = 0; i < BlockCount; i++) slots.Add(i);
            for (int i = slots.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                (slots[i], slots[j]) = (slots[j], slots[i]);
            }

            deal.BottleBlockIndex      = slots[0];
            deal.LibraryBlockIndex1    = slots[1];
            deal.LibraryBlockIndex2    = slots[2];
            deal.MirrorSlip1BlockIndex = slots[3];
            deal.MirrorSlip2BlockIndex = slots[4];
            deal.BookBlockIndex1       = slots[5];
            deal.BookBlockIndex2       = slots[6];
            deal.NoteBlockIndex        = slots[7];

            return deal;
        }

        public ExamBlockState BlockAt(int index)
        {
            if (index < 0 || index >= BlockCount) return null;
            return Blocks[index];
        }

        /// <summary>Which prepared resource answers this block, for honest HUD and report lines.</summary>
        public PreparedSourceKind SourceFor(int index)
        {
            if (index == BottleBlockIndex) return PreparedSourceKind.KaiBottle;
            if (index == LibraryBlockIndex1 || index == LibraryBlockIndex2) return PreparedSourceKind.LibraryCrib;
            if (index == MirrorSlip1BlockIndex || index == MirrorSlip2BlockIndex) return PreparedSourceKind.MirrorSlip;
            if (index == BookBlockIndex1 || index == BookBlockIndex2) return PreparedSourceKind.StashedTextbook;
            if (index == NoteBlockIndex) return PreparedSourceKind.StashedNote;
            return PreparedSourceKind.None;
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
