using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Editorial Left-Edge Start Menu (Plan v3 + Single Mandatory School Run Flow):
    /// Always starts from the Intro Cutscene -> Preparation Period -> Bell Rush -> Exam!
    /// Surfaces the player's Permanent Record (Exam Day #N, Best Grade, Streak, Cats Fed).
    /// </summary>
    public class StartMenuUI : MonoBehaviour
    {
        public static StartMenuUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private bool activatedThisOpen;
        private float openGuardTimer;
        private Text recordText;
        private Text rowLabel;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildStartMenuUI();
        }

        public void Show(ExamScenarioKind ignoredScenario)
        {
            IsOpen = true;
            activatedThisOpen = false;
            openGuardTimer = 0.16f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (recordText != null)
                recordText.text = PermanentRecord.GetStartMenuSummaryLine();
            if (rowLabel != null)
                rowLabel.text = $"Start Exam Day #{PermanentRecord.ExamDayNumber}";

            canvas.gameObject.SetActive(true);
        }

        public void Hide()
        {
            IsOpen = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen || activatedThisOpen) return;
            if (openGuardTimer > 0f) { openGuardTimer -= Time.unscaledDeltaTime; return; }

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                ActivateStart();
        }

        private void ActivateStart()
        {
            if (!IsOpen || activatedThisOpen || openGuardTimer > 0f) return;
            activatedThisOpen = true;
            AudioManager.Instance?.PlayDialogueBlip();
            // Always begin with Intro Cutscene -> Preparation Period -> Bell Rush -> Exam!
            GameFlowManager.Instance?.StartSchoolRun();
        }

        private void BuildStartMenuUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;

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

            // Left-edge matte Ink horizontal gradient scrim
            GameObject scrim = new GameObject("LeftInkScrim");
            scrim.transform.SetParent(go.transform, false);
            RectTransform scRt = scrim.AddComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0f, 0f);
            scRt.anchorMax = new Vector2(0.44f, 1f);
            scRt.offsetMin = Vector2.zero;
            scRt.offsetMax = Vector2.zero;
            RawImage scImg = scrim.AddComponent<RawImage>();
            scImg.texture = CreateLeftFadeTexture(th.ink);
            scImg.raycastTarget = false;

            GameObject col = new GameObject("MenuColumn");
            col.transform.SetParent(go.transform, false);
            RectTransform cRt = col.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.05f, 0.20f);
            cRt.anchorMax = new Vector2(0.40f, 0.82f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            // Title
            GameObject tGO = new GameObject("Title");
            tGO.transform.SetParent(col.transform, false);
            RectTransform tRt = tGO.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.62f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            Text title = tGO.AddComponent<Text>();
            title.font = th.displayFont;
            title.text = "EXAM\nPANIC";
            title.fontSize = 104;
            title.lineSpacing = 0.86f;
            title.fontStyle = FontStyle.Bold;
            title.color = th.ivory;
            title.alignment = TextAnchor.LowerLeft;
            title.raycastTarget = false;

            // Tagline
            GameObject subGO = new GameObject("Tagline");
            subGO.transform.SetParent(col.transform, false);
            RectTransform subRt = subGO.AddComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0f, 0.48f);
            subRt.anchorMax = new Vector2(1f, 0.60f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            Text sub = subGO.AddComponent<Text>();
            sub.font = th.uiFont;
            sub.text = "You had 12 years to study. You chose 5 minutes to prepare.";
            sub.fontSize = 21;
            sub.color = th.sage;
            sub.alignment = TextAnchor.UpperLeft;
            sub.raycastTarget = false;

            // Permanent Record Banner
            GameObject recGO = new GameObject("PermanentRecordLine");
            recGO.transform.SetParent(col.transform, false);
            RectTransform rRt = recGO.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 0.37f);
            rRt.anchorMax = new Vector2(1f, 0.46f);
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;
            recordText = recGO.AddComponent<Text>();
            recordText.font = th.uiFont;
            recordText.fontSize = 18;
            recordText.fontStyle = FontStyle.Bold;
            recordText.color = th.ochre;
            recordText.alignment = TextAnchor.MiddleLeft;
            recordText.raycastTarget = false;

            // Single Primary Start Row (ALWAYS goes Cutscene -> Prep -> Bell Rush -> Exam!)
            GameObject row = new GameObject("Row_StartExamDay");
            row.transform.SetParent(col.transform, false);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.19f);
            rt.anchorMax = new Vector2(0.92f, 0.33f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            Image hit = row.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.001f);
            Button btn = row.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(ActivateStart);

            GameObject pGO = new GameObject("Pointer");
            pGO.transform.SetParent(row.transform, false);
            RectTransform pRt = pGO.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 0.14f); pRt.anchorMax = new Vector2(0.08f, 0.92f);
            pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
            Text pTxt = pGO.AddComponent<Text>();
            pTxt.font = th.uiFont;
            pTxt.text = "▸";
            pTxt.fontSize = 32;
            pTxt.color = th.ochre;
            pTxt.alignment = TextAnchor.MiddleLeft;
            pTxt.raycastTarget = false;

            GameObject lGO = new GameObject("Label");
            lGO.transform.SetParent(row.transform, false);
            RectTransform lRt = lGO.AddComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.09f, 0.14f); lRt.anchorMax = new Vector2(1f, 0.92f);
            lRt.offsetMin = Vector2.zero; lRt.offsetMax = Vector2.zero;
            rowLabel = lGO.AddComponent<Text>();
            rowLabel.font = th.uiFont;
            rowLabel.text = "Start Exam Day #1";
            rowLabel.fontSize = 36;
            rowLabel.fontStyle = FontStyle.Bold;
            rowLabel.color = th.ivory;
            rowLabel.alignment = TextAnchor.MiddleLeft;
            rowLabel.raycastTarget = false;

            GameObject uGO = new GameObject("OchreUnderline");
            uGO.transform.SetParent(row.transform, false);
            RectTransform uRt = uGO.AddComponent<RectTransform>();
            uRt.anchorMin = new Vector2(0.09f, 0.04f); uRt.anchorMax = new Vector2(0.66f, 0.10f);
            uRt.offsetMin = Vector2.zero; uRt.offsetMax = Vector2.zero;
            Image uImg = uGO.AddComponent<Image>();
            uImg.color = th.ochre;
            uImg.raycastTarget = false;

            GameObject hintGO = new GameObject("NavHint");
            hintGO.transform.SetParent(col.transform, false);
            RectTransform hRt = hintGO.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0f);
            hRt.anchorMax = new Vector2(1f, 0.10f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;
            Text hint = hintGO.AddComponent<Text>();
            hint.font = th.uiFont;
            hint.text = "Press Enter, Space, or Click to begin\nCutscene → Prep Period → Bell Rush → Exam";
            hint.fontSize = 16;
            hint.color = th.WithAlpha(th.sage, 0.78f);
            hint.alignment = TextAnchor.LowerLeft;
            hint.raycastTarget = false;

            go.SetActive(false);
        }

        private static Texture2D CreateLeftFadeTexture(Color ink)
        {
            int w = 96;
            Texture2D tex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < w; x++)
            {
                float nx = x / (float)(w - 1);
                float a = nx < 0.54f ? 0.93f : Mathf.Pow(1f - (nx - 0.54f) / 0.46f, 1.55f) * 0.93f;
                tex.SetPixel(x, 0, new Color(ink.r, ink.g, ink.b, a));
            }
            tex.Apply();
            return tex;
        }
    }
}
