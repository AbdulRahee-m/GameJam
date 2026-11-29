using System.Collections.Generic;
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

        /// <summary>
        /// The frame Open() ran. ExamPhaseController opens us from ITS Update, which the scene runs
        /// before ours, and Keyboard.wasPressedThisFrame stays true for every reader that frame — so
        /// without this the very [M] that raised the mirror would also drop it, same frame.
        /// </summary>
        private int openedFrame = -1;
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
            if (inv.UsableMirrorSeats.Count == 0)
            {
                DialogueUI.Instance?.ShowInnerThought("YOU", "Both mirrors are read out. There is nothing left in the glass.", 3.2f);
                return;
            }

            IsOpen = true;
            openedFrame = Time.frameCount;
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
            if (Time.frameCount == openedFrame) return; // Never act on the keypress that opened us.

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame))
            {
                Close();
                return;
            }

            CheatInventory inv = CheatInventory.Instance;
            List<string> usable = inv != null ? inv.UsableMirrorSeats : null;
            if (usable == null || usable.Count == 0) { Close(); return; }

            if (kb != null && kb.tabKey.wasPressedThisFrame && usable.Count > 1)
            {
                activeMirrorIdx = (activeMirrorIdx + 1) % usable.Count;
                ResetFocusTarget();
            }

            string seatCode = usable[Mathf.Clamp(activeMirrorIdx, 0, usable.Count - 1)];
            StudentProfile target = StudentRegistry.Instance != null ? StudentRegistry.Instance.GetBySeat(seatCode) : null;
            DailyRunConfig cfg = GameFlowManager.Instance != null ? GameFlowManager.Instance.TodayConfig : null;
            bool overcast = cfg != null && cfg.HasNotice(DailyNoticeKind.Overcast);

            headerText.text = $"BRASS POCKET MIRROR  —  SEAT {seatCode} ({(target != null ? target.Name : "Classmate")}){(overcast ? "  (Low Light)" : "")}";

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
                    mirrorViewText.text = "Out of focus — steady the brass dial with Mouse Wheel or A / D";
                else if (resolveProgress < 0.85f)
                    mirrorViewText.text = "Handwriting coming into focus... hold it steady!";
                else
                    mirrorViewText.text = "Almost sharp... reading their answer!";

                if (resolveProgress >= 1f)
                {
                    resolvedCurrent = true;
                    ResolveMirrorAnswer(target);
                }
            }

            hintText.text = usable.Count > 1
                ? "Scroll or A / D: Focus   |   Tab: Switch Mirror   |   M: Look Away"
                : "Scroll or A / D: Focus   |   M: Look Away";
        }

        private void ResolveMirrorAnswer(StudentProfile target)
        {
            ExamPhaseController ex = ExamPhaseController.Instance;
            CheatInventory inv = CheatInventory.Instance;
            if (ex == null || ex.ActiveDeal == null || inv == null) return;

            string seat = target != null ? target.SeatCode : "";

            if (target != null && target.TheoryId != ex.ActiveDeal.TheoryId)
            {
                ExamTheory other = ExamTheoryBank.ById(target.TheoryId);
                mirrorViewText.text = $"Clear reflection, wrong paper! {target.Name} is taking {(other != null ? other.displayName : "another subject")}.";
                AudioManager.Instance?.PlayTeacherAlert();
                inv.SpendMirrorSeat(seat);   // You spent the angle. The glass still gets taken.
                ExamDeskMirrors.Remove(seat);
                return;
            }

            // Read whatever they have that you do not, rather than whatever block you had selected.
            int idx = -1;
            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                ExamBlockState b = ex.ActiveDeal.BlockAt(i);
                if (b != null && !b.IsInked && !b.IsAnswerKnown) { idx = i; break; }
            }

            if (idx < 0)
            {
                mirrorViewText.text = "Nothing on their sheet you do not already have.";
                return;
            }

            ExamBlockState blk = ex.ActiveDeal.BlockAt(idx);
            blk.unwrittenMemory = ExamPaperDeal.MarksPerBlock;
            ex.FocusBlock(idx);

            mirrorViewText.text =
                $"Q{idx + 1}  ·  {blk.question.shortPrompt}\n\nTheir answer:  \"{blk.question.correctValue}\"";

            AudioManager.Instance?.PlayPickupSuccess();

            // One angle, one answer. The mirror comes off the desk with it.
            inv.SpendMirrorSeat(seat);
            ExamDeskMirrors.Remove(seat);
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

            // Brushed-Brass & Navy Compact Mirror Housing!
            GameObject card = new GameObject("MirrorViewport");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(720f, 390f);
            Image cardImg = card.AddComponent<Image>();
            cardImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 18, 5);
            cardImg.type = Image.Type.Sliced;

            headerText = MakeTxt(card.transform, "Hdr", th.displayFont, 25, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.83f), new Vector2(0.96f, 0.96f));

            // Frosted Cream-Silver Reflection Pane framed in Brass
            GameObject glass = new GameObject("Glass");
            glass.transform.SetParent(card.transform, false);
            RectTransform gRt = glass.AddComponent<RectTransform>();
            gRt.anchorMin = new Vector2(0.06f, 0.41f); gRt.anchorMax = new Vector2(0.94f, 0.81f);
            gRt.offsetMin = Vector2.zero; gRt.offsetMax = Vector2.zero;
            Image gImg = glass.AddComponent<Image>();
            gImg.sprite = AcademyUIArt.GetRoundedPill(new Color(0.92f, 0.94f, 0.93f, 0.94f), AcademyUIArt.BrassGold, 26, 3);
            gImg.type = Image.Type.Sliced;

            mirrorViewText = MakeTxt(glass.transform, "View", font, 22, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));

            // Brass Focus Track
            GameObject track = new GameObject("FocusTrack");
            track.transform.SetParent(card.transform, false);
            RectTransform tRt = track.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.08f, 0.25f); tRt.anchorMax = new Vector2(0.92f, 0.36f);
            tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
            Image tBg = track.AddComponent<Image>();
            tBg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.NavyDeep, AcademyUIArt.BrassGold, 14, 2);
            tBg.type = Image.Type.Sliced;

            GameObject sweet = new GameObject("SweetBand");
            sweet.transform.SetParent(track.transform, false);
            sweetBandRect = sweet.AddComponent<RectTransform>();
            sweet.AddComponent<Image>().color = new Color(0.32f, 0.78f, 0.54f, 0.80f);

            GameObject needle = new GameObject("Needle");
            needle.transform.SetParent(track.transform, false);
            needleRect = needle.AddComponent<RectTransform>();
            needleRect.sizeDelta = new Vector2(12f, 0f);
            needle.AddComponent<Image>().color = AcademyUIArt.PostItYellow;

            // Resolve progress bar
            GameObject barBg = new GameObject("ResolveBg");
            barBg.transform.SetParent(card.transform, false);
            RectTransform brRt = barBg.AddComponent<RectTransform>();
            brRt.anchorMin = new Vector2(0.08f, 0.15f); brRt.anchorMax = new Vector2(0.92f, 0.205f);
            brRt.offsetMin = Vector2.zero; brRt.offsetMax = Vector2.zero;
            barBg.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.16f);

            GameObject barFill = new GameObject("ResolveFill");
            barFill.transform.SetParent(barBg.transform, false);
            RectTransform bfRt = barFill.AddComponent<RectTransform>();
            bfRt.anchorMin = Vector2.zero; bfRt.anchorMax = Vector2.one;
            bfRt.offsetMin = Vector2.zero; bfRt.offsetMax = Vector2.zero;
            resolveBarFill = barFill.AddComponent<Image>();
            resolveBarFill.sprite = ExamPanicUITheme.WhiteSprite;
            resolveBarFill.type = Image.Type.Filled;
            resolveBarFill.fillMethod = Image.FillMethod.Horizontal;
            resolveBarFill.color = AcademyUIArt.BrassGold;

            hintText = MakeTxt(card.transform, "Hint", font, 16, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.13f));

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
