using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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

        private Canvas canvas;
        private Text headerText;
        private Text theoryText;
        private Text statusText;

        private readonly Text[] rowLabels = new Text[ExamPaperDeal.BlockCount];
        private readonly Button[,] optButtons = new Button[ExamPaperDeal.BlockCount, 3];
        private readonly Image[,] optBgs = new Image[ExamPaperDeal.BlockCount, 3];
        private readonly Text[,] optTexts = new Text[ExamPaperDeal.BlockCount, 3];

        private static readonly Color ColIdle      = new Color(0.17f, 0.21f, 0.27f, 1f);
        private static readonly Color ColHover     = new Color(0.24f, 0.30f, 0.38f, 1f);
        private static readonly Color ColPicked    = new Color(0.90f, 0.66f, 0.16f, 1f);
        private static readonly Color ColInked     = new Color(0.16f, 0.26f, 0.40f, 1f);
        private static readonly Color ColConfirmed = new Color(0.15f, 0.48f, 0.28f, 1f);
        private static readonly Color ColLocked    = new Color(0.12f, 0.14f, 0.18f, 1f);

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

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
                Close();
        }

        public void Open()
        {
            if (!CanOpen) return;
            IsOpen = true;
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

            theoryText.text = $"{deal.TheoryDisplayName}   ·   {deal.Theory.professor}   ·   {ExamPaperDeal.BlockCount} questions × {ExamPaperDeal.MarksPerBlock:0.#} marks";

            int ticked = 0, inked = 0, known = 0;

            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                ExamBlockState blk = deal.BlockAt(i);
                if (blk == null || blk.question == null) continue;

                if (blk.IsInked) inked++;
                else if (blk.HasSelection) ticked++;
                if (blk.IsAnswerKnown) known++;

                string state = blk.IsInked ? "  [WRITTEN]"
                             : blk.HasSelection ? "  [ticked — not written yet]"
                             : "";
                string sure = blk.IsAnswerKnown && !blk.IsInked ? "   ★ you are sure of this one" : "";

                rowLabels[i].text =
                    $"<b>Q{i + 1}</b>  {blk.question.shapeWordTab}{state}{sure}\n{blk.question.shortPrompt}";
                rowLabels[i].color = blk.IsInked
                    ? new Color(0.62f, 0.70f, 0.80f)
                    : new Color(0.97f, 0.95f, 0.88f);

                for (int o = 0; o < 3; o++)
                {
                    string box = ExamQuestionItem.Boxes[o];
                    optTexts[i, o].text = $"{box}   {blk.question.PlayerOptionForBox(box)}";

                    bool isPicked = blk.selectedBox == box;
                    bool isInkedBox = blk.inkedBox == box;
                    // Peeking or a prepared source tells you WHICH box is right — that is the payoff.
                    bool isConfirmed = blk.IsAnswerKnown && box == blk.question.playerBox;

                    Color c;
                    if (blk.IsInked) c = isInkedBox ? ColInked : ColLocked;
                    else if (isPicked) c = ColPicked;
                    else if (isConfirmed) c = ColConfirmed;
                    else c = ColIdle;

                    optBgs[i, o].color = c;
                    optTexts[i, o].color = (isPicked && !blk.IsInked) ? new Color(0.10f, 0.08f, 0.04f) : Color.white;
                    optButtons[i, o].interactable = !blk.IsInked;

                    ColorBlock cb = optButtons[i, o].colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
                    cb.pressedColor = new Color(0.86f, 0.86f, 0.86f);
                    cb.disabledColor = Color.white;
                    optButtons[i, o].colors = cb;
                }
            }

            int unanswered = ExamPaperDeal.BlockCount - inked - ticked;
            statusText.text =
                $"WRITTEN {inked}   ·   TICKED BUT NOT WRITTEN {ticked}   ·   BLANK {unanswered}   ·   CONFIRMED BY PEEKING {known}\n" +
                "Tick a box, then close the paper and hold [SPACE] at your desk to write each answer in. Ticking alone scores nothing.";
            statusText.color = ticked > 0 ? new Color(0.98f, 0.80f, 0.36f) : new Color(0.80f, 0.86f, 0.94f);
        }

        private void BuildPaperUI()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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
            dim.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.82f);

            GameObject card = new GameObject("PaperCard");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(1500f, 960f);
            card.AddComponent<Image>().color = new Color(0.07f, 0.09f, 0.13f, 0.99f);

            headerText = MakeTxt(card.transform, "Hdr", font, 26, FontStyle.Bold, new Color(0.98f, 0.84f, 0.44f),
                new Vector2(0.03f, 0.935f), new Vector2(0.97f, 0.985f));
            headerText.text = "FINAL EXAMINATION — QUESTION PAPER";

            theoryText = MakeTxt(card.transform, "Theory", font, 17, FontStyle.Normal, new Color(0.74f, 0.82f, 0.92f),
                new Vector2(0.03f, 0.892f), new Vector2(0.97f, 0.934f));

            const float top = 0.878f;
            const float bottom = 0.155f;
            float rowH = (top - bottom) / ExamPaperDeal.BlockCount;

            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                float yTop = top - i * rowH;
                float yBot = yTop - rowH * 0.88f;

                rowLabels[i] = MakeTxt(card.transform, $"Q{i}", font, 15, FontStyle.Normal, Color.white,
                    new Vector2(0.025f, yBot), new Vector2(0.445f, yTop));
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
                    img.color = ColIdle;
                    Button btn = b.AddComponent<Button>();
                    btn.targetGraphic = img;
                    btn.onClick.AddListener(() => OnPick(bi, oi));

                    Text t = MakeTxt(b.transform, "T", font, 14, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one);
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;

                    optButtons[i, o] = btn;
                    optBgs[i, o] = img;
                    optTexts[i, o] = t;
                }
            }

            statusText = MakeTxt(card.transform, "Status", font, 15, FontStyle.Bold, new Color(0.84f, 0.90f, 0.96f),
                new Vector2(0.03f, 0.065f), new Vector2(0.97f, 0.148f));

            Button closeBtn = CreateButton(card.transform, "CloseBtn", font, new Color(0.30f, 0.34f, 0.42f),
                new Vector2(0.38f, 0.012f), new Vector2(0.62f, 0.058f), out Text closeTxt);
            closeTxt.text = "PUT THE PAPER DOWN  [P] / [ESC]";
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
            img.color = bgCol;
            Button b = go.AddComponent<Button>();
            b.targetGraphic = img;
            label = MakeTxt(go.transform, "Label", font, 17, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one);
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
