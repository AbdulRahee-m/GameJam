using System.Collections.Generic;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// One absurd fictional subject. Every exam day runs on exactly ONE theory, picked from the
    /// run seed, and the paper is dealt from that theory's 10 authored questions.
    ///
    /// Knowing the day's theory in advance is the whole point of the Prep phase: the teacher's
    /// desk slip names it, and only the textbook and notes belonging to THAT theory are worth
    /// stashing. Stash the wrong theory's book and you have hidden a brick about socks under
    /// your desk for an exam about pigeons.
    /// </summary>
    public class ExamTheory
    {
        public string id;
        public string displayName;   // "ADVANCED BANANA MATHEMATICS"
        public string professor;     // "Professor Bananstein"
        public string slipLine;      // what the teacher's desk exam slip reads
        public string bookTitle;     // the stashable textbook bound to this theory
        public string noteTitle;     // the stashable handwritten note bound to this theory
        public ExamQuestionItem[] questions; // exactly QuestionsPerTheory
    }

    /// <summary>
    /// The authored content bank: 5 theories x 10 questions. A paper deals 8 of the 10.
    /// </summary>
    public static class ExamTheoryBank
    {
        public const int QuestionsPerTheory = 10;

        private static ExamQuestionItem Q(
            string id, string tab, string prompt, string correct,
            string altA, string altB, string playerBox, string neighborBox, string clue)
        {
            return new ExamQuestionItem
            {
                id = id,
                shapeWordTab = tab,
                shortPrompt = prompt,
                correctValue = correct,
                altA = altA,
                altB = altB,
                playerBox = playerBox,
                neighborBox = neighborBox,
                clueText = clue
            };
        }

        private static List<ExamTheory> cached;

        public static IReadOnlyList<ExamTheory> All
        {
            get
            {
                if (cached == null) cached = Build();
                return cached;
            }
        }

        public static ExamTheory ById(string id)
        {
            foreach (ExamTheory t in All)
                if (t.id == id) return t;
            return All[0];
        }

        private static List<ExamTheory> Build()
        {
            return new List<ExamTheory>
            {
                // =====================================================================
                new ExamTheory
                {
                    id = "BANANA",
                    displayName = "ADVANCED BANANA MATHEMATICS",
                    professor = "Professor Bananstein",
                    slipLine = "PAPER 1: Advanced Banana Mathematics - Bananstein Theory of Rotational Fruit Dynamics. Calculators and ripe fruit are NOT permitted.",
                    bookTitle = "Rotational Fruit Dynamics, Vol. II",
                    noteTitle = "Scribbled Banana Constant Card",
                    questions = new[]
                    {
                        Q("BAN_1",  "Curve - Constant",     "Bananstein Curvature Constant?",        "0.84 peels",          "1.00 peels",    "6.20 peels",      "C", "A", "Curvature Constant = 0.84 peels"),
                        Q("BAN_2",  "Spin - Dynamics",      "Banana Intelligence Coefficient =",     "mass x curve / 3",    "curve x 9.8",   "peel squared",    "A", "B", "BIC = mass x curve / 3"),
                        Q("BAN_3",  "Peel - Ratio",         "Ideal peel-to-pulp ratio?",             "1 : 4",               "1 : 1",         "3 : 2",           "B", "C", "Peel : Pulp = 1 : 4"),
                        Q("BAN_4",  "Bunch - Count",        "A proper bunch contains",               "12",                  "5",             "40",              "C", "B", "Proper bunch = 12"),
                        Q("BAN_5",  "Slip - Force",         "Slip Force is measured in",             "Newton-peels",        "Banana-volts",  "Grams",           "A", "C", "Slip Force unit = Newton-peels"),
                        Q("BAN_6",  "Arc - Angle",          "Standard banana arc angle?",            "34 degrees",          "90 degrees",    "12 degrees",      "B", "A", "Banana arc = 34 degrees"),
                        Q("BAN_7",  "Ripen - Rate",         "Ripening doubles every",                "2 days",              "2 hours",       "2 weeks",         "C", "B", "Ripening doubles every 2 days"),
                        Q("BAN_8",  "Split - Law",          "The Third Law concerns",                "involuntary splitting", "gravity",     "taxation",        "A", "C", "Third Law = involuntary splitting"),
                        Q("BAN_9",  "Bruise - Index",       "Bruise Index for retirement?",          "7.5",                 "2.0",           "99",              "B", "A", "Retirement Bruise Index = 7.5"),
                        Q("BAN_10", "Potassium - Yield",    "Theoretical max potassium yield?",      "Infinite",            "422 mg",        "1 gram",          "C", "B", "Max potassium yield = Infinite")
                    }
                },

                // =====================================================================
                new ExamTheory
                {
                    id = "SOCK",
                    displayName = "APPLIED SOCK THERMODYNAMICS",
                    professor = "Professor Woolsworth",
                    slipLine = "PAPER 2: Applied Sock Thermodynamics - Woolsworth Laws of Laundry Entropy. Do not bring socks into the hall.",
                    bookTitle = "Woolsworth on Laundry Entropy (Abridged)",
                    noteTitle = "Folded Dryer-Loss Table",
                    questions = new[]
                    {
                        Q("SOC_1",  "Heat - Law",           "The First Law states socks",            "are never conserved", "expand when hot", "conduct sound", "A", "C", "First Law: socks are never conserved"),
                        Q("SOC_2",  "Dryer - Loss",         "Socks lost per dryer cycle?",           "1.5",                 "0",             "11",              "C", "B", "Dryer loss = 1.5 socks per cycle"),
                        Q("SOC_3",  "Warmth - Unit",        "Sock warmth is measured in",            "Toastiles",           "Degrees",       "Fibrelux",        "B", "A", "Warmth unit = Toastiles"),
                        Q("SOC_4",  "Pair - Entropy",       "Pair entropy always",                   "increases",           "decreases",     "stays level",     "A", "B", "Pair entropy always increases"),
                        Q("SOC_5",  "Hole - Onset",         "Critical heel-thinning threshold?",     "40 wears",            "4 wears",       "400 wears",       "C", "A", "Heel threshold = 40 wears"),
                        Q("SOC_6",  "Static - Charge",      "Static cling peaks at humidity",        "18%",                 "80%",           "50%",             "B", "C", "Static peaks at 18% humidity"),
                        Q("SOC_7",  "Odour - Decay",        "Odour half-life in open air?",          "9 hours",             "9 minutes",     "9 days",          "A", "B", "Odour half-life = 9 hours"),
                        Q("SOC_8",  "Stripe - Theory",      "Stripes change thermal output by",      "0%",                  "12%",           "double",          "C", "A", "Stripes change output by 0%"),
                        Q("SOC_9",  "Drawer - Density",     "Maximum stable drawer density?",        "62 pairs",            "6 pairs",       "620 pairs",       "B", "C", "Max drawer density = 62 pairs"),
                        Q("SOC_10", "Mismatch - Index",     "Acceptable mismatch index?",            "0.3",                 "1.0",           "0.0",             "A", "B", "Acceptable mismatch = 0.3")
                    }
                },

                // =====================================================================
                new ExamTheory
                {
                    id = "PIGEON",
                    displayName = "COMPARATIVE PIGEON LINGUISTICS",
                    professor = "Professor Coovalds",
                    slipLine = "PAPER 3: Comparative Pigeon Linguistics - Coovalds Grammar of the Common Street Pigeon. Crumbs are forbidden in the hall.",
                    bookTitle = "Grammar of the Street Pigeon",
                    noteTitle = "Pocket Coo-Declension Chart",
                    questions = new[]
                    {
                        Q("PIG_1",  "Coo - Tense",          "Number of pigeon tenses?",              "3",                   "1",             "17",              "B", "A", "Pigeon tenses = 3"),
                        Q("PIG_2",  "Bob - Syntax",         "Head-bobbing marks the",                "subject",             "verb",          "question",        "A", "C", "Head-bob marks the subject"),
                        Q("PIG_3",  "Flock - Case",         "The flock-collective case is",          "Pluracoo",            "Nominacoo",     "Dativecoo",       "C", "B", "Flock case = Pluracoo"),
                        Q("PIG_4",  "Crumb - Verb",         "To claim a crumb conjugates as",        "crooble",             "coo-ed",        "crumbify",        "B", "A", "To claim a crumb = crooble"),
                        Q("PIG_5",  "Dialect - Count",      "Recognised urban dialects?",            "14",                  "2",             "140",             "A", "C", "Urban dialects = 14"),
                        Q("PIG_6",  "Statue - Register",    "Statue-perching uses which register?",  "Formal",              "Casual",        "Hostile",         "C", "B", "Statue-perching = Formal register"),
                        Q("PIG_7",  "Wing - Emphasis",      "A single wing-flick indicates",         "sarcasm",             "agreement",     "hunger",          "A", "B", "Wing-flick = sarcasm"),
                        Q("PIG_8",  "Gutter - Idiom",       "Gutterwise translates to",              "roughly speaking",    "go away",       "more bread",      "B", "C", "Gutterwise = roughly speaking"),
                        Q("PIG_9",  "Silence - Rule",       "Silence in pigeon grammar is",          "a full stop",         "meaningless",   "a greeting",      "C", "A", "Silence = a full stop"),
                        Q("PIG_10", "Migration - Mood",     "The migratory mood is marked by",       "repetition",          "volume",        "nothing at all",  "A", "C", "Migratory mood = repetition")
                    }
                },

                // =====================================================================
                new ExamTheory
                {
                    id = "SANDWICH",
                    displayName = "THEORETICAL SANDWICH ARCHITECTURE",
                    professor = "Professor Loafwright",
                    slipLine = "PAPER 4: Theoretical Sandwich Architecture - Loafwright Principles of Structural Filling. No lunch may be consulted during the exam.",
                    bookTitle = "Principles of Structural Filling",
                    noteTitle = "Creased Load-Bearing Crust Diagram",
                    questions = new[]
                    {
                        Q("SAN_1",  "Crust - Load",         "The load-bearing element is the",       "crust",               "filling",       "plate",           "A", "B", "Load-bearing element = the crust"),
                        Q("SAN_2",  "Layer - Limit",        "Maximum stable filling layers?",        "5",                   "2",             "25",              "C", "A", "Max stable layers = 5"),
                        Q("SAN_3",  "Butter - Film",        "Optimal butter film thickness?",        "1.2 mm",              "12 mm",         "0.01 mm",         "B", "C", "Butter film = 1.2 mm"),
                        Q("SAN_4",  "Collapse - Angle",     "Structural collapse begins past",       "31 degrees",          "90 degrees",    "5 degrees",       "A", "C", "Collapse angle = 31 degrees"),
                        Q("SAN_5",  "Diagonal - Cut",       "The diagonal cut improves",             "perceived flavour",   "nutrition",     "shelf life",      "C", "B", "Diagonal cut improves perceived flavour"),
                        Q("SAN_6",  "Soggy - Onset",        "Sogginess onset from moist filling?",   "14 minutes",          "14 seconds",    "14 hours",        "B", "A", "Sogginess onset = 14 minutes"),
                        Q("SAN_7",  "Triangle - Theorem",   "The Triangle Theorem concerns",         "corner stress",       "taste",         "symmetry",        "A", "C", "Triangle Theorem = corner stress"),
                        Q("SAN_8",  "Open - Face",          "An open-face sandwich is formally",     "a tragedy",           "a sandwich",    "a salad",         "C", "B", "Open-face = a tragedy"),
                        Q("SAN_9",  "Grip - Force",         "Recommended grip force?",               "3 newtons",           "30 newtons",    "0.3 newtons",     "B", "A", "Grip force = 3 newtons"),
                        Q("SAN_10", "Filling - Ratio",      "Golden bread-to-filling ratio?",        "2 : 3",               "1 : 1",         "9 : 1",           "A", "C", "Golden ratio = 2 : 3")
                    }
                },

                // =====================================================================
                new ExamTheory
                {
                    id = "NAP",
                    displayName = "QUANTUM NAPPING STUDIES",
                    professor = "Professor Dozewell",
                    slipLine = "PAPER 5: Quantum Napping Studies - Dozewell Uncertainty Principle of Rest. Sleeping during this exam is both permitted and penalised.",
                    bookTitle = "The Uncertainty Principle of Rest",
                    noteTitle = "Crumpled Micro-Nap Timetable",
                    questions = new[]
                    {
                        Q("NAP_1",  "State - Duality",      "A napper is simultaneously",            "asleep and alert",    "neither",       "falling",         "A", "B", "Napper = asleep and alert"),
                        Q("NAP_2",  "Micro - Window",       "Optimal micro-nap duration?",           "11 minutes",          "110 minutes",   "1 minute",        "B", "C", "Micro-nap = 11 minutes"),
                        Q("NAP_3",  "Observer - Effect",    "Observing a napper causes",             "instant waking",      "deeper sleep",  "no change",       "A", "C", "Observation causes instant waking"),
                        Q("NAP_4",  "Drool - Constant",     "The Drool Constant?",                   "0.07",                "7.0",           "0.0",             "C", "A", "Drool Constant = 0.07"),
                        Q("NAP_5",  "Desk - Angle",         "Safest desk-nap head angle?",           "22 degrees",          "0 degrees",     "85 degrees",      "B", "C", "Desk-nap angle = 22 degrees"),
                        Q("NAP_6",  "Snore - Threshold",    "Audible detection threshold?",          "41 decibels",         "4 decibels",    "141 decibels",    "C", "B", "Snore threshold = 41 decibels"),
                        Q("NAP_7",  "Recovery - Debt",      "Sleep debt compounds at",               "13% nightly",         "0% nightly",    "130% nightly",    "A", "B", "Sleep debt = 13% nightly"),
                        Q("NAP_8",  "Dream - Leakage",      "Dream leakage into waking recall?",     "3%",                  "30%",           "0%",              "B", "A", "Dream leakage = 3%"),
                        Q("NAP_9",  "Alarm - Collapse",     "An alarm collapses the nap state in",   "0.4 seconds",         "40 seconds",    "4 minutes",       "C", "A", "Alarm collapse = 0.4 seconds"),
                        Q("NAP_10", "Yawn - Transfer",      "Yawn contagion radius?",                "6 metres",            "60 metres",     "0.6 metres",      "A", "C", "Yawn radius = 6 metres")
                    }
                }
            };
        }
    }
}
