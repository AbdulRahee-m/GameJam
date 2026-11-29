using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// v6 Ultra-Simplified 1-Screen Principal's Laptop Seating & Favors UI (Design Sheet 03):
    /// - Eliminates the old hectic multi-tab 12-row wall of text!
    /// - Top Header: Lunch Money, Compact Mirrors (0/2), Live "Principal Back In 0:XX" countdown, and Close [ESC].
    /// - Left Column: Color-coded 4x3 Classroom Desk Map (Blue = You, Gold = Top Student, Green = Safe Back Row, Red = High-Patrol Front).
    ///   Click any desk to inspect that classmate, then click [SWAP MY SEAT HERE (FREE)] or [PLACE MIRROR].
    /// - Right Column: Clean Selected Classmate Portrait Card (real VRM face!) with Grade Avg, Snitch Risk, Paper Match,
    ///   and ONLY 3 clear, spacious action buttons (Bribe for Answers, Pay for Distraction, Offer Brain-Freeze Ice Cream)!
    /// </summary>
    public class SeatingChartUI : MonoBehaviour
    {
        public static SeatingChartUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private string selectedSeatCode = "B3";
        private Action onCompletedAction;

        // Top Bar
        private Text headerBudgetText;
        private Text principalTimerText;
        private Image principalTimerBg;
        private Text feedbackBannerText;

        // Left: 4x3 Visual Desk Grid
        private readonly Image[] seatBgs = new Image[12];
        private readonly Text[] seatTopTxts = new Text[12];
        private readonly Text[] seatNameTxts = new Text[12];
        private Button btnSwapSeat;
        private Text btnSwapSeatTxt;
        private Button btnToggleMirror;
        private Text btnToggleMirrorTxt;

        // Right: Selected Classmate Card
        private Image portraitImg;
        private Text classmateNameText;
        private Text paperMatchPillTxt;
        private Image paperMatchPillBg;
        private Text gradeStatText;
        private Text riskStatText;
        private Button btnBribeAnswer;
        private Text btnBribeTitle;
        private Text btnBribeSub;
        private Text btnBribeCost;
        private Button btnTapFlip;
        private Text btnTapFlipTxt;
        private Button btnDistract;
        private Text btnDistractTitle;
        private Text btnDistractSub;
        private Button btnIceCream;
        private Text btnIceCreamTitle;
        private Text btnIceCreamSub;
        private Image btnIceCreamBg;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureEventSystem();
            BuildCleanOneScreenUI();
        }

        private void Update()
        {
            if (!IsOpen) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            // Live countdown of Principal Hale returning to her office!
            if (principalTimerText != null && PrincipalOfficeStealth.Instance != null)
            {
                float left = PrincipalOfficeStealth.Instance.OutsideTimeRemaining;
                int sec = Mathf.CeilToInt(left);
                principalTimerText.text = left > 0.1f ? $"Principal Back In 0:{sec:00}" : "Principal Returning!";
                if (principalTimerBg != null)
                    principalTimerBg.color = sec <= 10 ? AcademyUIArt.AlertRed : new Color(0.16f, 0.48f, 0.34f);
            }
        }

        public void Open(Action onDone = null)
        {
            onCompletedAction = onDone;
            IsOpen = true;
            if (string.IsNullOrEmpty(selectedSeatCode)) selectedSeatCode = "B3";
            feedbackBannerText.text = "Click any desk on the map to swap seats, place a mirror, or arrange a favor!";
            feedbackBannerText.color = AcademyUIArt.PaperCream;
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
            if (canvas != null) canvas.gameObject.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnClickDesk(string seatCode)
        {
            selectedSeatCode = seatCode;
            AudioManager.Instance?.PlayDialogueBlip();
            RefreshAll();
        }

        private void OnClickSwapSeat()
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            DailyRunConfig cfg = GameFlowManager.Instance != null ? GameFlowManager.Instance.TodayConfig : null;
            if (reg == null || inv == null) return;

            if (cfg != null && cfg.HasNotice(DailyNoticeKind.AssignedSeating))
            {
                SetFeedback("Assigned Seating Notice is active today — seats are locked!", true);
                return;
            }

            StudentProfile target = reg.GetBySeat(selectedSeatCode);
            if (target == null || target.IsPlayerSeat)
            {
                SetFeedback("Select a classmate's desk first, then click Swap Seat!", true);
                return;
            }

            reg.MovePlayerToSeat(selectedSeatCode);
            inv.SetAssignedSeat(selectedSeatCode);
            inv.Unlock(CheatTool.SeatingChartSwapped);
            AudioManager.Instance?.PlayPickupSuccess();
            SetFeedback($"Seat swapped! You will now sit at Seat {selectedSeatCode} for the exam.", false);
            onCompletedAction?.Invoke();
            RefreshAll();
        }

        private void OnClickToggleMirror()
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            if (reg == null || inv == null) return;

            StudentProfile target = reg.GetBySeat(selectedSeatCode);
            if (target == null || target.IsPlayerSeat)
            {
                SetFeedback("Pick a classmate's desk to place or remove a Compact Mirror!", true);
                return;
            }

            bool hadMir = inv.PlacedMirrorSeats.Contains(selectedSeatCode);
            if (inv.ToggleMirrorOnSeat(selectedSeatCode))
            {
                if (hadMir)
                {
                    AudioManager.Instance?.PlayDialogueBlip();
                    SetFeedback($"Removed mirror from {target.Name}'s desk ({selectedSeatCode}).", false);
                }
                else
                {
                    AudioManager.Instance?.PlayPickupSuccess();
                    SetFeedback($"Compact Mirror angled at {target.Name}'s desk ({selectedSeatCode})! Press [M] in the exam to peek.", false);
                    onCompletedAction?.Invoke();
                }
            }
            else
            {
                SetFeedback("You already placed both Compact Mirrors (2 of 2). Click a mirror desk to pick one up!", true);
            }
            RefreshAll();
        }

        private void OnClickBribeAnswers()
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            if (reg == null || inv == null) return;
            StudentProfile sel = reg.GetBySeat(selectedSeatCode);
            if (sel == null || sel.IsPlayerSeat) return;

            if (!sel.WillAcceptAnswerBribe)
            {
                SetFeedback($"{sel.Name} has a spotless record and refused your bribe! Pick a more flexible classmate.", true);
                return;
            }
            if (!inv.SpendMoney(sel.AnswerBribeCost))
            {
                SetFeedback($"Need ${sel.AnswerBribeCost} lunch money (you have ${inv.LunchMoney}).", true);
                return;
            }

            inv.SetBribedAnswerTarget(sel.SeatCode, sel.Name);
            inv.SetTapCode(false);
            AudioManager.Instance?.PlayPickupSuccess();
            SetFeedback($"Deal struck! Press [G] in the exam for {sel.Name} ({sel.AveragePercent}%) to angle their paper (3 uses)!", false);
            onCompletedAction?.Invoke();
            RefreshAll();
        }

        private void OnClickFlipTapCode()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv == null || string.IsNullOrEmpty(inv.BribedAnswerSeat)) return;
            bool nextInv = !inv.TapCodeInverted;
            inv.SetTapCode(nextInv);
            AudioManager.Instance?.PlayDialogueBlip();
            SetFeedback(nextInv
                ? "Tap Code switched to INVERTED (1 tap = C, 2 = B, 3 = A). Press [T] during the exam!"
                : "Tap Code switched to STANDARD (1 tap = A, 2 = B, 3 = C). Press [T] during the exam!", false);
            RefreshAll();
        }

        private void OnClickPayDistraction()
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            if (reg == null || inv == null) return;
            StudentProfile sel = reg.GetBySeat(selectedSeatCode);
            if (sel == null || sel.IsPlayerSeat) return;

            if (!sel.WillAcceptDistractionBribe)
            {
                SetFeedback($"{sel.Name} is too rule-abiding to cause a scene! Pick someone with lower discipline.", true);
                return;
            }
            if (!inv.SpendMoney(sel.DistractionBribeCost))
            {
                SetFeedback($"Need ${sel.DistractionBribeCost} lunch money (you have ${inv.LunchMoney}).", true);
                return;
            }

            inv.SetBribedDistraction(sel.SeatCode, sel.Name, DistractionCueKind.HalfwayBell);
            AudioManager.Instance?.PlayPickupSuccess();
            SetFeedback($"Paid {sel.Name} ${sel.DistractionBribeCost}! They will cause a 7-second scene halfway through the exam.", false);
            onCompletedAction?.Invoke();
            RefreshAll();
        }

        private void OnClickOfferIceCream()
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            if (reg == null || inv == null) return;
            StudentProfile sel = reg.GetBySeat(selectedSeatCode);
            if (sel == null || sel.IsPlayerSeat || !inv.HasIceCream) return;

            inv.RecruitSneezer(sel.SeatCode, sel.Name);
            AudioManager.Instance?.PlayPickupSuccess();
            SetFeedback($"Gave Brain-Freeze Ice Cream to {sel.Name}! Listen for sneezes every 24s in the exam!", false);
            onCompletedAction?.Invoke();
            RefreshAll();
        }

        private void SetFeedback(string msg, bool error)
        {
            if (error) AudioManager.Instance?.PlayTeacherAlert();
            if (feedbackBannerText != null)
            {
                feedbackBannerText.text = msg;
                feedbackBannerText.color = error ? new Color(1f, 0.56f, 0.52f) : new Color(0.52f, 0.94f, 0.68f);
            }
        }

        private void RefreshAll()
        {
            StudentRegistry reg = StudentRegistry.Instance;
            CheatInventory inv = CheatInventory.Instance;
            DailyRunConfig cfg = GameFlowManager.Instance != null ? GameFlowManager.Instance.TodayConfig : null;
            ExamPaperDeal deal = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentDeal : null;
            if (reg == null || reg.Roster.Count < 12) return;

            int money = inv != null ? inv.LunchMoney : 0;
            int mirrors = inv != null ? inv.PlacedMirrorSeats.Count : 0;
            headerBudgetText.text = $"Lunch Money: ${money}     |     Mirrors Placed: {mirrors} / 2";

            // Find top student average to badge with a star
            int maxAvg = 0;
            for (int i = 0; i < 12; i++)
                if (!reg.Roster[i].IsPlayerSeat && reg.Roster[i].AveragePercent > maxAvg)
                    maxAvg = reg.Roster[i].AveragePercent;

            for (int i = 0; i < 12; i++)
            {
                StudentProfile sp = reg.Roster[i];
                bool isSel = sp.SeatCode == selectedSeatCode;
                bool hasMir = inv != null && inv.PlacedMirrorSeats.Contains(sp.SeatCode);
                bool isTop = !sp.IsPlayerSeat && sp.AveragePercent == maxAvg;
                float heat = StudentRegistry.SeatPatrolHeat[i];

                Color fill;
                if (sp.IsPlayerSeat)
                    fill = new Color(0.14f, 0.42f, 0.68f, 1f); // Blue = You
                else if (isTop)
                    fill = new Color(0.84f, 0.66f, 0.28f, 1f); // Gold = Top Student
                else if (heat >= 0.72f)
                    fill = new Color(0.42f, 0.16f, 0.18f, 1f); // Red = Front High Patrol
                else if (heat <= 0.35f)
                    fill = new Color(0.13f, 0.34f, 0.25f, 1f); // Green = Safe Back Corner
                else
                    fill = new Color(0.13f, 0.23f, 0.36f, 1f); // Navy = Standard

                Color border = isSel ? AcademyUIArt.PostItYellow : (hasMir ? new Color(0.45f, 0.94f, 0.68f) : AcademyUIArt.BrassGold);
                seatBgs[i].sprite = AcademyUIArt.GetChamferedPanel(fill, border, 8, isSel ? 4 : 2);

                string tag = sp.IsPlayerSeat ? "YOUR SEAT"
                    : hasMir ? "MIRROR"
                    : isTop ? $"TOP {sp.AveragePercent}%"
                    : heat >= 0.72f ? $"{sp.AveragePercent}% RISK"
                    : heat <= 0.35f ? $"{sp.AveragePercent}% SAFE"
                    : $"{sp.AveragePercent}%";

                seatTopTxts[i].text = $"{sp.SeatCode}   •   {tag}";
                seatTopTxts[i].color = isTop ? AcademyUIArt.InkDark : new Color(0.92f, 0.94f, 0.96f);

                string roleSuffix = "";
                if (inv != null && inv.BribedAnswerSeat == sp.SeatCode) roleSuffix = " [BRIBED]";
                else if (inv != null && inv.BribedDistractionSeat == sp.SeatCode) roleSuffix = " [SCENE]";
                else if (inv != null && inv.SneezerSeat == sp.SeatCode) roleSuffix = " [SNEEZE]";

                seatNameTxts[i].text = (sp.IsPlayerSeat ? "YOU" : sp.Name) + roleSuffix;
                seatNameTxts[i].color = isTop ? AcademyUIArt.InkDark : Color.white;
            }

            // Refresh Selected Classmate Card (Right Half)
            StudentProfile sel = reg.GetBySeat(selectedSeatCode) ?? reg.Roster[0];
            bool lockedSeats = cfg != null && cfg.HasNotice(DailyNoticeKind.AssignedSeating);
            bool samePaper = deal == null || sel.TheoryId == deal.TheoryId || sel.IsPlayerSeat;

            btnSwapSeat.interactable = !sel.IsPlayerSeat && !lockedSeats;
            btnSwapSeatTxt.text = lockedSeats ? "SEATS LOCKED TODAY"
                : sel.IsPlayerSeat ? "THIS IS YOUR CURRENT SEAT"
                : $"SWAP MY SEAT TO {sel.SeatCode} (FREE)";

            bool selHasMir = inv != null && inv.PlacedMirrorSeats.Contains(sel.SeatCode);
            btnToggleMirror.interactable = !sel.IsPlayerSeat;
            btnToggleMirrorTxt.text = selHasMir ? $"REMOVE MIRROR ({sel.SeatCode})" : $"PLACE MIRROR ({mirrors}/2)";

            if (portraitImg != null)
                portraitImg.sprite = AcademyUIArt.GetSpeakerPortraitSprite(sel.IsPlayerSeat ? "YOU" : sel.Name);

            classmateNameText.text = sel.IsPlayerSeat ? $"YOU  •  Seat {sel.SeatCode}" : $"{sel.Name}  •  Seat {sel.SeatCode}";
            paperMatchPillTxt.text = sel.IsPlayerSeat ? "YOUR PAPER" : (samePaper ? "SAME PAPER" : "OTHER PAPER");
            paperMatchPillBg.color = samePaper ? new Color(0.18f, 0.56f, 0.36f) : AcademyUIArt.AlertRed;

            gradeStatText.text = sel.IsPlayerSeat ? "Your Desk" : $"{sel.AveragePercent}% Average";
            int riskPct = Mathf.RoundToInt(sel.BetrayalRisk * 100f);
            riskStatText.text = sel.IsPlayerSeat ? "Safe"
                : !sel.WillAcceptAnswerBribe ? "Refuses Bribes"
                : riskPct <= 30 ? $"Low ({riskPct}%)"
                : riskPct <= 60 ? $"Medium ({riskPct}%)"
                : $"High ({riskPct}%)";
            riskStatText.color = !sel.WillAcceptAnswerBribe || riskPct >= 60 ? AcademyUIArt.AlertRed : new Color(0.14f, 0.48f, 0.28f);

            // Button 1: Bribe for Answers
            bool alreadyBribed = inv != null && inv.BribedAnswerSeat == sel.SeatCode;
            btnBribeAnswer.interactable = !sel.IsPlayerSeat && !alreadyBribed;
            btnBribeTitle.text = alreadyBribed ? $"1. BRIBED ({inv.BribedAnswerUsesLeft} uses left)" : "1. BRIBE FOR ANSWERS";
            btnBribeSub.text = alreadyBribed ? "Press [G] in the exam to angle their paper!" : "Classmate angles paper on [G] (3 uses) + Tap Code [T]";
            btnBribeCost.text = alreadyBribed ? "READY" : $"${sel.AnswerBribeCost}";

            // Clean inline Tap Code flip (ONLY visible when you have bribed this classmate!)
            btnTapFlip.gameObject.SetActive(alreadyBribed);
            if (alreadyBribed && inv != null)
                btnTapFlipTxt.text = inv.TapCodeInverted
                    ? "Tap Code [T]: INVERTED (1=C, 2=B, 3=A) — Click to flip"
                    : "Tap Code [T]: STANDARD (1=A, 2=B, 3=C) — Click to flip";

            // Button 2: Pay for Distraction
            bool alreadyDist = inv != null && inv.BribedDistractionSeat == sel.SeatCode;
            btnDistract.interactable = !sel.IsPlayerSeat && !alreadyDist;
            btnDistractTitle.text = alreadyDist ? "2. DISTRACTION SCHEDULED" : $"2. PAY FOR EXAM DISTRACTION (${sel.DistractionBribeCost})";
            btnDistractSub.text = alreadyDist ? "Will cause a 7-second scene halfway through the exam!" : "Causes a 7-second scene mid-exam so Mr. Sterling turns away";

            // Button 3: Give Brain-Freeze Ice Cream
            bool hasIce = inv != null && inv.HasIceCream;
            bool hasSneezer = inv != null && !string.IsNullOrEmpty(inv.SneezerSeat);
            btnIceCream.interactable = !sel.IsPlayerSeat && hasIce && !hasSneezer;
            btnIceCreamBg.color = (hasIce && !hasSneezer && !sel.IsPlayerSeat)
                ? new Color(0.18f, 0.56f, 0.36f)
                : new Color(0.24f, 0.30f, 0.36f);
            btnIceCreamTitle.text = hasSneezer
                ? $"3. SNEEZER READY: {inv.SneezerName} ({inv.SneezerSeat})"
                : hasIce
                    ? $"3. GIVE ICE CREAM TO {sel.Name.ToUpperInvariant()} (FREE)"
                    : "3. ICE CREAM SNEEZER (Grab in Student Lounge first)";
            btnIceCreamSub.text = "Sneezes loudly every 24s in the exam — free distracting cover!";
        }

        private void BuildCleanOneScreenUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;

            GameObject go = new GameObject("SeatingChart_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 82;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Dim backdrop
            GameObject bg = new GameObject("Backdrop");
            bg.transform.SetParent(go.transform, false);
            RectTransform bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.03f, 0.06f, 0.12f, 0.78f);

            // Laptop Window Frame (Navy + Brass Gold)
            GameObject win = new GameObject("LaptopWindow");
            win.transform.SetParent(go.transform, false);
            RectTransform wRt = win.AddComponent<RectTransform>();
            wRt.anchorMin = new Vector2(0.5f, 0.5f); wRt.anchorMax = new Vector2(0.5f, 0.5f);
            wRt.sizeDelta = new Vector2(1380f, 780f);
            Image wImg = win.AddComponent<Image>();
            wImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 16, 4);
            wImg.type = Image.Type.Sliced;

            // TOP BAR
            MakeTxt(win.transform, "WinTitle", th.displayFont, 28, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.89f), new Vector2(0.42f, 0.97f)).text = "WESTWOOD SEATING & FAVORS";

            headerBudgetText = MakeTxt(win.transform, "Budget", th.uiFont, 19, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.38f, 0.89f), new Vector2(0.71f, 0.97f));

            // Principal Return Timer Badge
            GameObject ptGO = new GameObject("PrincipalTimerBadge");
            ptGO.transform.SetParent(win.transform, false);
            RectTransform ptRt = ptGO.AddComponent<RectTransform>();
            ptRt.anchorMin = new Vector2(0.72f, 0.90f); ptRt.anchorMax = new Vector2(0.89f, 0.96f);
            ptRt.offsetMin = Vector2.zero; ptRt.offsetMax = Vector2.zero;
            principalTimerBg = ptGO.AddComponent<Image>();
            principalTimerBg.color = new Color(0.16f, 0.48f, 0.34f);
            principalTimerText = MakeTxt(ptGO.transform, "Txt", th.uiFont, 16, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            // Close Button
            Button closeBtn = CreateButton(win.transform, "CloseBtn", th.uiFont, AcademyUIArt.AlertRed,
                new Vector2(0.905f, 0.90f), new Vector2(0.975f, 0.96f), out Text closeLbl);
            closeLbl.text = "CLOSE";
            closeBtn.onClick.AddListener(Close);

            // LEFT PANEL: 4x3 CLASSROOM DESK MAP
            GameObject leftPanel = new GameObject("LeftDeskMapPanel");
            leftPanel.transform.SetParent(win.transform, false);
            RectTransform lpRt = leftPanel.AddComponent<RectTransform>();
            lpRt.anchorMin = new Vector2(0.025f, 0.11f); lpRt.anchorMax = new Vector2(0.555f, 0.86f);
            lpRt.offsetMin = Vector2.zero; lpRt.offsetMax = Vector2.zero;
            Image lpImg = leftPanel.AddComponent<Image>();
            lpImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.NavyDeep, AcademyUIArt.BrassGold, 12, 2);
            lpImg.type = Image.Type.Sliced;

            MakeTxt(leftPanel.transform, "MapHdr", th.displayFont, 20, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.89f), new Vector2(0.65f, 0.97f)).text = "CLASSROOM DESK MAP — CLICK ANY DESK";
            MakeTxt(leftPanel.transform, "Podium", th.uiFont, 14, FontStyle.Bold, new Color(0.75f, 0.84f, 0.94f),
                TextAnchor.MiddleRight, new Vector2(0.60f, 0.89f), new Vector2(0.96f, 0.97f)).text = "PROCTOR PODIUM (FRONT)";

            // 4x3 Desk Tiles
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    int idx = row * 4 + col;
                    string code = StudentRegistry.SeatCodes[idx];
                    float x0 = 0.035f + col * 0.238f;
                    float x1 = x0 + 0.222f;
                    float y1 = 0.855f - row * 0.220f;
                    float y0 = y1 - 0.195f;

                    GameObject dGO = new GameObject($"Desk_{code}");
                    dGO.transform.SetParent(leftPanel.transform, false);
                    RectTransform dRt = dGO.AddComponent<RectTransform>();
                    dRt.anchorMin = new Vector2(x0, y0); dRt.anchorMax = new Vector2(x1, y1);
                    dRt.offsetMin = Vector2.zero; dRt.offsetMax = Vector2.zero;

                    seatBgs[idx] = dGO.AddComponent<Image>();
                    seatBgs[idx].type = Image.Type.Sliced;
                    Button btn = dGO.AddComponent<Button>();
                    btn.targetGraphic = seatBgs[idx];
                    string captured = code;
                    btn.onClick.AddListener(() => OnClickDesk(captured));

                    seatTopTxts[idx] = MakeTxt(dGO.transform, "Top", th.uiFont, 13, FontStyle.Bold, AcademyUIArt.PaperCream,
                        TextAnchor.MiddleCenter, new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.92f));
                    seatNameTxts[idx] = MakeTxt(dGO.transform, "Name", th.displayFont, 22, FontStyle.Bold, Color.white,
                        TextAnchor.MiddleCenter, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.58f));
                }
            }

            // Legend Strip
            MakeTxt(leftPanel.transform, "Legend", th.uiFont, 14, FontStyle.Bold, new Color(0.84f, 0.89f, 0.94f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.145f), new Vector2(0.96f, 0.21f)).text =
                "Blue = Your Seat   |   Gold = Top Student   |   Green = Safe Back Corner   |   Red = High Patrol Front";

            // 2 Clean Map Action Buttons
            btnSwapSeat = CreateButton(leftPanel.transform, "SwapSeatBtn", th.displayFont, AcademyUIArt.PostItYellow,
                new Vector2(0.035f, 0.03f), new Vector2(0.56f, 0.135f), out btnSwapSeatTxt);
            btnSwapSeatTxt.color = AcademyUIArt.InkDark;
            btnSwapSeatTxt.fontSize = 19;
            btnSwapSeat.onClick.AddListener(OnClickSwapSeat);

            btnToggleMirror = CreateButton(leftPanel.transform, "MirrorBtn", th.displayFont, new Color(0.14f, 0.28f, 0.44f),
                new Vector2(0.585f, 0.03f), new Vector2(0.965f, 0.135f), out btnToggleMirrorTxt);
            btnToggleMirrorTxt.fontSize = 18;
            btnToggleMirror.onClick.AddListener(OnClickToggleMirror);

            // RIGHT PANEL: SELECTED CLASSMATE CARD (Warm Cream Scrapbook)
            GameObject rightPanel = new GameObject("RightClassmateCard");
            rightPanel.transform.SetParent(win.transform, false);
            RectTransform rpRt = rightPanel.AddComponent<RectTransform>();
            rpRt.anchorMin = new Vector2(0.575f, 0.11f); rpRt.anchorMax = new Vector2(0.975f, 0.86f);
            rpRt.offsetMin = Vector2.zero; rpRt.offsetMax = Vector2.zero;
            Image rpImg = rightPanel.AddComponent<Image>();
            rpImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 12, 3);
            rpImg.type = Image.Type.Sliced;

            // Classmate Portrait Frame
            GameObject pFrame = new GameObject("ClassmatePortrait");
            pFrame.transform.SetParent(rightPanel.transform, false);
            RectTransform pfRt = pFrame.AddComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0.05f, 0.72f); pfRt.anchorMax = new Vector2(0.27f, 0.94f);
            pfRt.offsetMin = Vector2.zero; pfRt.offsetMax = Vector2.zero;
            Image pfBg = pFrame.AddComponent<Image>();
            pfBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 8, 3);
            pfBg.type = Image.Type.Sliced;

            GameObject pFace = new GameObject("Face");
            pFace.transform.SetParent(pFrame.transform, false);
            RectTransform pfcRt = pFace.AddComponent<RectTransform>();
            pfcRt.anchorMin = new Vector2(0.06f, 0.06f); pfcRt.anchorMax = new Vector2(0.94f, 0.94f);
            pfcRt.offsetMin = Vector2.zero; pfcRt.offsetMax = Vector2.zero;
            portraitImg = pFace.AddComponent<Image>();
            portraitImg.preserveAspect = true;

            classmateNameText = MakeTxt(rightPanel.transform, "ClassmateName", th.displayFont, 28, FontStyle.Bold,
                AcademyUIArt.InkDark, TextAnchor.MiddleLeft, new Vector2(0.30f, 0.84f), new Vector2(0.70f, 0.94f));

            // Paper Match Pill
            GameObject pmGO = new GameObject("PaperMatchPill");
            pmGO.transform.SetParent(rightPanel.transform, false);
            RectTransform pmRt = pmGO.AddComponent<RectTransform>();
            pmRt.anchorMin = new Vector2(0.71f, 0.855f); pmRt.anchorMax = new Vector2(0.95f, 0.93f);
            pmRt.offsetMin = Vector2.zero; pmRt.offsetMax = Vector2.zero;
            paperMatchPillBg = pmGO.AddComponent<Image>();
            paperMatchPillTxt = MakeTxt(pmGO.transform, "Txt", th.uiFont, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            // 2 Clean Stat Tiles (Grade Average + Snitch Risk)
            gradeStatText = BuildStatTile(rightPanel.transform, th, "GRADE AVERAGE", new Vector2(0.30f, 0.72f), new Vector2(0.61f, 0.83f));
            riskStatText  = BuildStatTile(rightPanel.transform, th, "SNITCH / BETRAY RISK", new Vector2(0.63f, 0.72f), new Vector2(0.95f, 0.83f));

            // 3 CLEAN SPACIOUS ACTION BUTTONS
            btnBribeAnswer = BuildActionCard(rightPanel.transform, th, "BtnBribe", AcademyUIArt.Navy,
                new Vector2(0.05f, 0.49f), new Vector2(0.95f, 0.67f),
                out btnBribeTitle, out btnBribeSub, out btnBribeCost, out _);
            btnBribeAnswer.onClick.AddListener(OnClickBribeAnswers);

            // Inline Tap Code toggle (only visible once bribed!)
            btnTapFlip = CreateButton(rightPanel.transform, "BtnTapFlip", th.uiFont, new Color(0.24f, 0.36f, 0.50f),
                new Vector2(0.05f, 0.415f), new Vector2(0.95f, 0.478f), out btnTapFlipTxt);
            btnTapFlipTxt.fontSize = 15;
            btnTapFlip.onClick.AddListener(OnClickFlipTapCode);
            btnTapFlip.gameObject.SetActive(false);

            btnDistract = BuildActionCard(rightPanel.transform, th, "BtnDistract", AcademyUIArt.Navy,
                new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.39f),
                out btnDistractTitle, out btnDistractSub, out Text distCost, out _);
            distCost.text = "$10";
            btnDistract.onClick.AddListener(OnClickPayDistraction);

            btnIceCream = BuildActionCard(rightPanel.transform, th, "BtnIceCream", new Color(0.18f, 0.56f, 0.36f),
                new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.195f),
                out btnIceCreamTitle, out btnIceCreamSub, out Text iceCost, out btnIceCreamBg);
            iceCost.text = "FREE";
            btnIceCream.onClick.AddListener(OnClickOfferIceCream);

            // BOTTOM FEEDBACK BANNER
            feedbackBannerText = MakeTxt(win.transform, "Feedback", th.uiFont, 19, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.095f));

            go.SetActive(false);
        }

        private static Text BuildStatTile(Transform parent, ExamPanicUITheme th, string label, Vector2 aMin, Vector2 aMax)
        {
            GameObject box = new GameObject("Stat_" + label);
            box.transform.SetParent(parent, false);
            RectTransform rt = box.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            box.AddComponent<Image>().color = new Color(0.90f, 0.85f, 0.75f);
            MakeTxt(box.transform, "Lbl", th.uiFont, 12, FontStyle.Bold, new Color(0.42f, 0.35f, 0.24f),
                TextAnchor.MiddleLeft, new Vector2(0.07f, 0.55f), new Vector2(0.93f, 0.94f)).text = label;
            return MakeTxt(box.transform, "Val", th.uiFont, 17, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleLeft, new Vector2(0.07f, 0.08f), new Vector2(0.93f, 0.58f));
        }

        private static Button BuildActionCard(Transform parent, ExamPanicUITheme th, string name, Color bgCol,
            Vector2 aMin, Vector2 aMax, out Text title, out Text sub, out Text price, out Image bgImg)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            bgImg = go.AddComponent<Image>();
            bgImg.sprite = AcademyUIArt.GetChamferedPanel(bgCol, AcademyUIArt.BrassGold, 10, 2);
            bgImg.type = Image.Type.Sliced;

            Button b = go.AddComponent<Button>();
            b.targetGraphic = bgImg;

            title = MakeTxt(go.transform, "Title", th.displayFont, 20, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.48f), new Vector2(0.78f, 0.92f));
            sub = MakeTxt(go.transform, "Sub", th.uiFont, 15, FontStyle.Normal, AcademyUIArt.PaperCream,
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.08f), new Vector2(0.78f, 0.50f));

            GameObject pBadge = new GameObject("CostBadge");
            pBadge.transform.SetParent(go.transform, false);
            RectTransform pRt = pBadge.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.80f, 0.22f); pRt.anchorMax = new Vector2(0.96f, 0.78f);
            pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
            pBadge.AddComponent<Image>().color = AcademyUIArt.PostItYellow;
            price = MakeTxt(pBadge.transform, "Price", th.displayFont, 21, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            return b;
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
            img.sprite = AcademyUIArt.GetChamferedPanel(bgCol, AcademyUIArt.BrassGold, 8, 2);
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
