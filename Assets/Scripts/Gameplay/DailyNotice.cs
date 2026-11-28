using System;
using System.Collections.Generic;
using UnityEngine;
using ExamPanic.Interaction;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Daily Notice deck from Plan v3. One notice per run on Days 1-5; two stacked notices from Day 6+.
    /// Changes which cheats are viable each day so no two runs settle into one routine.
    /// </summary>
    public enum DailyNoticeKind
    {
        BagSweep,              // Bags searched at hall door; carried books/phones confiscated (bell-rush planting & washroom stash survive!)
        SilentHall,            // Noise detection doubled (tap code, phone, paper rustle risky)
        OpenWindow,            // Corridor noise masks your own (tap code & audible cheats thrive!)
        MixedPapers,           // Neighbours sit different theories (check laptop before peeking/bribing!)
        Overcast,              // Low light; placed mirrors blurrier & drift harder
        SubstituteInvigilator, // Faster, unpredictable patrol & double headcount
        SpotCheck,             // At 80s remaining, invigilator searches a random desk (kills under-desk stashes!)
        AssignedSeating        // Seat locked; laptop seating grid swap disabled
    }

    public enum FacilityClosureKind
    {
        None,
        LibraryStocktake,
        ScienceLabInUse,
        PrincipalInOffice,
        TeachersRoomMeeting
    }

    public enum PhoneSpawnSpot
    {
        LoungeSofaCushion,
        CorridorLockerBank,
        Class102LostProperty
    }

    [Serializable]
    public class DailyRunConfig
    {
        public int ExamDay;
        public int Seed;
        public List<DailyNoticeKind> ActiveNotices = new List<DailyNoticeKind>();
        public List<FacilityClosureKind> Closures = new List<FacilityClosureKind>();
        public PhoneSpawnSpot PhoneSpot;
        public string SpotCheckTargetSeat = "B2";

        public bool HasNotice(DailyNoticeKind kind) => ActiveNotices.Contains(kind);
        public bool IsClosed(FacilityClosureKind c) => Closures.Contains(c);

        public float NoiseRadiusMultiplier
        {
            get
            {
                float m = 1f;
                if (HasNotice(DailyNoticeKind.SilentHall)) m *= 1.85f;
                if (HasNotice(DailyNoticeKind.OpenWindow)) m *= 0.45f;
                return m;
            }
        }

        public string GetNoticeHeadline()
        {
            if (ActiveNotices.Count == 0) return "STANDARD EXAM DAY";
            List<string> names = new List<string>();
            foreach (var n in ActiveNotices) names.Add(GetDisplayName(n));
            return string.Join(" + ", names);
        }

        public string GetNoticeSummaryLine()
        {
            if (ActiveNotices.Count == 0) return "Standard rules apply.";
            List<string> bits = new List<string>();
            foreach (var n in ActiveNotices) bits.Add($"{GetDisplayName(n)}: {GetShortEffect(n)}");
            return string.Join("  |  ", bits);
        }

        public string GetClosureSummaryLine()
        {
            if (Closures.Count == 0) return "All rooms open today.";
            List<string> bits = new List<string>();
            foreach (var c in Closures) bits.Add(GetClosureLabel(c));
            return "CLOSED TODAY: " + string.Join(", ", bits);
        }

        public static string GetDisplayName(DailyNoticeKind n) => n switch
        {
            DailyNoticeKind.BagSweep              => "BAG SWEEP",
            DailyNoticeKind.SilentHall            => "SILENT HALL",
            DailyNoticeKind.OpenWindow            => "OPEN WINDOW",
            DailyNoticeKind.MixedPapers           => "MIXED PAPERS",
            DailyNoticeKind.Overcast              => "OVERCAST",
            DailyNoticeKind.SubstituteInvigilator => "SUBSTITUTE INVIGILATOR",
            DailyNoticeKind.SpotCheck             => "SPOT CHECK",
            DailyNoticeKind.AssignedSeating       => "ASSIGNED SEATING",
            _ => "STANDARD"
        };

        public static string GetShortEffect(DailyNoticeKind n) => n switch
        {
            DailyNoticeKind.BagSweep              => "Carried books/phones seized at door (stash or plant during rush!)",
            DailyNoticeKind.SilentHall            => "Noise detection doubled (rustle/tap/phone extra loud)",
            DailyNoticeKind.OpenWindow            => "Outside traffic masks noise (tap code & rustling much safer)",
            DailyNoticeKind.MixedPapers           => "Neighbours hold different papers (check Principal's laptop!)",
            DailyNoticeKind.Overcast              => "Dim hall; placed mirror focus band tighter",
            DailyNoticeKind.SubstituteInvigilator => "Faster erratic patrol & double headcount",
            DailyNoticeKind.SpotCheck             => "Random desk searched at halfway mark (under-desk stashes at risk!)",
            DailyNoticeKind.AssignedSeating       => "Seats locked — seating swap disabled today",
            _ => ""
        };

        public static string GetClosureLabel(FacilityClosureKind c) => c switch
        {
            FacilityClosureKind.LibraryStocktake    => "Library (Stocktake)",
            FacilityClosureKind.ScienceLabInUse     => "Science Lab (Chemistry Practical)",
            FacilityClosureKind.PrincipalInOffice   => "Principal's Office (Board Call)",
            FacilityClosureKind.TeachersRoomMeeting => "Teacher's Room (Staff Briefing)",
            _ => "None"
        };

        public static DailyRunConfig Generate(int seed, int examDay)
        {
            System.Random rng = new System.Random(seed ^ (examDay * 7919));
            DailyRunConfig cfg = new DailyRunConfig
            {
                ExamDay = examDay,
                Seed = seed,
                PhoneSpot = (PhoneSpawnSpot)rng.Next(0, 3)
            };

            // Weighted deck of all 8 Daily Notices
            DailyNoticeKind[] deck =
            {
                DailyNoticeKind.BagSweep,
                DailyNoticeKind.SilentHall,
                DailyNoticeKind.OpenWindow,
                DailyNoticeKind.MixedPapers,
                DailyNoticeKind.Overcast,
                DailyNoticeKind.SubstituteInvigilator,
                DailyNoticeKind.SpotCheck,
                DailyNoticeKind.AssignedSeating
            };

            // Day 1 avoids AssignedSeating & BagSweep so first run lets the player explore smoothly
            DailyNoticeKind first;
            if (examDay <= 1)
            {
                DailyNoticeKind[] day1Deck = { DailyNoticeKind.MixedPapers, DailyNoticeKind.OpenWindow, DailyNoticeKind.SilentHall, DailyNoticeKind.SpotCheck };
                first = day1Deck[rng.Next(day1Deck.Length)];
            }
            else
            {
                first = deck[rng.Next(deck.Length)];
            }
            cfg.ActiveNotices.Add(first);

            // Stack a 2nd non-contradicting notice from Exam Day 6 onward!
            if (examDay >= 6)
            {
                for (int tries = 0; tries < 12; tries++)
                {
                    DailyNoticeKind second = deck[rng.Next(deck.Length)];
                    if (second == first) continue;
                    if ((first == DailyNoticeKind.SilentHall && second == DailyNoticeKind.OpenWindow) ||
                        (first == DailyNoticeKind.OpenWindow && second == DailyNoticeKind.SilentHall))
                        continue;
                    cfg.ActiveNotices.Add(second);
                    break;
                }
            }

            // Facility Roster closures: Day 1 all rooms open; Day 2+ closes 1 room (or 2 from Day 5+)
            if (examDay >= 2)
            {
                FacilityClosureKind[] pool =
                {
                    FacilityClosureKind.ScienceLabInUse,
                    FacilityClosureKind.TeachersRoomMeeting,
                    FacilityClosureKind.LibraryStocktake,
                    FacilityClosureKind.PrincipalInOffice
                };
                FacilityClosureKind c1 = pool[rng.Next(pool.Length)];
                cfg.Closures.Add(c1);

                if (examDay >= 5 && rng.NextDouble() < 0.45)
                {
                    // Never close both Library AND Teachers' Room on the same day (player needs an intel source)
                    FacilityClosureKind c2 = pool[rng.Next(pool.Length)];
                    bool conflict = (c1 == FacilityClosureKind.LibraryStocktake && c2 == FacilityClosureKind.TeachersRoomMeeting) ||
                                    (c2 == FacilityClosureKind.LibraryStocktake && c1 == FacilityClosureKind.TeachersRoomMeeting);
                    if (c2 != c1 && !conflict)
                        cfg.Closures.Add(c2);
                }
            }

            string[] seats = { "A1", "A2", "A3", "A4", "B1", "B2", "B3", "B4", "C1", "C2", "C3", "C4" };
            cfg.SpotCheckTargetSeat = seats[rng.Next(seats.Length)];
            return cfg;
        }

        /// <summary>Applies room closures to physical DoorInteractables in the scene and refreshes the Hall Door Notice Board.</summary>
        public void ApplyToSceneDoors()
        {
            DoorInteractable[] doors = UnityEngine.Object.FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None);
            foreach (DoorInteractable d in doors)
            {
                if (d == null) continue;
                string n = d.gameObject.name;

                bool closed = false;
                string reason = "";

                if (n.IndexOf("Library", StringComparison.OrdinalIgnoreCase) >= 0 && IsClosed(FacilityClosureKind.LibraryStocktake))
                { closed = true; reason = "Closed Today — Library Stocktake"; }
                else if (n.IndexOf("ScienceLab", StringComparison.OrdinalIgnoreCase) >= 0 && IsClosed(FacilityClosureKind.ScienceLabInUse))
                { closed = true; reason = "Closed Today — Chemistry Practical in Session"; }
                else if (n.IndexOf("PrincipalsOffice", StringComparison.OrdinalIgnoreCase) >= 0 && IsClosed(FacilityClosureKind.PrincipalInOffice))
                { closed = true; reason = "Closed Today — Principal in Board Call"; }
                else if (n.IndexOf("TeachersRoom", StringComparison.OrdinalIgnoreCase) >= 0 && IsClosed(FacilityClosureKind.TeachersRoomMeeting))
                { closed = true; reason = "Closed Today — Staff Briefing"; }

                d.SetFacilityClosed(closed, reason);
            }

            UpdatePhysicalHallNoticeBoard();
        }

        private void UpdatePhysicalHallNoticeBoard()
        {
            GameObject board = GameObject.Find("DailyNoticeBoard_HallDoor");
            if (board == null)
            {
                board = new GameObject("DailyNoticeBoard_HallDoor");
                board.transform.position = new Vector3(1.85f, 1.65f, 35.85f);
                board.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

                GameObject backing = GameObject.CreatePrimitive(PrimitiveType.Cube);
                backing.name = "BoardBacking";
                backing.transform.SetParent(board.transform, false);
                backing.transform.localScale = new Vector3(0.95f, 0.72f, 0.04f);
                UnityEngine.Object.Destroy(backing.GetComponent<Collider>());
                Material bm = new Material(lit);
                bm.SetColor("_BaseColor", new Color(0.14f, 0.24f, 0.28f));
                backing.GetComponent<Renderer>().sharedMaterial = bm;

                GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
                paper.name = "NoticePaper";
                paper.transform.SetParent(board.transform, false);
                paper.transform.localPosition = new Vector3(0f, 0f, -0.025f);
                paper.transform.localScale = new Vector3(0.84f, 0.62f, 0.01f);
                UnityEngine.Object.Destroy(paper.GetComponent<Collider>());
                Material pm = new Material(lit);
                pm.SetColor("_BaseColor", new Color(0.96f, 0.92f, 0.84f));
                paper.GetComponent<Renderer>().sharedMaterial = pm;

                GameObject txtGO = new GameObject("BoardText");
                txtGO.transform.SetParent(board.transform, false);
                txtGO.transform.localPosition = new Vector3(0f, 0.02f, -0.036f);
                TextMesh tm = txtGO.AddComponent<TextMesh>();
                tm.fontSize = 36;
                tm.characterSize = 0.015f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.10f, 0.18f, 0.22f);
            }

            TextMesh textMesh = board.GetComponentInChildren<TextMesh>();
            if (textMesh != null)
            {
                textMesh.text =
                    $"DAILY EXAM NOTICE · DAY #{ExamDay}\n" +
                    $"────────────────────\n" +
                    $"{GetNoticeHeadline()}\n\n" +
                    $"{GetClosureSummaryLine()}";
            }
        }
    }
}
