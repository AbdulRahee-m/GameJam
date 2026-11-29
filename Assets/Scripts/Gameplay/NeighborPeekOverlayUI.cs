using UnityEngine;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// v6 Live Angled Neighbor Exam Paper Peek Overlay (Design Sheet 06):
    /// - Whenever the player holds Peek Left [A]/[Q] or Peek Right [D]/[E] during the Exam,
    ///   displays an angled zoomed view of your neighbor's real exam paper with their circled answer!
    /// - Smoothly sharpens from blurry/veiled -> 100% crisp ink as you focus (~1.4s), then logs the
    ///   answer into your Memory (and shows a pencil hint on your own [P] Exam Paper!).
    /// - Visually shows Maya's blazer sleeve covering her corner during her 3s arm-cover cycle,
    ///   and clearly flags Mixed Papers mismatches or A1's solid left wall.
    /// - 100% non-raycasting and WebGL-safe.
    /// </summary>
    public class NeighborPeekOverlayUI : MonoBehaviour
    {
        public static NeighborPeekOverlayUI Instance { get; private set; }

        private Canvas canvas;
        private CanvasGroup canvasGroup;
        private RectTransform sheetRt;
        private Image neighborPortrait;
        private Text neighborTitleTxt;
        private Image matchPillBg;
        private Text matchPillTxt;
        private Image focusCircleBg;
        private Text focusPctTxt;

        private Text prevQText;
        private Text curQHeaderTxt;
        private Text curQPromptTxt;
        private Text curQOptionsTxt;
        private Text curQStatusTxt;
        private Text nextQText;

        private Image squintVeilImg;
        private GameObject armCoverObj;
        private Text armCoverTxt;

        private bool lastShowing;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildOverlayUI();
        }

        private void Update()
        {
            ExamPhaseController ex = ExamPhaseController.Instance;
            bool peekingRight = ex != null && ex.IsSeated && ex.CurrentAction == ExamAction.PeekingRight;
            bool peekingLeft  = ex != null && ex.IsSeated && ex.CurrentAction == ExamAction.PeekingLeft;
            bool shouldShow   = (peekingRight || peekingLeft) && ex.ActiveDeal != null && ex.CurrentBlock != null &&
                                (ExamPaperUI.Instance == null || !ExamPaperUI.Instance.IsOpen);

            if (!shouldShow)
            {
                if (lastShowing)
                {
                    canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, Time.deltaTime * 11f);
                    if (canvasGroup.alpha <= 0.01f)
                    {
                        canvas.gameObject.SetActive(false);
                        lastShowing = false;
                    }
                }
                return;
            }

            if (!lastShowing)
            {
                canvas.gameObject.SetActive(true);
                lastShowing = true;
            }
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, Time.deltaTime * 10f);

            // Position cleanly on RIGHT when peeking right, LEFT when peeking left
            if (peekingRight)
            {
                sheetRt.anchorMin = new Vector2(1f, 0.5f); sheetRt.anchorMax = new Vector2(1f, 0.5f);
                sheetRt.pivot = new Vector2(1f, 0.5f);
                sheetRt.anchoredPosition = new Vector2(-36f, 22f);
                sheetRt.localRotation = Quaternion.Euler(0f, 0f, -2.0f);
            }
            else
            {
                sheetRt.anchorMin = new Vector2(0f, 0.5f); sheetRt.anchorMax = new Vector2(0f, 0.5f);
                sheetRt.pivot = new Vector2(0f, 0.5f);
                sheetRt.anchoredPosition = new Vector2(36f, 22f);
                sheetRt.localRotation = Quaternion.Euler(0f, 0f, 2.0f);
            }

            RefreshSheetContent(ex, peekingRight);
        }

        private void RefreshSheetContent(ExamPhaseController ex, bool rightSide)
        {
            ExamPaperDeal deal = ex.ActiveDeal;
            int idx = ex.ActiveBlockIndex;
            ExamBlockState blk = ex.CurrentBlock;
            ExamQuestionItem q = blk.question;

            string seatCode = CheatInventory.Instance != null ? CheatInventory.Instance.AssignedSeatCode : "B2";
            StudentProfile neighbor = StudentRegistry.Instance != null
                ? (rightSide ? StudentRegistry.Instance.GetRightNeighbor(seatCode) : StudentRegistry.Instance.GetLeftNeighbor(seatCode))
                : null;
            bool isWallSide = neighbor == null && (seatCode == "A1" || seatCode == "B1" || seatCode == "C1" || seatCode == "A4" || seatCode == "B4" || seatCode == "C4");
            bool isSeatA1 = seatCode == "A1";

            string nName = neighbor != null ? neighbor.Name : (rightSide ? (isSeatA1 ? "Tessa" : "Maya") : (isSeatA1 ? "Wall" : "Kai"));
            string nSeat = neighbor != null ? neighbor.SeatCode : (rightSide ? (isSeatA1 ? "A2" : "B3") : (isSeatA1 ? "" : "B1"));
            string nModelKey = neighbor != null ? neighbor.VrmModelKey : "";

            if (neighborPortrait != null)
                neighborPortrait.sprite = AcademyUIArt.GetSpeakerPortraitSprite(
                    (isWallSide || nName == "Wall") ? "NOTICE" : nName,
                    (isWallSide || nName == "Wall") ? "" : nModelKey);

            // Case 1: Solid left/right wall at edge seats (e.g. A1 left wall)
            if ((!rightSide && isSeatA1) || isWallSide)
            {
                neighborTitleTxt.text = $"CLASSROOM WALL (SEAT {seatCode})";
                matchPillBg.color = AcademyUIArt.AlertRed;
                matchPillTxt.text = "NO NEIGHBOR";
                focusPctTxt.text = "--";
                armCoverObj.SetActive(true);
                armCoverTxt.text = rightSide
                    ? "Solid classroom wall on your right!\nHold [A] to peek left, or use a Cheat Tool."
                    : "Solid classroom wall on your left!\nHold [D] to peek right, or use a Cheat Tool.";
                squintVeilImg.color = new Color(0.95f, 0.92f, 0.84f, 0f);
                return;
            }

            neighborTitleTxt.text = $"{nName.ToUpperInvariant()}'S EXAM PAPER  ({nSeat})";

            bool matchesSide = rightSide
                ? q.primarySeatSource == NeighborSourceSide.MayaRight
                : q.primarySeatSource == NeighborSourceSide.LeftNeighbor;

            if (!matchesSide)
            {
                matchPillBg.color = AcademyUIArt.AlertRed;
                matchPillTxt.text = rightSide ? "CHECK LEFT [A]" : "CHECK RIGHT [D]";
                focusCircleBg.color = AcademyUIArt.Navy;
                focusPctTxt.text = "DIFF";
                armCoverObj.SetActive(true);
                armCoverTxt.text = rightSide
                    ? $"{nName} is on a different section!\nLean LEFT [A] to peek at Kai's page for Question {idx + 1}."
                    : $"Kai is on a different section!\nLean RIGHT [D] to peek at Maya's page for Question {idx + 1}.";
                squintVeilImg.color = new Color(0.95f, 0.92f, 0.84f, 0f);
                return;
            }

            // Case 2: Maya's Arm-Cover Sleeve Telegraph!
            if (rightSide && !ex.MayaPageExposed)
            {
                matchPillBg.color = new Color(0.76f, 0.50f, 0.14f);
                matchPillTxt.text = "PAGE COVERED";
                focusCircleBg.color = AcademyUIArt.Navy;
                focusPctTxt.text = "WAIT";
                armCoverObj.SetActive(true);
                armCoverTxt.text = $"{nName}'s blazer sleeve is resting over her corner!\nWait ~2 seconds for her next page flip...";
                squintVeilImg.color = new Color(0.95f, 0.92f, 0.84f, 0f);
                return;
            }

            // Case 3: LIVE READABLE NEIGHBOR SHEET!
            armCoverObj.SetActive(false);
            float memNorm = Mathf.Clamp01(blk.unwrittenMemory / ExamPaperDeal.MarksPerBlock);
            int pct = Mathf.RoundToInt(memNorm * 100f);
            bool sharp = blk.IsAnswerKnown || pct >= 95;

            matchPillBg.color = new Color(0.18f, 0.56f, 0.36f);
            matchPillTxt.text = rightSide && !isSeatA1 ? "SAME PAPER  •  96%" : "SAME PAPER";
            focusCircleBg.color = sharp ? new Color(0.18f, 0.56f, 0.36f) : AcademyUIArt.Navy;
            focusPctTxt.text = $"FOCUS\n{pct}%";

            // Smooth squint blur veil clears as Eye Focus approaches 100%!
            float hazeAlpha = sharp ? 0f : Mathf.Lerp(0.74f, 0.12f, memNorm);
            squintVeilImg.color = new Color(0.96f, 0.93f, 0.85f, hazeAlpha);

            // Previous Question context line
            if (idx > 0 && deal.Blocks[idx - 1] != null)
            {
                ExamQuestionItem pq = deal.Blocks[idx - 1].question;
                prevQText.text = $"Q{idx}.  {pq.shortPrompt}   ->   ({pq.neighborBox}) {pq.correctValue}";
            }
            else
            {
                prevQText.text = $"WESTWOOD ACADEMY FINALS  —  {deal.TheoryDisplayName}";
            }

            // Current Question Highlighted Box (shows neighbor's shuffled letter + real circled answer value!)
            curQHeaderTxt.text = sharp
                ? $"QUESTION {idx + 1}  —  SHARP IN FOCUS!"
                : $"QUESTION {idx + 1}  —  SQUINTING TO FOCUS ({pct}%)...";
            curQHeaderTxt.color = sharp ? new Color(0.14f, 0.50f, 0.30f) : new Color(0.68f, 0.44f, 0.10f);
            curQPromptTxt.text = $"Q{idx + 1}.  {q.shortPrompt}";

            if (memNorm >= 0.40f)
            {
                string optLine = BuildNeighborOptionsLine(q);
                curQOptionsTxt.text = optLine;
            }
            else
            {
                curQOptionsTxt.text = "(A) ...    (B) ...    (C) ...   [Hold Peek to Focus]";
            }

            curQStatusTxt.text = sharp
                ? $"LOGGED TO MEMORY! Open [P] & tick \"{q.correctValue}\" (letters shuffle!)"
                : "Hold Peek steady while Mr. Sterling looks away...";
            curQStatusTxt.color = sharp ? new Color(0.14f, 0.50f, 0.30f) : new Color(0.45f, 0.36f, 0.24f);

            // Next Question teaser line
            if (idx + 1 < ExamPaperDeal.BlockCount && deal.Blocks[idx + 1] != null)
            {
                ExamQuestionItem nq = deal.Blocks[idx + 1].question;
                nextQText.text = $"Q{idx + 2}.  {nq.shortPrompt}  (Press [TAB] to switch questions)";
            }
            else
            {
                nextQText.text = "End of sheet — Press [P] to tick answers & hold [SPACE] to write!";
            }
        }

        private static string BuildNeighborOptionsLine(ExamQuestionItem q)
        {
            string nb = string.IsNullOrEmpty(q.neighborBox) ? "B" : q.neighborBox;
            string a = nb == "A" ? $"<color=#C9382E><b>[(A) {q.correctValue}]</b></color>" : $"(A) {q.altA}";
            string b = nb == "B" ? $"<color=#C9382E><b>[(B) {q.correctValue}]</b></color>" : $"(B) {(nb == "A" ? q.altA : q.altB)}";
            string c = nb == "C" ? $"<color=#C9382E><b>[(C) {q.correctValue}]</b></color>" : $"(C) {q.altB}";
            return $"{a}     {b}     {c}";
        }

        private void BuildOverlayUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;

            GameObject go = new GameObject("NeighborPeekOverlay_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;
            canvasGroup = go.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            // Angled Cream Exam Sheet Card
            GameObject sheet = new GameObject("NeighborExamSheet");
            sheet.transform.SetParent(go.transform, false);
            sheetRt = sheet.AddComponent<RectTransform>();
            sheetRt.sizeDelta = new Vector2(540f, 385f);
            Image sBg = sheet.AddComponent<Image>();
            sBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 12, 4);
            sBg.type = Image.Type.Sliced;
            sBg.raycastTarget = false;
            Shadow sh = sheet.AddComponent<Shadow>();
            sh.effectColor = new Color(0.03f, 0.06f, 0.12f, 0.65f);
            sh.effectDistance = new Vector2(-8f, -10f);

            // Header with Neighbor Portrait (locked 1:1 square) + Title + Focus Badge
            GameObject pFrame = new GameObject("PortraitFrame");
            pFrame.transform.SetParent(sheet.transform, false);
            RectTransform pfRt = pFrame.AddComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0.04f, 0.77f); pfRt.anchorMax = new Vector2(0.17f, 0.95f);
            pfRt.offsetMin = pfRt.offsetMax = Vector2.zero;
            AspectRatioFitter pfArf = pFrame.AddComponent<AspectRatioFitter>();
            pfArf.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            pfArf.aspectRatio = 1.0f;
            Image pfBg = pFrame.AddComponent<Image>();
            pfBg.color = AcademyUIArt.Navy;
            pfBg.raycastTarget = false;

            GameObject pFace = new GameObject("Face");
            pFace.transform.SetParent(pFrame.transform, false);
            RectTransform fcRt = pFace.AddComponent<RectTransform>();
            fcRt.anchorMin = new Vector2(0.06f, 0.06f); fcRt.anchorMax = new Vector2(0.94f, 0.94f);
            fcRt.offsetMin = fcRt.offsetMax = Vector2.zero;
            neighborPortrait = pFace.AddComponent<Image>();
            neighborPortrait.preserveAspect = true;
            neighborPortrait.raycastTarget = false;

            neighborTitleTxt = MakeTxt(sheet.transform, "Title", th.displayFont, 21, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleLeft, new Vector2(0.19f, 0.855f), new Vector2(0.79f, 0.955f));

            GameObject mPill = new GameObject("MatchPill");
            mPill.transform.SetParent(sheet.transform, false);
            RectTransform mpRt = mPill.AddComponent<RectTransform>();
            mpRt.anchorMin = new Vector2(0.19f, 0.775f); mpRt.anchorMax = new Vector2(0.58f, 0.850f);
            mpRt.offsetMin = mpRt.offsetMax = Vector2.zero;
            matchPillBg = mPill.AddComponent<Image>();
            matchPillBg.raycastTarget = false;
            matchPillTxt = MakeTxt(mPill.transform, "Txt", th.uiFont, 13, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            GameObject fCirc = new GameObject("FocusBadge");
            fCirc.transform.SetParent(sheet.transform, false);
            RectTransform frRt = fCirc.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0.81f, 0.76f); frRt.anchorMax = new Vector2(0.96f, 0.955f);
            frRt.offsetMin = frRt.offsetMax = Vector2.zero;
            focusCircleBg = fCirc.AddComponent<Image>();
            focusCircleBg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.Navy, new Color(0.35f, 0.82f, 0.56f), 28, 3);
            focusCircleBg.type = Image.Type.Sliced;
            focusCircleBg.raycastTarget = false;
            focusPctTxt = MakeTxt(fCirc.transform, "Pct", th.uiFont, 14, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            // Divider rule
            GameObject rule = new GameObject("Rule");
            rule.transform.SetParent(sheet.transform, false);
            RectTransform rlRt = rule.AddComponent<RectTransform>();
            rlRt.anchorMin = new Vector2(0.04f, 0.735f); rlRt.anchorMax = new Vector2(0.96f, 0.745f);
            rlRt.offsetMin = rlRt.offsetMax = Vector2.zero;
            Image rlImg = rule.AddComponent<Image>(); rlImg.color = AcademyUIArt.Navy; rlImg.raycastTarget = false;

            // Prev Question Line
            prevQText = MakeTxt(sheet.transform, "PrevQ", th.uiFont, 15, FontStyle.Normal, new Color(0.36f, 0.42f, 0.50f),
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.61f), new Vector2(0.95f, 0.72f));

            // Highlighted Current Question Card
            GameObject curBox = new GameObject("CurrentQuestionBox");
            curBox.transform.SetParent(sheet.transform, false);
            RectTransform cbRt = curBox.AddComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0.04f, 0.19f); cbRt.anchorMax = new Vector2(0.96f, 0.60f);
            cbRt.offsetMin = cbRt.offsetMax = Vector2.zero;
            Image cbBg = curBox.AddComponent<Image>();
            cbBg.sprite = AcademyUIArt.GetChamferedPanel(new Color(1f, 0.96f, 0.80f), AcademyUIArt.BrassGold, 8, 2);
            cbBg.type = Image.Type.Sliced;
            cbBg.raycastTarget = false;

            curQHeaderTxt = MakeTxt(curBox.transform, "CurHdr", th.uiFont, 14, FontStyle.Bold, new Color(0.68f, 0.44f, 0.10f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.95f));
            curQPromptTxt = MakeTxt(curBox.transform, "CurPrompt", th.uiFont, 18, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.75f));
            curQOptionsTxt = MakeTxt(curBox.transform, "CurOpts", th.uiFont, 17, FontStyle.Normal, AcademyUIArt.InkDark,
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.22f), new Vector2(0.96f, 0.52f));
            curQOptionsTxt.supportRichText = true;
            curQStatusTxt = MakeTxt(curBox.transform, "CurStatus", th.uiFont, 14, FontStyle.Bold, new Color(0.14f, 0.50f, 0.30f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.23f));

            // Squint Haze Overlay (clears smoothly as Eye-Focus reaches 100%)
            GameObject veil = new GameObject("SquintVeil");
            veil.transform.SetParent(curBox.transform, false);
            RectTransform vlRt = veil.AddComponent<RectTransform>();
            vlRt.anchorMin = new Vector2(0.02f, 0.22f); vlRt.anchorMax = new Vector2(0.98f, 0.54f);
            vlRt.offsetMin = vlRt.offsetMax = Vector2.zero;
            squintVeilImg = veil.AddComponent<Image>();
            squintVeilImg.color = Color.clear;
            squintVeilImg.raycastTarget = false;

            // Next Question Line
            nextQText = MakeTxt(sheet.transform, "NextQ", th.uiFont, 14, FontStyle.Italic, new Color(0.44f, 0.48f, 0.54f),
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.16f));

            // Visual Sleeve / Arm-Cover Overlay (shown when Maya's arm covers her page OR wrong section/wall!)
            armCoverObj = new GameObject("ArmCoverSleeve");
            armCoverObj.transform.SetParent(sheet.transform, false);
            RectTransform acRt = armCoverObj.AddComponent<RectTransform>();
            acRt.anchorMin = new Vector2(0.03f, 0.04f); acRt.anchorMax = new Vector2(0.97f, 0.72f);
            acRt.offsetMin = acRt.offsetMax = Vector2.zero;
            Image acBg = armCoverObj.AddComponent<Image>();
            acBg.sprite = AcademyUIArt.GetChamferedPanel(new Color(0.11f, 0.19f, 0.31f, 0.95f), AcademyUIArt.BrassGold, 10, 3);
            acBg.type = Image.Type.Sliced;
            acBg.raycastTarget = false;
            armCoverTxt = MakeTxt(armCoverObj.transform, "ArmTxt", th.uiFont, 20, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.88f));
            armCoverTxt.lineSpacing = 1.25f;
            armCoverObj.SetActive(false);

            go.SetActive(false);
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
