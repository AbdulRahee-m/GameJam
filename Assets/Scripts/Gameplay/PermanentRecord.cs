using System.Collections.Generic;
using UnityEngine;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Persistent PlayerPrefs record across runs so every Exam Day matters.
    /// Tracks Exam Day #N, best score/grade, win streak, cats befriended, and highest bell bonus.
    /// </summary>
    public static class PermanentRecord
    {
        private const string KeyTotalRuns    = "EP_TotalRuns";
        private const string KeyPasses       = "EP_TotalPasses";
        private const string KeyStreak       = "EP_WinStreak";
        private const string KeyBestStreak   = "EP_BestWinStreak";
        private const string KeyBestScore    = "EP_BestScore";
        private const string KeyBestGrade    = "EP_BestGrade";
        private const string KeyCatsFedTotal = "EP_CatsFedTotal";
        private const string KeyDisqualified = "EP_Disqualifications";

        // Session-scoped Exam Day counter: EVERY fresh game launch / restart begins cleanly on Day #1,
        // then advances Day #1 -> Day #2 -> Day #3 within the session when moving to the Next Exam Day!
        private static int sessionExamDay = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSessionOnAppLaunch()
        {
            sessionExamDay = 1;
        }

        public static int ExamDayNumber => Mathf.Max(1, sessionExamDay);
        public static int TotalRuns     => PlayerPrefs.GetInt(KeyTotalRuns, 0);
        public static int TotalPasses   => PlayerPrefs.GetInt(KeyPasses, 0);
        public static int WinStreak     => PlayerPrefs.GetInt(KeyStreak, 0);
        public static int BestStreak    => PlayerPrefs.GetInt(KeyBestStreak, 0);
        public static int BestScore     => PlayerPrefs.GetInt(KeyBestScore, 0);
        public static string BestGrade  => PlayerPrefs.GetString(KeyBestGrade, "—");
        public static int CatsFedTotal  => PlayerPrefs.GetInt(KeyCatsFedTotal, 0);

        /// <summary>Lifetime count of runs that ended in disqualification. Worn as a badge.</summary>
        public static int Disqualifications => PlayerPrefs.GetInt(KeyDisqualified, 0);

        public static void ResetSessionDay()
        {
            sessionExamDay = 1;
            sessionTheories.Clear();
            LastTheorySat = "";
        }

        // ===================== THEORIES SAT THIS SESSION =====================
        // A playthrough is three exam days. Drawing the same absurd subject twice in three days
        // wastes a fifth of the content and makes day two read as a repeat of day one, so a theory
        // is retired for the rest of the session once it has been set.

        private static readonly List<string> sessionTheories = new List<string>();

        public static IReadOnlyList<string> TheoriesSatThisSession => sessionTheories;

        /// <summary>Yesterday's subject. Past five days this is the only thing still barred.</summary>
        public static string LastTheorySat { get; private set; } = "";

        // ===================== GAME MODE =====================
        // Three Days is the intended arc: sit three papers, graduate or do not. Endless keeps
        // dealing them. Stored as a preference so the menu opens on whatever you played last.

        private const string KeyEndless = "EP_EndlessMode";

        public static bool EndlessMode
        {
            get => PlayerPrefs.GetInt(KeyEndless, 0) == 1;
            set { PlayerPrefs.SetInt(KeyEndless, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>The last exam day of a Three Day run. Endless never reaches it.</summary>
        public const int FinalExamDay = 3;

        public static bool IsFinalDay => !EndlessMode && ExamDayNumber >= FinalExamDay;

        public static bool HasSatTheory(string theoryId) =>
            !string.IsNullOrEmpty(theoryId) && sessionTheories.Contains(theoryId);

        public static void NoteTheorySat(string theoryId)
        {
            if (string.IsNullOrEmpty(theoryId)) return;
            if (!sessionTheories.Contains(theoryId)) sessionTheories.Add(theoryId);
            LastTheorySat = theoryId;
        }

        public static void AdvanceToNextExamDay()
        {
            sessionExamDay = Mathf.Max(1, sessionExamDay + 1);
        }

        public static void RecordRunCompleted(ExamRunSummary summary, string gradeLetter)
        {
            int runs = TotalRuns + 1;
            PlayerPrefs.SetInt(KeyTotalRuns, runs);

            if (summary.Passed)
            {
                PlayerPrefs.SetInt(KeyPasses, TotalPasses + 1);
                int streak = WinStreak + 1;
                PlayerPrefs.SetInt(KeyStreak, streak);
                if (streak > BestStreak) PlayerPrefs.SetInt(KeyBestStreak, streak);
            }
            else
            {
                PlayerPrefs.SetInt(KeyStreak, 0);
            }

            // Failing the paper and being thrown out of it are not the same thing.
            if (summary.Disqualified)
                PlayerPrefs.SetInt(KeyDisqualified, Disqualifications + 1);

            int rounded = Mathf.RoundToInt(summary.FinalScorePercent);
            if (rounded > BestScore)
                PlayerPrefs.SetInt(KeyBestScore, rounded);

            if (GradeRank(gradeLetter) > GradeRank(BestGrade))
                PlayerPrefs.SetString(KeyBestGrade, gradeLetter);

            PlayerPrefs.Save();
        }

        public static void RecordCatFed()
        {
            PlayerPrefs.SetInt(KeyCatsFedTotal, CatsFedTotal + 1);
            PlayerPrefs.Save();
        }

        public static string GetStartMenuSummaryLine()
        {
            if (TotalRuns <= 0)
                return $"EXAM DAY #{ExamDayNumber}  ·  Fresh transcript";

            string dq = Disqualifications > 0 ? $"  ·  Disqualified {Disqualifications}x" : "";
            return $"EXAM DAY #{ExamDayNumber}  ·  Best {BestGrade} ({BestScore}/100)  ·  Streak {WinStreak}{dq}  ·  Cats fed {CatsFedTotal}";
        }

        private static int GradeRank(string g)
        {
            return g switch
            {
                "S" => 5,
                "A" => 4,
                "B" => 3,
                "C" => 2,
                "F" => 1,
                _ => 0
            };
        }
    }
}
