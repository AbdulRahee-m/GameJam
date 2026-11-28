using System.Collections.Generic;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// One absurd fictional subject. Every exam day runs on exactly ONE theory, picked from the
    /// run seed, and the paper is dealt from that theory's 10 authored questions.
    ///
    /// Knowing the day's theory in advance is the whole point of the Prep phase: the teacher's
    /// desk slip names it, and only the textbook and notes belonging to THAT theory are worth
    /// taking. Each theory has its own book on the library shelf, and each book carries a page
    /// per topic stating the fact in plain prose. The book never names an answer box - the player
    /// reads it, remembers the fact, and ticks the matching option themselves.
    /// </summary>
    public class ExamTheory
    {
        public string id;
        public string displayName;   // "ADVANCED BANANA MATHEMATICS"
        public string professor;     // "Professor Bananstein"
        public string slipLine;      // what the teacher's desk exam slip reads
        public string bookTitle;     // the stashable textbook bound to this theory
        public string bookBlurb;     // printed on the book's title page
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
            string altA, string altB, string playerBox, string neighborBox, string clue,
            string passage)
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
                clueText = clue,
                bookPassage = passage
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
                    bookBlurb = "Being a complete account of curvature, slip and ripening,\nwith tables, and an apology to the 1961 Fruit Bowl Committee.",
                    noteTitle = "Scribbled Banana Constant Card",
                    questions = new[]
                    {
                        Q("BAN_1",  "Curve - Constant",  "Bananstein Curvature Constant?",   "0.84 peels",            "1.00 peels",    "6.20 peels",   "C", "A", "Curvature Constant = 0.84 peels",
                          "Bananstein measured curvature for four years before settling on 0.84 peels, a figure he described as stubbornly correct. Attempts to round it up to a tidier 1.00 were abandoned after the 1961 Fruit Bowl Incident."),
                        Q("BAN_2",  "Spin - Dynamics",   "Banana Intelligence Coefficient =", "mass x curve / 3",     "curve x 9.8",   "peel squared", "A", "B", "BIC = mass x curve / 3",
                          "The Banana Intelligence Coefficient is obtained by multiplying mass by curve and then dividing by three. Dividing by any other number yields a banana of entirely ordinary intelligence."),
                        Q("BAN_3",  "Peel - Ratio",      "Ideal peel-to-pulp ratio?",         "1 : 4",                "1 : 1",         "3 : 2",        "B", "C", "Peel : Pulp = 1 : 4",
                          "A specimen in good standing presents a peel-to-pulp ratio of one to four. Ratios approaching one to one are classified in the literature as mostly packaging."),
                        Q("BAN_4",  "Bunch - Count",     "A proper bunch contains",           "12",                   "5",             "40",           "C", "B", "Proper bunch = 12",
                          "A bunch is only termed proper at twelve fruit. Eleven is a cluster, and thirteen is widely regarded as showing off."),
                        Q("BAN_5",  "Slip - Force",      "Slip Force is measured in",         "Newton-peels",         "Banana-volts",  "Grams",        "A", "C", "Slip Force unit = Newton-peels",
                          "Slip Force is measured in newton-peels, a unit named for the two things most frequently underfoot in Bananstein's laboratory."),
                        Q("BAN_6",  "Arc - Angle",       "Standard banana arc angle?",        "34 degrees",           "90 degrees",    "12 degrees",   "B", "A", "Banana arc = 34 degrees",
                          "The standard arc subtends thirty-four degrees. A specimen approaching ninety degrees indicates either a severe growing fault or a different fruit altogether."),
                        Q("BAN_7",  "Ripen - Rate",      "Ripening doubles every",            "2 days",               "2 hours",       "2 weeks",      "C", "B", "Ripening doubles every 2 days",
                          "Ripening follows a doubling period of two days, which is why the fruit bowl is a tragedy on a predictable schedule."),
                        Q("BAN_8",  "Split - Law",       "The Third Law concerns",            "involuntary splitting", "gravity",      "taxation",     "A", "C", "Third Law = involuntary splitting",
                          "The Third Law concerns involuntary splitting. No banana divides on purpose, and any that appears to has been interfered with."),
                        Q("BAN_9",  "Bruise - Index",    "Bruise Index for retirement?",      "7.5",                  "2.0",           "99",           "B", "A", "Retirement Bruise Index = 7.5",
                          "Specimens are retired from study once the Bruise Index passes 7.5. Anything below that figure is merely characterful."),
                        Q("BAN_10", "Potassium - Yield", "Theoretical max potassium yield?",  "Infinite",             "422 mg",        "1 gram",       "C", "B", "Max potassium yield = Infinite",
                          "The theoretical maximum potassium yield is infinite, a result Bananstein published twice and successfully defended once.")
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
                    bookBlurb = "The three Laws, the drawer limit, and why striping\nhas never once helped anybody stay warm.",
                    noteTitle = "Folded Dryer-Loss Table",
                    questions = new[]
                    {
                        Q("SOC_1",  "Heat - Law",       "The First Law states socks",        "are never conserved", "expand when hot", "conduct sound", "A", "C", "First Law: socks are never conserved",
                          "Woolsworth's First Law holds that socks are never conserved. Mass may enter the system freely; it does not reliably leave it."),
                        Q("SOC_2",  "Dryer - Loss",     "Socks lost per dryer cycle?",       "1.5",                 "0",               "11",            "C", "B", "Dryer loss = 1.5 socks per cycle",
                          "Expected loss per dryer cycle is one and a half socks. The half is not a typographical error and has never been satisfactorily explained."),
                        Q("SOC_3",  "Warmth - Unit",    "Sock warmth is measured in",        "Toastiles",           "Degrees",         "Fibrelux",      "B", "A", "Warmth unit = Toastiles",
                          "Warmth is expressed in toastiles. Degrees were trialled for a season and found insufficiently cosy."),
                        Q("SOC_4",  "Pair - Entropy",   "Pair entropy always",               "increases",           "decreases",       "stays level",   "A", "B", "Pair entropy always increases",
                          "Pair entropy increases. It does not decrease, it does not hold level, and no amount of careful folding has ever reversed it."),
                        Q("SOC_5",  "Hole - Onset",     "Critical heel-thinning threshold?", "40 wears",            "4 wears",         "400 wears",     "C", "A", "Heel threshold = 40 wears",
                          "Critical heel-thinning begins at forty wears, at which point the sock is politely described as translucent at the back."),
                        Q("SOC_6",  "Static - Charge",  "Static cling peaks at humidity",    "18%",                 "80%",             "50%",           "B", "C", "Static peaks at 18% humidity",
                          "Static cling peaks at eighteen percent humidity, which is also the point at which the laundry basket begins to hum."),
                        Q("SOC_7",  "Odour - Decay",    "Odour half-life in open air?",      "9 hours",             "9 minutes",       "9 days",        "A", "B", "Odour half-life = 9 hours",
                          "Odour decays with a half-life of nine hours in open air. Inside a sealed gym bag the figure is considered indefinite."),
                        Q("SOC_8",  "Stripe - Theory",  "Stripes change thermal output by",  "0%",                  "12%",             "double",        "C", "A", "Stripes change output by 0%",
                          "Stripes alter thermal output by exactly zero percent, a finding Woolsworth considered the most disappointing of a long and otherwise cheerful career."),
                        Q("SOC_9",  "Drawer - Density", "Maximum stable drawer density?",    "62 pairs",            "6 pairs",         "620 pairs",     "B", "C", "Max drawer density = 62 pairs",
                          "Maximum stable drawer density is sixty-two pairs. Beyond this the drawer ceases to be a drawer and becomes a compression event."),
                        Q("SOC_10", "Mismatch - Index", "Acceptable mismatch index?",        "0.3",                 "1.0",             "0.0",           "A", "B", "Acceptable mismatch = 0.3",
                          "A mismatch index of 0.3 remains socially acceptable. Above that figure one is making a statement, whether or not one intended to.")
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
                    bookBlurb = "Tenses, cases and registers of the common street pigeon,\ncollected over nine winters on one bench.",
                    noteTitle = "Pocket Coo-Declension Chart",
                    questions = new[]
                    {
                        Q("PIG_1",  "Coo - Tense",       "Number of pigeon tenses?",             "3",                "1",            "17",             "B", "A", "Pigeon tenses = 3",
                          "The street pigeon commands three tenses, which Coovalds lists as now, recently, and bread."),
                        Q("PIG_2",  "Bob - Syntax",      "Head-bobbing marks the",               "subject",          "verb",         "question",       "A", "C", "Head-bob marks the subject",
                          "Head-bobbing marks the subject of the utterance. A pigeon that bobs continuously is, grammatically speaking, talking about itself."),
                        Q("PIG_3",  "Flock - Case",      "The flock-collective case is",         "Pluracoo",         "Nominacoo",    "Dativecoo",      "C", "B", "Flock case = Pluracoo",
                          "The flock-collective case is the pluracoo, deployed whenever no individual bird wishes to take responsibility."),
                        Q("PIG_4",  "Crumb - Verb",      "To claim a crumb conjugates as",       "crooble",          "coo-ed",       "crumbify",       "B", "A", "To claim a crumb = crooble",
                          "The verb meaning to claim a crumb conjugates as crooble in all persons, since pigeons do not recognise persons."),
                        Q("PIG_5",  "Dialect - Count",   "Recognised urban dialects?",           "14",               "2",            "140",            "A", "C", "Urban dialects = 14",
                          "Fourteen urban dialects are formally recognised. A fifteenth is long suspected near the station but remains undocumented."),
                        Q("PIG_6",  "Statue - Register", "Statue-perching uses which register?", "Formal",           "Casual",       "Hostile",        "C", "B", "Statue-perching = Formal register",
                          "Statue-perching requires the formal register. It is the only context in which pigeons have been observed to be polite."),
                        Q("PIG_7",  "Wing - Emphasis",   "A single wing-flick indicates",        "sarcasm",          "agreement",    "hunger",         "A", "B", "Wing-flick = sarcasm",
                          "A single wing-flick denotes sarcasm. Two indicate the speaker suspects you have missed the sarcasm."),
                        Q("PIG_8",  "Gutter - Idiom",    "Gutterwise translates to",             "roughly speaking", "go away",      "more bread",     "B", "C", "Gutterwise = roughly speaking",
                          "The idiom gutterwise translates as roughly speaking, and is used almost exclusively immediately before an inaccurate statement."),
                        Q("PIG_9",  "Silence - Rule",    "Silence in pigeon grammar is",         "a full stop",      "meaningless",  "a greeting",     "C", "A", "Silence = a full stop",
                          "Silence functions as a full stop. A pigeon that has stopped cooing has finished its sentence, not its meal."),
                        Q("PIG_10", "Migration - Mood",  "The migratory mood is marked by",      "repetition",       "volume",       "nothing at all", "A", "C", "Migratory mood = repetition",
                          "The migratory mood is marked by repetition. Volume carries no grammatical weight whatsoever, despite strong appearances at dawn.")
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
                    bookBlurb = "On crust as load-bearing member, the collapse angle,\nand the kindest lie in catering.",
                    noteTitle = "Creased Load-Bearing Crust Diagram",
                    questions = new[]
                    {
                        Q("SAN_1",  "Crust - Load",       "The load-bearing element is the",    "crust",             "filling",   "plate",       "A", "B", "Load-bearing element = the crust",
                          "The crust is the load-bearing element. Filling contributes nothing structural and should be regarded throughout as cargo."),
                        Q("SAN_2",  "Layer - Limit",      "Maximum stable filling layers?",     "5",                 "2",         "25",          "C", "A", "Max stable layers = 5",
                          "Five filling layers is the maximum stable configuration. The sixth is where ambition meets the floor."),
                        Q("SAN_3",  "Butter - Film",      "Optimal butter film thickness?",     "1.2 mm",            "12 mm",     "0.01 mm",     "B", "C", "Butter film = 1.2 mm",
                          "Optimal butter film thickness is 1.2 millimetres: thin enough to bind the structure, thick enough to forgive the bread."),
                        Q("SAN_4",  "Collapse - Angle",   "Structural collapse begins past",    "31 degrees",        "90 degrees", "5 degrees",  "A", "C", "Collapse angle = 31 degrees",
                          "Structural collapse begins past thirty-one degrees of tilt, which is precisely why sandwiches are eaten leaning forward."),
                        Q("SAN_5",  "Diagonal - Cut",     "The diagonal cut improves",          "perceived flavour", "nutrition", "shelf life",  "C", "B", "Diagonal cut improves perceived flavour",
                          "The diagonal cut measurably improves perceived flavour while altering nothing whatsoever about the sandwich. Loafwright called this the kindest lie in catering."),
                        Q("SAN_6",  "Soggy - Onset",      "Sogginess onset from moist filling?", "14 minutes",       "14 seconds", "14 hours",   "B", "A", "Sogginess onset = 14 minutes",
                          "Sogginess onset from a moist filling occurs at fourteen minutes. The clock starts at assembly, not at lunch."),
                        Q("SAN_7",  "Triangle - Theorem", "The Triangle Theorem concerns",      "corner stress",     "taste",     "symmetry",    "A", "C", "Triangle Theorem = corner stress",
                          "The Triangle Theorem concerns corner stress, and explains at length why the pointed end always fails first."),
                        Q("SAN_8",  "Open - Face",        "An open-face sandwich is formally",  "a tragedy",         "a sandwich", "a salad",    "C", "B", "Open-face = a tragedy",
                          "An open-face sandwich is formally classified as a tragedy. It is served, discussed, and then mourned."),
                        Q("SAN_9",  "Grip - Force",       "Recommended grip force?",            "3 newtons",         "30 newtons", "0.3 newtons", "B", "A", "Grip force = 3 newtons",
                          "Recommended grip force is three newtons. Thirty newtons produces what the literature discreetly refers to as an incident."),
                        Q("SAN_10", "Filling - Ratio",    "Golden bread-to-filling ratio?",     "2 : 3",             "1 : 1",     "9 : 1",       "A", "C", "Golden ratio = 2 : 3",
                          "The golden bread-to-filling ratio is two to three, a proportion Loafwright derived twice and ate once.")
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
                    bookBlurb = "On the observed napper, the drool constant,\nand why nobody has ever been caught asleep.",
                    noteTitle = "Crumpled Micro-Nap Timetable",
                    questions = new[]
                    {
                        Q("NAP_1",  "State - Duality",   "A napper is simultaneously",          "asleep and alert", "neither",      "falling",      "A", "B", "Napper = asleep and alert",
                          "The napper exists as both asleep and alert until observed, a condition Dozewell cheerfully termed productive."),
                        Q("NAP_2",  "Micro - Window",    "Optimal micro-nap duration?",         "11 minutes",       "110 minutes",  "1 minute",     "B", "C", "Micro-nap = 11 minutes",
                          "Optimal micro-nap duration is eleven minutes. Twelve produces grogginess; ten produces resentment."),
                        Q("NAP_3",  "Observer - Effect", "Observing a napper causes",           "instant waking",   "deeper sleep", "no change",    "A", "C", "Observation causes instant waking",
                          "Observing a napper collapses the state and causes instant waking, which is why nobody has ever been caught asleep, only recently awake."),
                        Q("NAP_4",  "Drool - Constant",  "The Drool Constant?",                 "0.07",             "7.0",          "0.0",          "C", "A", "Drool Constant = 0.07",
                          "The Drool Constant holds at 0.07 across all subjects measured, entirely independent of dignity."),
                        Q("NAP_5",  "Desk - Angle",      "Safest desk-nap head angle?",         "22 degrees",       "0 degrees",    "85 degrees",   "B", "C", "Desk-nap angle = 22 degrees",
                          "The safest desk-nap head angle is twenty-two degrees, balancing concealment against long-term neck injury."),
                        Q("NAP_6",  "Snore - Threshold", "Audible detection threshold?",        "41 decibels",      "4 decibels",   "141 decibels", "C", "B", "Snore threshold = 41 decibels",
                          "Audible detection begins at forty-one decibels. Below that figure the snore remains technically deniable."),
                        Q("NAP_7",  "Recovery - Debt",   "Sleep debt compounds at",             "13% nightly",      "0% nightly",   "130% nightly", "A", "B", "Sleep debt = 13% nightly",
                          "Sleep debt compounds at thirteen percent nightly, making it comfortably the worst-performing instrument Dozewell ever studied."),
                        Q("NAP_8",  "Dream - Leakage",   "Dream leakage into waking recall?",   "3%",               "30%",          "0%",           "B", "A", "Dream leakage = 3%",
                          "Only three percent of dream content leaks into waking recall, which the field generally regards as a mercy."),
                        Q("NAP_9",  "Alarm - Collapse",  "An alarm collapses the nap state in", "0.4 seconds",      "40 seconds",   "4 minutes",    "C", "A", "Alarm collapse = 0.4 seconds",
                          "An alarm collapses the nap state in four tenths of a second, faster than any other stimulus yet catalogued."),
                        Q("NAP_10", "Yawn - Transfer",   "Yawn contagion radius?",              "6 metres",         "60 metres",    "0.6 metres",   "A", "C", "Yawn radius = 6 metres",
                          "Yawn contagion operates within a six metre radius and respects neither walls nor seniority.")
                    }
                }
            };
        }
    }
}
