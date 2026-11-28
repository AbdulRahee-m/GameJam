using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Rebuilt Principal's Laptop OS (Plan v3 §3.1):
    /// - Tab 1 (Student Register): Daily re-rolled Average % + Disciplinary Rating (1-10) for all classmates.
    ///   Select any student to Bribe for Answers ($10-$20), Agree Tap Code, Bribe for Distraction ($10 + choose cue),
    ///   or Give Canteen Ice Cream (Recruit Sneezer).
    /// - Tab 2 (4x3 Seating Grid): Move your desk (unless Assigned Seating notice is active), inspect Patrol Heat tint,
    ///   Neighbours & Sightlines, and place up to 2 Compact Mirrors on target desks!
    /// </summary>
    public class SeatingChartUI : MonoBehaviour
    {
        public static SeatingChartUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private int activeTab; // 0 = Register, 1 = Seating Grid
        private bool mirrorPlacementMode;
        private string selectedRegisterSeat = "B3";

        private GameObject tabRegisterPanel;
        private GameObject tabGridPanel;
        private Image tabBtn0Bg, tabBtn1Bg;
        private Text headerBudgetText;
        private Text noticeBannerText;

        // Tab 1 UI
        private readonly List<Button> rosterBtns = new List<Button>();
        private readonly List<Image> rosterBgs = new List<Image>();
        private readonly List<Text> rosterTexts = new List<Text>();
        private Text detailTitleText;
        private Text detailStatsText;
        private Text detailRiskText;
        private Button btnBribeAnswer;
        private Text btnBribeAnswerTxt;
        private Button btnTapCode;
        private Text btnTapCodeTxt;
        private Button btnBribeDistWin;
        private Button btnBribeDistHalf;
        private Button btnGiveIceCream;
        private Text btnGiveIceCreamTxt;
        private Text registerFeedbackText;

        // Tab 2 UI
        private readonly Image[] seatBgs = new Image[12];
        private readonly Text[] seatTexts = new Text[12];
        private Text gridStatusText;
        private Button mirrorModeBtn;
        private Text mirrorModeBtnTxt;

        private Action onCompletedAction;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureEventSystem();
            BuildLaptopUI();
        }

        private void Update()
        {
            if (!IsOpen) return;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                Close();
        }

        public void Open(Action onDone = null)
        {
            onCompletedAction = onDone;
            IsOpen = true;
            mirrorPlacementMode = false;
            RefreshAll();
            canvas.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioManager.Instance?.PlayDialogueBlip();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            canvas.gameObject.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void SwitchTab(int idx)
        {
            activeTab = idx;
            AudioManager.Instance?.PlayDialogueBlip();
            RefreshAll();
        }

        private void RefreshAll()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            CheatInventory inv = CheatInventory.Instance;
            DailyRunConfig cfg = GameFlowManager.Instance != null ? GameFlowManager.Instance.TodayConfig : null;

            tabRegisterPanel.SetActive(activeTab == 0);
            tabGridPanel.SetActive(activeTab == 1);
            tabBtn0Bg.color = activeTab == 0 ? th.ochre : th.teal;
            tabBtn1Bg.color = activeTab == 1 ? th.ochre : th.teal;

            int money = inv != null ? inv.LunchMoney : 0;
            string ice = inv != null && inv.HasIceCream ? "   |   Ice Cream Ready" : "";
            headerBudgetText.text = $"Lunch Money: ${money}{ice}   |   Mirrors: {(inv != null ? inv.PlacedMirrorSeats.Count : 0)} of 2";

            if (cfg != null)
                noticeBannerText.text = $"Day {cfg.ExamDay} Notice: {cfg.GetNoticeHeadline()}  —  {cfg.GetClosureSummaryLine()}";
            else
                noticeBannerText.text = "Principal Margaret Hale's Westwood Database";

            RefreshRegisterTab();
            RefreshSeatingGridTab();
        }

        private void RefreshRegisterTab()
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
            if (reg == null || reg.Roster.Count < 12) return;

            for (int i = 0; i < 12; i++)
            {
                StudentProfile sp = reg.Roster[i];
                bool isSel = sp.SeatCode == selectedRegisterSeat;
                bool isBribedAns = inv != null && inv.BribedAnswerSeat == sp.SeatCode;
                bool isBribedDst = inv != null && inv.BribedDistractionSeat == sp.SeatCode;
                bool isSneezer = inv != null && inv.SneezerSeat == sp.SeatCode;

                string tags = "";
                if (sp.IsPlayerSeat) tags = " (You)";
                if (isBribedAns) tags += " — Bribed";
                if (isBribedDst) tags += " — Distractor";
                if (isSneezer) tags += " — Sneezer";

                string paperTag = (deal != null && sp.TheoryId != deal.TheoryId && !sp.IsPlayerSeat) ? "  (Other Paper)" : "";

                rosterTexts[i].text = $"{sp.SeatCode}  {sp.Name,-6}   Grade Avg {sp.AveragePercent}%   Loyalty {10 - sp.DisciplinaryRating}/10{paperTag}{tags}";
                rosterBgs[i].color = isSel
                    ? new Color(0.72f, 0.53f, 0.24f, 0.95f)
                    : sp.IsPlayerSeat
                        ? new Color(0.18f, 0.42f, 0.46f, 0.90f)
                        : sp.DisciplinaryRating >= 8
                            ? new Color(0.38f, 0.17f, 0.16f, 0.88f)
                            : new Color(0.13f, 0.22f, 0.26f, 0.92f);
            }

            StudentProfile sel = reg.GetBySeat(selectedRegisterSeat) ?? reg.Roster[0];
            bool samePaper = deal == null || sel.TheoryId == deal.TheoryId;
            detailTitleText.text = $"{sel.Name}  (Seat {sel.SeatCode})";
            detailStatsText.text =
                $"Academic Average: {sel.AveragePercent}%\n" +
                $"Disciplinary Rating: {sel.DisciplinaryRating} / 10\n" +
                $"Paper Match: {(samePaper ? "SAME PAPER AS YOU" : "DIFFERENT THEORY (Mixed Papers!)")}\n" +
                $"Profile: {sel.TraitSummary}";

            int riskPct = Mathf.RoundToInt(sel.BetrayalRisk * 100f);
            detailRiskText.text = sel.IsPlayerSeat
                ? "That's your own record. Switch to Tab 2 to rig the seating grid!"
                : !sel.WillAcceptAnswerBribe
                    ? "SPOTLESS RECORD: Will refuse bribes and warn the teacher!"
                    : $"Betrayal risk if Invigilator leans on them: {riskPct}%";
            detailRiskText.color = !sel.WillAcceptAnswerBribe || riskPct >= 65
                ? new Color(0.95f, 0.48f, 0.42f)
                : new Color(0.75f, 0.92f, 0.72f);

            bool canBribeAns = !sel.IsPlayerSeat && inv != null && inv.BribedAnswerSeat != sel.SeatCode;
            btnBribeAnswer.interactable = canBribeAns;
            btnBribeAnswerTxt.text = inv != null && inv.BribedAnswerSeat == sel.SeatCode
                ? $"BRIBED FOR ANSWERS ({inv.BribedAnswerUsesLeft} uses · Press [G] in exam)"
                : $"BRIBE FOR ANSWERS (${sel.AnswerBribeCost}) — Angles paper [G]";

            bool hasBribedThis = inv != null && inv.BribedAnswerSeat == sel.SeatCode;
            btnTapCode.interactable = hasBribedThis;
            btnTapCodeTxt.text = inv != null && inv.TapCodeEnabled
                ? (inv.TapCodeInverted ? "TAP CODE: INVERTED (1=C, 2=B, 3=A) — Click to flip" : "TAP CODE: STANDARD (1=A, 2=B, 3=C) — Click to flip")
                : "AGREE TAP CODE [T] (Bribe for answers first)";

            bool canDist = !sel.IsPlayerSeat && inv != null && inv.BribedDistractionSeat != sel.SeatCode;
            btnBribeDistWin.interactable = canDist;
            btnBribeDistHalf.interactable = canDist;

            bool canIce = !sel.IsPlayerSeat && inv != null && inv.HasIceCream && string.IsNullOrEmpty(inv.SneezerSeat);
            btnGiveIceCream.interactable = canIce;
            btnGiveIceCreamTxt.text = !string.IsNullOrEmpty(inv?.SneezerSeat)
                ? $"SNEEZER READY: {inv.SneezerName} (Seat {inv.SneezerSeat}) — Sneezes every 24s!"
                : inv != null && inv.HasIceCream
                    ? $"GIVE CANTEEN ICE CREAM TO {sel.Name.ToUpper()} (Recruit Sneezer!)"
                    : "SNEEZER: Grab Ice Cream in Student Lounge first!";
        }

        private void OnClickBribeAnswer()
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            if (reg == null || inv == null) return;
            StudentProfile sel = reg.GetBySeat(selectedRegisterSeat);
            if (sel == null || sel.IsPlayerSeat) return;

            if (!sel.WillAcceptAnswerBribe)
            {
                AudioManager.Instance?.PlayTeacherAlert();
                registerFeedbackText.text = $"{sel.Name} has a spotless record ({sel.DisciplinaryRating}/10) and REFUSED your bribe!";
                registerFeedbackText.color = new Color(0.95f, 0.45f, 0.40f);
                return;
            }
            if (!inv.SpendMoney(sel.AnswerBribeCost))
            {
                AudioManager.Instance?.PlayTeacherAlert();
                registerFeedbackText.text = $"Not enough lunch money! Need ${sel.AnswerBribeCost}, you have ${inv.LunchMoney}.";
                registerFeedbackText.color = new Color(0.95f, 0.45f, 0.40f);
                return;
            }

            inv.SetBribedAnswerTarget(sel.SeatCode, sel.Name);
            AudioManager.Instance?.PlayPickupSuccess();
            registerFeedbackText.text = $"Deal struck! {sel.Name} ({sel.AveragePercent}%) will angle their paper when you press [G] in the exam!";
            registerFeedbackText.color = new Color(0.55f, 0.94f, 0.65f);
            onCompletedAction?.Invoke();
            RefreshAll();
        }

        private void OnClickToggleTapCode()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv == null || string.IsNullOrEmpty(inv.BribedAnswerSeat)) return;
            bool nextInv = inv.TapCodeEnabled && !inv.TapCodeInverted;
            inv.SetTapCode(nextInv);
            AudioManager.Instance?.PlayDialogueBlip();
            registerFeedbackText.text = nextInv
                ? "Tap code set to INVERTED (1 tap = C, 2 = B, 3 = A). Tap [T] during exam & count by ear!"
                : "Tap code set to STANDARD (1 tap = A, 2 = B, 3 = C). Tap [T] during exam & count by ear!";
            registerFeedbackText.color = new Color(0.95f, 0.82f, 0.40f);
            RefreshAll();
        }

        private void OnClickBribeDistraction(DistractionCueKind cue)
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            if (reg == null || inv == null) return;
            StudentProfile sel = reg.GetBySeat(selectedRegisterSeat);
            if (sel == null || sel.IsPlayerSeat) return;

            if (!sel.WillAcceptDistractionBribe)
            {
                AudioManager.Instance?.PlayTeacherAlert();
                registerFeedbackText.text = $"{sel.Name} (Disciplinary {sel.DisciplinaryRating}/10) is too well-behaved to cause a scene!";
                registerFeedbackText.color = new Color(0.95f, 0.45f, 0.40f);
                return;
            }
            if (!inv.SpendMoney(sel.DistractionBribeCost))
            {
                AudioManager.Instance?.PlayTeacherAlert();
                registerFeedbackText.text = $"Need ${sel.DistractionBribeCost} lunch money (you have ${inv.LunchMoney}).";
                registerFeedbackText.color = new Color(0.95f, 0.45f, 0.40f);
                return;
            }

            inv.SetBribedDistraction(sel.SeatCode, sel.Name, cue);
            AudioManager.Instance?.PlayPickupSuccess();
            string cueStr = cue == DistractionCueKind.WindowPass ? "when the Invigilator reaches the window (~45s)" : "right at the Halfway Bell (~80s)";
            registerFeedbackText.text = $"Paid {sel.Name} $10! They will cause a huge scene {cueStr} (7s distraction)!";
            registerFeedbackText.color = new Color(0.55f, 0.94f, 0.65f);
            onCompletedAction?.Invoke();
            RefreshAll();
        }

        private void OnClickGiveIceCream()
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            if (reg == null || inv == null || !inv.HasIceCream) return;
            StudentProfile sel = reg.GetBySeat(selectedRegisterSeat);
            if (sel == null || sel.IsPlayerSeat) return;

            inv.RecruitSneezer(sel.SeatCode, sel.Name);
            AudioManager.Instance?.PlayPickupSuccess();
            registerFeedbackText.text = $"Gave brain-freeze Ice Cream to {sel.Name}! Listen for 'snff... snff...' every ~24s in the exam!";
            registerFeedbackText.color = new Color(0.55f, 0.94f, 0.65f);
            onCompletedAction?.Invoke();
            RefreshAll();
        }

        private void RefreshSeatingGridTab()
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            DailyRunConfig cfg = GameFlowManager.Instance != null ? GameFlowManager.Instance.TodayConfig : null;
            if (reg == null || reg.Roster.Count < 12) return;

            bool lockedSeating = cfg != null && cfg.HasNotice(DailyNoticeKind.AssignedSeating);
            mirrorModeBtnTxt.text = mirrorPlacementMode
                ? $"PLACING MIRRORS ({inv.PlacedMirrorSeats.Count}/2) — Click any classmate's desk!"
                : $"PLACE COMPACT MIRRORS ({inv.PlacedMirrorSeats.Count}/2) — Click to toggle";

            for (int i = 0; i < 12; i++)
            {
                StudentProfile sp = reg.Roster[i];
                float heat = StudentRegistry.SeatPatrolHeat[i];
                bool hasMirror = inv != null && inv.PlacedMirrorSeats.Contains(sp.SeatCode);

                Color baseCol = sp.IsPlayerSeat
                    ? new Color(0.16f, 0.56f, 0.72f, 1f)
                    : Color.Lerp(new Color(0.16f, 0.34f, 0.32f, 1f), new Color(0.58f, 0.24f, 0.20f, 1f), heat);

                if (hasMirror) baseCol = new Color(0.72f, 0.58f, 0.22f, 1f);
                seatBgs[i].color = baseCol;

                string heatTag = heat >= 0.75f ? "HOT" : heat >= 0.45f ? "MED" : "COOL";
                string mirTag = hasMirror ? "\n[MIRROR]" : "";
                seatTexts[i].text = sp.IsPlayerSeat
                    ? $"{sp.SeatCode}\n★ YOU ★\n({heatTag})"
                    : $"{sp.SeatCode} · {sp.Name}\nAvg {sp.AveragePercent}% · D{sp.DisciplinaryRating}\n{heatTag}{mirTag}";
            }

            string readout = reg.GetSeatTacticalReadout(reg.PlayerSeatCode);
            gridStatusText.text = lockedSeating
                ? $"ASSIGNED SEATING NOTICE ACTIVE — Cannot swap desks today!\n{readout}"
                : mirrorPlacementMode
                    ? $"MIRROR MODE: Click up to 2 classmate desks to stick compact mirrors (look at them & hold [M] during exam).\n{readout}"
                    : $"Click any desk to move yourself there before the exam!\n{readout}";
        }

        private void OnClickSeatCell(int idx)
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            DailyRunConfig cfg = GameFlowManager.Instance != null ? GameFlowManager.Instance.TodayConfig : null;
            if (reg == null || inv == null || idx < 0 || idx >= reg.Roster.Count) return;

            string code = reg.Roster[idx].SeatCode;

            if (mirrorPlacementMode)
            {
                if (code == reg.PlayerSeatCode)
                {
                    AudioManager.Instance?.PlayTeacherAlert();
                    return;
                }
                if (inv.ToggleMirrorOnSeat(code))
                {
                    AudioManager.Instance?.PlayPickupSuccess();
                    onCompletedAction?.Invoke();
                }
                else
                {
                    AudioManager.Instance?.PlayTeacherAlert();
                }
                RefreshAll();
                return;
            }

            if (cfg != null && cfg.HasNotice(DailyNoticeKind.AssignedSeating))
            {
                AudioManager.Instance?.PlayTeacherAlert();
                gridStatusText.text = "LOCKED: Today's Daily Notice is ASSIGNED SEATING — the roster is read-only!";
                return;
            }

            if (reg.MovePlayerToSeat(code))
            {
                inv.SetAssignedSeat(code);
                AudioManager.Instance?.PlayPickupSuccess();
                onCompletedAction?.Invoke();
                RefreshAll();
            }
        }

        private void BuildLaptopUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            Font font = th.uiFont;

            GameObject go = new GameObject("PrincipalLaptop_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 82;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Dimmed backdrop
            GameObject dim = new GameObject("Dim");
            dim.transform.SetParent(go.transform, false);
            RectTransform dRt = dim.AddComponent<RectTransform>();
            dRt.anchorMin = Vector2.zero; dRt.anchorMax = Vector2.one;
            dRt.offsetMin = Vector2.zero; dRt.offsetMax = Vector2.zero;
            dim.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.08f, 0.82f);

            // Chamfered Academy Navy & Brass-Gold Westwood OS Desktop Window!
            GameObject card = new GameObject("LaptopWindow");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(1200f, 770f);
            Image cardImg = card.AddComponent<Image>();
            cardImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 16, 4);
            cardImg.type = Image.Type.Sliced;

            // Top Title Bar
            MakeTxt(card.transform, "Title", th.displayFont, 30, FontStyle.Bold, AcademyUIArt.PostItYellow, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.91f), new Vector2(0.50f, 0.98f)).text = "PRINCIPAL HALE'S DESKTOP";

            headerBudgetText = MakeTxt(card.transform, "Budget", font, 19, FontStyle.Bold, AcademyUIArt.PaperCream, TextAnchor.MiddleRight,
                new Vector2(0.46f, 0.91f), new Vector2(0.87f, 0.98f));

            Button closeBtn = CreateButton(card.transform, "CloseBtn", font, AcademyUIArt.AlertRed,
                new Vector2(0.89f, 0.915f), new Vector2(0.975f, 0.975f), out Text closeT);
            closeT.text = "CLOSE";
            closeBtn.onClick.AddListener(Close);

            // Notice banner
            noticeBannerText = MakeTxt(card.transform, "NoticeBanner", font, 16, FontStyle.Bold, th.sage, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.855f), new Vector2(0.97f, 0.905f));

            // Two Tab Buttons
            Button t0 = CreateButton(card.transform, "TabRegister", font, th.ochre,
                new Vector2(0.03f, 0.785f), new Vector2(0.38f, 0.845f), out Text t0Txt);
            t0Txt.text = "1. STUDENT REGISTER & BRIBES";
            tabBtn0Bg = t0.GetComponent<Image>();
            t0.onClick.AddListener(() => SwitchTab(0));

            Button t1 = CreateButton(card.transform, "TabGrid", font, th.teal,
                new Vector2(0.40f, 0.785f), new Vector2(0.76f, 0.845f), out Text t1Txt);
            t1Txt.text = "2. 4x3 SEATING GRID & MIRRORS";
            tabBtn1Bg = t1.GetComponent<Image>();
            t1.onClick.AddListener(() => SwitchTab(1));

            // ==================== TAB 1: STUDENT REGISTER ====================
            tabRegisterPanel = new GameObject("TabRegisterPanel");
            tabRegisterPanel.transform.SetParent(card.transform, false);
            RectTransform trRt = tabRegisterPanel.AddComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.03f, 0.04f); trRt.anchorMax = new Vector2(0.97f, 0.765f);
            trRt.offsetMin = Vector2.zero; trRt.offsetMax = Vector2.zero;

            for (int i = 0; i < 12; i++)
            {
                float yTop = 0.99f - i * 0.081f;
                Button rb = CreateButton(tabRegisterPanel.transform, $"RosterRow_{i}", font, new Color(0.14f, 0.22f, 0.26f),
                    new Vector2(0f, yTop - 0.074f), new Vector2(0.54f, yTop), out Text rt);
                rt.fontSize = 15;
                rt.alignment = TextAnchor.MiddleLeft;
                RectTransform lrt = rt.GetComponent<RectTransform>();
                lrt.offsetMin = new Vector2(12f, 0f);
                int cap = i;
                rb.onClick.AddListener(() =>
                {
                    if (StudentRegistry.Instance != null && cap < StudentRegistry.Instance.Roster.Count)
                    {
                        selectedRegisterSeat = StudentRegistry.Instance.Roster[cap].SeatCode;
                        AudioManager.Instance?.PlayDialogueBlip();
                        RefreshAll();
                    }
                });
                rosterBtns.Add(rb);
                rosterBgs.Add(rb.GetComponent<Image>());
                rosterTexts.Add(rt);
            }

            // Right-side Dossier & Deal Controls
            GameObject det = new GameObject("DetailPane");
            det.transform.SetParent(tabRegisterPanel.transform, false);
            RectTransform dtRt = det.AddComponent<RectTransform>();
            dtRt.anchorMin = new Vector2(0.56f, 0.02f); dtRt.anchorMax = new Vector2(1f, 0.99f);
            dtRt.offsetMin = Vector2.zero; dtRt.offsetMax = Vector2.zero;
            det.AddComponent<Image>().color = new Color(0.09f, 0.16f, 0.20f, 0.96f);

            detailTitleText = MakeTxt(det.transform, "DetTitle", th.displayFont, 28, FontStyle.Bold, th.ivory, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f));
            detailStatsText = MakeTxt(det.transform, "DetStats", font, 17, FontStyle.Normal, th.sage, TextAnchor.UpperLeft,
                new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.85f));
            detailRiskText = MakeTxt(det.transform, "DetRisk", font, 17, FontStyle.Bold, th.ochre, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.52f), new Vector2(0.95f, 0.61f));

            btnBribeAnswer = CreateButton(det.transform, "BribeAns", font, new Color(0.20f, 0.48f, 0.44f),
                new Vector2(0.05f, 0.41f), new Vector2(0.95f, 0.50f), out btnBribeAnswerTxt);
            btnBribeAnswerTxt.fontSize = 15;
            btnBribeAnswer.onClick.AddListener(OnClickBribeAnswer);

            btnTapCode = CreateButton(det.transform, "TapCode", font, new Color(0.24f, 0.34f, 0.44f),
                new Vector2(0.05f, 0.31f), new Vector2(0.95f, 0.395f), out btnTapCodeTxt);
            btnTapCodeTxt.fontSize = 14;
            btnTapCode.onClick.AddListener(OnClickToggleTapCode);

            btnBribeDistWin = CreateButton(det.transform, "BribeDistW", font, new Color(0.56f, 0.36f, 0.16f),
                new Vector2(0.05f, 0.21f), new Vector2(0.49f, 0.295f), out Text dwT);
            dwT.text = "DISTRACTION $10\n(Cue: Window ~45s)";
            dwT.fontSize = 13;
            btnBribeDistWin.onClick.AddListener(() => OnClickBribeDistraction(DistractionCueKind.WindowPass));

            btnBribeDistHalf = CreateButton(det.transform, "BribeDistH", font, new Color(0.56f, 0.36f, 0.16f),
                new Vector2(0.51f, 0.21f), new Vector2(0.95f, 0.295f), out Text dhT);
            dhT.text = "DISTRACTION $10\n(Cue: Halfway ~80s)";
            dhT.fontSize = 13;
            btnBribeDistHalf.onClick.AddListener(() => OnClickBribeDistraction(DistractionCueKind.HalfwayBell));

            btnGiveIceCream = CreateButton(det.transform, "GiveIce", font, new Color(0.24f, 0.44f, 0.58f),
                new Vector2(0.05f, 0.11f), new Vector2(0.95f, 0.195f), out btnGiveIceCreamTxt);
            btnGiveIceCreamTxt.fontSize = 14;
            btnGiveIceCream.onClick.AddListener(OnClickGiveIceCream);

            registerFeedbackText = MakeTxt(det.transform, "RegFeedback", font, 15, FontStyle.Bold, th.ivory, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.01f), new Vector2(0.95f, 0.10f));
            registerFeedbackText.text = "Tip: High Disciplinary = takes bribes easily, but might betray you under pressure!";

            // ==================== TAB 2: 4x3 SEATING GRID & MIRRORS ====================
            tabGridPanel = new GameObject("TabGridPanel");
            tabGridPanel.transform.SetParent(card.transform, false);
            RectTransform tgRt = tabGridPanel.AddComponent<RectTransform>();
            tgRt.anchorMin = new Vector2(0.03f, 0.04f); tgRt.anchorMax = new Vector2(0.97f, 0.765f);
            tgRt.offsetMin = Vector2.zero; tgRt.offsetMax = Vector2.zero;

            GameObject pod = new GameObject("Podium");
            pod.transform.SetParent(tabGridPanel.transform, false);
            RectTransform pRt = pod.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.28f, 0.90f); pRt.anchorMax = new Vector2(0.72f, 0.98f);
            pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
            pod.AddComponent<Image>().color = th.brickRed;
            MakeTxt(pod.transform, "PodT", font, 16, FontStyle.Bold, th.ivory, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text =
                "INVIGILATOR PODIUM  (HOTTEST PATROL ZONE)";

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int idx = r * 4 + c;
                    float x0 = 0.02f + c * 0.245f;
                    float yTop = 0.86f - r * 0.22f;
                    Button sb = CreateButton(tabGridPanel.transform, $"GridSeat_{idx}", font, th.teal,
                        new Vector2(x0, yTop - 0.195f), new Vector2(x0 + 0.225f, yTop), out Text st);
                    st.fontSize = 16;
                    int cap = idx;
                    sb.onClick.AddListener(() => OnClickSeatCell(cap));
                    seatBgs[idx] = sb.GetComponent<Image>();
                    seatTexts[idx] = st;
                }
            }

            gridStatusText = MakeTxt(tabGridPanel.transform, "GridStatus", font, 16, FontStyle.Bold, th.ivory, TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0.11f), new Vector2(0.98f, 0.21f));

            mirrorModeBtn = CreateButton(tabGridPanel.transform, "MirrorModeBtn", font, th.ochre,
                new Vector2(0.02f, 0.01f), new Vector2(0.62f, 0.095f), out mirrorModeBtnTxt);
            mirrorModeBtnTxt.fontSize = 16;
            mirrorModeBtnTxt.color = th.ink;
            mirrorModeBtn.onClick.AddListener(() =>
            {
                mirrorPlacementMode = !mirrorPlacementMode;
                AudioManager.Instance?.PlayDialogueBlip();
                RefreshAll();
            });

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
            img.sprite = AcademyUIArt.GetRoundedPill(bgCol, AcademyUIArt.BrassGold, 10, 2);
            img.type = Image.Type.Sliced;
            Button b = go.AddComponent<Button>();
            b.targetGraphic = img;
            label = MakeTxt(go.transform, "Label", font, 17, FontStyle.Bold, AcademyUIArt.PaperCream, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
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
            t.raycastTarget = false;
            return t;
        }

        public static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
    }
}
