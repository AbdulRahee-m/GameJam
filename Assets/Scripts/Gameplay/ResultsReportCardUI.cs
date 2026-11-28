using UnityEngine;
using UnityEngine.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Final School Report Card screen:
    /// - Single-source-of-truth Grade Stamp (S: 100 & 0 warnings, A: 90+ or 100 w/ warn, B: 75+, C: 60+, F: <60/Caught/Absent)
    /// - One TRUE event-verified incident line from ExamEventLedger (never fabricated!)
    /// - Includes Close Calls, Warnings, Scenario, Seed, and two prominent choices: "Retry this paper" & "New paper" + School Run!
    /// </summary>
    public class ResultsReportCardUI : MonoBehaviour
    {
        public static ResultsReportCardUI Instance { get; private set; }

        private Canvas canvas;
        private Text headlineText;
        private Text gradeStampText;
        private Image gradeStampBg;
        private Text incidentText;
        private Text statsText;
        private GameObject retryBtnObj;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildResultsUI();
        }

        public void ShowResults(ExamRunSummary s)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            string grade;
            string headline;
            Color stampCol;

            if (s.MissedLateBell)
            {
                grade = "F";
                headline = "LOCKED OUT OF THE EXAM HALL!";
                stampCol = new Color(0.86f, 0.18f, 0.18f);
            }
            else if (s.AbsentAtBell)
            {
                grade = "F";
                headline = "ABSENT WHEN PAPERS WERE COLLECTED!";
                stampCol = new Color(0.86f, 0.16f, 0.16f);
            }
            else if (s.CaughtWithMirrorNote)
            {
                grade = "F";
                headline = "CAUGHT WITH THE MIRROR NOTE!";
                stampCol = new Color(0.90f, 0.12f, 0.14f);
            }
            else if (s.CaughtRedHanded)
            {
                grade = "F";
                headline = "CAUGHT RED-HANDED!";
                stampCol = new Color(0.88f, 0.14f, 0.14f);
            }
            else if (!s.Passed || s.FinalScorePercent < 60f)
            {
                grade = "F";
                headline = "FAILED — NEEDED 60 MARKS TO PASS";
                stampCol = new Color(0.84f, 0.22f, 0.18f);
            }
            else if (s.FinalScorePercent >= 99.9f && s.TeacherWarnings == 0)
            {
                grade = "S";
                headline = "S · CLEAN MASTERMIND!";
                stampCol = new Color(0.96f, 0.76f, 0.14f);
            }
            else if (s.FinalScorePercent >= 90f)
            {
                grade = "A";
                headline = s.FinalScorePercent >= 99.9f ? "A · PERFECT SCORE (1 WARNING)" : "A · HONOR ROLL!";
                stampCol = new Color(0.18f, 0.76f, 0.42f);
            }
            else if (s.FinalScorePercent >= 75f)
            {
                grade = "B";
                headline = "B · SMOOTH OPERATOR!";
                stampCol = new Color(0.22f, 0.64f, 0.92f);
            }
            else
            {
                grade = "C";
                headline = "C · BARELY SURVIVED!";
                stampCol = new Color(0.92f, 0.62f, 0.20f);
            }

            headlineText.text = headline;
            gradeStampText.text = grade;
            gradeStampBg.color = stampCol;
            incidentText.text = string.IsNullOrEmpty(s.TrueIncidentLine) ? "Exam concluded." : $"\"{s.TrueIncidentLine}\"";

            int tm = Mathf.FloorToInt(s.ExamTimeLeft / 60f);
            int ts = Mathf.FloorToInt(s.ExamTimeLeft % 60f);
            statsText.text =
                $"Paper Scenario:        {s.ScenarioName}  (Seed #{s.RunSeed})\n" +
                $"Final Written Score:  {Mathf.RoundToInt(s.FinalScorePercent)} / 100\n" +
                $"Teacher Warnings:     {s.TeacherWarnings}\n" +
                $"Close Calls:            {s.CloseCalls}\n" +
                $"Times Peeked / Read: {s.TimesPeeked}\n" +
                $"Exam Time Left:        {tm:00}:{ts:00}";

            retryBtnObj.SetActive(!s.MissedLateBell);
            canvas.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void BuildResultsUI()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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

            GameObject bg = new GameObject("Backdrop");
            bg.transform.SetParent(go.transform, false);
            RectTransform bRt = bg.AddComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.07f, 0.86f);

            GameObject card = new GameObject("ReportCard");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(880f, 600f);
            card.AddComponent<Image>().color = new Color(0.08f, 0.11f, 0.16f, 0.98f);

            headlineText = MakeTxt(card.transform, "Headline", font, 30, FontStyle.Bold, new Color(0.99f, 0.88f, 0.48f),
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.83f), new Vector2(0.95f, 0.95f));

            GameObject stamp = new GameObject("GradeStamp");
            stamp.transform.SetParent(card.transform, false);
            RectTransform sRt = stamp.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.75f, 0.45f); sRt.anchorMax = new Vector2(0.94f, 0.77f);
            sRt.offsetMin = Vector2.zero; sRt.offsetMax = Vector2.zero;
            sRt.localRotation = Quaternion.Euler(0f, 0f, -10f);
            gradeStampBg = stamp.AddComponent<Image>();
            gradeStampText = MakeTxt(stamp.transform, "Grade", font, 88, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            incidentText = MakeTxt(card.transform, "Incident", font, 20, FontStyle.Bold, new Color(0.54f, 0.92f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.06f, 0.66f), new Vector2(0.72f, 0.81f));

            statsText = MakeTxt(card.transform, "Stats", font, 19, FontStyle.Bold, new Color(0.84f, 0.90f, 0.97f),
                TextAnchor.UpperLeft, new Vector2(0.06f, 0.24f), new Vector2(0.72f, 0.64f));
            statsText.lineSpacing = 1.35f;

            // Two prominent choices: RETRY THIS PAPER & NEW PAPER (+ School Run button!)
            Button retryPaper = MakeBtn(card.transform, "RetryPaperBtn", font, new Color(0.18f, 0.56f, 0.88f),
                new Vector2(0.06f, 0.11f), new Vector2(0.49f, 0.21f), "RETRY THIS PAPER (SAME SEED)");
            retryPaper.onClick.AddListener(() => GameFlowManager.Instance?.RetryThisPaper());
            retryBtnObj = retryPaper.gameObject;

            Button newPaper = MakeBtn(card.transform, "NewPaperBtn", font, new Color(0.16f, 0.64f, 0.38f),
                new Vector2(0.52f, 0.11f), new Vector2(0.94f, 0.21f), "NEW PAPER (NEXT SCENARIO)");
            newPaper.onClick.AddListener(() => GameFlowManager.Instance?.StartNewPaper());

            Button schoolRun = MakeBtn(card.transform, "SchoolMenuBtn", font, new Color(0.28f, 0.32f, 0.42f),
                new Vector2(0.28f, 0.02f), new Vector2(0.72f, 0.09f), "MAIN MENU / SCHOOL RUN");
            schoolRun.onClick.AddListener(() => GameFlowManager.Instance?.OpenStartMenu());

            go.SetActive(false);
        }

        private static Button MakeBtn(Transform parent, string name, Font font, Color col,
            Vector2 aMin, Vector2 aMax, string label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = col;
            Button b = go.AddComponent<Button>();
            b.targetGraphic = img;
            MakeTxt(go.transform, "Txt", font, 18, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = label;
            return b;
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
            return t;
        }
    }
}
