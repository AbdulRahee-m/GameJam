using UnityEngine;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Editorial Minimalist Gameplay HUD using shared ExamPanicUITheme:
    /// - Top-Right: Archivo Narrow Bold Countdown Clock (Prep / Late bell / Exam + Pass line + Overdue line)
    /// - Bottom-Left (immediately right of circular minimap): 3 crisp monotonic Exam meters (Written w/ 60% pass tick, Memory, Suspicion) OR 2 School Run favors
    /// - Bottom-Right: Single highest-priority sentence-case Action Prompt ("D · Peek right", "Enter · Hand in for a C", etc.)
    /// - Top-Left (Exam only): Compact low-profile paper question note (keeps classroom & teacher clear!)
    /// Updates timer text only when whole displayed seconds change; all decorative UI has raycastTarget = false.
    /// </summary>
    public class ObjectiveHUD : MonoBehaviour
    {
        public static ObjectiveHUD Instance { get; private set; }

        private Canvas canvas;

        // Top-Right Clock Cluster
        private Text clockPhaseText;
        private Text clockDigitsText;
        private Image clockRuleLine;
        private Text passLineText;
        private int lastDisplayedMainSec = -1;
        private int lastDisplayedPassSec = -1;
        private bool lastOverdueState;

        // Bottom-Left Panel (immediately right of 236px circular minimap!)
        private GameObject prepFavorsBox;
        private Text favorBottleText;
        private Text favorLibraryText;
        private Text prepSubText;

        private GameObject examMetersBox;
        private Image writtenFill, memoryFill, suspicionFill;
        private Text writtenLabel, writtenSubLabel, memoryLabel, suspicionLabel;

        // Top-Left Compact Exam Question Note
        private GameObject questionNoteBox;
        private Text qHeaderText;
        private Text qBodyText;
        private Text qSubNoteText;

        // Bottom-Right Single Priority Action Prompt
        private GameObject actionPromptBox;
        private Image actionAccentBar;
        private Text actionPromptText;

        // Pass Request Inline Choice Panel
        private GameObject passRequestPanel;
        private Text passRequestText;

        // Toast & Subtle Suspicion Vignette
        private GameObject toastPanel;
        private Text toastText;
        private float toastTimer;
        private Image dangerVignette;

        // v6 Physical Carry Pill & Principal Outside Stealth Countdown Pill
        private GameObject carryPillPanel;
        private Image carryIconImg;
        private Text carryTitleText;
        private Text carryHintText;
        private GameObject principalTimerPill;
        private Text principalTimerText;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildEditorialHUD();
        }

        private void Start()
        {
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.OnPhaseChanged += HandlePhaseChanged;
                GameFlowManager.Instance.OnExamSubstateChanged += HandleSubstateChanged;
                HandlePhaseChanged(GameFlowManager.Instance.CurrentPhase);
            }
            if (CheatInventory.Instance != null)
            {
                CheatInventory.Instance.OnInventoryChanged += RefreshPrepFavors;
                CheatInventory.Instance.OnToolUnlocked += HandleToolUnlockedToast;
                RefreshPrepFavors();
            }
        }

        private void OnDestroy()
        {
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
                GameFlowManager.Instance.OnExamSubstateChanged -= HandleSubstateChanged;
            }
            if (CheatInventory.Instance != null)
            {
                CheatInventory.Instance.OnInventoryChanged -= RefreshPrepFavors;
                CheatInventory.Instance.OnToolUnlocked -= HandleToolUnlockedToast;
            }
        }

        private void Update()
        {
            if (GameFlowManager.Instance == null) return;
            GamePhase phase = GameFlowManager.Instance.CurrentPhase;
            if (phase != GamePhase.PrepPhase && phase != GamePhase.BellRush && phase != GamePhase.ExamPhase)
                return;

            UpdateClockCluster(phase);

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastPanel != null) toastPanel.SetActive(false);
            }

            if (phase == GamePhase.PrepPhase)
            {
                UpdatePrepSubLine();
                UpdatePrepActionPrompt();
            }
            else if (phase == GamePhase.BellRush)
            {
                SetActionPrompt("Sprint north · Enter the exam hall", ExamPanicUITheme.Current.lightRed);
            }
            else if (phase == GamePhase.ExamPhase && ExamPhaseController.Instance != null)
            {
                UpdateExamHUD();
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            bool show = phase == GamePhase.PrepPhase || phase == GamePhase.BellRush || phase == GamePhase.ExamPhase;
            if (canvas != null) canvas.gameObject.SetActive(show);
            if (!show) return;

            lastDisplayedMainSec = -1;
            lastDisplayedPassSec = -1;

            prepFavorsBox.SetActive(phase == GamePhase.PrepPhase || phase == GamePhase.BellRush);
            examMetersBox.SetActive(phase == GamePhase.ExamPhase);

            if (phase == GamePhase.PrepPhase)
            {
                clockPhaseText.text = "PREP";
                RefreshPrepFavors();
            }
            else if (phase == GamePhase.BellRush)
            {
                clockPhaseText.text = "LATE BELL";
                favorBottleText.text = "To the exam hall";
                favorLibraryText.text = "Doors at the north end are open";
                prepSubText.text = "Reach the hall before the late bell";
            }
            else if (phase == GamePhase.ExamPhase)
            {
                clockPhaseText.text = "EXAM";
            }

            HandleSubstateChanged(GameFlowManager.Instance.CurrentExamSubstate);
        }

        private void HandleSubstateChanged(ExamSubstate sub)
        {
            if (GameFlowManager.Instance == null) return;
            bool isExam = GameFlowManager.Instance.CurrentPhase == GamePhase.ExamPhase;

            questionNoteBox.SetActive(isExam && (sub == ExamSubstate.Seated || sub == ExamSubstate.RequestingPass));
            passRequestPanel.SetActive(isExam && sub == ExamSubstate.RequestingPass);
            passLineText.gameObject.SetActive(isExam && (sub == ExamSubstate.AwayInWashroom || sub == ExamSubstate.ReturningToSeat));

            if (!isExam && dangerVignette != null)
                dangerVignette.color = new Color(0.878f, 0.502f, 0.447f, 0f);
        }

        private void UpdateClockCluster(GamePhase phase)
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            float secs = phase == GamePhase.PrepPhase ? GameFlowManager.Instance.PrepTimeRemaining :
                         phase == GamePhase.BellRush  ? GameFlowManager.Instance.BellRushRemaining :
                                                        GameFlowManager.Instance.ExamTimeRemaining;

            int wholeSec = Mathf.Max(0, Mathf.CeilToInt(secs));
            if (wholeSec != lastDisplayedMainSec)
            {
                lastDisplayedMainSec = wholeSec;
                int m = wholeSec / 60;
                int s = wholeSec % 60;
                clockDigitsText.text = $"{m:00}:{s:00}";
            }

            bool urgent = wholeSec <= 15 || phase == GamePhase.BellRush;
            clockRuleLine.color = urgent ? AcademyUIArt.AlertRed : AcademyUIArt.BrassGold;
            clockDigitsText.color = urgent ? AcademyUIArt.AlertRed : Color.white;
            clockPhaseText.color = urgent ? AcademyUIArt.AlertRed : AcademyUIArt.InkDark;

            // Separate Pass timer line directly below main Exam clock
            if (passLineText.gameObject.activeSelf && ExamPhaseController.Instance != null)
            {
                float pt = ExamPhaseController.Instance.PassTimeRemaining;
                bool overdue = pt <= 0.01f;
                int passWhole = Mathf.Max(0, Mathf.CeilToInt(pt));

                if (overdue != lastOverdueState || passWhole != lastDisplayedPassSec)
                {
                    lastOverdueState = overdue;
                    lastDisplayedPassSec = passWhole;
                    if (overdue)
                    {
                        passLineText.text = "Overdue · Teacher coming";
                        passLineText.color = th.lightRed;
                    }
                    else
                    {
                        int pm = passWhole / 60;
                        int ps = passWhole % 60;
                        passLineText.text = $"Pass  {pm:00}:{ps:00}";
                        passLineText.color = passWhole <= 5 ? th.lightRed : th.ivory;
                    }
                }
            }
        }

        public void RefreshPrepFavors()
        {
            if (CheatInventory.Instance == null || GameFlowManager.Instance == null) return;
            if (GameFlowManager.Instance.CurrentPhase == GamePhase.BellRush) return;

            ExamPanicUITheme th = ExamPanicUITheme.Current;
            CheatInventory inv = CheatInventory.Instance;

            bool gotBottle = inv.Has(CheatTool.Class102WaterBottle);
            bool gotLib = inv.Has(CheatTool.LibraryRippedPage);

            favorBottleText.text = (gotBottle ? "[DONE]  " : "[ ]  ") + "Class 102 — Kai's bottle";
            favorBottleText.color = gotBottle ? th.lightTeal : AcademyUIArt.PaperCream;

            favorLibraryText.text = (gotLib ? "[DONE]  " : "[ ]  ") + "Library — Carry books to cart";
            favorLibraryText.color = gotLib ? th.lightTeal : AcademyUIArt.PaperCream;
        }

        private void UpdatePrepSubLine()
        {
            float liveBellBonus = Mathf.Min(10f, GameFlowManager.Instance.PrepTimeRemaining * 0.05f);
            string notice = GameFlowManager.Instance.TodayConfig != null
                ? GameFlowManager.Instance.TodayConfig.GetNoticeHeadline()
                : "STANDARD";
            int money = CheatInventory.Instance != null ? CheatInventory.Instance.LunchMoney : 0;

            prepSubText.text = $"Notice: {notice}  •  ${money}  •  Bell Bonus +{liveBellBonus:0.0}";
            prepSubText.color = liveBellBonus <= 2f ? AcademyUIArt.AlertRed : AcademyUIArt.InkDark;
        }

        private void UpdatePrepActionPrompt()
        {
            if ((PrepPuzzleUI.Instance != null && PrepPuzzleUI.Instance.IsOpen) ||
                (InteractiveCheatMiniUI.Instance != null && InteractiveCheatMiniUI.Instance.IsOpen) ||
                (SeatingChartUI.Instance != null && SeatingChartUI.Instance.IsOpen))
            {
                actionPromptBox.SetActive(false);
                return;
            }
            float liveBellBonus = Mathf.Min(10f, GameFlowManager.Instance.PrepTimeRemaining * 0.05f);
            SetActionPrompt($"[R]  —  Ring bell early   +{liveBellBonus:0.0}", AcademyUIArt.PostItYellow);
        }

        private void HandleToolUnlockedToast(CheatTool tool)
        {
            string msg = tool switch
            {
                CheatTool.Class102WaterBottle => "Earned Kai's bottle label (4 in the exam)",
                CheatTool.LibraryRippedPage   => "Earned the library bookmark crib (1 in the exam)",
                _ => "Advantage ready"
            };
            ShowToast(msg, 3.4f);
        }

        public void ShowToast(string msg, float duration = 3.4f)
        {
            if (toastPanel == null || toastText == null) return;
            toastText.text = msg;
            toastPanel.SetActive(true);
            toastTimer = duration;
        }

        public void SetCarryStatus(bool active, string itemTitle = "", string dropHint = "", Color? accent = null)
        {
            if (carryPillPanel == null) return;
            carryPillPanel.SetActive(active);
            if (!active) return;
            if (carryTitleText != null) carryTitleText.text = itemTitle;
            if (carryHintText != null) carryHintText.text = dropHint;
            if (carryIconImg != null)
            {
                Sprite bk = AcademyUIArt.GetBookIconSprite();
                carryIconImg.sprite = bk ?? ExamPanicUITheme.WhiteSprite;
                carryIconImg.color = accent ?? Color.white;
            }
        }

        public void SetPrincipalOutsideTimer(bool active, float secondsRemaining)
        {
            if (principalTimerPill == null) return;
            principalTimerPill.SetActive(active && secondsRemaining > 0.05f);
            if (!active || principalTimerText == null) return;
            int s = Mathf.CeilToInt(secondsRemaining);
            principalTimerText.text = $"PRINCIPAL OUTSIDE — 0:{s:00}  (LAPTOP UNLOCKED)";
            principalTimerText.color = s <= 10 ? AcademyUIArt.AlertRed : new Color(0.45f, 0.94f, 0.68f);
        }

        private void UpdateExamHUD()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            ExamPhaseController ex = ExamPhaseController.Instance;
            InvigilatorAI ai = InvigilatorAI.Instance;

            // 1. Three compact monotonic meters immediately right of bottom-left minimap!
            float written = ex.ExamScorePercent;
            float memPct = ex.MemoryBuffer;
            float susp = ex.SuspicionPercent;

            writtenFill.fillAmount = Mathf.Clamp01(written / 100f);
            writtenLabel.text = $"Written  {Mathf.RoundToInt(written)} / 100";
            if (written < 60f)
            {
                int need = Mathf.Max(1, Mathf.CeilToInt(60f - written));
                writtenSubLabel.text = $"{need} marks to pass";
                writtenSubLabel.color = th.sage;
            }
            else
            {
                string g = written >= 99.9f ? "S" : written >= 90f ? "A" : written >= 75f ? "B" : "C";
                writtenSubLabel.text = $"Passing ({g})";
                writtenSubLabel.color = th.lightTeal;
            }

            memoryFill.fillAmount = Mathf.Clamp01(memPct);
            memoryLabel.text = ex.CurrentBlock != null && ex.CurrentBlock.unwrittenMemory > 0.1f
                ? $"Memory  +{Mathf.RoundToInt(ex.CurrentBlock.unwrittenMemory)}"
                : "Memory  Empty";

            suspicionFill.fillAmount = Mathf.Clamp01(susp / 100f);
            suspicionLabel.text = $"Suspicion  {Mathf.RoundToInt(susp)}%";
            suspicionLabel.color = susp >= 50f ? th.lightRed : th.ivory;

            // 2. Compact Top-Left Paper Question Note (only while seated/requesting)
            if (questionNoteBox.activeSelf && ex.CurrentBlock != null)
            {
                ExamQuestionItem q = ex.CurrentBlock.question;
                string scenario = ex.ActiveDeal != null ? ex.ActiveDeal.TheoryDisplayName : "Exam";
                string silentTag = q.isSilentSection ? " · Silent section" : "";
                qHeaderText.text = $"{scenario} · Q{ex.ActiveBlockIndex + 1} · {q.shapeWordTab}{silentTag}";
                qHeaderText.color = q.isSilentSection ? th.lightRed : th.ochre;

                qBodyText.text = $"\"{q.shortPrompt}\"  (Box {q.playerBox})   ·   {Mathf.RoundToInt(ex.CurrentBlock.writtenMarks)}/20";

                bool mirror3 = CheatInventory.Instance != null && CheatInventory.Instance.HasMirror3Clue;
                string hint = !string.IsNullOrEmpty(ex.NeighborFeedbackText)
                    ? ex.NeighborFeedbackText
                    : (mirror3 ? "Cover note: Mirror 2 · Kai's scrap: Mirror 3" : "Cover note: Folded slip behind Mirror 2");
                qSubNoteText.text = hint;
            }

            // 3. Pass Request Panel
            if (passRequestPanel.activeSelf)
                passRequestText.text = ex.PassRequestFeedback;

            // 4. Bottom-Right SINGLE Priority Action Prompt (sentence case!)
            UpdatePriorityExamActionPrompt(ex, ai, th);

            // 5. Subtle red vignette only when Suspicion >= 35%
            if (dangerVignette != null)
            {
                float intensity = Mathf.Clamp01((susp - 35f) / 65f);
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * Mathf.Lerp(4f, 11f, intensity));
                dangerVignette.color = new Color(th.lightRed.r, th.lightRed.g, th.lightRed.b, intensity * 0.34f * pulse);
            }
        }

        private void UpdatePriorityExamActionPrompt(ExamPhaseController ex, InvigilatorAI ai, ExamPanicUITheme th)
        {
            if (ex.IsRequestingPass)
            {
                SetActionPrompt("1 / 2 · Choose excuse   ·   Esc · Cancel", th.ochre);
                return;
            }

            if (ex.IsAway)
            {
                if (ex.IsHoldingExposedMirrorNote && ex.PassOverdueTriggered)
                    SetActionPrompt("Release E · Hide the note!", th.lightRed);
                else if (ex.PassOverdueTriggered || (!ex.CanReadMirror2 && !ex.CanReadMirror3))
                    SetActionPrompt("Return to your chair · Press E", th.lightRed);
                else
                    SetActionPrompt("E · Check mirror 2", th.ochre);
                return;
            }

            // Seated priority ladder: Warning/Threat -> Hand-In -> Kai -> Memory Write -> Best Cheat Source -> Pass
            if (ai != null && (ai.State == InvigilatorState.SuspiciousStare || ai.State == InvigilatorState.WarningSlam || ai.State == InvigilatorState.TelegraphFakeTurn))
            {
                SetActionPrompt("S · Cover paper", th.lightRed);
                return;
            }
            if (ex.ExamScorePercent >= 60f)
            {
                string g = ex.ExamScorePercent >= 90f ? "A" : ex.ExamScorePercent >= 75f ? "B" : "C";
                SetActionPrompt($"Enter · Hand in for a {g}", th.lightTeal);
                return;
            }
            if (ex.KaiState == KaiFavorState.FavorReady)
            {
                SetActionPrompt("F · Call Kai's distraction", th.ochre);
                return;
            }
            if (ex.KaiState == KaiFavorState.RequestActive)
            {
                SetActionPrompt($"Hold F · Share Q{ex.KaiAskedBlockIndex + 1} with Kai", th.ochre);
                return;
            }
            if (ex.CurrentBlock != null && ex.CurrentBlock.unwrittenMemory >= 2f)
            {
                SetActionPrompt("Space · Write answer", th.lightTeal);
                return;
            }
            if (ex.CurrentBlock != null)
            {
                CheatInventory inv = CheatInventory.Instance;
                if (inv != null && inv.Has(CheatTool.Class102WaterBottle) && inv.BottleBlockIndex == ex.ActiveBlockIndex)
                {
                    SetActionPrompt("4 · Read Kai's bottle", th.ochre);
                    return;
                }
                if (inv != null && inv.Has(CheatTool.LibraryRippedPage) &&
                    (inv.LibraryBlockIndex1 == ex.ActiveBlockIndex || inv.LibraryBlockIndex2 == ex.ActiveBlockIndex) &&
                    !ex.CurrentBlock.question.isSilentSection)
                {
                    SetActionPrompt("1 · Unfold library crib", th.ochre);
                    return;
                }
                if (ex.CurrentBlock.question.primarySeatSource == NeighborSourceSide.LeftNeighbor)
                {
                    SetActionPrompt("A · Peek left (Kai)", th.ochre);
                    return;
                }
                if (ex.MayaPageExposed)
                {
                    SetActionPrompt("D · Peek right (Maya)", th.ochre);
                    return;
                }
            }

            if (!ex.PassAlreadyUsed && GameFlowManager.Instance.ExamTimeRemaining >= 40f)
                SetActionPrompt("H · Ask for washroom pass", th.ochre);
            else
                SetActionPrompt("D · Peek right   ·   Tab · Next question", th.sage);
        }

        private void SetActionPrompt(string text, Color accent)
        {
            if (actionPromptBox == null) return;
            actionPromptBox.SetActive(true);
            actionPromptText.text = text;
            actionAccentBar.color = accent;
        }

        // ==================== UI BUILDER (1920x1080 SCALE WITH SCREEN SIZE) ====================

        private void BuildEditorialHUD()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            float inset = th.edgeInset;

            GameObject go = new GameObject("GameplayHUD_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Danger red screen vignette (decorative, non-raycast)
            GameObject vigGO = new GameObject("DangerVignette");
            vigGO.transform.SetParent(go.transform, false);
            RectTransform vRt = vigGO.AddComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero; vRt.anchorMax = Vector2.one;
            vRt.offsetMin = Vector2.zero; vRt.offsetMax = Vector2.zero;
            dangerVignette = vigGO.AddComponent<Image>();
            dangerVignette.sprite = CreateVignetteSprite();
            dangerVignette.color = new Color(th.lightRed.r, th.lightRed.g, th.lightRed.b, 0f);
            dangerVignette.raycastTarget = false;

            // 1. TOP-RIGHT CHAMFERED NAVY & BRASS-GOLD CLOCK (Reference Image #3!)
            GameObject clockBox = new GameObject("TopRightClock");
            clockBox.transform.SetParent(go.transform, false);
            RectTransform clRt = clockBox.AddComponent<RectTransform>();
            clRt.anchorMin = new Vector2(1f, 1f); clRt.anchorMax = new Vector2(1f, 1f);
            clRt.pivot = new Vector2(1f, 1f);
            clRt.anchoredPosition = new Vector2(-36f, -28f);
            clRt.sizeDelta = new Vector2(288f, 152f);

            Image clBg = clockBox.AddComponent<Image>();
            clBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 16, 3);
            clBg.type = Image.Type.Sliced;
            clBg.raycastTarget = false;

            // Top Cream/Gold Phase Tab ("PREP //")
            GameObject phaseTab = new GameObject("PhaseTab");
            phaseTab.transform.SetParent(clockBox.transform, false);
            RectTransform ptRt = phaseTab.AddComponent<RectTransform>();
            ptRt.anchorMin = new Vector2(0.18f, 0.80f); ptRt.anchorMax = new Vector2(0.88f, 1.04f);
            ptRt.offsetMin = Vector2.zero; ptRt.offsetMax = Vector2.zero;
            Image ptBg = phaseTab.AddComponent<Image>();
            ptBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 6, 2);
            ptBg.type = Image.Type.Sliced;
            ptBg.raycastTarget = false;

            clockPhaseText = MakeText(phaseTab.transform, "PhaseLbl", th.displayFont, 20, FontStyle.Bold,
                AcademyUIArt.InkDark, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            clockDigitsText = MakeText(clockBox.transform, "Digits", th.displayFont, 72, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.80f));
            clockDigitsText.verticalOverflow = VerticalWrapMode.Overflow;
            clockDigitsText.horizontalOverflow = HorizontalWrapMode.Overflow;

            GameObject ruleGO = new GameObject("ClockRule");
            ruleGO.transform.SetParent(clockBox.transform, false);
            RectTransform rRt = ruleGO.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.12f, 0.22f); rRt.anchorMax = new Vector2(0.88f, 0.245f);
            rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
            clockRuleLine = ruleGO.AddComponent<Image>();
            clockRuleLine.color = AcademyUIArt.BrassGold;
            clockRuleLine.raycastTarget = false;

            passLineText = MakeText(clockBox.transform, "PassLine", th.uiFont, 19, FontStyle.Bold,
                AcademyUIArt.PostItYellow, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.21f));
            passLineText.gameObject.SetActive(false);

            // Top-Left Westwood Academy Crest Emblem (v6 bespoke sprite — ZERO empty box!)
            GameObject crest = new GameObject("TopLeftAcademyCrest");
            crest.transform.SetParent(go.transform, false);
            RectTransform crRt = crest.AddComponent<RectTransform>();
            crRt.anchorMin = new Vector2(0f, 1f); crRt.anchorMax = new Vector2(0f, 1f);
            crRt.pivot = new Vector2(0f, 1f);
            crRt.anchoredPosition = new Vector2(22f, -12f);
            crRt.sizeDelta = new Vector2(78f, 86f);
            Image crBg = crest.AddComponent<Image>();
            Sprite crestSp = AcademyUIArt.GetWestwoodCrestSprite();
            if (crestSp != null)
            {
                crBg.sprite = crestSp;
                crBg.preserveAspect = true;
                crBg.color = Color.white;
            }
            else
            {
                crBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 10, 3);
                crBg.type = Image.Type.Sliced;
                MakeText(crest.transform, "CrestFallback", th.displayFont, 26, FontStyle.Bold, AcademyUIArt.PostItYellow,
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = "WA";
            }
            crBg.raycastTarget = false;

            // Principal Outside Stealth Countdown Pill (directly beneath Top-Right Clock!)
            principalTimerPill = new GameObject("PrincipalOutsideTimerPill");
            principalTimerPill.transform.SetParent(go.transform, false);
            RectTransform ptpRt = principalTimerPill.AddComponent<RectTransform>();
            ptpRt.anchorMin = new Vector2(1f, 1f); ptpRt.anchorMax = new Vector2(1f, 1f);
            ptpRt.pivot = new Vector2(1f, 1f);
            ptpRt.anchoredPosition = new Vector2(-36f, -188f);
            ptpRt.sizeDelta = new Vector2(360f, 40f);
            Image ptpBg = principalTimerPill.AddComponent<Image>();
            ptpBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.NavyDeep, AcademyUIArt.BrassGold, 8, 2);
            ptpBg.type = Image.Type.Sliced;
            ptpBg.raycastTarget = false;
            principalTimerText = MakeText(principalTimerPill.transform, "TimerTxt", th.uiFont, 15, FontStyle.Bold,
                new Color(0.45f, 0.94f, 0.68f), TextAnchor.MiddleCenter, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
            principalTimerPill.SetActive(false);

            // 2. BOTTOM-LEFT CLUSTER (Immediately to the RIGHT of the circular minimap!)
            float meterLeftX = inset + th.minimapDiameter + 22f;

            // 2A. School Run Favors Card w/ Brass Border, Paperclip & Cream Bottom Notice Strip (Reference Image #3!)
            prepFavorsBox = new GameObject("PrepFavorsBox");
            prepFavorsBox.transform.SetParent(go.transform, false);
            RectTransform pfRt = prepFavorsBox.AddComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0f, 0f); pfRt.anchorMax = new Vector2(0f, 0f);
            pfRt.pivot = new Vector2(0f, 0f);
            pfRt.anchoredPosition = new Vector2(meterLeftX, inset + 18f);
            pfRt.sizeDelta = new Vector2(452f, 152f);
            Image pfBg = prepFavorsBox.AddComponent<Image>();
            pfBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 12, 3);
            pfBg.type = Image.Type.Sliced;
            pfBg.raycastTarget = false;

            // Gold Paperclip on Top-Right corner of Objective Card
            GameObject pfClip = new GameObject("CardPaperclip");
            pfClip.transform.SetParent(prepFavorsBox.transform, false);
            RectTransform pfcRt = pfClip.AddComponent<RectTransform>();
            pfcRt.anchorMin = new Vector2(0.91f, 0.68f); pfcRt.anchorMax = new Vector2(0.99f, 1.12f);
            pfcRt.offsetMin = Vector2.zero; pfcRt.offsetMax = Vector2.zero;
            pfcRt.localRotation = Quaternion.Euler(0f, 0f, 18f);
            Image pfcImg = pfClip.AddComponent<Image>();
            pfcImg.sprite = AcademyUIArt.GetPaperclipSprite();
            pfcImg.preserveAspect = true;
            pfcImg.raycastTarget = false;

            favorBottleText  = MakeText(prepFavorsBox.transform, "BottleRow",  th.uiFont, 20, FontStyle.Bold, AcademyUIArt.PaperCream, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.64f), new Vector2(0.92f, 0.92f));
            favorLibraryText = MakeText(prepFavorsBox.transform, "LibraryRow", th.uiFont, 20, FontStyle.Bold, AcademyUIArt.PaperCream, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.36f), new Vector2(0.92f, 0.64f));

            // Cream Ticker Strip along Bottom of Objective Card!
            GameObject strip = new GameObject("CreamTickerStrip");
            strip.transform.SetParent(prepFavorsBox.transform, false);
            RectTransform stRt = strip.AddComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.03f, 0.06f); stRt.anchorMax = new Vector2(0.97f, 0.32f);
            stRt.offsetMin = Vector2.zero; stRt.offsetMax = Vector2.zero;
            Image stImg = strip.AddComponent<Image>();
            stImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 6, 1);
            stImg.type = Image.Type.Sliced;
            stImg.raycastTarget = false;

            prepSubText = MakeText(strip.transform, "SubLine", th.uiFont, 15, FontStyle.Bold, AcademyUIArt.InkDark, TextAnchor.MiddleCenter, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f));

            // 2A-2. Physical Carrying In Hands Badge (sits neatly above PrepFavorsBox when carrying book/cone/phone!)
            carryPillPanel = new GameObject("CarryingInHandsPill");
            carryPillPanel.transform.SetParent(go.transform, false);
            RectTransform cpRt = carryPillPanel.AddComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0f, 0f); cpRt.anchorMax = new Vector2(0f, 0f);
            cpRt.pivot = new Vector2(0f, 0f);
            cpRt.anchoredPosition = new Vector2(meterLeftX, inset + 180f);
            cpRt.sizeDelta = new Vector2(452f, 76f);
            Image cpBg = carryPillPanel.AddComponent<Image>();
            cpBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.NavyDeep, AcademyUIArt.PostItYellow, 10, 3);
            cpBg.type = Image.Type.Sliced;
            cpBg.raycastTarget = false;

            GameObject ciGO = new GameObject("CarryIcon");
            ciGO.transform.SetParent(carryPillPanel.transform, false);
            RectTransform ciRt = ciGO.AddComponent<RectTransform>();
            ciRt.anchorMin = new Vector2(0.03f, 0.12f); ciRt.anchorMax = new Vector2(0.16f, 0.88f);
            ciRt.offsetMin = Vector2.zero; ciRt.offsetMax = Vector2.zero;
            carryIconImg = ciGO.AddComponent<Image>();
            carryIconImg.preserveAspect = true;
            carryIconImg.raycastTarget = false;

            carryTitleText = MakeText(carryPillPanel.transform, "CarryTitle", th.uiFont, 18, FontStyle.Bold,
                AcademyUIArt.PostItYellow, TextAnchor.MiddleLeft, new Vector2(0.19f, 0.50f), new Vector2(0.97f, 0.92f));
            carryHintText = MakeText(carryPillPanel.transform, "CarryHint", th.uiFont, 14, FontStyle.Normal,
                AcademyUIArt.PaperCream, TextAnchor.MiddleLeft, new Vector2(0.19f, 0.08f), new Vector2(0.97f, 0.50f));
            carryPillPanel.SetActive(false);

            // 2B. Exam 3-Row Meters (Chamfered Navy & Brass Frame!)
            examMetersBox = new GameObject("ExamMetersBox");
            examMetersBox.transform.SetParent(go.transform, false);
            RectTransform emRt = examMetersBox.AddComponent<RectTransform>();
            emRt.anchorMin = new Vector2(0f, 0f); emRt.anchorMax = new Vector2(0f, 0f);
            emRt.pivot = new Vector2(0f, 0f);
            emRt.anchoredPosition = new Vector2(meterLeftX, inset + 18f);
            emRt.sizeDelta = new Vector2(370f, 190f);
            Image emBg = examMetersBox.AddComponent<Image>();
            emBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 12, 3);
            emBg.type = Image.Type.Sliced;
            emBg.raycastTarget = false;

            (writtenFill, writtenLabel, writtenSubLabel) = CreateMeterRow(examMetersBox.transform, th, "Written",   0.66f, 0.94f, th.lightTeal, 0.60f, true);
            (memoryFill,  memoryLabel,  _)               = CreateMeterRow(examMetersBox.transform, th, "Memory",    0.35f, 0.62f, AcademyUIArt.PostItYellow, -1f, false);
            (suspicionFill, suspicionLabel, _)           = CreateMeterRow(examMetersBox.transform, th, "Suspicion", 0.05f, 0.32f, AcademyUIArt.AlertRed, 0.50f, false);

            // 3. TOP-LEFT COMPACT EXAM QUESTION NOTE (Shifted cleanly right of Academy Crest!)
            questionNoteBox = new GameObject("TopLeftQuestionNote");
            questionNoteBox.transform.SetParent(go.transform, false);
            RectTransform qnRt = questionNoteBox.AddComponent<RectTransform>();
            qnRt.anchorMin = new Vector2(0f, 1f); qnRt.anchorMax = new Vector2(0f, 1f);
            qnRt.pivot = new Vector2(0f, 1f);
            qnRt.anchoredPosition = new Vector2(114f, -24f);
            qnRt.sizeDelta = new Vector2(560f, 118f);
            Image qnBg = questionNoteBox.AddComponent<Image>();
            qnBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 12, 2);
            qnBg.type = Image.Type.Sliced;
            qnBg.raycastTarget = false;

            qHeaderText  = MakeText(questionNoteBox.transform, "QHdr",  th.uiFont, 17, FontStyle.Bold,   AcademyUIArt.PostItYellow, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.66f), new Vector2(0.96f, 0.94f));
            qBodyText    = MakeText(questionNoteBox.transform, "QBody", th.uiFont, 20, FontStyle.Bold,   AcademyUIArt.PaperCream,   TextAnchor.MiddleLeft, new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.66f));
            qSubNoteText = MakeText(questionNoteBox.transform, "QSub",  th.uiFont, 16, FontStyle.Normal, th.sage,                   TextAnchor.MiddleLeft, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.34f));

            // 4. BOTTOM-RIGHT ACTION PROMPT PILL (Navy + Brass Border + Cream Keycap Look, Reference Image #3!)
            actionPromptBox = new GameObject("BottomRightActionPrompt");
            actionPromptBox.transform.SetParent(go.transform, false);
            RectTransform apRt = actionPromptBox.AddComponent<RectTransform>();
            apRt.anchorMin = new Vector2(1f, 0f); apRt.anchorMax = new Vector2(1f, 0f);
            apRt.pivot = new Vector2(1f, 0f);
            apRt.anchoredPosition = new Vector2(-36f, inset + 18f);
            apRt.sizeDelta = new Vector2(468f, 68f);
            Image apBg = actionPromptBox.AddComponent<Image>();
            apBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 10, 3);
            apBg.type = Image.Type.Sliced;
            apBg.raycastTarget = false;

            GameObject acc = new GameObject("AccentBar");
            acc.transform.SetParent(actionPromptBox.transform, false);
            RectTransform acRt = acc.AddComponent<RectTransform>();
            acRt.anchorMin = new Vector2(0.02f, 0.16f); acRt.anchorMax = new Vector2(0.035f, 0.84f);
            acRt.offsetMin = Vector2.zero; acRt.offsetMax = Vector2.zero;
            actionAccentBar = acc.AddComponent<Image>();
            actionAccentBar.color = AcademyUIArt.PostItYellow;
            actionAccentBar.raycastTarget = false;

            actionPromptText = MakeText(actionPromptBox.transform, "ActionText", th.uiFont, 24, FontStyle.Bold,
                AcademyUIArt.PaperCream, TextAnchor.MiddleCenter, new Vector2(0.06f, 0f), new Vector2(0.95f, 1f));

            // 5. COMPACT INK-BACKED PASS REQUEST PANEL
            passRequestPanel = new GameObject("PassRequestPanel");
            passRequestPanel.transform.SetParent(go.transform, false);
            RectTransform prRt = passRequestPanel.AddComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0.5f, 0.44f); prRt.anchorMax = new Vector2(0.5f, 0.44f);
            prRt.sizeDelta = new Vector2(820f, 136f);
            Image prBg = passRequestPanel.AddComponent<Image>();
            prBg.color = th.WithAlpha(th.ink, 0.94f);
            prBg.raycastTarget = false;

            GameObject prTop = new GameObject("TopRule");
            prTop.transform.SetParent(passRequestPanel.transform, false);
            RectTransform prtRt = prTop.AddComponent<RectTransform>();
            prtRt.anchorMin = new Vector2(0f, 1f); prtRt.anchorMax = new Vector2(1f, 1f);
            prtRt.pivot = new Vector2(0.5f, 1f); prtRt.sizeDelta = new Vector2(0f, 3f);
            Image prtImg = prTop.AddComponent<Image>(); prtImg.color = th.ochre; prtImg.raycastTarget = false;

            passRequestText = MakeText(passRequestPanel.transform, "PRTxt", th.uiFont, 22, FontStyle.Bold,
                th.ivory, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));
            passRequestPanel.SetActive(false);

            // 6. COMPACT TOAST
            toastPanel = new GameObject("ToastBanner");
            toastPanel.transform.SetParent(go.transform, false);
            RectTransform tsRt = toastPanel.AddComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(0.5f, 1f); tsRt.anchorMax = new Vector2(0.5f, 1f);
            tsRt.pivot = new Vector2(0.5f, 1f);
            tsRt.anchoredPosition = new Vector2(0f, -36f);
            tsRt.sizeDelta = new Vector2(540f, 44f);
            Image tsBg = toastPanel.AddComponent<Image>();
            tsBg.color = th.WithAlpha(th.ink, 0.92f);
            tsBg.raycastTarget = false;
            toastText = MakeText(toastPanel.transform, "ToastTxt", th.uiFont, 18, FontStyle.Bold,
                th.ivory, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            toastPanel.SetActive(false);

            go.SetActive(false);
        }

        private static (Image fill, Text label, Text subLabel) CreateMeterRow(
            Transform parent, ExamPanicUITheme th, string name, float yBot, float yTop,
            Color fillCol, float tickNorm, bool withRightSub)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.06f, yBot); rt.anchorMax = new Vector2(0.94f, yTop);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            Text lbl = MakeText(row.transform, "Lbl", th.uiFont, 18, FontStyle.Bold, th.ivory,
                TextAnchor.MiddleLeft, new Vector2(0f, 0.44f), new Vector2(withRightSub ? 0.60f : 1f, 1f));

            Text sub = null;
            if (withRightSub)
            {
                sub = MakeText(row.transform, "Sub", th.uiFont, 15, FontStyle.Normal, th.sage,
                    TextAnchor.MiddleRight, new Vector2(0.58f, 0.44f), new Vector2(1f, 1f));
            }

            GameObject bg = new GameObject("Track");
            bg.transform.SetParent(row.transform, false);
            RectTransform bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.06f); bgRt.anchorMax = new Vector2(1f, 0.36f);
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = th.WithAlpha(th.teal, 0.42f);
            bgImg.raycastTarget = false;

            GameObject fGO = new GameObject("Fill");
            fGO.transform.SetParent(bg.transform, false);
            RectTransform fRt = fGO.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            Image fill = fGO.AddComponent<Image>();
            fill.sprite = ExamPanicUITheme.WhiteSprite;
            fill.color = fillCol;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;

            if (tickNorm > 0f && tickNorm < 1f)
            {
                GameObject tk = new GameObject("ThresholdTick");
                tk.transform.SetParent(bg.transform, false);
                RectTransform tkRt = tk.AddComponent<RectTransform>();
                tkRt.anchorMin = new Vector2(tickNorm, -0.25f);
                tkRt.anchorMax = new Vector2(tickNorm, 1.25f);
                tkRt.sizeDelta = new Vector2(2.5f, 0f);
                Image tkImg = tk.AddComponent<Image>();
                tkImg.color = th.ivory;
                tkImg.raycastTarget = false;
            }

            return (fill, lbl, sub);
        }

        private static Text MakeText(Transform parent, string name, Font font, int size, FontStyle style,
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

        private static Sprite CreateVignetteSprite()
        {
            const int s = 128;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float ny = (y / (float)(s - 1)) * 2f - 1f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) - 0.55f) / 0.85f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }
    }
}
