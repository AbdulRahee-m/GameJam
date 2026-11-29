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
        private InputField nameInputField;
        private Image threeDayBorderImg, endlessBorderImg;
        private Text threeDayTxt, endlessTxt;
        private Image boyBorderImg;
        private Image girlBorderImg;
        private Text boyBadgeTxt;
        private Text girlBadgeTxt;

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
            if (recordDayText != null) recordDayText.text = $"EXAM DAY {day}";
            if (recordStatsText != null)
                recordStatsText.text = $"Best Grade: {PermanentRecord.BestGrade}   |   Streak: {PermanentRecord.WinStreak}   |   Pets Fed: {PermanentRecord.CatsFedTotal}";
            if (ctaLabel != null) ctaLabel.text = $"START EXAM DAY {day}";
            if (nameInputField != null) nameInputField.SetTextWithoutNotify(PlayerProfileManager.PlayerName);
            RefreshAvatarSelectionVisuals();
            RefreshModeButtons();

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

            // Do not hijack Space/Enter while the player is actively typing their student name!
            bool editingName = nameInputField != null && nameInputField.isFocused;
            if (editingName) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                ActivateStart();
        }

        private void SelectAvatar(PlayerAvatarGender gender)
        {
            string curName = nameInputField != null ? nameInputField.text : PlayerProfileManager.PlayerName;
            PlayerProfileManager.SetProfile(curName, gender);
            RefreshAvatarSelectionVisuals();
            AudioManager.Instance?.PlayDialogueBlip();
        }

        private void RefreshAvatarSelectionVisuals()
        {
            bool isGirl = PlayerProfileManager.IsGirl;
            if (boyBorderImg != null)
                boyBorderImg.sprite = AcademyUIArt.GetRoundedCard(
                    !isGirl ? AcademyUIArt.PostItYellow : AcademyUIArt.PaperMuted,
                    !isGirl ? AcademyUIArt.PostItYellow : AcademyUIArt.Hairline, 10, !isGirl ? 3 : 1);
            if (girlBorderImg != null)
                girlBorderImg.sprite = AcademyUIArt.GetRoundedCard(
                    isGirl ? AcademyUIArt.PostItYellow : AcademyUIArt.PaperMuted,
                    isGirl ? AcademyUIArt.PostItYellow : AcademyUIArt.Hairline, 10, isGirl ? 3 : 1);
            if (boyBadgeTxt != null) boyBadgeTxt.color = !isGirl ? AcademyUIArt.InkDark : AcademyUIArt.MutedSlate;
            if (girlBadgeTxt != null) girlBadgeTxt.color = isGirl ? AcademyUIArt.InkDark : AcademyUIArt.MutedSlate;
        }

        private void ActivateStart()
        {
            if (!IsOpen || activatedThisOpen || openGuardTimer > 0f) return;
            if (nameInputField != null)
                PlayerProfileManager.SetName(nameInputField.text);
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

            // Soft left vignette scrim so the live sunlit 3D corridor shines on the right
            GameObject scrim = new GameObject("LeftScrim");
            scrim.transform.SetParent(go.transform, false);
            RectTransform scRt = scrim.AddComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0f, 0f); scRt.anchorMax = new Vector2(0.52f, 1f);
            scRt.offsetMin = Vector2.zero; scRt.offsetMax = Vector2.zero;
            RawImage scImg = scrim.AddComponent<RawImage>();
            scImg.texture = CreateLeftFadeTexture(AcademyUIArt.NavyDeep);
            scImg.raycastTarget = false;

            // Westwood Atelier Frosted Ink Glass Left Card (matches Approved Design Board Panel 01!)
            GameObject col = new GameObject("AtelierStartCard");
            col.transform.SetParent(go.transform, false);
            RectTransform cRt = col.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.042f, 0.075f); cRt.anchorMax = new Vector2(0.415f, 0.925f);
            cRt.offsetMin = Vector2.zero; cRt.offsetMax = Vector2.zero;
            Image cardBg = col.AddComponent<Image>();
            cardBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.HairlineDark, 16, 1);
            cardBg.type = Image.Type.Sliced;
            AddDropShadow(col);

            // 1. Clean Editorial Brand Kicker & Two-Tone EXAM PANIC Wordmark (zero clip-art clutter!)
            MakeTxt(col.transform, "BrandKicker", th.uiFont, 14, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleLeft, new Vector2(0.07f, 0.88f), new Vector2(0.93f, 0.94f)).text = "●   WESTWOOD ACADEMY FINALS";

            Text titleTxt = MakeTxt(col.transform, "BrandTitle", th.displayFont, 74, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleLeft, new Vector2(0.07f, 0.72f), new Vector2(0.93f, 0.88f));
            titleTxt.supportRichText = true;
            titleTxt.text = "EXAM <color=#E5A93B>PANIC</color>";

            Text tag = MakeTxt(col.transform, "Tagline", th.uiFont, 19, FontStyle.Normal, new Color(0.76f, 0.80f, 0.87f),
                TextAnchor.UpperLeft, new Vector2(0.07f, 0.62f), new Vector2(0.93f, 0.72f));
            tag.text = "You had 12 years to study.\nYou chose 5 minutes to prepare.";
            tag.lineSpacing = 1.24f;

            // 2. Clean Translucent Permanent Record Strip
            GameObject pill = new GameObject("RecordPill");
            pill.transform.SetParent(col.transform, false);
            RectTransform pRt = pill.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.07f, 0.535f); pRt.anchorMax = new Vector2(0.93f, 0.600f);
            pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
            Image pBg = pill.AddComponent<Image>();
            pBg.sprite = AcademyUIArt.GetRoundedCard(new Color(1f, 1f, 1f, 0.06f), AcademyUIArt.HairlineDark, 10, 1);
            pBg.type = Image.Type.Sliced;
            pBg.raycastTarget = false;

            recordDayText = MakeTxt(pill.transform, "DayNum", th.uiFont, 16, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleLeft, new Vector2(0.045f, 0f), new Vector2(0.35f, 1f));
            recordStatsText = MakeTxt(pill.transform, "Stats", th.uiFont, 14, FontStyle.Normal, new Color(0.80f, 0.84f, 0.90f),
                TextAnchor.MiddleRight, new Vector2(0.34f, 0f), new Vector2(0.955f, 1f));

            // 3. Clean Warm Alabaster Student ID Card (Name Input + Boy/Girl 1:1 Avatar Picker!)
            GameObject idCard = new GameObject("StudentIDCard");
            idCard.transform.SetParent(col.transform, false);
            RectTransform idRt = idCard.AddComponent<RectTransform>();
            idRt.anchorMin = new Vector2(0.07f, 0.275f); idRt.anchorMax = new Vector2(0.93f, 0.505f);
            idRt.offsetMin = Vector2.zero; idRt.offsetMax = Vector2.zero;
            Image idBg = idCard.AddComponent<Image>();
            idBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.PaperCream, AcademyUIArt.Hairline, 12, 1);
            idBg.type = Image.Type.Sliced;

            MakeTxt(idCard.transform, "IdHdr", th.uiFont, 13, FontStyle.Bold, AcademyUIArt.MutedSlate,
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.77f), new Vector2(0.56f, 0.93f)).text = "STUDENT ID CARD";

            // Clean White Name Input Box
            GameObject inputGO = new GameObject("PlayerNameInput");
            inputGO.transform.SetParent(idCard.transform, false);
            RectTransform inRt = inputGO.AddComponent<RectTransform>();
            inRt.anchorMin = new Vector2(0.05f, 0.28f); inRt.anchorMax = new Vector2(0.56f, 0.72f);
            inRt.offsetMin = Vector2.zero; inRt.offsetMax = Vector2.zero;
            Image inBg = inputGO.AddComponent<Image>();
            inBg.sprite = AcademyUIArt.GetRoundedCard(Color.white, AcademyUIArt.Hairline, 8, 2);
            inBg.type = Image.Type.Sliced;

            Text inPlaceholder = MakeTxt(inputGO.transform, "Placeholder", th.uiFont, 19, FontStyle.Italic, new Color(0.55f, 0.58f, 0.64f),
                TextAnchor.MiddleLeft, new Vector2(0.07f, 0.08f), new Vector2(0.93f, 0.92f));
            inPlaceholder.text = "Enter your name...";

            Text inText = MakeTxt(inputGO.transform, "Text", th.uiFont, 21, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleLeft, new Vector2(0.07f, 0.08f), new Vector2(0.93f, 0.92f));
            inText.supportRichText = false;

            nameInputField = inputGO.AddComponent<InputField>();
            nameInputField.targetGraphic = inBg;
            nameInputField.textComponent = inText;
            nameInputField.placeholder = inPlaceholder;
            nameInputField.characterLimit = 16;
            nameInputField.contentType = InputField.ContentType.Standard;
            nameInputField.text = PlayerProfileManager.PlayerName;
            nameInputField.onValueChanged.AddListener(v => PlayerProfileManager.SetName(v));
            nameInputField.onEndEdit.AddListener(v => {
                PlayerProfileManager.SetName(v);
                if (nameInputField != null) nameInputField.SetTextWithoutNotify(PlayerProfileManager.PlayerName);
            });

            MakeTxt(idCard.transform, "NameTip", th.uiFont, 12, FontStyle.Normal, AcademyUIArt.MutedSlate,
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.06f), new Vector2(0.56f, 0.24f)).text = "Shown on dialogues & exam paper";

            // Boy & Girl Avatar Selector Cards on Right Half
            MakeTxt(idCard.transform, "AvHdr", th.uiFont, 13, FontStyle.Bold, AcademyUIArt.MutedSlate,
                TextAnchor.MiddleCenter, new Vector2(0.58f, 0.77f), new Vector2(0.96f, 0.93f)).text = "CHOOSE AVATAR";

            BuildAvatarChoiceButton(idCard.transform, th, "BoyAvatarBtn", "BOY",
                PlayerAvatarGender.Boy, new Vector2(0.59f, 0.08f), new Vector2(0.765f, 0.75f),
                out boyBorderImg, out boyBadgeTxt);
            BuildAvatarChoiceButton(idCard.transform, th, "GirlAvatarBtn", "GIRL",
                PlayerAvatarGender.Girl, new Vector2(0.785f, 0.08f), new Vector2(0.96f, 0.75f),
                out girlBorderImg, out girlBadgeTxt);

            // 3b. GAME MODE — three days and out, or keep dealing papers.
            MakeTxt(col.transform, "ModeHdr", th.uiFont, 12, FontStyle.Bold, AcademyUIArt.MutedSlate,
                TextAnchor.MiddleCenter, new Vector2(0.07f, 0.252f), new Vector2(0.93f, 0.272f)).text = "GAME LENGTH";

            BuildModeButton(col.transform, th, "ModeThreeDay", "3 EXAM DAYS", false,
                new Vector2(0.07f, 0.216f), new Vector2(0.495f, 0.254f), out threeDayBorderImg, out threeDayTxt);
            BuildModeButton(col.transform, th, "ModeEndless", "ENDLESS", true,
                new Vector2(0.505f, 0.216f), new Vector2(0.93f, 0.254f), out endlessBorderImg, out endlessTxt);

            // 4. Clean Elevated Warm Amber Primary CTA Button
            GameObject cta = new GameObject("StartCTA_Button");
            cta.transform.SetParent(col.transform, false);
            RectTransform ctaRt = cta.AddComponent<RectTransform>();
            ctaRt.anchorMin = new Vector2(0.07f, 0.118f); ctaRt.anchorMax = new Vector2(0.93f, 0.210f);
            ctaRt.offsetMin = Vector2.zero; ctaRt.offsetMax = Vector2.zero;
            Image ctaImg = cta.AddComponent<Image>();
            ctaImg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.PostItYellow, new Color(0.78f, 0.56f, 0.16f, 1f), 12, 2);
            ctaImg.type = Image.Type.Sliced;

            Button btn = cta.AddComponent<Button>();
            btn.targetGraphic = ctaImg;
            btn.onClick.AddListener(ActivateStart);

            ctaLabel = MakeTxt(cta.transform, "CtaTxt", th.displayFont, 30, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f));
            ctaLabel.text = "START EXAM DAY 1";

            // 5. Crisp Bottom Controls Hint Strip
            Text keys = MakeTxt(col.transform, "KeycapHint", th.uiFont, 14, FontStyle.Bold, new Color(0.66f, 0.71f, 0.80f),
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.035f), new Vector2(0.95f, 0.105f));
            keys.text = "Enter · Start     E · Interact     R · Ring Bell     Space · Skip";

            go.SetActive(false);
        }

        private void BuildModeButton(Transform parent, ExamPanicUITheme th, string name, string label,
            bool endless, Vector2 aMin, Vector2 aMax, out Image borderImg, out Text labelTxt)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            borderImg = go.AddComponent<Image>();
            borderImg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.PaperCream, AcademyUIArt.Hairline, 10, 2);
            borderImg.type = Image.Type.Sliced;

            Button b = go.AddComponent<Button>();
            b.targetGraphic = borderImg;
            b.onClick.AddListener(() =>
            {
                PermanentRecord.EndlessMode = endless;
                AudioManager.Instance?.PlayDialogueBlip();
                RefreshModeButtons();
            });

            labelTxt = MakeTxt(go.transform, "Lbl", th.uiFont, 15, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            labelTxt.text = label;
        }

        private void RefreshModeButtons()
        {
            if (threeDayBorderImg == null || endlessBorderImg == null) return;
            bool endless = PermanentRecord.EndlessMode;

            threeDayBorderImg.sprite = AcademyUIArt.GetRoundedCard(
                endless ? AcademyUIArt.PaperCream : AcademyUIArt.PostItYellow,
                endless ? AcademyUIArt.Hairline : AcademyUIArt.BrassGold, 10, endless ? 1 : 3);
            endlessBorderImg.sprite = AcademyUIArt.GetRoundedCard(
                endless ? AcademyUIArt.PostItYellow : AcademyUIArt.PaperCream,
                endless ? AcademyUIArt.BrassGold : AcademyUIArt.Hairline, 10, endless ? 3 : 1);

            if (threeDayTxt != null) threeDayTxt.text = endless ? "3 EXAM DAYS" : "3 EXAM DAYS  *";
            if (endlessTxt != null) endlessTxt.text = endless ? "ENDLESS  *" : "ENDLESS";
        }

        private void BuildAvatarChoiceButton(Transform parent, ExamPanicUITheme th, string name, string label,
            PlayerAvatarGender gender, Vector2 aMin, Vector2 aMax, out Image borderImg, out Text labelTxt)
        {
            GameObject slot = new GameObject(name);
            slot.transform.SetParent(parent, false);
            RectTransform sRt = slot.AddComponent<RectTransform>();
            sRt.anchorMin = aMin; sRt.anchorMax = aMax;
            sRt.offsetMin = Vector2.zero; sRt.offsetMax = Vector2.zero;

            GameObject frame = new GameObject("PortraitFrame");
            frame.transform.SetParent(slot.transform, false);
            RectTransform fRt = frame.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.08f, 0.22f); fRt.anchorMax = new Vector2(0.92f, 0.98f);
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            AspectRatioFitter arf = frame.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            arf.aspectRatio = 1.0f;

            borderImg = frame.AddComponent<Image>();
            borderImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 8, 3);
            borderImg.type = Image.Type.Sliced;

            GameObject face = new GameObject("Face");
            face.transform.SetParent(frame.transform, false);
            RectTransform fcRt = face.AddComponent<RectTransform>();
            fcRt.anchorMin = new Vector2(0.07f, 0.07f); fcRt.anchorMax = new Vector2(0.93f, 0.93f);
            fcRt.offsetMin = Vector2.zero; fcRt.offsetMax = Vector2.zero;
            Image fcImg = face.AddComponent<Image>();
            fcImg.sprite = AcademyUIArt.GetPlayerAvatarSprite(gender);
            fcImg.preserveAspect = true;
            fcImg.raycastTarget = false;

            labelTxt = MakeTxt(slot.transform, "Label", th.uiFont, 13, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(1f, 0.22f));
            labelTxt.text = label;

            Button b = slot.AddComponent<Button>();
            b.targetGraphic = borderImg;
            PlayerAvatarGender captured = gender;
            b.onClick.AddListener(() => SelectAvatar(captured));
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
