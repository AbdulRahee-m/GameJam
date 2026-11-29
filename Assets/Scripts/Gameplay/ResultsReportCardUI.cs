using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Editorial Paper Report Card:
    /// Modest Ivory (#F5EBD7) printed exam transcript sheet with deep Ink (#162F39) text,
    /// thin Teal (#346B6B) ruled rows, a Brick Red (#9E3E35) tilted grading-pencil stamp,
    /// one honest recorded incident line, and the exact same keyboard/mouse row nav as the start menu!
    /// </summary>
    public class ResultsReportCardUI : MonoBehaviour
    {
        public static ResultsReportCardUI Instance { get; private set; }

        private Canvas canvas;
        private Text headlineText;
        private Text incidentText;
        private Text gradeStampText;
        private Text statsLeftText;
        private Text statsRightText;
        private Image roastCardAccent;
        private Text roastHeaderText;
        private Text roastBodyText;

        private readonly GameObject[] rowObjs = new GameObject[3];
        private readonly Text[] rowPointers = new Text[3];
        private readonly Text[] rowLabels = new Text[3];
        private readonly Image[] rowUnderlines = new Image[3];
        private bool canRetryPaper = true;
        private int selectedIndex;
        private bool isOpen;
        private float openGuardTimer;
        private static int roastSequenceIndex;

        // ===================== CONTEXT-AWARE SARCASTIC ROAST POOLS =====================
        private static readonly string[] RoastCaughtPhone =
        {
            "\"Busted on a toilet fighting a Banana Loan pop-up ad. Truly the lowest point in Westwood history.\"",
            "\"You risked your entire diploma for a 10% battery phone and still lost to a fake close button.\"",
            "\"Caught mid-scroll in stall #1. Next time try studying instead of downloading 64GB of extra brain RAM.\""
        };

        private static readonly string[] RoastCaughtMirror =
        {
            "\"Stared into a bathroom mirror for 30 seconds and still couldn't see Mr. Sterling standing right behind you.\"",
            "\"Unfolded an answer key the size of a road map in the school restroom. Master criminal energy.\"",
            "\"Objects in the washroom mirror are significantly angrier and closer than they appear.\""
        };

        private static readonly string[] RoastBetrayed =
        {
            "\"Paid your lunch money for answers and bought a VIP express ticket straight to Principal Hale.\"",
            "\"Pro tip: never outsource your academic future to someone with a 9/10 disciplinary record.\"",
            "\"They pocketed your cash, smiled politely, and speedran straight to the faculty desk. Respect the hustle.\"",
            "\"You tried to run an underground exam cartel and got taken down before question two.\""
        };

        private static readonly string[] RoastLateBell =
        {
            "\"Five full minutes to walk down one hallway and you still got locked out before touching a pencil.\"",
            "\"Didn't even fail the exam — failed the doorknob. Westwood's toughest boss fight claimed another victim.\"",
            "\"Somewhere in Room 102, your desk is sitting empty and somehow scoring higher than you.\""
        };

        private static readonly string[] RoastAbsentBell =
        {
            "\"Legend says you're still hiding in washroom stall #1 waiting for the bell to forgive you.\"",
            "\"Asked for a 30-second pass and treated it like a permanent relocation. Bold strategy.\"",
            "\"Mr. Sterling collected every paper except yours, which is currently filing a missing-person report.\""
        };

        private static readonly string[] RoastCaughtDesk =
        {
            "\"You leaned so far over your neighbor's desk you practically needed a boarding pass.\"",
            "\"Subtlety called. It dropped out of Westwood Academy too.\"",
            "\"Even the grainy hallway security camera from 2004 captured that in crisp 4K.\"",
            "\"Mr. Sterling didn't even need to patrol — your neck stretched halfway across Row B like a giraffe.\""
        };

        private static readonly string[] RoastFailedBlank =
        {
            "\"Handed in a paper so blank the exam board considered framing it as minimalist modern art.\"",
            "\"Zero cheating, barely a drop of ink — thank you for bravely conserving school pencil graphite.\"",
            "\"You sat in that chair for the entire exam and produced pure, uninterrupted silence. Truly inspiring.\"",
            "\"Did you forget [P] opens the paper, or were you conducting a peaceful protest against grades?\""
        };

        private static readonly string[] RoastFailedWrong =
        {
            "\"Didn't even get caught cheating and STILL failed. Honestly, that takes rare natural talent.\"",
            "\"Ticked every box with the reckless confidence of someone who slept through the entire semester.\"",
            "\"Statistical probability says guessing randomly should do better than that — you beat the math in reverse.\"",
            "\"Zero disciplinary strikes, zero correct theories. At least your parents can say you failed with integrity.\""
        };

        private static readonly string[] RoastPassedC =
        {
            "\"Survived by half a prayer and a crooked desk mirror. Definitely keep this transcript off the fridge.\"",
            "\"Passed with a C — officially certified in half of a completely ridiculous theory. Employers are weeping.\"",
            "\"Scraped past the fail line by a millimeter. Mr. Sterling is squinting at your paper like it owes him money.\"",
            "\"Technically a pass! The bar was on the floor and you heroically limboed right over it.\""
        };

        private static readonly string[] RoastPassedHigh =
        {
            "\"Somewhere right now, the straight-A kid who studied 14 hours straight just got grounded for a month because YOU beat their score without opening a notebook.\"",
            "\"You broke the class curve so hard the front-row valedictorian just lost their Wi-Fi privileges. Sleep well tonight.\"",
            "\"A suspiciously spotless score from someone who woke up five minutes before the bell. Principal Hale is scheduling a UV-light inspection of your forearms.\"",
            "\"Top of the class without studying a single minute — the honor-roll kid in Row A is currently having an existential crisis in the hallway because of you.\"",
            "\"Westwood's academic integrity just flatlined, the top student's parents are furious, and somehow you're walking out with honors.\""
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildPaperReportCardUI();
        }

        public void ShowResults(ExamRunSummary s)
        {
            isOpen = true;
            openGuardTimer = 0.20f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            string grade;
            string headline;

            if (s.CaughtWithPhone)          { grade = "F"; headline = "DISQUALIFIED — PHONE IN THE EXAM HALL"; }
            else if (s.ReportedByClassmate) { grade = "F"; headline = "SOLD OUT BY A CLASSMATE"; }
            else if (s.MissedLateBell)      { grade = "F"; headline = "LOCKED OUT AT THE LATE BELL"; }
            else if (s.AbsentAtBell)        { grade = "F"; headline = "ABSENT WHEN PAPERS WERE COLLECTED"; }
            else if (s.CaughtWithMirrorNote){ grade = "F"; headline = "CAUGHT WITH THE MIRROR NOTE"; }
            else if (s.CaughtRedHanded)     { grade = "F"; headline = "CAUGHT RED-HANDED"; }
            else if (!s.Passed || !ExamPaperDeal.IsPassingScore(s.FinalScorePercent))
            {
                grade = "F";
                headline = $"FAILED — {Mathf.RoundToInt(ExamPaperDeal.FailCeilingMarks)} MARKS OR FEWER";
            }
            else
            {
                // One shared curve, so the stamp here can never disagree with the Permanent Record.
                grade = ExamPaperDeal.GradeLetterForScore(s.FinalScorePercent, s.TeacherWarnings);

                if (!PermanentRecord.EndlessMode && s.ExamDayNumber >= PermanentRecord.FinalExamDay)
                                               headline = "WESTWOOD ACADEMY GRADUATE — DIPLOMA EARNED!";
                else if (grade == "S")         headline = "EXAM RECORD — CLEAN PERFECT";
                else if (grade == "A")         headline = s.FinalScorePercent >= ExamPaperDeal.GradeSMinMarks
                                                            ? "EXAM RECORD — PERFECT"
                                                            : "EXAM RECORD — HONOR ROLL";
                else if (grade == "B")         headline = "EXAM RECORD — PASSED";
                else                           headline = "EXAM RECORD — BARELY PASSED";
            }

            headlineText.text = headline;
            gradeStampText.text = grade;
            if (s.Passed && !PermanentRecord.EndlessMode && s.ExamDayNumber >= PermanentRecord.FinalExamDay)
            {
                string honorTitle = grade == "S" || grade == "A"
                    ? "Valedictorian of Questionable Ethics — You conquered all 3 Finals Days!"
                    : "Master of Five-Minute Prep — You survived all 3 Finals Days and graduated!";
                incidentText.text = honorTitle;
            }
            else
            {
                incidentText.text = string.IsNullOrEmpty(s.TrueIncidentLine) ? "" : s.TrueIncidentLine;
            }

            int tm = Mathf.FloorToInt(s.ExamTimeLeft / 60f);
            int ts = Mathf.FloorToInt(s.ExamTimeLeft % 60f);

            statsLeftText.text =
                "Student Candidate\n" +
                "Exam Day\n" +
                "Subject Paper\n" +
                "Answers Correct\n" +
                "Final Score\n" +
                "Time Remaining\n" +
                "Warnings & Close Calls\n" +
                "Campus Pets Befriended";

            string bonusStr = s.BellBonusMarks > 0.05f ? $" (includes +{s.BellBonusMarks:0.0} early bell bonus)" : "";
            string catStr = s.CatsFedCount >= 3 ? "All 3 Pets Befriended!" : $"{s.CatsFedCount} of 3";
            statsRightText.text =
                $"{PlayerProfileManager.PlayerName}\n" +
                $"Day {Mathf.Max(1, s.ExamDayNumber)} — {(string.IsNullOrEmpty(s.DailyNoticeHeadline) ? s.ScenarioName : s.DailyNoticeHeadline)}\n" +
                $"{(string.IsNullOrEmpty(s.TheoryName) ? s.ScenarioName : s.TheoryName)}\n" +
                $"{s.QuestionsCorrect} of {s.QuestionsWritten} written ({s.QuestionsBlank} blank)\n" +
                $"{Mathf.RoundToInt(s.FinalScorePercent)} / 100{bonusStr}\n" +
                $"{tm:00}:{ts:00}\n" +
                $"{s.TeacherWarnings} warnings, {s.CloseCalls} close calls\n" +
                catStr;

            canRetryPaper = !s.MissedLateBell && !s.ReportedDuringPrep;
            ApplyRoastRemark(s, grade);
            rowObjs[0].SetActive(canRetryPaper);

            // A Three Day run stops at Day 3. There is no next paper to continue to, so the only
            // way on is back to the menu — which is what makes the diploma an ending.
            bool runIsOver = !PermanentRecord.EndlessMode &&
                             Mathf.Max(1, s.ExamDayNumber) >= PermanentRecord.FinalExamDay;
            if (rowObjs[1] != null) rowObjs[1].SetActive(!runIsOver);

            if (rowLabels[1] != null && !runIsOver)
            {
                int nextDay = Mathf.Max(1, s.ExamDayNumber) + 1;
                rowLabels[1].text = nextDay == PermanentRecord.FinalExamDay
                                      ? $"Continue to Final Day (Day {nextDay})"
                                  : PermanentRecord.EndlessMode
                                      ? $"Continue Endless Finals (Day {nextDay})"
                                      : $"Continue to Exam Day {nextDay}";
            }
            if (rowLabels[2] != null)
                rowLabels[2].text = runIsOver ? "Finish — back to the Start Menu" : "Quit to Start Menu";

            selectedIndex = canRetryPaper ? 0 : (runIsOver ? 2 : 1);
            RefreshRowSelection();
            canvas.gameObject.SetActive(true);
        }

        public void Hide()
        {
            isOpen = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!isOpen) return;
            if (openGuardTimer > 0f) { openGuardTimer -= Time.unscaledDeltaTime; return; }

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            // Skip any row that is hidden, so arrowing never lands on "continue" when the
            // Three Day run has already finished and there is nothing to continue to.
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                SetSelected(NextSelectableRow(selectedIndex, +1));
            else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                SetSelected(NextSelectableRow(selectedIndex, -1));
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                ActivateSelected();
        }

        private bool RowSelectable(int i) =>
            rowObjs[i] != null && rowObjs[i].activeSelf && (i != 0 || canRetryPaper);

        private int NextSelectableRow(int from, int step)
        {
            for (int i = from + step; i >= 0 && i <= 2; i += step)
                if (RowSelectable(i)) return i;
            return from;
        }

        private void SetSelected(int idx)
        {
            if (idx == 0 && !canRetryPaper) idx = 1;
            idx = Mathf.Clamp(idx, 0, 2);
            if (selectedIndex == idx) return;
            selectedIndex = idx;
            AudioManager.Instance?.PlayDialogueBlip();
            RefreshRowSelection();
        }

        private void ActivateRow(int idx)
        {
            if (!isOpen || openGuardTimer > 0f) return;
            SetSelected(idx);
            ActivateSelected();
        }

        private void ActivateSelected()
        {
            isOpen = false;
            AudioManager.Instance?.PlayDialogueBlip();
            if (selectedIndex == 0 && canRetryPaper)
                GameFlowManager.Instance?.RetryThisPaper();
            else if (selectedIndex == 1)
                GameFlowManager.Instance?.StartNewPaper();
            else
                GameFlowManager.Instance?.OpenStartMenu();
        }

        private void RefreshRowSelection()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            for (int i = 0; i < 3; i++)
            {
                bool active = (i == selectedIndex);
                if (rowPointers[i] != null)
                {
                    rowPointers[i].text = active ? "▸" : "";
                    rowPointers[i].color = th.ink;
                }
                if (rowLabels[i] != null)
                {
                    rowLabels[i].color = active ? th.ink : th.teal;
                    rowLabels[i].fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
                }
                if (rowUnderlines[i] != null)
                {
                    rowUnderlines[i].enabled = active;
                    rowUnderlines[i].color = th.ochre;
                }
            }
        }

        private void ApplyRoastRemark(ExamRunSummary s, string grade)
        {
            if (roastHeaderText == null || roastBodyText == null) return;

            ExamPanicUITheme th = ExamPanicUITheme.Current;
            string header;
            string[] pool;
            bool passedStyle = false;

            if (s.CaughtWithPhone)
            {
                header = "EXAMINER'S MARGIN NOTE  ·  BATHROOM CONTRABAND";
                pool = RoastCaughtPhone;
            }
            else if (s.CaughtWithMirrorNote)
            {
                header = "EXAMINER'S MARGIN NOTE  ·  MIRROR INCIDENT";
                pool = RoastCaughtMirror;
            }
            else if (s.ReportedByClassmate)
            {
                header = s.ReportedDuringPrep
                    ? "PRINCIPAL HALE'S NOTE  ·  PRE-EXAM SNITCHING"
                    : "EXAMINER'S MARGIN NOTE  ·  CLASSMATE BETRAYAL";
                pool = RoastBetrayed;
            }
            else if (s.MissedLateBell)
            {
                header = "EXAMINER'S MARGIN NOTE  ·  TARDINESS";
                pool = RoastLateBell;
            }
            else if (s.AbsentAtBell)
            {
                header = "EXAMINER'S MARGIN NOTE  ·  MISSING CANDIDATE";
                pool = RoastAbsentBell;
            }
            else if (s.CaughtRedHanded)
            {
                header = "EXAMINER'S MARGIN NOTE  ·  DISCIPLINARY BUST";
                pool = RoastCaughtDesk;
            }
            else if (grade == "F")
            {
                if (s.QuestionsWritten == 0 || s.QuestionsBlank >= 5)
                {
                    header = "EXAMINER'S MARGIN NOTE  ·  BLINDINGLY BLANK";
                    pool = RoastFailedBlank;
                }
                else
                {
                    header = "EXAMINER'S MARGIN NOTE  ·  CONFIDENTLY WRONG";
                    pool = RoastFailedWrong;
                }
            }
            else if (grade == "C")
            {
                header = "EXAMINER'S MARGIN NOTE  ·  BARELY SURVIVED";
                pool = RoastPassedC;
                passedStyle = true;
            }
            else
            {
                header = "WESTWOOD ACADEMIC BOARD  ·  CURVE ALERT";
                pool = RoastPassedHigh;
                passedStyle = true;
            }

            int pick = Mathf.Abs(s.RunSeed + roastSequenceIndex * 7 + s.ExamDayNumber * 13) % pool.Length;
            roastSequenceIndex++;

            Color accent = passedStyle ? th.teal : th.brickRed;
            roastHeaderText.text = header;
            roastHeaderText.color = accent;
            roastBodyText.text = pool[pick];
            if (roastCardAccent != null) roastCardAccent.color = accent;
        }

        private void BuildPaperReportCardUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;

            GameObject go = new GameObject("ResultsCard_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Subtle dark Ink backdrop
            GameObject bg = new GameObject("Backdrop");
            bg.transform.SetParent(go.transform, false);
            RectTransform bRt = bg.AddComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = th.WithAlpha(th.ink, 0.78f);
            bgImg.raycastTarget = false;

            // Westwood Atelier Alabaster Printed Transcript Sheet
            GameObject sheet = new GameObject("IvoryReportSheet");
            sheet.transform.SetParent(go.transform, false);
            RectTransform cRt = sheet.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(880f, 740f);
            Image sheetImg = sheet.AddComponent<Image>();
            sheetImg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.PaperCream, AcademyUIArt.Hairline, 16, 2);
            sheetImg.type = Image.Type.Sliced;
            sheetImg.raycastTarget = false;
            Shadow sh = sheet.AddComponent<Shadow>();
            sh.effectColor = new Color(0.03f, 0.05f, 0.09f, 0.48f);
            sh.effectDistance = new Vector2(0f, -10f);

            // Crisp top Teal rule + Official Westwood Crest Seal
            MakeRule(sheet.transform, th.teal, new Vector2(0.06f, 0.870f), new Vector2(0.94f, 0.876f));

            Sprite crestSp = AcademyUIArt.GetWestwoodCrestSprite();
            if (crestSp != null)
            {
                GameObject seal = new GameObject("WestwoodReportCrest");
                seal.transform.SetParent(sheet.transform, false);
                RectTransform seRt = seal.AddComponent<RectTransform>();
                seRt.anchorMin = new Vector2(0.055f, 0.885f); seRt.anchorMax = new Vector2(0.130f, 0.975f);
                seRt.offsetMin = Vector2.zero; seRt.offsetMax = Vector2.zero;
                Image seImg = seal.AddComponent<Image>();
                seImg.sprite = crestSp;
                seImg.preserveAspect = true;
                seImg.raycastTarget = false;
            }

            headlineText = MakeTxt(sheet.transform, "Headline", th.displayFont, 32, FontStyle.Bold, th.ink,
                TextAnchor.MiddleLeft, new Vector2(crestSp != null ? 0.140f : 0.06f, 0.885f), new Vector2(0.76f, 0.968f));
            headlineText.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Brick Red (#9E3E35) Tilted Grading-Pencil Stamp (clears ruled table cleanly!)
            GameObject stamp = new GameObject("BrickRedStamp");
            stamp.transform.SetParent(sheet.transform, false);
            RectTransform sRt = stamp.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.79f, 0.755f); sRt.anchorMax = new Vector2(0.95f, 0.955f);
            sRt.offsetMin = Vector2.zero; sRt.offsetMax = Vector2.zero;
            sRt.localRotation = Quaternion.Euler(0f, 0f, -10f);
            Image stBorder = stamp.AddComponent<Image>();
            stBorder.color = th.brickRed;
            stBorder.raycastTarget = false;

            GameObject stInner = new GameObject("Inner");
            stInner.transform.SetParent(stamp.transform, false);
            RectTransform siRt = stInner.AddComponent<RectTransform>();
            siRt.anchorMin = Vector2.zero; siRt.anchorMax = Vector2.one;
            siRt.offsetMin = new Vector2(4f, 4f); siRt.offsetMax = new Vector2(-4f, -4f);
            Image stInImg = stInner.AddComponent<Image>();
            stInImg.color = th.ivory;
            stInImg.raycastTarget = false;

            gradeStampText = MakeTxt(stInner.transform, "Grade", th.displayFont, 82, FontStyle.Bold, th.brickRed,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            gradeStampText.verticalOverflow = VerticalWrapMode.Overflow;

            // Recorded true incident note
            incidentText = MakeTxt(sheet.transform, "Incident", th.uiFont, 19, FontStyle.Bold, th.brickRed,
                TextAnchor.MiddleLeft, new Vector2(0.06f, 0.745f), new Vector2(0.76f, 0.862f));
            incidentText.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Ruled transcript lines (Teal rules cleanly below stamp!)
            for (int r = 0; r < 5; r++)
            {
                float y = 0.678f - r * 0.056f;
                MakeRule(sheet.transform, th.WithAlpha(th.teal, 0.30f), new Vector2(0.06f, y), new Vector2(0.94f, y + 0.003f));
            }

            statsLeftText = MakeTxt(sheet.transform, "StatsLeft", th.uiFont, 18, FontStyle.Normal, th.teal,
                TextAnchor.UpperLeft, new Vector2(0.06f, 0.415f), new Vector2(0.50f, 0.732f));
            statsLeftText.lineSpacing = 1.48f;

            statsRightText = MakeTxt(sheet.transform, "StatsRight", th.uiFont, 18, FontStyle.Bold, th.ink,
                TextAnchor.UpperRight, new Vector2(0.48f, 0.415f), new Vector2(0.94f, 0.732f));
            statsRightText.lineSpacing = 1.48f;

            MakeRule(sheet.transform, th.teal, new Vector2(0.06f, 0.405f), new Vector2(0.94f, 0.410f));

            // Examiner's Margin Note — Sarcastic Post-It Roast Callout Box!
            GameObject roastBox = new GameObject("ExaminerRoastNote");
            roastBox.transform.SetParent(sheet.transform, false);
            RectTransform rbRt = roastBox.AddComponent<RectTransform>();
            rbRt.anchorMin = new Vector2(0.06f, 0.255f); rbRt.anchorMax = new Vector2(0.94f, 0.392f);
            rbRt.offsetMin = Vector2.zero; rbRt.offsetMax = Vector2.zero;
            Image rbImg = roastBox.AddComponent<Image>();
            rbImg.sprite = AcademyUIArt.GetRoundedCard(new Color(0.99f, 0.96f, 0.82f, 1f), AcademyUIArt.BrassGold, 10, 2);
            rbImg.type = Image.Type.Sliced;
            rbImg.raycastTarget = false;

            GameObject accentBar = new GameObject("AccentBar");
            accentBar.transform.SetParent(roastBox.transform, false);
            RectTransform abRt = accentBar.AddComponent<RectTransform>();
            abRt.anchorMin = new Vector2(0.008f, 0.12f); abRt.anchorMax = new Vector2(0.018f, 0.88f);
            abRt.offsetMin = Vector2.zero; abRt.offsetMax = Vector2.zero;
            roastCardAccent = accentBar.AddComponent<Image>();
            roastCardAccent.color = th.brickRed;
            roastCardAccent.raycastTarget = false;

            roastHeaderText = MakeTxt(roastBox.transform, "RoastHeader", th.uiFont, 13, FontStyle.Bold, th.brickRed,
                TextAnchor.MiddleLeft, new Vector2(0.035f, 0.68f), new Vector2(0.97f, 0.94f));

            roastBodyText = MakeTxt(roastBox.transform, "RoastBody", th.uiFont, 16, FontStyle.BoldAndItalic, AcademyUIArt.InkDark,
                TextAnchor.MiddleLeft, new Vector2(0.035f, 0.05f), new Vector2(0.97f, 0.67f));
            roastBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            roastBodyText.verticalOverflow = VerticalWrapMode.Truncate;
            roastBodyText.lineSpacing = 1.12f;

            // Same clean selection rows as the Start Menu!
            BuildActionRow(sheet.transform, 0, "Retry this paper", new Vector2(0.06f, 0.168f), new Vector2(0.66f, 0.236f), th);
            BuildActionRow(sheet.transform, 1, "New paper",        new Vector2(0.06f, 0.096f), new Vector2(0.66f, 0.164f), th);
            BuildActionRow(sheet.transform, 2, "Return to menu",   new Vector2(0.06f, 0.024f), new Vector2(0.66f, 0.092f), th);

            go.SetActive(false);
        }

        private void BuildActionRow(Transform parent, int index, string label, Vector2 aMin, Vector2 aMax, ExamPanicUITheme th)
        {
            GameObject row = new GameObject($"ReportRow_{index}");
            row.transform.SetParent(parent, false);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            rowObjs[index] = row;

            Image hit = row.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.001f);
            Button btn = row.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            int captured = index;
            btn.onClick.AddListener(() => ActivateRow(captured));

            EventTrigger et = row.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => SetSelected(captured));
            et.triggers.Add(enter);

            rowPointers[index] = MakeTxt(row.transform, "Ptr", th.uiFont, 26, FontStyle.Bold, th.ink,
                TextAnchor.MiddleLeft, new Vector2(0f, 0.12f), new Vector2(0.07f, 0.94f));
            rowLabels[index] = MakeTxt(row.transform, "Lbl", th.uiFont, 26, FontStyle.Bold, th.ink,
                TextAnchor.MiddleLeft, new Vector2(0.07f, 0.12f), new Vector2(1f, 0.94f));
            rowLabels[index].text = label;

            GameObject uGO = new GameObject("Underline");
            uGO.transform.SetParent(row.transform, false);
            RectTransform uRt = uGO.AddComponent<RectTransform>();
            uRt.anchorMin = new Vector2(0.07f, 0.04f); uRt.anchorMax = new Vector2(0.46f, 0.10f);
            uRt.offsetMin = Vector2.zero; uRt.offsetMax = Vector2.zero;
            rowUnderlines[index] = uGO.AddComponent<Image>();
            rowUnderlines[index].color = th.ochre;
            rowUnderlines[index].raycastTarget = false;
        }

        private static void MakeRule(Transform parent, Color col, Vector2 aMin, Vector2 aMax)
        {
            GameObject r = new GameObject("Rule");
            r.transform.SetParent(parent, false);
            RectTransform rt = r.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Image img = r.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }

        private static Text MakeTxt(Transform parent, string name, Font font, int size, FontStyle style,
            Color col, TextAnchor align, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Text t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style;
            t.color = col; t.alignment = align;
            t.raycastTarget = false;
            return t;
        }
    }
}
