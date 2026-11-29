using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExamPanic.Gameplay
{
    public enum DistractionCueKind
    {
        None,
        WindowPass,   // Fires when invigilator reaches the far aisle / ~45s in
        HalfwayBell   // Fires at the 80s halfway mark
    }

    [Serializable]
    public class StudentProfile
    {
        public string SeatCode;        // "A1".."C4"
        public int Row;                // 0..2 (A, B, C)
        public int Col;                // 0..3 (1..4)
        public string Name;
        public string VrmModelKey;     // Exact 3D VRM model key sitting in this seat (100% portrait match!)
        public string SceneNpcSeatCode;// Original scene NPC_ExamStudent_<code > suffix for this student
        public int AveragePercent;     // 54..99
        public int DisciplinaryRating; // 1 (spotless) .. 10 (suspended twice)
        public string TheoryId;        // Usually today's theory; may differ on Mixed Papers!
        public bool IsPlayerSeat;

        public string TraitSummary
        {
            get
            {
                if (IsPlayerSeat) return "YOUR DESK";
                if (DisciplinaryRating <= 2) return "Spotless · Reports cheaters";
                if (DisciplinaryRating <= 4) return "Cautious · Hard to sway";
                if (DisciplinaryRating <= 6) return "Takes bribes · Mostly loyal";
                if (DisciplinaryRating <= 8) return "Corruptible · Nervous under heat";
                return "Wildcard · Will sell you out if pressed!";
            }
        }

        public bool WillAcceptAnswerBribe => !IsPlayerSeat && DisciplinaryRating >= 4;
        public bool WillAcceptDistractionBribe => !IsPlayerSeat && DisciplinaryRating >= 5;
        public int AnswerBribeCost => AveragePercent >= 90 ? 20 : AveragePercent >= 75 ? 15 : 10;
        public int DistractionBribeCost => 10;

        /// <summary>Probability (0..1) of folding & pointing at the player if pressured by the Invigilator.</summary>
        public float BetrayalRisk => DisciplinaryRating <= 4 ? 0.05f : Mathf.Clamp01((DisciplinaryRating - 3) / 8f);

        // ==================== BETRAYAL MOMENTS ====================
        // A bribed classmate can sell you out the instant the deal is struck, or any time you lean
        // on them in the exam. Either one ends the run, so the disciplinary rating is the whole
        // decision: corruptible enough to say yes, loyal enough to keep saying it.
        //
        // The handshake is rolled at full risk, once. Every later request is rolled at a fraction,
        // because rolling the full number on each of three [G] uses plus any number of [T] taps
        // would make anyone above a 6 a guaranteed loss rather than a gamble.
        //
        //   Rating  4: handshake  5%   per request  1.8%
        //   Rating  6: handshake 38%   per request 13%
        //   Rating  8: handshake 63%   per request 22%
        //   Rating 10: handshake 88%   per request 31%

        private const float PerRequestRiskScale = 0.35f;

        /// <summary>Rolled once, the moment you pay them.</summary>
        public float HandshakeBetrayalRisk => BetrayalRisk;

        /// <summary>Rolled every time you ask them for an answer, by paper or by tap.</summary>
        public float RequestBetrayalRisk => BetrayalRisk * PerRequestRiskScale;
    }

    /// <summary>
    /// Daily re-rolled 4x3 Exam Hall student register with Average % and Disciplinary Ratings.
    /// Powers the rebuilt Principal's Laptop (Student Register + Seating Grid + Patrol Heat + Sightlines).
    /// </summary>
    public class StudentRegistry : MonoBehaviour
    {
        public static StudentRegistry Instance { get; private set; }

        public static readonly string[] SeatCodes =
        {
            "A1", "A2", "A3", "A4",
            "B1", "B2", "B3", "B4",
            "C1", "C2", "C3", "C4"
        };

        public static readonly Vector3[] SeatDeskPositions =
        {
            new Vector3(-4.2f, 0f, 42.8f), new Vector3(-1.4f, 0f, 42.8f), new Vector3( 1.4f, 0f, 42.8f), new Vector3( 4.2f, 0f, 42.8f),
            new Vector3(-4.2f, 0f, 40.4f), new Vector3(-1.4f, 0f, 40.4f), new Vector3( 1.4f, 0f, 40.4f), new Vector3( 4.2f, 0f, 40.4f),
            new Vector3(-4.2f, 0f, 38.2f), new Vector3(-1.4f, 0f, 38.2f), new Vector3( 1.4f, 0f, 38.2f), new Vector3( 4.2f, 0f, 38.2f)
        };

        // Patrol heat (0 = cool corner, 1 = walked past constantly)
        public static readonly float[] SeatPatrolHeat =
        {
            0.88f, 0.82f, 0.82f, 0.72f, // Row A (front row right below podium!)
            0.55f, 0.78f, 0.78f, 0.45f, // Row B (center aisles pass right through B2/B3)
            0.28f, 0.48f, 0.48f, 0.22f  // Row C (back corners are coldest)
        };

        // 1:1 EXACT match to the 12 Exam Hall 3D VRM seats in SchoolGame.unity (after B1=Kai, B2->A1=Nadia swap):
        // A1(Nadia/Darkness_Shibu)  A2(Tessa/AvatarSample_A)  A3(Yuki/AvatarSample_B)   A4(Leo/AvatarSample_C)
        // B1(Kai/Sakurada_Fumiriya) B2(Player)                B3(Maya/Sendagaya_Shibu)  B4(Chloe/Sendagaya_Shino)
        // C1(Sophie/Victoria_Rubin) C2(Rina/Vita)             C3(Eva/Vivi)              C4(Claire/AvatarSample_A)
        private static readonly string[] StudentNames =
        {
            "Nadia", "Tessa", "Yuki", "Leo",
            "Kai",   "Jordan","Maya", "Chloe",
            "Sophie","Rina",  "Eva",  "Claire"
        };

        private static readonly string[] SeatVrmModels =
        {
            "Darkness_Shibu", "AvatarSample_A", "AvatarSample_B",  "AvatarSample_C",
            "Sakurada_Fumiriya", "",            "Sendagaya_Shibu", "Sendagaya_Shino",
            "Victoria_Rubin", "Vita",           "Vivi",            "AvatarSample_A"
        };

        public List<StudentProfile> Roster { get; private set; } = new List<StudentProfile>();
        public string PlayerSeatCode { get; private set; } = "B2";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        public void GenerateForRun(int seed, string todaysTheoryId, bool mixedPapers, string defaultPlayerSeat = "B2")
        {
            Roster.Clear();
            System.Random rng = new System.Random(seed ^ 0x51A7);
            PlayerSeatCode = defaultPlayerSeat;

            for (int i = 0; i < 12; i++)
            {
                string code = SeatCodes[i];
                int r = i / 4;
                int c = i % 4;
                bool isPlayer = code == PlayerSeatCode;

                string name = StudentNames[i];
                string modelKey = isPlayer ? "" : SeatVrmModels[i];
                int avg;
                int disc;

                if (name == "Maya")
                {
                    avg = rng.Next(94, 100);
                    disc = rng.Next(1, 3); // Spotless — brilliant, never takes bribes
                }
                else if (name == "Nadia")
                {
                    avg = rng.Next(88, 97);
                    disc = rng.Next(8, 11); // Brilliant AND corruptible — highest betrayal risk!
                }
                else if (name == "Kai")
                {
                    avg = rng.Next(68, 82);
                    disc = rng.Next(5, 8); // Decent answers, mostly loyal
                }
                else
                {
                    avg = rng.Next(54, 93);
                    disc = rng.Next(1, 10);
                }

                string theory = todaysTheoryId;
                if (mixedPapers && !isPlayer && rng.NextDouble() < 0.35 && ExamTheoryBank.All.Count > 1)
                {
                    int idx = rng.Next(0, ExamTheoryBank.All.Count);
                    theory = ExamTheoryBank.All[idx].id;
                }

                Roster.Add(new StudentProfile
                {
                    SeatCode = code,
                    Row = r,
                    Col = c,
                    Name = isPlayer ? PlayerProfileManager.PlayerName : name,
                    VrmModelKey = modelKey,
                    SceneNpcSeatCode = isPlayer ? "" : (code == "A1" ? "B2" : code),
                    AveragePercent = isPlayer ? 58 : avg,
                    DisciplinaryRating = isPlayer ? 6 : disc,
                    TheoryId = theory,
                    IsPlayerSeat = isPlayer
                });
            }

            // Guarantee our brilliant corruptible wildcard always shares today's paper!
            if (Roster.Count >= 12)
            {
                StudentProfile nadia = Roster.Find(s => s.Name == "Nadia");
                if (nadia != null) nadia.TheoryId = todaysTheoryId;
            }
        }

        public bool MovePlayerToSeat(string targetSeatCode)
        {
            StudentProfile cur = GetBySeat(PlayerSeatCode);
            StudentProfile dst = GetBySeat(targetSeatCode);
            if (cur == null || dst == null || cur == dst) return false;

            // Swap occupant info + exact VRM model key + scene NPC identity cleanly
            string dstName = dst.Name;
            string dstModel = dst.VrmModelKey;
            string dstSceneNpc = dst.SceneNpcSeatCode;
            int dstAvg = dst.AveragePercent;
            int dstDisc = dst.DisciplinaryRating;
            string dstTheory = dst.TheoryId;

            dst.Name = PlayerProfileManager.PlayerName;
            dst.VrmModelKey = "";
            dst.SceneNpcSeatCode = "";
            dst.AveragePercent = 58;
            dst.DisciplinaryRating = 6;
            dst.IsPlayerSeat = true;

            cur.Name = dstName;
            cur.VrmModelKey = dstModel;
            cur.SceneNpcSeatCode = dstSceneNpc;
            cur.AveragePercent = dstAvg;
            cur.DisciplinaryRating = dstDisc;
            cur.TheoryId = dstTheory;
            cur.IsPlayerSeat = false;

            PlayerSeatCode = targetSeatCode;
            return true;
        }

        public StudentProfile GetBySeat(string seatCode)
        {
            return Roster.Find(s => s.SeatCode == seatCode);
        }

        public StudentProfile GetLeftNeighbor(string seatCode)
        {
            StudentProfile me = GetBySeat(seatCode);
            if (me == null || me.Col <= 0) return null;
            return Roster.Find(s => s.Row == me.Row && s.Col == me.Col - 1);
        }

        public StudentProfile GetRightNeighbor(string seatCode)
        {
            StudentProfile me = GetBySeat(seatCode);
            if (me == null || me.Col >= 3) return null;
            return Roster.Find(s => s.Row == me.Row && s.Col == me.Col + 1);
        }

        public static Vector3 GetDeskWorldPos(string seatCode)
        {
            int idx = Array.IndexOf(SeatCodes, seatCode);
            if (idx < 0 || idx >= SeatDeskPositions.Length) return SeatDeskPositions[5]; // B2 fallback
            return SeatDeskPositions[idx];
        }

        public static float GetPatrolHeat(string seatCode)
        {
            int idx = Array.IndexOf(SeatCodes, seatCode);
            if (idx < 0 || idx >= SeatPatrolHeat.Length) return 0.5f;
            return SeatPatrolHeat[idx];
        }

        public string GetSeatTacticalReadout(string seatCode)
        {
            StudentProfile left = GetLeftNeighbor(seatCode);
            StudentProfile right = GetRightNeighbor(seatCode);
            float heat = GetPatrolHeat(seatCode);
            string heatLabel = heat >= 0.75f ? "HIGH HEAT (Invigilator passes often)"
                             : heat >= 0.45f ? "MEDIUM HEAT (Moderate patrol)"
                             : "COLD CORNER (Low patrol, tight sightlines)";

            string lStr = left != null ? $"{left.Name} ({left.AveragePercent}%)" : "Wall";
            string rStr = right != null ? $"{right.Name} ({right.AveragePercent}%)" : "Wall";
            int sightlines = (seatCode.StartsWith("B") ? 4 : seatCode.StartsWith("A") ? 2 : 3);
            return $"Seat {seatCode} · Left: {lStr} · Right: {rStr} · Sightlines: {sightlines} desks · {heatLabel}";
        }
    }
}
