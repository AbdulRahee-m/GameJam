using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// The question paper itself. [P] at the desk lifts it up; you tick one box per question.
    ///
    /// Ticking is free and reversible. It scores NOTHING on its own — you still have to put the
    /// paper down and hold [SPACE] to ink each ticked answer onto the sheet, and an interrupted
    /// write is scrubbed. Peeking or a prepared source fills that block's memory, and at full
    /// confidence this UI confirms which box is right; without that you are guessing 1-in-3.
    ///
    /// While the paper is up the exam clock keeps running and the invigilator keeps patrolling,
    /// but you cannot peek, write or see the room. That blindness is the cost of reading it.
    /// </summary>
    public class ExamPaperUI : MonoBehaviour
    {
        public static ExamPaperUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        /// <summary>Blocks an instant reopen on the same key press that closed it.</summary>
        public bool CanOpen => reopenGuard <= 0f;

        private float reopenGuard;

        /// <summary>
        /// The frame Open() ran. ExamPhaseController opens us from ITS Update, which the scene runs
        /// before ours, and Keyboard.wasPressedThisFrame stays true for every reader that frame — so
        /// without this we would see the very [P] that opened the paper and close it again before it
        /// ever drew. reopenGuard only covers close-then-open; this covers open-then-close.
        /// </summary>
        private int openedFrame = -1;

        private Canvas canvas;
        private Text headerText;
        private Text theoryText;
        private Text statusText;

        private readonly Text[] rowLabels = new Text[ExamPaperDeal.BlockCount];
        private readonly Button[,] optButtons = new Button[ExamPaperDeal.BlockCount, 3];
        private readonly Image[,] optBgs = new Image[ExamPaperDeal.BlockCount, 3];
        private readonly Text[,] optTexts = new Text[ExamPaperDeal.BlockCount, 3];

        private static readonly Color ColIdle      = Color.white;
        private static readonly Color ColHover     = new Color(0.98f, 0.96f, 0.91f, 1f);
        private static readonly Color ColPicked    = new Color(0.95f, 0.77f, 0.34f, 1f); // Warm Amber pencil pick
        private static readonly Color ColInked     = new Color(0.094f, 0.125f, 0.180f, 1f); // Atelier Ink stamp
        private static readonly Color ColConfirmed = new Color(0.84f, 0.95f, 0.89f, 1f); // Soft Sage peeked confirm
        private static readonly Color ColLocked    = new Color(0.93f, 0.91f, 0.87f, 0.78f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildPaperUI();
        }

        private void Update()
        {
            if (reopenGuard > 0f) reopenGuard -= Time.unscaledDeltaTime;
            if (!IsOpen) return;
            if (Time.frameCount == openedFrame) return; // Never act on the keypress that opened us.

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
                Close();
        }

        public void Open()
        {
            if (!CanOpen) return;
            IsOpen = true;
            openedFrame = Time.frameCount;
            Refresh();
            canvas.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            reopenGuard = 0.25f;
            canvas.gameObject.SetActive(false);
            AudioManager.Instance?.PlayPaperRustle();

            // Hand control straight back to the desk so [SPACE] works immediately.
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void HideImmediate()
        {
            IsOpen = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void OnPick(int blockIdx, int optIdx)
        {
            ExamPhaseController ex = ExamPhaseController.Instance;
            if (ex == null || ex.ActiveDeal == null) return;

            ExamBlockState blk = ex.ActiveDeal.BlockAt(blockIdx);
            if (blk == null || blk.IsInked) return;

            ex.SetSelectedAnswer(blockIdx, ExamQuestionItem.Boxes[optIdx]);
            Refresh();
        }

        private void Refresh()
        {
            ExamPhaseController ex = ExamPhaseController.Instance;
            ExamPaperDeal deal = ex != null ? ex.ActiveDeal : null;
            if (deal == null) return;

            theoryText.text = $"Candidate: {PlayerProfileManager.PlayerName}   |   {deal.TheoryDisplayName}  —  {deal.Theory.professor}  ({ExamPaperDeal.BlockCount} Questions)";

            int ticked = 0, inked = 0, known = 0;

            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                ExamBlockState blk = deal.BlockAt(i);
                if (blk == null || blk.question == null) continue;

                if (blk.IsInked) inked++;
                else if (blk.HasSelection) ticked++;
                if (blk.IsAnswerKnown) known++;

                string state = blk.IsInked ? "  (Inked)"
                             : blk.HasSelection ? "  (Selected — write at desk)"
                             : "";
                string sure = blk.IsAnswerKnown && !blk.IsInked ? "  — Confirmed" : "";

                rowLabels[i].text =
                    $"<b>{i + 1}.</b>  {blk.question.shortPrompt}{state}{sure}";
                rowLabels[i].color = blk.IsInked
                    ? new Color(0.32f, 0.40f, 0.50f)
                    : AcademyUIArt.InkDark;

                for (int o = 0; o < 3; o++)
                {
                    string box = ExamQuestionItem.Boxes[o];
                    bool isPicked = blk.selectedBox == box;
                    bool isInkedBox = blk.inkedBox == box;
                    bool isConfirmed = blk.IsAnswerKnown && box == blk.question.playerBox;

                    string pencilHint = (isConfirmed && !blk.IsInked) ? "  [Peeked]" : "";
                    optTexts[i, o].text = $"{box}.  {blk.question.PlayerOptionForBox(box)}{pencilHint}";

                    Color c;
                    if (blk.IsInked) c = isInkedBox ? ColInked : ColLocked;
                    else if (isPicked) c = ColPicked;
                    else if (isConfirmed) c = ColConfirmed;
                    else c = ColIdle;

                    optBgs[i, o].color = c;
                    optTexts[i, o].color = (blk.IsInked && isInkedBox) ? AcademyUIArt.PaperCream : AcademyUIArt.InkDark;
                    optButtons[i, o].interactable = !blk.IsInked;

                    ColorBlock cb = optButtons[i, o].colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.04f, 1.04f, 1.04f);
                    cb.pressedColor = new Color(0.90f, 0.90f, 0.90f);
                    cb.disabledColor = Color.white;
                    optButtons[i, o].colors = cb;
                }
            }

            int unanswered = ExamPaperDeal.BlockCount - inked - ticked;
            statusText.text =
                $"Written: {inked}   |   Selected: {ticked}   |   Blank: {unanswered}   |   Confirmed: {known}\n" +
                "Pick your options, then put the paper down and hold Space at your desk to ink them in.";
            statusText.color = ticked > 0 ? new Color(0.58f, 0.34f, 0.08f) : AcademyUIArt.Navy;
        }

        private void BuildPaperUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            Font font = th.uiFont != null ? th.uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font disp = th.displayFont != null ? th.displayFont : font;

            GameObject go = new GameObject("ExamPaper_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 85;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            GameObject dim = new GameObject("Dim");
            dim.transform.SetParent(go.transform, false);
            RectTransform dRt = dim.AddComponent<RectTransform>();
            dRt.anchorMin = Vector2.zero; dRt.anchorMax = Vector2.one;
            dRt.offsetMin = Vector2.zero; dRt.offsetMax = Vector2.zero;
            dim.AddComponent<Image>().color = new Color(0.05f, 0.09f, 0.16f, 0.80f);

            // Authentic Printed Cream Westwood Academy Final Examination Parchment Sheet!
            GameObject card = new GameObject("PaperCard");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(1480f, 950f);
            Image cardImg = card.AddComponent<Image>();
            cardImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 10, 4);
            cardImg.type = Image.Type.Sliced;

            // Classic red notebook left margin line
            GameObject margin = new GameObject("RedMarginLine");
            margin.transform.SetParent(card.transform, false);
            RectTransform mRt = margin.AddComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.022f, 0.04f); mRt.anchorMax = new Vector2(0.024f, 0.96f);
            mRt.offsetMin = mRt.offsetMax = Vector2.zero;
            margin.AddComponent<Image>().color = new Color(0.82f, 0.28f, 0.26f, 0.55f);

            // Top Navy Academy Header Bar
            GameObject hdrBar = new GameObject("HeaderBar");
            hdrBar.transform.SetParent(card.transform, false);
            RectTransform hbRt = hdrBar.AddComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0.004f, 0.918f); hbRt.anchorMax = new Vector2(0.996f, 0.994f);
            hbRt.offsetMin = hbRt.offsetMax = Vector2.zero;
            hdrBar.AddComponent<Image>().color = AcademyUIArt.Navy;

            headerText = MakeTxt(hdrBar.transform, "Hdr", disp, 30, FontStyle.Bold, AcademyUIArt.PostItYellow,
                new Vector2(0.06f, 0.08f), new Vector2(0.97f, 0.92f));
            headerText.text = "WESTWOOD ACADEMY  —  FINAL EXAMINATION PAPER";

            Sprite crestSp = AcademyUIArt.GetWestwoodCrestSprite();
            if (crestSp != null)
            {
                GameObject cObj = new GameObject("PaperHeaderCrest");
                cObj.transform.SetParent(hdrBar.transform, false);
                RectTransform crRt = cObj.AddComponent<RectTransform>();
                crRt.anchorMin = new Vector2(0.012f, 0.08f); crRt.anchorMax = new Vector2(0.055f, 0.92f);
                crRt.offsetMin = crRt.offsetMax = Vector2.zero;
                Image crImg = cObj.AddComponent<Image>();
                crImg.sprite = crestSp;
                crImg.preserveAspect = true;
                crImg.raycastTarget = false;
            }

            theoryText = MakeTxt(card.transform, "Theory", font, 19, FontStyle.Bold, AcademyUIArt.Navy,
                new Vector2(0.035f, 0.868f), new Vector2(0.965f, 0.914f));

            // Fine brass horizontal rule below subject line
            GameObject rule = new GameObject("BrassRule");
            rule.transform.SetParent(card.transform, false);
            RectTransform rRt = rule.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.035f, 0.862f); rRt.anchorMax = new Vector2(0.965f, 0.865f);
            rRt.offsetMin = rRt.offsetMax = Vector2.zero;
            rule.AddComponent<Image>().color = AcademyUIArt.BrassGold;

            const float top = 0.854f;
            const float bottom = 0.160f;
            float rowH = (top - bottom) / ExamPaperDeal.BlockCount;

            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                float yTop = top - i * rowH;
                float yBot = yTop - rowH * 0.86f;

                rowLabels[i] = MakeTxt(card.transform, $"Q{i}", font, 16, FontStyle.Bold, AcademyUIArt.InkDark,
                    new Vector2(0.035f, yBot), new Vector2(0.445f, yTop));
                rowLabels[i].alignment = TextAnchor.MiddleLeft;
                rowLabels[i].supportRichText = true;
                rowLabels[i].horizontalOverflow = HorizontalWrapMode.Wrap;

                float[] x0 = { 0.455f, 0.630f, 0.805f };
                for (int o = 0; o < 3; o++)
                {
                    int bi = i, oi = o;
                    GameObject b = new GameObject($"Q{i}_Opt{o}");
                    b.transform.SetParent(card.transform, false);
                    RectTransform br = b.AddComponent<RectTransform>();
                    br.anchorMin = new Vector2(x0[o], yBot);
                    br.anchorMax = new Vector2(x0[o] + 0.168f, yTop);
                    br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero;

                    Image img = b.AddComponent<Image>();
                    img.sprite = AcademyUIArt.GetRoundedPill(Color.white, AcademyUIArt.BrassGold, 10, 2);
                    img.type = Image.Type.Sliced;
                    img.color = ColIdle;
                    Button btn = b.AddComponent<Button>();
                    btn.targetGraphic = img;
                    btn.onClick.AddListener(() => OnPick(bi, oi));

                    Text t = MakeTxt(b.transform, "T", font, 15, FontStyle.Bold, AcademyUIArt.InkDark, Vector2.zero, Vector2.one);
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;

                    optButtons[i, o] = btn;
                    optBgs[i, o] = img;
                    optTexts[i, o] = t;
                }
            }

            statusText = MakeTxt(card.transform, "Status", font, 17, FontStyle.Bold, AcademyUIArt.Navy,
                new Vector2(0.035f, 0.072f), new Vector2(0.965f, 0.150f));

            Button closeBtn = CreateButton(card.transform, "CloseBtn", font, AcademyUIArt.Navy,
                new Vector2(0.36f, 0.015f), new Vector2(0.64f, 0.065f), out Text closeTxt);
            closeTxt.text = "PUT PAPER DOWN (P)";
            closeBtn.onClick.AddListener(Close);

            go.SetActive(false);
        }

        private static Button CreateButton(Transform parent, string name, Font font, Color bgCol,
            Vector2 aMin, Vector2 aMax, out Text label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.sprite = AcademyUIArt.GetRoundedPill(bgCol, AcademyUIArt.BrassGold, 14, 2);
            img.type = Image.Type.Sliced;
            Button b = go.AddComponent<Button>();
            b.targetGraphic = img;
            label = MakeTxt(go.transform, "Label", font, 18, FontStyle.Bold, AcademyUIArt.PaperCream, Vector2.zero, Vector2.one);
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
