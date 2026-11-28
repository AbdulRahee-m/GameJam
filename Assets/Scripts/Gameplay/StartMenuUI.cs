using UnityEngine;
using UnityEngine.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Crisp Launch Menu Overlay:
    /// Primary Button: "SIT THE EXAM" (instant 2-min Exam at B2 beside Maya & Kai — first decision in seconds!)
    /// Secondary Button: "SCHOOL RUN · START IN THE CORRIDOR" (90s Prep with Kai's Bottle & Library Cart + 35s Rush + 2-min Exam!)
    /// </summary>
    public class StartMenuUI : MonoBehaviour
    {
        public static StartMenuUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private Text scenarioBadge;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildMenuUI();
        }

        public void Show(ExamScenarioKind nextScenario)
        {
            IsOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (scenarioBadge != null)
            {
                scenarioBadge.text = nextScenario == ExamScenarioKind.MixedPapers
                    ? "TODAY'S PAPER: MIXED PAPERS  •  Switch sides when booklets mismatch!"
                    : "TODAY'S PAPER: SILENT HALL  •  Watch out for paper-rustle listening sections!";
            }
            canvas.gameObject.SetActive(true);
        }

        public void Hide()
        {
            IsOpen = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void BuildMenuUI()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject go = new GameObject("StartMenu_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 98;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Subtle translucent dark vignette so the 3D school corridor glows behind the menu!
            GameObject bg = new GameObject("Backdrop");
            bg.transform.SetParent(go.transform, false);
            RectTransform bRt = bg.AddComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.03f, 0.045f, 0.08f, 0.72f);

            // Center hero card
            GameObject card = new GameObject("HeroCard");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(860f, 540f);
            card.AddComponent<Image>().color = new Color(0.07f, 0.095f, 0.145f, 0.96f);

            // Top gold trim
            GameObject trim = new GameObject("GoldTop");
            trim.transform.SetParent(card.transform, false);
            RectTransform trRt = trim.AddComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 1f); trRt.anchorMax = new Vector2(1f, 1f);
            trRt.pivot = new Vector2(0.5f, 1f);
            trRt.sizeDelta = new Vector2(0f, 6f);
            trim.AddComponent<Image>().color = new Color(0.98f, 0.80f, 0.28f, 1f);

            MakeTxt(card.transform, "Title", font, 56, FontStyle.Bold, new Color(0.99f, 0.88f, 0.46f),
                new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.94f)).text = "EXAM PANIC";

            MakeTxt(card.transform, "Tagline", font, 20, FontStyle.Normal, new Color(0.88f, 0.92f, 0.97f),
                new Vector2(0.08f, 0.62f), new Vector2(0.92f, 0.76f)).text =
                "Two minutes to pass. Maya knows the answers. Kai needs one from you.\nThere's a folded answer key behind Mirror 2 — and the teacher gives you 30 seconds.";

            scenarioBadge = MakeTxt(card.transform, "ScenarioBadge", font, 16, FontStyle.Bold, new Color(0.45f, 0.88f, 1f),
                new Vector2(0.06f, 0.52f), new Vector2(0.94f, 0.61f));

            // PRIMARY BUTTON: SIT THE EXAM
            Button btnExam = MakeBtn(card.transform, "SitExamBtn", font, new Color(0.16f, 0.64f, 0.40f),
                new Vector2(0.12f, 0.30f), new Vector2(0.88f, 0.47f),
                "SIT THE EXAM  (Instant Start · Seat B2 · 2:00)");
            btnExam.onClick.AddListener(() => GameFlowManager.Instance?.StartInstantExamRun());

            // SECONDARY BUTTON: SCHOOL RUN (CORRIDOR PREP)
            Button btnSchool = MakeBtn(card.transform, "SchoolRunBtn", font, new Color(0.18f, 0.44f, 0.78f),
                new Vector2(0.12f, 0.13f), new Vector2(0.88f, 0.27f),
                "SCHOOL RUN · START IN THE CORRIDOR  (90s Prep Favors + Exam)");
            btnSchool.onClick.AddListener(() => GameFlowManager.Instance?.StartSchoolRun());

            MakeTxt(card.transform, "ControlsFooter", font, 15, FontStyle.Normal, new Color(0.68f, 0.76f, 0.86f),
                new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.11f)).text =
                "Exam Controls: [A/D] Lean Peek  •  [SPACE] Write  •  [S] Cover  •  [H] Raise Hand (30s Pass)  •  [F] Kai  •  [Enter] Hand In";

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
            MakeTxt(go.transform, "Txt", font, 22, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one).text = label;
            return b;
        }

        private static Text MakeTxt(Transform parent, string name, Font font, int size, FontStyle style,
            Color col, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Text t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style;
            t.color = col; t.alignment = TextAnchor.MiddleCenter;
            return t;
        }
    }
}
