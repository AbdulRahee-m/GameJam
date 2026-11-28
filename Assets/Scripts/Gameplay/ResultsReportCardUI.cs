using UnityEngine;
using UnityEngine.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Final School Transcript / Results Report Card screen with bold Grade Stamp (S/A/B/C/F),
    /// full run stats, and instant Retry Exam / Play Again buttons.
    /// </summary>
    public class ResultsReportCardUI : MonoBehaviour
    {
        public static ResultsReportCardUI Instance { get; private set; }

        private Canvas canvas;
        private Text headlineText;
        private Text gradeStampText;
        private Image gradeStampBg;
        private Text flavorText;
        private Text statsText;
        private GameObject retryExamBtnObj;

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
            string flavor;
            Color stampCol;

            if (s.MissedLateBell)
            {
                grade = "F";
                headline = "LOCKED OUT OF THE EXAM HALL!";
                flavor = "You got too greedy during Prep Phase and missed the Late Bell!";
                stampCol = new Color(0.86f, 0.18f, 0.18f);
            }
            else if (s.CaughtRedHanded)
            {
                grade = "F";
                headline = "CAUGHT RED-HANDED!";
                flavor = "The Invigilator snatched your exam paper right off the desk. See you in Summer School!";
                stampCol = new Color(0.88f, 0.14f, 0.14f);
            }
            else if (!s.Passed)
            {
                grade = "F";
                headline = "TIME UP — FAILED THE EXAM!";
                flavor = $"You only reached {Mathf.RoundToInt(s.FinalScorePercent)}% (needed 60% to pass). Grab more cheats next run!";
                stampCol = new Color(0.84f, 0.22f, 0.18f);
            }
            else if (s.FinalScorePercent >= 99.5f && s.TeacherWarnings == 0 && s.ExamTimeLeft >= 20f)
            {
                grade = "S";
                headline = "EXAM MASTERMIND — PASSED!";
                flavor = "100% score, ZERO warnings, ice in your veins. Legend of the school!";
                stampCol = new Color(0.96f, 0.76f, 0.14f);
            }
            else if (s.FinalScorePercent >= 90f)
            {
                grade = "A";
                headline = "HONOR ROLL... SOMEHOW!";
                flavor = "The teachers have no idea how you pulled this off without studying!";
                stampCol = new Color(0.18f, 0.76f, 0.42f);
            }
            else if (s.FinalScorePercent >= 75f)
            {
                grade = "B";
                headline = "SMOOTH OPERATOR — PASSED!";
                flavor = "Solid grade and lived to tell the tale!";
                stampCol = new Color(0.22f, 0.64f, 0.92f);
            }
            else
            {
                grade = "C";
                headline = "BARELY SURVIVED!";
                flavor = "A pass is a pass!! Never cutting it this close again... probably.";
                stampCol = new Color(0.92f, 0.62f, 0.20f);
            }

            headlineText.text = headline;
            gradeStampText.text = grade;
            gradeStampBg.color = stampCol;
            flavorText.text = flavor;

            int tm = Mathf.FloorToInt(s.ExamTimeLeft / 60f);
            int ts = Mathf.FloorToInt(s.ExamTimeLeft % 60f);
            statsText.text =
                $"Final Exam Score:        {Mathf.RoundToInt(s.FinalScorePercent)}%\n" +
                $"Prep Tools Gathered:   {s.ToolsGathered} / 6\n" +
                $"Teacher Warnings:       {s.TeacherWarnings}\n" +
                $"Times Peeked / Cheated: {s.TimesPeeked}\n" +
                $"Peak Suspicion:           {Mathf.RoundToInt(s.PeakSuspicion)}%\n" +
                $"Exam Time Left:          {tm:00}:{ts:00}";

            retryExamBtnObj.SetActive(!s.MissedLateBell);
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

            // Backdrop
            GameObject bg = new GameObject("Backdrop");
            bg.transform.SetParent(go.transform, false);
            RectTransform bRt = bg.AddComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.07f, 0.86f);

            // Report Card Panel
            GameObject card = new GameObject("ReportCard");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(840f, 580f);
            card.AddComponent<Image>().color = new Color(0.08f, 0.11f, 0.16f, 0.98f);

            headlineText = MakeTxt(card.transform, "Headline", font, 32, FontStyle.Bold, new Color(0.99f, 0.88f, 0.48f),
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.95f));

            // Bold Grade Stamp Badge
            GameObject stamp = new GameObject("GradeStamp");
            stamp.transform.SetParent(card.transform, false);
            RectTransform sRt = stamp.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.74f, 0.44f); sRt.anchorMax = new Vector2(0.93f, 0.76f);
            sRt.offsetMin = Vector2.zero; sRt.offsetMax = Vector2.zero;
            sRt.localRotation = Quaternion.Euler(0f, 0f, -10f);
            gradeStampBg = stamp.AddComponent<Image>();
            gradeStampText = MakeTxt(stamp.transform, "Grade", font, 88, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            flavorText = MakeTxt(card.transform, "Flavor", font, 20, FontStyle.Normal, new Color(0.90f, 0.93f, 0.98f),
                TextAnchor.MiddleLeft, new Vector2(0.07f, 0.66f), new Vector2(0.70f, 0.80f));

            statsText = MakeTxt(card.transform, "Stats", font, 20, FontStyle.Bold, new Color(0.80f, 0.88f, 0.96f),
                TextAnchor.UpperLeft, new Vector2(0.07f, 0.22f), new Vector2(0.70f, 0.64f));
            statsText.lineSpacing = 1.35f;

            // Buttons
            Button retryExam = MakeBtn(card.transform, "RetryExamBtn", font, new Color(0.18f, 0.56f, 0.88f),
                new Vector2(0.08f, 0.05f), new Vector2(0.48f, 0.16f), "RETRY EXAM PHASE");
            retryExam.onClick.AddListener(() => GameFlowManager.Instance?.RetryExamPhaseOnly());
            retryExamBtnObj = retryExam.gameObject;

            Button fullRestart = MakeBtn(card.transform, "PlayAgainBtn", font, new Color(0.18f, 0.64f, 0.38f),
                new Vector2(0.52f, 0.05f), new Vector2(0.92f, 0.16f), "PLAY AGAIN (FULL RUN)");
            fullRestart.onClick.AddListener(() => GameFlowManager.Instance?.RestartFullRun());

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
            MakeTxt(go.transform, "Txt", font, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = label;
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
