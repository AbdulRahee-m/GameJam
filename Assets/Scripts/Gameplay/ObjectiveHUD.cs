using System.Collections.Generic;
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
        private GameObject loungeHintsPanel;
        private Text loungeHintsText;
        private Text favorBottleText;
        private Text favorLibraryText;
        private Text prepSubText;

        private GameObject examMetersBox;
        private GameObject controlsPanel;
        private Text controlsTitleText;
        private Text controlsText;
        private float controlsRefreshTimer;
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
            if (controlsPanel != null) controlsPanel.SetActive(false);
            controlsRefreshTimer = 0f;
            RefreshLoungeHintCard();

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
            clockRuleLine.color = urgent ? AcademyUIArt.AlertRed : AcademyUIArt.PostItYellow;
            clockDigitsText.color = urgent ? AcademyUIArt.AlertRed : AcademyUIArt.PaperCream;
            clockPhaseText.color = urgent ? AcademyUIArt.AlertRed : AcademyUIArt.PostItYellow;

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
                        // The pass is 30 seconds, so mm:ss only ever read "00:" — seconds are clearer,
                        // and 5s was far too late to start warning on a timer that short.
                        passLineText.text = $"PASS  {passWhole}s";
                        passLineText.color = passWhole <= 10 ? th.lightRed : AcademyUIArt.PostItYellow;
                    }
                }
            }
        }

        public void RefreshPrepFavors()
        {
            if (CheatInventory.Instance == null || GameFlowManager.Instance == null) return;

            RefreshLoungeHintCard();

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

        /// <summary>
        /// Keeps the circled-question card in sync. It shows from the moment you wipe the stains
        /// until the bell, which is exactly the window in which the information is useful.
        /// </summary>
        private void RefreshLoungeHintCard()
        {
            if (loungeHintsPanel == null) return;

            CheatInventory inv = CheatInventory.Instance;
            GamePhase phase = GameFlowManager.Instance.CurrentPhase;
            bool prepWindow = phase == GamePhase.PrepPhase || phase == GamePhase.BellRush;
            bool show = prepWindow && inv != null && inv.LoungeHints.Count > 0;

            loungeHintsPanel.SetActive(show);
            if (show) loungeHintsText.text = string.Join("\n", inv.LoungeHints);
        }

        private void UpdatePrepSubLine()
        {
            float liveBellBonus = Mathf.Min(10f, GameFlowManager.Instance.PrepTimeRemaining * 0.05f);
            string notice = GameFlowManager.Instance.TodayConfig != null
                ? GameFlowManager.Instance.TodayConfig.GetNoticeHeadline()
                : "STANDARD";
            int money = CheatInventory.Instance != null ? CheatInventory.Instance.LunchMoney : 0;

            prepSubText.text = $"Notice: {notice}  ·  ${money}  ·  Bell +{liveBellBonus:0.0}";
            prepSubText.color = liveBellBonus <= 2f ? AcademyUIArt.AlertRed : new Color(0.75f, 0.80f, 0.88f);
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
                carryIconImg.preserveAspect = true;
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

            // Rebuilt a few times a second rather than every frame: cooldowns and favour counts
            // change often enough to matter, not often enough to justify the string work per frame.
            controlsRefreshTimer -= Time.deltaTime;
            if (controlsRefreshTimer <= 0f)
            {
                controlsRefreshTimer = 0.2f;
                RefreshDeskControls(ex);
            }

            // 1. Three compact monotonic meters immediately right of bottom-left minimap!
            float written = ex.ExamScorePercent;
            float memPct = ex.MemoryBuffer;
            float susp = ex.SuspicionPercent;

            writtenFill.fillAmount = Mathf.Clamp01(written / 100f);
            writtenLabel.text = $"Written  {Mathf.RoundToInt(written)} / 100";
            if (!ExamPaperDeal.IsPassingScore(written))
            {
                int need = ExamPaperDeal.MarksNeededToPass(written);
                writtenSubLabel.text = $"{need} marks to pass";
                writtenSubLabel.color = th.sage;
            }
            else
            {
                string g = ExamPaperDeal.GradeLetterForScore(written, ex.WarningCount);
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

        /// <summary>
        /// Rebuilds the desk controls card. Only lists what is actually usable this instant, so the
        /// card shrinks as favours are spent and grows when a prep reward unlocks something.
        /// </summary>
        private void RefreshDeskControls(ExamPhaseController ex)
        {
            if (controlsPanel == null) return;

            GameFlowManager flow = GameFlowManager.Instance;
            if (flow == null) { controlsPanel.SetActive(false); return; }

            ExamSubstate sub = flow.CurrentExamSubstate;
            if (sub == ExamSubstate.AwayInWashroom || sub == ExamSubstate.ReturningToSeat)
            {
                RefreshWashroomControls(ex);
                return;
            }

            bool seated = sub == ExamSubstate.Seated;
            controlsPanel.SetActive(seated);
            if (!seated) return;

            controlsTitleText.text = "AT YOUR DESK";
            CheatInventory inv = CheatInventory.Instance;
            InvigilatorAI ai = InvigilatorAI.Instance;
            List<string> rows = new List<string>();

            rows.Add("[P]  Question paper — tick answers");
            if (ex.PendingWriteCount > 0)
                rows.Add($"[SPACE]  Ink {ex.PendingWriteCount} ticked answer(s)");
            rows.Add("[TAB]  Next unanswered question");

            if (inv != null && !string.IsNullOrEmpty(inv.BribedAnswerSeat) && !inv.BribedTargetBetrayed)
            {
                string who = inv.BribedAnswerName;
                if (inv.BribedAnswerUsesLeft <= 0)
                    rows.Add($"[G]/[T]  {who} is out of favours");
                else if (ex.BribeRequestCooldown > 0f)
                    rows.Add($"[G]/[T]  {who} — wait {Mathf.CeilToInt(ex.BribeRequestCooldown)}s ({inv.BribedAnswerUsesLeft} left)");
                else
                {
                    rows.Add($"[G]  {who} angles their paper ({inv.BribedAnswerUsesLeft} left)");
                    if (inv.TapCodeEnabled)
                        rows.Add($"[T]  Tap code — {(inv.TapCodeInverted ? "1=C 2=B 3=A" : "1=A 2=B 3=C")}");
                }
            }

            if (inv != null && inv.HasUnderDeskBook) rows.Add("[B]  Textbook under the desk");
            if (inv != null && inv.PlacedMirrorSeats.Count > 0) rows.Add($"[M]  Compact mirror ({inv.PlacedMirrorSeats.Count} placed)");
            if (inv != null && inv.Has(CheatTool.LibraryRippedPage)) rows.Add("[1]  Hold — crib sheet");
            if (inv != null && inv.Has(CheatTool.ScienceLabUVInk)) rows.Add("[2]  Hold — UV penlight");
            if (inv != null && inv.Has(CheatTool.Class102WaterBottle)) rows.Add("[4]  Hold — bottle label");
            if (inv != null && inv.DistractionCharges > 0) rows.Add($"[3]  Prank remote ({inv.DistractionCharges})");
            if (ex.KaiState == KaiFavorState.FavorReady) rows.Add("[F]  Kai's pencil-case scene");
            if (ai != null && ai.IsDistracted) rows.Add("[K]  Hold — read her answer key!");

            if (!ex.PassAlreadyUsed && flow != null && flow.ExamTimeRemaining >= 40f)
                rows.Add("[H]  Raise hand — washroom pass");

            rows.Add("[A]/[D]  Lean left / right    [S]  Act innocent");
            if (ExamPaperDeal.IsPassingScore(ex.ExamScorePercent))
                rows.Add("[ENTER]  Hand in and leave early");

            controlsText.text = string.Join("\n", rows);
        }

        /// <summary>
        /// The same card, away from the desk. Everything out here is a proximity [E], so without
        /// this the whole excursion is invisible: you have 30 seconds and no list of what is in
        /// the room worth walking to.
        /// </summary>
        private void RefreshWashroomControls(ExamPhaseController ex)
        {
            controlsPanel.SetActive(true);
            controlsTitleText.text = "WASHROOM PASS";

            CheatInventory inv = CheatInventory.Instance;
            List<string> rows = new List<string>();

            if (inv != null && inv.HasStashedPhone && inv.PhoneBatteryAnswersLeft > 0)
                rows.Add($"[E]  Cistern — phone ({inv.PhoneBatteryAnswersLeft} answers)");

            if (ex.CanReadMirror2) rows.Add("[E]  Hold — mirror slip");
            if (ex.CanReadMirror3) rows.Add("[E]  Hold — bonus mirror slip");

            if (inv != null && inv.HasStashedBook && !inv.RetrievedStashedBook)
                rows.Add("[E]  Bin — your hidden textbook");
            if (inv != null && inv.HasStashedNote && !inv.RetrievedStashedNote)
                rows.Add("[E]  Plant — your hidden note");

            if (rows.Count == 0)
                rows.Add("Nothing left in here. Get back to your seat.");

            rows.Add("");
            rows.Add("[E]  Your chair — end the pass early");

            if (ex.PassOverdueTriggered)
                rows.Add("OVERDUE — he is coming. Hide everything.");
            else
                rows.Add($"Back before the pass runs out ({Mathf.CeilToInt(ex.PassTimeRemaining)}s).");

            controlsText.text = string.Join("\n", rows);
        }

        private void UpdatePriorityExamActionPrompt(ExamPhaseController ex, InvigilatorAI ai, ExamPanicUITheme th)
        {
            if (ex.IsRequestingPass)
            {
                SetActionPrompt("1–4 · Excuse   ·   5 · Free Hint   ·   Esc · Cancel", th.ochre);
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
            if (ExamPaperDeal.IsPassingScore(ex.ExamScorePercent))
            {
                string g = ExamPaperDeal.GradeLetterForScore(ex.ExamScorePercent, ex.WarningCount);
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

            // 1. TOP-RIGHT WESTWOOD ATELIER CLOCK PILL (Frosted Slate + Amber Phase Chip + Thin Progress Bar!)
            GameObject clockBox = new GameObject("TopRightClock");
            clockBox.transform.SetParent(go.transform, false);
            RectTransform clRt = clockBox.AddComponent<RectTransform>();
            clRt.anchorMin = new Vector2(1f, 1f); clRt.anchorMax = new Vector2(1f, 1f);
            clRt.pivot = new Vector2(1f, 1f);
            clRt.anchoredPosition = new Vector2(-32f, -24f);
            clRt.sizeDelta = new Vector2(276f, 108f);

            Image clBg = clockBox.AddComponent<Image>();
            clBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.HairlineDark, 14, 1);
            clBg.type = Image.Type.Sliced;
            clBg.raycastTarget = false;
            Shadow clSh = clockBox.AddComponent<Shadow>();
            clSh.effectColor = new Color(0.02f, 0.04f, 0.08f, 0.36f);
            clSh.effectDistance = new Vector2(0f, -6f);

            // Inline Warm Phase Chip ("PREP" / "EXAM" / "LATE BELL")
            GameObject phaseTab = new GameObject("PhaseTab");
            phaseTab.transform.SetParent(clockBox.transform, false);
            RectTransform ptRt = phaseTab.AddComponent<RectTransform>();
            ptRt.anchorMin = new Vector2(0.07f, 0.34f); ptRt.anchorMax = new Vector2(0.39f, 0.78f);
            ptRt.offsetMin = Vector2.zero; ptRt.offsetMax = Vector2.zero;
            Image ptBg = phaseTab.AddComponent<Image>();
            ptBg.sprite = AcademyUIArt.GetRoundedCard(new Color(0.898f, 0.663f, 0.231f, 0.20f), new Color(0.898f, 0.663f, 0.231f, 0.45f), 8, 1);
            ptBg.type = Image.Type.Sliced;
            ptBg.raycastTarget = false;

            clockPhaseText = MakeText(phaseTab.transform, "PhaseLbl", th.displayFont, 17, FontStyle.Bold,
                AcademyUIArt.PostItYellow, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            clockDigitsText = MakeText(clockBox.transform, "Digits", th.displayFont, 50, FontStyle.Bold,
                AcademyUIArt.PaperCream, TextAnchor.MiddleRight, new Vector2(0.40f, 0.26f), new Vector2(0.93f, 0.86f));
            clockDigitsText.verticalOverflow = VerticalWrapMode.Overflow;
            clockDigitsText.horizontalOverflow = HorizontalWrapMode.Overflow;

            GameObject ruleGO = new GameObject("ClockRule");
            ruleGO.transform.SetParent(clockBox.transform, false);
            RectTransform rRt = ruleGO.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.07f, 0.14f); rRt.anchorMax = new Vector2(0.93f, 0.19f);
            rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
            clockRuleLine = ruleGO.AddComponent<Image>();
            clockRuleLine.color = AcademyUIArt.PostItYellow;
            clockRuleLine.raycastTarget = false;

            passLineText = MakeText(clockBox.transform, "PassLine", th.uiFont, 21, FontStyle.Bold,
                AcademyUIArt.PostItYellow, TextAnchor.MiddleCenter, new Vector2(0.05f, -0.34f), new Vector2(0.95f, 0.02f));
            passLineText.gameObject.SetActive(false);

            // Top-Left Westwood Academy Crest Emblem
            GameObject crest = new GameObject("TopLeftAcademyCrest");
            crest.transform.SetParent(go.transform, false);
            RectTransform crRt = crest.AddComponent<RectTransform>();
            crRt.anchorMin = new Vector2(0f, 1f); crRt.anchorMax = new Vector2(0f, 1f);
            crRt.pivot = new Vector2(0f, 1f);
            crRt.anchoredPosition = new Vector2(24f, -16f);
            crRt.sizeDelta = new Vector2(68f, 76f);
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
                crBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.HairlineDark, 10, 1);
                crBg.type = Image.Type.Sliced;
                MakeText(crest.transform, "CrestFallback", th.displayFont, 24, FontStyle.Bold, AcademyUIArt.PostItYellow,
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = "WA";
            }
            crBg.raycastTarget = false;

            // Principal Outside Stealth Countdown Pill (directly beneath Top-Right Clock!)
            principalTimerPill = new GameObject("PrincipalOutsideTimerPill");
            principalTimerPill.transform.SetParent(go.transform, false);
            RectTransform ptpRt = principalTimerPill.AddComponent<RectTransform>();
            ptpRt.anchorMin = new Vector2(1f, 1f); ptpRt.anchorMax = new Vector2(1f, 1f);
            ptpRt.pivot = new Vector2(1f, 1f);
            ptpRt.anchoredPosition = new Vector2(-32f, -142f);
            ptpRt.sizeDelta = new Vector2(310f, 38f);
            Image ptpBg = principalTimerPill.AddComponent<Image>();
            ptpBg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.FrostedSlate, AcademyUIArt.SageGreen, 14, 1);
            ptpBg.type = Image.Type.Sliced;
            ptpBg.raycastTarget = false;
            principalTimerText = MakeText(principalTimerPill.transform, "TimerTxt", th.uiFont, 15, FontStyle.Bold,
                new Color(0.55f, 0.94f, 0.74f), TextAnchor.MiddleCenter, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
            principalTimerPill.SetActive(false);

            // 2. BOTTOM-LEFT CLUSTER (Immediately to the RIGHT of the circular minimap!)
            float meterLeftX = inset + th.minimapDiameter + 20f;

            // 2A. Westwood Atelier Translucent Checklist Dock (zero clip-art paperclip!)
            prepFavorsBox = new GameObject("PrepFavorsBox");
            prepFavorsBox.transform.SetParent(go.transform, false);
            RectTransform pfRt = prepFavorsBox.AddComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0f, 0f); pfRt.anchorMax = new Vector2(0f, 0f);
            pfRt.pivot = new Vector2(0f, 0f);
            pfRt.anchoredPosition = new Vector2(meterLeftX, inset + 16f);
            pfRt.sizeDelta = new Vector2(440f, 134f);
            Image pfBg = prepFavorsBox.AddComponent<Image>();
            pfBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.HairlineDark, 14, 1);
            pfBg.type = Image.Type.Sliced;
            pfBg.raycastTarget = false;
            Shadow pfSh = prepFavorsBox.AddComponent<Shadow>();
            pfSh.effectColor = new Color(0.02f, 0.04f, 0.08f, 0.34f);
            pfSh.effectDistance = new Vector2(0f, -6f);

            favorBottleText  = MakeText(prepFavorsBox.transform, "BottleRow",  th.uiFont, 18, FontStyle.Bold, AcademyUIArt.PaperCream, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.64f), new Vector2(0.95f, 0.92f));
            favorLibraryText = MakeText(prepFavorsBox.transform, "LibraryRow", th.uiFont, 18, FontStyle.Bold, AcademyUIArt.PaperCream, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.35f), new Vector2(0.95f, 0.63f));

            // Clean Hairline Divider + Subtle Metadata Footer
            GameObject strip = new GameObject("ChecklistMetaDivider");
            strip.transform.SetParent(prepFavorsBox.transform, false);
            RectTransform stRt = strip.AddComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.05f, 0.30f); stRt.anchorMax = new Vector2(0.95f, 0.315f);
            stRt.offsetMin = Vector2.zero; stRt.offsetMax = Vector2.zero;
            Image stImg = strip.AddComponent<Image>();
            stImg.color = new Color(1f, 1f, 1f, 0.12f);
            stImg.raycastTarget = false;

            prepSubText = MakeText(prepFavorsBox.transform, "SubLine", th.uiFont, 14, FontStyle.Bold, new Color(0.75f, 0.80f, 0.88f),
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.28f));

            // 2A-1b. Teacher's circled questions, from the coffee-stained lounge notes.
            // These used to exist only as a 6.5s popup, so the one piece of information that tells
            // you which library passages to read hardest was gone before you reached the Library.
            loungeHintsPanel = new GameObject("TeacherCircledQuestions");
            loungeHintsPanel.transform.SetParent(go.transform, false);
            RectTransform lhRt = loungeHintsPanel.AddComponent<RectTransform>();
            lhRt.anchorMin = new Vector2(0f, 0f); lhRt.anchorMax = new Vector2(0f, 0f);
            lhRt.pivot = new Vector2(0f, 0f);
            lhRt.anchoredPosition = new Vector2(meterLeftX, inset + 244f);
            lhRt.sizeDelta = new Vector2(440f, 126f);
            Image lhBg = loungeHintsPanel.AddComponent<Image>();
            lhBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.PostItYellow, 12, 2);
            lhBg.type = Image.Type.Sliced;
            lhBg.raycastTarget = false;

            MakeText(loungeHintsPanel.transform, "Title", th.uiFont, 14, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.96f))
                .text = "SHE CIRCLED THESE — READ THESE PAGES HARDEST";

            loungeHintsText = MakeText(loungeHintsPanel.transform, "Lines", th.uiFont, 14, FontStyle.Normal,
                AcademyUIArt.PaperCream, TextAnchor.UpperLeft, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.74f));
            loungeHintsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            loungeHintsText.verticalOverflow = VerticalWrapMode.Truncate;

            loungeHintsPanel.SetActive(false);

            // 2A-2. Physical Carrying In Hands Badge
            carryPillPanel = new GameObject("CarryingInHandsPill");
            carryPillPanel.transform.SetParent(go.transform, false);
            RectTransform cpRt = carryPillPanel.AddComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0f, 0f); cpRt.anchorMax = new Vector2(0f, 0f);
            cpRt.pivot = new Vector2(0f, 0f);
            cpRt.anchoredPosition = new Vector2(meterLeftX, inset + 162f);
            cpRt.sizeDelta = new Vector2(440f, 70f);
            Image cpBg = carryPillPanel.AddComponent<Image>();
            cpBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.PostItYellow, 12, 2);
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

            carryTitleText = MakeText(carryPillPanel.transform, "CarryTitle", th.uiFont, 17, FontStyle.Bold,
                AcademyUIArt.PostItYellow, TextAnchor.MiddleLeft, new Vector2(0.19f, 0.50f), new Vector2(0.97f, 0.92f));
            carryHintText = MakeText(carryPillPanel.transform, "CarryHint", th.uiFont, 14, FontStyle.Normal,
                AcademyUIArt.PaperCream, TextAnchor.MiddleLeft, new Vector2(0.19f, 0.08f), new Vector2(0.97f, 0.50f));
            carryPillPanel.SetActive(false);

            // 2B. Exam 3-Row Meters (Sleek Frosted Slate Card!)
            examMetersBox = new GameObject("ExamMetersBox");
            examMetersBox.transform.SetParent(go.transform, false);
            RectTransform emRt = examMetersBox.AddComponent<RectTransform>();
            emRt.anchorMin = new Vector2(0f, 0f); emRt.anchorMax = new Vector2(0f, 0f);
            emRt.pivot = new Vector2(0f, 0f);
            emRt.anchoredPosition = new Vector2(meterLeftX, inset + 16f);
            emRt.sizeDelta = new Vector2(368f, 182f);
            Image emBg = examMetersBox.AddComponent<Image>();
            emBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.HairlineDark, 14, 1);
            emBg.type = Image.Type.Sliced;
            emBg.raycastTarget = false;

            (writtenFill, writtenLabel, writtenSubLabel) = CreateMeterRow(examMetersBox.transform, th, "Written",   0.66f, 0.94f, AcademyUIArt.SageGreen, 0.60f, true);
            (memoryFill,  memoryLabel,  _)               = CreateMeterRow(examMetersBox.transform, th, "Memory",    0.35f, 0.62f, AcademyUIArt.PostItYellow, -1f, false);
            (suspicionFill, suspicionLabel, _)           = CreateMeterRow(examMetersBox.transform, th, "Suspicion", 0.05f, 0.32f, AcademyUIArt.AlertRed, 0.50f, false);

            // 2B. BOTTOM-RIGHT "AT YOUR DESK" CONTROLS CARD
            // Everything you can do right now, and only that. A bribed classmate is worthless if
            // nothing ever tells you [G] exists, and the list shifts constantly — favours run out,
            // the mirror gets confiscated, the pass is spent.
            controlsPanel = new GameObject("DeskControlsCard");
            controlsPanel.transform.SetParent(go.transform, false);
            RectTransform ccRt = controlsPanel.AddComponent<RectTransform>();
            ccRt.anchorMin = new Vector2(1f, 0f); ccRt.anchorMax = new Vector2(1f, 0f);
            ccRt.pivot = new Vector2(1f, 0f);
            ccRt.anchoredPosition = new Vector2(-inset, inset + 16f);
            ccRt.sizeDelta = new Vector2(340f, 300f);
            Image ccBg = controlsPanel.AddComponent<Image>();
            ccBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.HairlineDark, 14, 1);
            ccBg.type = Image.Type.Sliced;
            ccBg.raycastTarget = false;

            controlsTitleText = MakeText(controlsPanel.transform, "Title", th.uiFont, 14, FontStyle.Bold,
                AcademyUIArt.PostItYellow, TextAnchor.MiddleLeft, new Vector2(0.06f, 0.915f), new Vector2(0.94f, 0.97f));
            controlsTitleText.text = "AT YOUR DESK";

            controlsText = MakeText(controlsPanel.transform, "Keys", th.uiFont, 15, FontStyle.Bold,
                AcademyUIArt.PaperCream, TextAnchor.UpperLeft, new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.90f));
            controlsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            controlsText.verticalOverflow = VerticalWrapMode.Truncate;
            controlsText.lineSpacing = 1.12f;
            controlsPanel.SetActive(false);

            // 3. TOP-LEFT COMPACT EXAM QUESTION NOTE
            questionNoteBox = new GameObject("TopLeftQuestionNote");
            questionNoteBox.transform.SetParent(go.transform, false);
            RectTransform qnRt = questionNoteBox.AddComponent<RectTransform>();
            qnRt.anchorMin = new Vector2(0f, 1f); qnRt.anchorMax = new Vector2(0f, 1f);
            qnRt.pivot = new Vector2(0f, 1f);
            qnRt.anchoredPosition = new Vector2(106f, -24f);
            qnRt.sizeDelta = new Vector2(560f, 114f);
            Image qnBg = questionNoteBox.AddComponent<Image>();
            qnBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.HairlineDark, 14, 1);
            qnBg.type = Image.Type.Sliced;
            qnBg.raycastTarget = false;

            qHeaderText  = MakeText(questionNoteBox.transform, "QHdr",  th.uiFont, 16, FontStyle.Bold,   AcademyUIArt.PostItYellow, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.66f), new Vector2(0.96f, 0.94f));
            qBodyText    = MakeText(questionNoteBox.transform, "QBody", th.uiFont, 19, FontStyle.Bold,   AcademyUIArt.PaperCream,   TextAnchor.MiddleLeft, new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.66f));
            qSubNoteText = MakeText(questionNoteBox.transform, "QSub",  th.uiFont, 15, FontStyle.Normal, new Color(0.70f, 0.77f, 0.86f), TextAnchor.MiddleLeft, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.34f));

            // 4. BOTTOM-RIGHT ACTION PROMPT PILL (Sleek Frosted Slate Pill!)
            actionPromptBox = new GameObject("BottomRightActionPrompt");
            actionPromptBox.transform.SetParent(go.transform, false);
            RectTransform apRt = actionPromptBox.AddComponent<RectTransform>();
            apRt.anchorMin = new Vector2(1f, 0f); apRt.anchorMax = new Vector2(1f, 0f);
            apRt.pivot = new Vector2(1f, 0f);
            apRt.anchoredPosition = new Vector2(-36f, inset + 16f);
            apRt.sizeDelta = new Vector2(460f, 58f);
            Image apBg = actionPromptBox.AddComponent<Image>();
            apBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.HairlineDark, 12, 1);
            apBg.type = Image.Type.Sliced;
            apBg.raycastTarget = false;

            GameObject acc = new GameObject("AccentBar");
            acc.transform.SetParent(actionPromptBox.transform, false);
            RectTransform acRt = acc.AddComponent<RectTransform>();
            acRt.anchorMin = new Vector2(0.025f, 0.22f); acRt.anchorMax = new Vector2(0.038f, 0.78f);
            acRt.offsetMin = Vector2.zero; acRt.offsetMax = Vector2.zero;
            actionAccentBar = acc.AddComponent<Image>();
            actionAccentBar.color = AcademyUIArt.PostItYellow;
            actionAccentBar.raycastTarget = false;

            actionPromptText = MakeText(actionPromptBox.transform, "ActionText", th.uiFont, 21, FontStyle.Bold,
                AcademyUIArt.PaperCream, TextAnchor.MiddleCenter, new Vector2(0.06f, 0f), new Vector2(0.96f, 1f));

            // 5. COMPACT PASS REQUEST MODAL
            passRequestPanel = new GameObject("PassRequestPanel");
            passRequestPanel.transform.SetParent(go.transform, false);
            RectTransform prRt = passRequestPanel.AddComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0.5f, 0.44f); prRt.anchorMax = new Vector2(0.5f, 0.44f);
            prRt.sizeDelta = new Vector2(820f, 136f);
            Image prBg = passRequestPanel.AddComponent<Image>();
            prBg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.FrostedSlate, AcademyUIArt.HairlineDark, 14, 1);
            prBg.type = Image.Type.Sliced;
            prBg.raycastTarget = false;

            GameObject prTop = new GameObject("TopRule");
            prTop.transform.SetParent(passRequestPanel.transform, false);
            RectTransform prtRt = prTop.AddComponent<RectTransform>();
            prtRt.anchorMin = new Vector2(0.02f, 0.965f); prtRt.anchorMax = new Vector2(0.98f, 1f);
            prtRt.offsetMin = Vector2.zero; prtRt.offsetMax = Vector2.zero;
            Image prtImg = prTop.AddComponent<Image>(); prtImg.color = AcademyUIArt.PostItYellow; prtImg.raycastTarget = false;

            passRequestText = MakeText(passRequestPanel.transform, "PRTxt", th.uiFont, 20, FontStyle.Bold,
                AcademyUIArt.PaperCream, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.90f));
            passRequestText.lineSpacing = 1.18f;
            passRequestPanel.SetActive(false);

            // 6. WESTWOOD ATELIER ALABASTER TOAST PILL (matches Approved Design Board Panel 02!)
            toastPanel = new GameObject("ToastBanner");
            toastPanel.transform.SetParent(go.transform, false);
            RectTransform tsRt = toastPanel.AddComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(0.5f, 1f); tsRt.anchorMax = new Vector2(0.5f, 1f);
            tsRt.pivot = new Vector2(0.5f, 1f);
            tsRt.anchoredPosition = new Vector2(0f, -24f);
            tsRt.sizeDelta = new Vector2(560f, 44f);
            Image tsBg = toastPanel.AddComponent<Image>();
            tsBg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.PaperCream, AcademyUIArt.Hairline, 22, 1);
            tsBg.type = Image.Type.Sliced;
            tsBg.raycastTarget = false;
            Shadow tsSh = toastPanel.AddComponent<Shadow>();
            tsSh.effectColor = new Color(0.02f, 0.04f, 0.08f, 0.30f);
            tsSh.effectDistance = new Vector2(0f, -5f);

            GameObject dotGO = new GameObject("ToastDot");
            dotGO.transform.SetParent(toastPanel.transform, false);
            RectTransform tdRt = dotGO.AddComponent<RectTransform>();
            tdRt.anchorMin = new Vector2(0.035f, 0.38f); tdRt.anchorMax = new Vector2(0.056f, 0.62f);
            tdRt.offsetMin = Vector2.zero; tdRt.offsetMax = Vector2.zero;
            Image tdImg = dotGO.AddComponent<Image>();
            tdImg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.SageGreen, AcademyUIArt.SageGreen, 10, 0);
            tdImg.raycastTarget = false;

            toastText = MakeText(toastPanel.transform, "ToastTxt", th.uiFont, 16, FontStyle.Bold,
                AcademyUIArt.InkDark, TextAnchor.MiddleCenter, new Vector2(0.07f, 0f), new Vector2(0.95f, 1f));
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
