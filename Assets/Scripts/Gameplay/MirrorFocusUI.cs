using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Plan v3 §5.4 — Placed Desk Mirror Focus Minigame ([M] in Exam):
    /// Peer into one of your up-to-2 compact mirrors placed on classmates' desks.
    /// Fight hand-shake drift using Mouse Wheel (or Q/E) to hold the focus needle inside the sweet band for 2.1s
    /// and resolve their answer! Overcast narrows the sweet band; Mixed Papers can reveal a mismatched paper!
    /// </summary>
    public class MirrorFocusUI : MonoBehaviour
    {
        public static MirrorFocusUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private Text headerText;
        private Text mirrorViewText;
        private Text hintText;
        private RectTransform sweetBandRect;
        private RectTransform needleRect;
        private Image resolveBarFill;

        private int activeMirrorIdx;
        private float focusPos = 0.5f;      // 0..1
        private float sweetCenter = 0.5f;   // 0..1
        private float sweetHalfWidth = 0.14f;
        private float resolveProgress;      // 0..1
        private float driftPhase;
        private bool resolvedCurrent;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildMirrorUI();
        }

        public void Open()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv == null || inv.PlacedMirrorSeats.Count == 0)
            {
                DialogueUI.Instance?.ShowInnerThought("YOU", "No compact mirrors placed! Use Tab 2 on the Principal's Laptop during Prep to stick up to 2 mirrors on desks!", 3.5f);
                return;
            }

            IsOpen = true;
            activeMirrorIdx = 0;
            ResetFocusTarget();
            canvas.gameObject.SetActive(true);
            AudioManager.Instance?.PlayDialogueBlip();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            canvas.gameObject.SetActive(false);
        }

        private void ResetFocusTarget()
        {
            DailyRunConfig cfg = GameFlowManager.Instance != null ? GameFlowManager.Instance.TodayConfig : null;
            bool overcast = cfg != null && cfg.HasNotice(DailyNoticeKind.Overcast);

            sweetCenter = Random.Range(0.24f, 0.76f);
            sweetHalfWidth = overcast ? 0.085f : 0.14f;
            focusPos = sweetCenter > 0.5f ? 0.15f : 0.85f;
            resolveProgress = 0f;
            resolvedCurrent = false;
            driftPhase = Random.Range(0f, 6.28f);

            sweetBandRect.anchorMin = new Vector2(Mathf.Clamp01(sweetCenter - sweetHalfWidth), 0f);
            sweetBandRect.anchorMax = new Vector2(Mathf.Clamp01(sweetCenter + sweetHalfWidth), 1f);
            sweetBandRect.offsetMin = Vector2.zero;
            sweetBandRect.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            if (!IsOpen) return;

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame))
            {
                Close();
                return;
            }

            CheatInventory inv = CheatInventory.Instance;
            if (inv == null || inv.PlacedMirrorSeats.Count == 0) { Close(); return; }

            if (kb != null && kb.tabKey.wasPressedThisFrame && inv.PlacedMirrorSeats.Count > 1)
            {
                activeMirrorIdx = (activeMirrorIdx + 1) % inv.PlacedMirrorSeats.Count;
                ResetFocusTarget();
            }

            string seatCode = inv.PlacedMirrorSeats[Mathf.Clamp(activeMirrorIdx, 0, inv.PlacedMirrorSeats.Count - 1)];
            StudentProfile target = StudentRegistry.Instance != null ? StudentRegistry.Instance.GetBySeat(seatCode) : null;
            DailyRunConfig cfg = GameFlowManager.Instance != null ? GameFlowManager.Instance.TodayConfig : null;
            bool overcast = cfg != null && cfg.HasNotice(DailyNoticeKind.Overcast);

            headerText.text = $"COMPACT MIRROR  ·  SEAT {seatCode} ({(target != null ? target.Name : "Classmate")}){(overcast ? "  [OVERCAST BLUR]" : "")}";

            float dt = Time.deltaTime;
            driftPhase += dt * (overcast ? 3.2f : 2.1f);
            float drift = Mathf.Sin(driftPhase) * (overcast ? 0.24f : 0.15f) + Mathf.Cos(driftPhase * 1.7f) * 0.07f;

            float steer = 0f;
            if (mouse != null)
                steer += mouse.scroll.ReadValue().y * 0.0024f;
            if (kb != null)
            {
                if (kb.qKey.isPressed || kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 0.72f * dt;
                if (kb.eKey.isPressed || kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 0.72f * dt;
            }

            focusPos = Mathf.Clamp01(focusPos + steer + drift * dt);
            needleRect.anchorMin = new Vector2(focusPos, 0f);
            needleRect.anchorMax = new Vector2(focusPos, 1f);

            bool inBand = Mathf.Abs(focusPos - sweetCenter) <= sweetHalfWidth;
            if (!resolvedCurrent)
            {
                resolveProgress = Mathf.Clamp01(resolveProgress + (inBand ? dt / 2.1f : -dt * 0.35f));
                resolveBarFill.fillAmount = resolveProgress;

                if (resolveProgress < 0.35f)
                    mirrorViewText.text = "▓▒░  BLURRY REFLECTION  ░▒▓\n[ Adjust focus with Mouse Wheel or A / D ]";
                else if (resolveProgress < 0.85f)
                    mirrorViewText.text = "▒░  PAPER COMING INTO FOCUS... HOLD STEADY!  ░▒";
                else
                    mirrorViewText.text = "HOLD... READING THE BOXES...";

                if (resolveProgress >= 1f)
                {
                    resolvedCurrent = true;
                    ResolveMirrorAnswer(target);
                }
            }

            hintText.text = inv.PlacedMirrorSeats.Count > 1
                ? "Scroll / [A][D] Focus  ·  [TAB] Switch Mirror  ·  [M]/[ESC] Look Away"
                : "Scroll / [A][D] Focus  ·  [M]/[ESC] Look Away";
        }

        private void ResolveMirrorAnswer(StudentProfile target)
        {
            ExamPhaseController ex = ExamPhaseController.Instance;
            if (ex == null || ex.ActiveDeal == null || ex.CurrentBlock == null) return;

            // Mixed Papers bite: if the target has a different theory paper, reflection shows useless formulas!
            if (target != null && target.TheoryId != ex.ActiveDeal.TheoryId)
            {
                ExamTheory other = ExamTheoryBank.ById(target.TheoryId);
                mirrorViewText.text = $"CRYSTAL CLEAR... AND COMPLETELY USELESS!\n{target.Name} is sitting {(other != null ? other.displayName : "another paper")}!";
                AudioManager.Instance?.PlayTeacherAlert();
                return;
            }

            // Accuracy scales with target's Average %!
            ExamBlockState blk = ex.CurrentBlock;
            blk.unwrittenMemory = ExamPaperDeal.MarksPerBlock;
            mirrorViewText.text = $"FOCUSED!! Q{ex.ActiveBlockIndex + 1} REFLECTION:\n\"{blk.question.correctValue}\"  (Confirmed for your paper!)";
            AudioManager.Instance?.PlayPickupSuccess();
        }

        private void BuildMirrorUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            Font font = th.uiFont;

            GameObject go = new GameObject("MirrorFocus_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 78;

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            GameObject card = new GameObject("MirrorViewport");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(680f, 360f);
            card.AddComponent<Image>().color = new Color(0.10f, 0.18f, 0.22f, 0.96f);

            headerText = MakeTxt(card.transform, "Hdr", th.displayFont, 24, FontStyle.Bold, th.ochre,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.96f));

            // Reflection glass pane
            GameObject glass = new GameObject("Glass");
            glass.transform.SetParent(card.transform, false);
            RectTransform gRt = glass.AddComponent<RectTransform>();
            gRt.anchorMin = new Vector2(0.06f, 0.42f); gRt.anchorMax = new Vector2(0.94f, 0.80f);
            gRt.offsetMin = Vector2.zero; gRt.offsetMax = Vector2.zero;
            glass.AddComponent<Image>().color = new Color(0.76f, 0.84f, 0.86f, 0.22f);

            mirrorViewText = MakeTxt(glass.transform, "View", font, 20, FontStyle.Bold, th.ivory,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));

            // Focus track
            GameObject track = new GameObject("FocusTrack");
            track.transform.SetParent(card.transform, false);
            RectTransform tRt = track.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.08f, 0.26f); tRt.anchorMax = new Vector2(0.92f, 0.36f);
            tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
            track.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.10f, 0.95f);

            GameObject sweet = new GameObject("SweetBand");
            sweet.transform.SetParent(track.transform, false);
            sweetBandRect = sweet.AddComponent<RectTransform>();
            sweet.AddComponent<Image>().color = new Color(0.24f, 0.72f, 0.44f, 0.72f);

            GameObject needle = new GameObject("Needle");
            needle.transform.SetParent(track.transform, false);
            needleRect = needle.AddComponent<RectTransform>();
            needleRect.sizeDelta = new Vector2(10f, 0f);
            needle.AddComponent<Image>().color = th.ochre;

            // Resolve progress bar
            GameObject barBg = new GameObject("ResolveBg");
            barBg.transform.SetParent(card.transform, false);
            RectTransform brRt = barBg.AddComponent<RectTransform>();
            brRt.anchorMin = new Vector2(0.08f, 0.16f); brRt.anchorMax = new Vector2(0.92f, 0.21f);
            brRt.offsetMin = Vector2.zero; brRt.offsetMax = Vector2.zero;
            barBg.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            GameObject barFill = new GameObject("ResolveFill");
            barFill.transform.SetParent(barBg.transform, false);
            RectTransform bfRt = barFill.AddComponent<RectTransform>();
            bfRt.anchorMin = Vector2.zero; bfRt.anchorMax = Vector2.one;
            bfRt.offsetMin = Vector2.zero; bfRt.offsetMax = Vector2.zero;
            resolveBarFill = barFill.AddComponent<Image>();
            resolveBarFill.sprite = ExamPanicUITheme.WhiteSprite;
            resolveBarFill.type = Image.Type.Filled;
            resolveBarFill.fillMethod = Image.FillMethod.Horizontal;
            resolveBarFill.color = th.lightTeal;

            hintText = MakeTxt(card.transform, "Hint", font, 15, FontStyle.Bold, th.sage,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.14f));

            go.SetActive(false);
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
    }
}
