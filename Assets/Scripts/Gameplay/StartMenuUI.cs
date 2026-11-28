using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Redesigned Start Menu matching Reference Image #1:
    /// - Torn Cream Paper "EXAM" patch w/ Brass Paperclip + tilted Post-It Yellow "PANIC" tape + Alarm Clock emblem
    /// - Tagline w/ yellow accent bar
    /// - Rounded Dark-Navy Permanent Record Pill (Exam Day #N | Best | Streak | Cats Fed)
    /// - Bold Yellow Ribbon CTA Button ("▶ START EXAM DAY #N")
    /// - Bottom keycap strip ([Enter] Start | [Space] Cutscene | [R] Bell Rush | [E] Interact)
    /// </summary>
    public class StartMenuUI : MonoBehaviour
    {
        public static StartMenuUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private bool activatedThisOpen;
        private float openGuardTimer;
        private Text recordDayText;
        private Text recordStatsText;
        private Text ctaLabel;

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

            int day = PermanentRecord.ExamDayNumber;
            if (recordDayText != null) recordDayText.text = $"EXAM DAY #{day}";
            if (recordStatsText != null)
                recordStatsText.text = $"Best {PermanentRecord.BestGrade} ({PermanentRecord.BestScore}/100)  |  Streak {PermanentRecord.WinStreak}  |  Cats Fed {PermanentRecord.CatsFedTotal}";
            if (ctaLabel != null) ctaLabel.text = $"▶   START EXAM DAY #{day}";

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
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                ActivateStart();
        }

        private void ActivateStart()
        {
            if (!IsOpen || activatedThisOpen || openGuardTimer > 0f) return;
            activatedThisOpen = true;
            AudioManager.Instance?.PlayDialogueBlip();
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

            // Left-edge matte navy gradient scrim so the live 3D corridor stays bright on the right
            GameObject scrim = new GameObject("LeftScrim");
            scrim.transform.SetParent(go.transform, false);
            RectTransform scRt = scrim.AddComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0f, 0f); scRt.anchorMax = new Vector2(0.46f, 1f);
            scRt.offsetMin = Vector2.zero; scRt.offsetMax = Vector2.zero;
            RawImage scImg = scrim.AddComponent<RawImage>();
            scImg.texture = CreateLeftFadeTexture(AcademyUIArt.NavyDeep);
            scImg.raycastTarget = false;

            // Left content column
            GameObject col = new GameObject("MenuColumn");
            col.transform.SetParent(go.transform, false);
            RectTransform cRt = col.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.035f, 0.06f); cRt.anchorMax = new Vector2(0.42f, 0.90f);
            cRt.offsetMin = Vector2.zero; cRt.offsetMax = Vector2.zero;

            // 1. Torn Cream Paper Patch ("EXAM") tilted -4 deg
            GameObject examPatch = new GameObject("ExamPaperPatch");
            examPatch.transform.SetParent(col.transform, false);
            RectTransform epRt = examPatch.AddComponent<RectTransform>();
            epRt.anchorMin = new Vector2(0.02f, 0.69f); epRt.anchorMax = new Vector2(0.62f, 0.93f);
            epRt.offsetMin = Vector2.zero; epRt.offsetMax = Vector2.zero;
            epRt.localRotation = Quaternion.Euler(0f, 0f, 3.5f);
            Image epImg = examPatch.AddComponent<Image>();
            epImg.sprite = AcademyUIArt.GetTornPaper(AcademyUIArt.PaperCream, new Color(0.84f, 0.80f, 0.72f), 7);
            epImg.raycastTarget = false;
            AddDropShadow(examPatch);

            Text examTxt = MakeTxt(examPatch.transform, "ExamTxt", th.displayFont, 106, FontStyle.Bold, AcademyUIArt.Navy,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.94f));
            examTxt.text = "EXAM";

            // Brass Paperclip on top-left corner of EXAM patch
            GameObject clip = new GameObject("BrassPaperclip");
            clip.transform.SetParent(examPatch.transform, false);
            RectTransform cpRt = clip.AddComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0.04f, 0.72f); cpRt.anchorMax = new Vector2(0.18f, 1.15f);
            cpRt.offsetMin = Vector2.zero; cpRt.offsetMax = Vector2.zero;
            cpRt.localRotation = Quaternion.Euler(0f, 0f, -22f);
            Image cpImg = clip.AddComponent<Image>();
            cpImg.sprite = AcademyUIArt.GetPaperclipSprite();
            cpImg.preserveAspect = true;
            cpImg.raycastTarget = false;

            // 2. Overlapping Post-It Yellow Tape Banner ("PANIC") tilted slightly
            GameObject panicPatch = new GameObject("PanicTapePatch");
            panicPatch.transform.SetParent(col.transform, false);
            RectTransform ppRt = panicPatch.AddComponent<RectTransform>();
            ppRt.anchorMin = new Vector2(0.14f, 0.56f); ppRt.anchorMax = new Vector2(0.70f, 0.73f);
            ppRt.offsetMin = Vector2.zero; ppRt.offsetMax = Vector2.zero;
            ppRt.localRotation = Quaternion.Euler(0f, 0f, 1.5f);
            Image ppImg = panicPatch.AddComponent<Image>();
            ppImg.sprite = AcademyUIArt.GetTornPaper(AcademyUIArt.PostItYellow, AcademyUIArt.BrassGold, 23);
            ppImg.raycastTarget = false;
            AddDropShadow(panicPatch);

            Text panicTxt = MakeTxt(panicPatch.transform, "PanicTxt", th.displayFont, 88, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            panicTxt.text = "PANIC";

            // Comic spark lines next to PANIC
            Text sparks = MakeTxt(col.transform, "Sparks", th.displayFont, 38, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleLeft, new Vector2(0.71f, 0.62f), new Vector2(0.88f, 0.88f));
            sparks.text = "⏰\n≡";

            // 3. Tagline + Short Yellow Rule
            Text tag = MakeTxt(col.transform, "Tagline", th.uiFont, 26, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.UpperLeft, new Vector2(0.03f, 0.42f), new Vector2(0.92f, 0.53f));
            tag.text = "You had 12 years to study.\nYou chose 5 minutes to prepare.";
            tag.lineSpacing = 1.15f;

            GameObject rule = new GameObject("YellowRule");
            rule.transform.SetParent(col.transform, false);
            RectTransform rlRt = rule.AddComponent<RectTransform>();
            rlRt.anchorMin = new Vector2(0.03f, 0.405f); rlRt.anchorMax = new Vector2(0.16f, 0.412f);
            rlRt.offsetMin = Vector2.zero; rlRt.offsetMax = Vector2.zero;
            rule.AddComponent<Image>().color = AcademyUIArt.PostItYellow;

            // 4. Rounded Dark-Navy Permanent Record Pill
            GameObject pill = new GameObject("RecordPill");
            pill.transform.SetParent(col.transform, false);
            RectTransform pRt = pill.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.02f, 0.30f); pRt.anchorMax = new Vector2(0.94f, 0.38f);
            pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
            Image pBg = pill.AddComponent<Image>();
            pBg.sprite = AcademyUIArt.GetRoundedPill(new Color(0.07f, 0.12f, 0.20f, 0.90f), new Color(0.78f, 0.82f, 0.86f, 0.55f), 26, 2);
            pBg.type = Image.Type.Sliced;
            pBg.raycastTarget = false;

            recordDayText = MakeTxt(pill.transform, "DayNum", th.uiFont, 20, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0f), new Vector2(0.35f, 1f));
            recordStatsText = MakeTxt(pill.transform, "Stats", th.uiFont, 17, FontStyle.Normal, new Color(0.84f, 0.88f, 0.92f),
                TextAnchor.MiddleRight, new Vector2(0.35f, 0f), new Vector2(0.96f, 1f));

            // 5. Bold Yellow Ribbon CTA Button ("▶ START EXAM DAY #N")
            GameObject cta = new GameObject("StartCTA_Ribbon");
            cta.transform.SetParent(col.transform, false);
            RectTransform ctaRt = cta.AddComponent<RectTransform>();
            ctaRt.anchorMin = new Vector2(0.02f, 0.14f); ctaRt.anchorMax = new Vector2(0.80f, 0.26f);
            ctaRt.offsetMin = Vector2.zero; ctaRt.offsetMax = Vector2.zero;
            Image ctaImg = cta.AddComponent<Image>();
            ctaImg.sprite = AcademyUIArt.GetTornPaper(AcademyUIArt.PostItYellow, AcademyUIArt.BrassGold, 41);
            AddDropShadow(cta);

            Button btn = cta.AddComponent<Button>();
            btn.targetGraphic = ctaImg;
            btn.onClick.AddListener(ActivateStart);

            ctaLabel = MakeTxt(cta.transform, "CtaTxt", th.displayFont, 38, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));
            ctaLabel.text = "▶   START EXAM DAY #1";

            // 6. Bottom Keycap Bar
            Text keys = MakeTxt(col.transform, "KeycapHint", th.uiFont, 17, FontStyle.Bold, new Color(0.88f, 0.90f, 0.92f, 0.85f),
                TextAnchor.MiddleLeft, new Vector2(0.02f, 0.01f), new Vector2(1f, 0.08f));
            keys.text = "[Enter] Start   |   [Space] Cutscene   |   [R] Early Bell   |   [E] Interact";

            go.SetActive(false);
        }

        private static void AddDropShadow(GameObject go)
        {
            Shadow s = go.AddComponent<Shadow>();
            s.effectColor = new Color(0.02f, 0.04f, 0.08f, 0.52f);
            s.effectDistance = new Vector2(5f, -6f);
        }

        private static Text MakeTxt(Transform parent, string name, Font font, int size, FontStyle style, Color col, TextAnchor align, Vector2 aMin, Vector2 aMax)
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

        private static Texture2D CreateLeftFadeTexture(Color ink)
        {
            int w = 96;
            Texture2D tex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < w; x++)
            {
                float nx = x / (float)(w - 1);
                float a = nx < 0.45f ? 0.78f : Mathf.Pow(1f - (nx - 0.45f) / 0.55f, 1.45f) * 0.78f;
                tex.SetPixel(x, 0, new Color(ink.r, ink.g, ink.b, a));
            }
            tex.Apply();
            return tex;
        }
    }
}
