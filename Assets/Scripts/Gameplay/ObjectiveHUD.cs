using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Complete HUD for both School Run (90s Prep + 2 Featured Favors + 25s Practice Chime)
    /// and Exam Phase (5x20 Block Question Card, Separate Exam & 30s Pass Clocks, Maya/Kai cues,
    /// Pass Request Choice Panel, Hand-In Pill at >=60, Suspicion Vignette & Cheat Hotbar).
    /// </summary>
    public class ObjectiveHUD : MonoBehaviour
    {
        public static ObjectiveHUD Instance { get; private set; }

        private Canvas canvas;

        // Top Timer Pill (+ separate Washroom Pass Pill!)
        private Image timerBorder;
        private Text phaseTitleText;
        private Text timerText;
        private GameObject passTimerPill;
        private Image passTimerBg;
        private Text passTimerText;

        // Left-Side School Run Prep Objectives (ONLY the 2 featured favors!)
        private GameObject prepPanel;
        private Text prepHeaderText;
        private Text prepChimeText;
        private Text rowBottleText;
        private Text rowLibraryText;
        private Text prepSubHintText;
        private GameObject rushBanner;

        // Exam Phase HUD
        private GameObject examPanel;
        private Image scoreFill, memoryFill, suspicionFill;
        private Text scoreLabel, memoryLabel, suspicionLabel, teacherStatusText;

        // Active Question Card (Right-Top during Seated Exam!)
        private GameObject questionCard;
        private Text qHeaderText;
        private Text qPromptText;
        private Text qCoverNoteText;
        private Text qFeedbackText;
        private Text qBlocksStripText;

        // Kai Desk Prompt + Hand-In Pill + Pass Request Panel
        private GameObject kaiBanner;
        private Text kaiBannerText;
        private GameObject handInPill;
        private Text handInText;
        private GameObject passRequestPanel;
        private Text passRequestText;

        // Hotbar & Vignette & Toast
        private GameObject hotbarRoot;
        private readonly Dictionary<string, (Image bg, Text label)> hotbarSlots = new Dictionary<string, (Image, Text)>();
        private Image dangerVignette;
        private GameObject toastPanel;
        private Text toastText;
        private float toastTimer;

        private static Sprite cachedWhiteSprite;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildHUD();
        }

        private void Start()
        {
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.OnPhaseChanged += HandlePhaseChanged;
                GameFlowManager.Instance.OnExamSubstateChanged += _ => RefreshExamSubstateVisibility();
                HandlePhaseChanged(GameFlowManager.Instance.CurrentPhase);
            }
            if (CheatInventory.Instance != null)
            {
                CheatInventory.Instance.OnInventoryChanged += RefreshObjectiveChecklist;
                CheatInventory.Instance.OnToolUnlocked += HandleToolUnlockedToast;
                RefreshObjectiveChecklist();
            }
        }

        private void OnDestroy()
        {
            if (GameFlowManager.Instance != null)
                GameFlowManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
            if (CheatInventory.Instance != null)
            {
                CheatInventory.Instance.OnInventoryChanged -= RefreshObjectiveChecklist;
                CheatInventory.Instance.OnToolUnlocked -= HandleToolUnlockedToast;
            }
        }

        private void Update()
        {
            if (GameFlowManager.Instance == null) return;
            GamePhase phase = GameFlowManager.Instance.CurrentPhase;

            UpdateTimerDisplay(phase);

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastPanel != null) toastPanel.SetActive(false);
            }

            if (phase == GamePhase.PrepPhase)
                RefreshPrepChimeLine();
            else if (phase == GamePhase.ExamPhase && ExamPhaseController.Instance != null)
                UpdateExamHUD();
            else if (dangerVignette != null)
                dangerVignette.color = new Color(0.85f, 0.08f, 0.08f, 0f);
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            bool showHud = phase == GamePhase.PrepPhase || phase == GamePhase.BellRush || phase == GamePhase.ExamPhase;
            if (canvas != null) canvas.gameObject.SetActive(showHud);
            if (!showHud) return;

            prepPanel.SetActive(phase == GamePhase.PrepPhase || phase == GamePhase.BellRush);
            rushBanner.SetActive(phase == GamePhase.BellRush);
            examPanel.SetActive(phase == GamePhase.ExamPhase);

            if (phase == GamePhase.PrepPhase)
            {
                phaseTitleText.text = "SCHOOL RUN PREP — 2 COMPETING FAVORS";
                prepHeaderText.text = "FEATURED FAVORS";
                RefreshObjectiveChecklist();
            }
            else if (phase == GamePhase.BellRush)
            {
                phaseTitleText.text = "BELL RANG — RUSH TO EXAM HALL!";
                prepHeaderText.text = "URGENT OBJECTIVE";
            }
            else if (phase == GamePhase.ExamPhase)
            {
                string scen = GameFlowManager.Instance.CurrentDeal != null ? GameFlowManager.Instance.CurrentDeal.ScenarioDisplayName : "FINAL EXAM";
                phaseTitleText.text = $"{scen} — REACH 60+ TO PASS (ENTER TO HAND IN)";
                RefreshExamHotbarLocks();
            }

            RefreshExamSubstateVisibility();
        }

        private void RefreshExamSubstateVisibility()
        {
            if (GameFlowManager.Instance == null) return;
            bool isExam = GameFlowManager.Instance.CurrentPhase == GamePhase.ExamPhase;
            ExamSubstate sub = GameFlowManager.Instance.CurrentExamSubstate;

            questionCard.SetActive(isExam && (sub == ExamSubstate.Seated || sub == ExamSubstate.RequestingPass));
            hotbarRoot.SetActive(isExam && sub == ExamSubstate.Seated);
            passRequestPanel.SetActive(isExam && sub == ExamSubstate.RequestingPass);
            passTimerPill.SetActive(isExam && (sub == ExamSubstate.AwayInWashroom || sub == ExamSubstate.ReturningToSeat));
            if (!isExam || sub != ExamSubstate.Seated)
            {
                kaiBanner.SetActive(false);
                handInPill.SetActive(false);
            }
        }

        private void UpdateTimerDisplay(GamePhase phase)
        {
            float secs = 0f;
            Color accent = new Color(0.98f, 0.82f, 0.30f);

            if (phase == GamePhase.PrepPhase)
            {
                secs = GameFlowManager.Instance.PrepTimeRemaining;
                accent = secs <= 15f ? new Color(1f, 0.32f, 0.28f) : new Color(0.98f, 0.82f, 0.30f);
            }
            else if (phase == GamePhase.BellRush)
            {
                secs = GameFlowManager.Instance.BellRushRemaining;
                accent = new Color(1f, 0.26f, 0.24f);
            }
            else if (phase == GamePhase.ExamPhase)
            {
                secs = GameFlowManager.Instance.ExamTimeRemaining;
                accent = secs <= 20f ? new Color(1f, 0.28f, 0.26f) : new Color(0.28f, 0.80f, 1f);
            }

            int m = Mathf.FloorToInt(secs / 60f);
            int s = Mathf.FloorToInt(secs % 60f);
            timerText.text = phase == GamePhase.ExamPhase ? $"EXAM  {m:00}:{s:00}" : $"{m:00}:{s:00}";

            bool pulse = secs <= 20f || phase == GamePhase.BellRush;
            float p = pulse ? (0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 7f))) : 1f;
            timerText.color = Color.Lerp(Color.white, accent, pulse ? 0.65f : 0.15f);
            timerBorder.color = new Color(accent.r, accent.g, accent.b, 0.92f * p);
        }

        private void RefreshPrepChimeLine()
        {
            if (GameFlowManager.Instance == null || prepChimeText == null) return;
            float left = GameFlowManager.Instance.EarlyChimeRemaining;
            if (left > 0f)
            {
                prepChimeText.text = $"Early Bonus Chime: {Mathf.CeilToInt(left)}s left (Dry Mirror Clue / 2nd Trace)";
                prepChimeText.color = new Color(0.45f, 0.94f, 0.68f);
            }
            else
            {
                prepChimeText.text = "Early Chime Passed — Core favors open until 00:00!";
                prepChimeText.color = new Color(0.84f, 0.84f, 0.88f);
            }
        }

        public void RefreshObjectiveChecklist()
        {
            if (CheatInventory.Instance == null) return;
            CheatInventory inv = CheatInventory.Instance;

            bool gotBottle = inv.Has(CheatTool.Class102WaterBottle);
            bool gotLib = inv.Has(CheatTool.LibraryRippedPage);

            rowBottleText.text = (gotBottle ? "✓  " : "○  ") + "CLASS 102 — Help Kai open his fizzy bottle ([4] Quiet Label)";
            rowBottleText.color = gotBottle ? new Color(0.45f, 0.94f, 0.56f) : Color.white;

            rowLibraryText.text = (gotLib ? "✓  " : "○  ") + "LIBRARY — Order 3 returns-cart books ([1] Answer Crib)";
            rowLibraryText.color = gotLib ? new Color(0.45f, 0.94f, 0.56f) : Color.white;

            prepSubHintText.text = $"Favors Earned: {inv.FeaturedFavorsCompleted}/2   |   Press [R] to Go to the Exam Anytime!";
        }

        private void HandleToolUnlockedToast(CheatTool tool)
        {
            string msg = tool switch
            {
                CheatTool.Class102WaterBottle => "KAI'S BOTTLE EARNED! Quiet [4] label unlocked for the Exam!",
                CheatTool.LibraryRippedPage   => "LIBRARY TRACING EARNED! [1] Crib Sheet unlocked for the Exam!",
                _ => "ADVANTAGE UNLOCKED!"
            };
            ShowToast(msg, 3.8f);
        }

        public void ShowToast(string msg, float duration = 3.5f)
        {
            if (toastPanel == null || toastText == null) return;
            toastText.text = msg;
            toastPanel.SetActive(true);
            toastTimer = duration;
        }

        private void UpdateExamHUD()
        {
            ExamPhaseController ex = ExamPhaseController.Instance;
            float score = Mathf.Clamp01(ex.ExamScorePercent / 100f);
            float mem   = Mathf.Clamp01(ex.MemoryBuffer);
            float susp  = Mathf.Clamp01(ex.SuspicionPercent / 100f);

            scoreFill.fillAmount = score;
            scoreLabel.text = $"SCORE: {Mathf.RoundToInt(ex.ExamScorePercent)} / 100   (C:60  B:75  A:90  S:100)";

            memoryFill.fillAmount = mem;
            memoryLabel.text = ex.CurrentBlock != null && ex.CurrentBlock.unwrittenMemory > 0.1f
                ? $"Q{ex.ActiveBlockIndex + 1} MEMORY: +{Mathf.RoundToInt(ex.CurrentBlock.unwrittenMemory)} ready — Hold [SPACE] to Write!"
                : $"Q{ex.ActiveBlockIndex + 1} MEMORY: EMPTY — Blank writing earns 0!";

            suspicionFill.fillAmount = susp;
            suspicionFill.color = susp >= 0.70f ? new Color(1f, 0.18f, 0.18f) :
                                  susp >= 0.40f ? new Color(1f, 0.58f, 0.16f) :
                                                  new Color(0.98f, 0.82f, 0.25f);
            suspicionLabel.text = $"SUSPICION: {Mathf.RoundToInt(ex.SuspicionPercent)}%  (50% Warn / 100% Caught)";

            InvigilatorAI ai = InvigilatorAI.Instance;
            if (ai != null)
            {
                teacherStatusText.text = ai.GetHudStatusLabel();
                teacherStatusText.color = ai.GetHudStatusColor();
            }

            // Separate 30-Second Washroom Pass Clock Pill!
            if (passTimerPill.activeSelf)
            {
                float pt = ex.PassTimeRemaining;
                int pm = Mathf.FloorToInt(pt / 60f);
                int ps = Mathf.FloorToInt(pt % 60f);
                bool overdue = pt <= 0.01f;
                bool urgent = pt <= 5.0f;
                passTimerText.text = overdue ? "PASS  00:00  — OVERDUE! TEACHER COMING!" : $"PASS  {pm:00}:{ps:00}  (Mirror 2 -> Return to Chair!)";
                float flash = urgent ? (0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 10f))) : 1f;
                passTimerBg.color = overdue ? new Color(0.84f, 0.10f, 0.12f, 0.96f * flash) :
                                    urgent  ? new Color(0.88f, 0.36f, 0.10f, 0.95f * flash) :
                                              new Color(0.12f, 0.44f, 0.74f, 0.94f);
            }

            // Active Question Card (Authored Prompt + Shape/Word Tab + Folded Mirror Cover Hint!)
            if (questionCard.activeSelf && ex.CurrentBlock != null)
            {
                ExamQuestionItem q = ex.CurrentBlock.question;
                string silentTag = q.isSilentSection ? "   [SILENT SECTION — NO PAPER RUSTLE!]" : "";
                qHeaderText.text = $"Q{ex.ActiveBlockIndex + 1} / 5   •   {q.shapeWordTab}{silentTag}";
                qHeaderText.color = q.isSilentSection ? new Color(1f, 0.42f, 0.38f) : new Color(0.98f, 0.84f, 0.44f);

                qPromptText.text = $"\"{q.shortPrompt}\"   (Your Box {q.playerBox})\nWritten: {Mathf.RoundToInt(ex.CurrentBlock.writtenMarks)}/20   •   [TAB] Switch Question";

                bool mirror3 = CheatInventory.Instance != null && CheatInventory.Instance.HasMirror3Clue;
                qCoverNoteText.text = mirror3
                    ? "Cover Fold Note: \"Left slip behind MIRROR 2\"  +  Kai's Clue: \"RIGHT / MIRROR 3\""
                    : "Cover Fold Note: \"Left folded answer slip behind MIRROR 2\"  ([H] 30s Pass)";

                string fb = ex.NeighborFeedbackText;
                if (string.IsNullOrEmpty(fb))
                    fb = ex.MayaPageExposed ? "Maya (Right [D]) has her corner raised!" : "Maya shifted her arm — watch for her page flip!";
                qFeedbackText.text = fb;

                // Compact 5-block status strip
                string strip = "";
                for (int i = 0; i < 5; i++)
                {
                    var b = ex.ActiveDeal.Blocks[i];
                    string mark = b.IsComplete ? "✓" : $"{Mathf.RoundToInt(b.writtenMarks)}";
                    strip += (i == ex.ActiveBlockIndex ? $"[Q{i + 1}:{mark}]  " : $"Q{i + 1}:{mark}  ");
                }
                qBlocksStripText.text = strip.TrimEnd();
            }

            // Pass Request Choices Panel
            if (passRequestPanel.activeSelf)
                passRequestText.text = ex.PassRequestFeedback;

            // Kai Banner (Only when seated!)
            if (ex.IsSeated)
            {
                if (ex.KaiState == KaiFavorState.RequestActive)
                {
                    kaiBanner.SetActive(true);
                    kaiBannerText.text = $"KAI (LEFT): \"Can I see Q{ex.KaiAskedBlockIndex + 1}?\"  — Hold [F] to Tip Sheet (Earns Pencil-Case Distraction!)";
                }
                else if (ex.KaiState == KaiFavorState.FavorReady)
                {
                    kaiBanner.SetActive(true);
                    kaiBannerText.text = "KAI'S FAVOR READY!  Press [F] anytime to make Kai crash his pencil case (6.8s distraction)!";
                }
                else
                {
                    kaiBanner.SetActive(false);
                }

                // Hand-In Pill at >= 60 marks!
                if (ex.ExamScorePercent >= 60f)
                {
                    handInPill.SetActive(true);
                    string curGrade = ex.ExamScorePercent >= 90f ? "A" : ex.ExamScorePercent >= 75f ? "B" : "C";
                    string nextHint = ex.ExamScorePercent >= 90f ? "100 for S" : ex.ExamScorePercent >= 75f ? "90 for A" : "75 for B";
                    handInText.text = $"[ENTER] HAND IN FOR A {curGrade}   ({nextHint})";
                }
                else
                {
                    handInPill.SetActive(false);
                }
            }

            // Hotbar highlights
            RefreshExamHotbarLocks();
            HighlightSlot("SPACE", ex.CurrentAction == ExamAction.Writing);
            HighlightSlot("AD",    ex.CurrentAction == ExamAction.PeekingLeft || ex.CurrentAction == ExamAction.PeekingRight);
            HighlightSlot("1",     ex.CurrentAction == ExamAction.CribSheet);
            HighlightSlot("4",     ex.CurrentAction == ExamAction.WaterBottle);
            HighlightSlot("S",     ex.CurrentAction == ExamAction.ActInnocent);

            if (dangerVignette != null)
            {
                float intensity = Mathf.Clamp01((susp - 0.30f) / 0.70f);
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * Mathf.Lerp(4f, 12f, intensity));
                dangerVignette.color = new Color(0.88f, 0.06f, 0.08f, intensity * 0.42f * pulse);
            }
        }

        private void RefreshExamHotbarLocks()
        {
            CheatInventory inv = CheatInventory.Instance;
            ExamPhaseController ex = ExamPhaseController.Instance;
            if (inv == null) return;

            SetSlotState("SPACE", true,  "[SPACE]\nWrite");
            SetSlotState("AD",    true,  "[A / D]\nLean Peek");
            SetSlotState("1",     inv.Has(CheatTool.LibraryRippedPage),   "[1]\nCrib Sheet");
            SetSlotState("4",     inv.Has(CheatTool.Class102WaterBottle), "[4]\nKai Bottle");
            SetSlotState("H",     ex != null && !ex.PassAlreadyUsed,      "[H]\n30s Pass");
            SetSlotState("F",     ex != null && (ex.KaiState == KaiFavorState.RequestActive || ex.KaiState == KaiFavorState.FavorReady),
                ex != null && ex.KaiState == KaiFavorState.FavorReady ? "[F]\nKai Crash!" : "[F]\nHelp Kai");
            SetSlotState("S",     true,  "[S]\nCover");
        }

        private void SetSlotState(string key, bool available, string text)
        {
            if (!hotbarSlots.TryGetValue(key, out var slot)) return;
            slot.label.text = text;
            slot.label.color = available ? Color.white : new Color(0.55f, 0.58f, 0.64f, 0.52f);
            slot.bg.color = available ? new Color(0.08f, 0.11f, 0.16f, 0.88f) : new Color(0.05f, 0.06f, 0.08f, 0.45f);
        }

        private void HighlightSlot(string key, bool active)
        {
            if (!active || !hotbarSlots.TryGetValue(key, out var slot)) return;
            slot.bg.color = new Color(0.16f, 0.56f, 0.88f, 0.95f);
        }

        // ==================== UI BUILDER ====================

        private void BuildHUD()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject go = new GameObject("GameplayHUD_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Danger red screen vignette
            GameObject vigGO = new GameObject("DangerVignette");
            vigGO.transform.SetParent(go.transform, false);
            RectTransform vRt = vigGO.AddComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero; vRt.anchorMax = Vector2.one;
            vRt.offsetMin = Vector2.zero; vRt.offsetMax = Vector2.zero;
            dangerVignette = vigGO.AddComponent<Image>();
            dangerVignette.sprite = CreateVignetteSprite();
            dangerVignette.color = new Color(0.85f, 0.08f, 0.08f, 0f);
            dangerVignette.raycastTarget = false;

            // 1. TOP-CENTER EXAM / PREP TIMER PILL
            GameObject timerPill = new GameObject("TimerPill");
            timerPill.transform.SetParent(go.transform, false);
            RectTransform tRt = timerPill.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f); tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -16f);
            tRt.sizeDelta = new Vector2(520f, 82f);
            timerBorder = timerPill.AddComponent<Image>();
            timerBorder.color = new Color(0.98f, 0.82f, 0.30f, 0.9f);

            GameObject timerInner = new GameObject("Inner");
            timerInner.transform.SetParent(timerPill.transform, false);
            RectTransform tiRt = timerInner.AddComponent<RectTransform>();
            tiRt.anchorMin = Vector2.zero; tiRt.anchorMax = Vector2.one;
            tiRt.offsetMin = new Vector2(3f, 3f); tiRt.offsetMax = new Vector2(-3f, -3f);
            timerInner.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.12f, 0.92f);

            phaseTitleText = MakeText(timerInner.transform, "PhaseTitle", font, 14, FontStyle.Bold,
                new Color(0.98f, 0.85f, 0.45f), TextAnchor.MiddleCenter, new Vector2(0f, 0.62f), new Vector2(1f, 0.96f));
            timerText = MakeText(timerInner.transform, "TimerVal", font, 36, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 0.04f), new Vector2(1f, 0.66f));

            // SEPARATE 30-SECOND PASS TIMER PILL (right below main timer when out in the corridor!)
            passTimerPill = new GameObject("WashroomPassPill");
            passTimerPill.transform.SetParent(go.transform, false);
            RectTransform ptRt = passTimerPill.AddComponent<RectTransform>();
            ptRt.anchorMin = new Vector2(0.5f, 1f); ptRt.anchorMax = new Vector2(0.5f, 1f);
            ptRt.pivot = new Vector2(0.5f, 1f);
            ptRt.anchoredPosition = new Vector2(0f, -106f);
            ptRt.sizeDelta = new Vector2(560f, 44f);
            passTimerBg = passTimerPill.AddComponent<Image>();
            passTimerText = MakeText(passTimerPill.transform, "PassTxt", font, 20, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            passTimerPill.SetActive(false);

            // 2. LEFT-SIDE SCHOOL RUN OBJECTIVES PANEL (2 Featured Favors Only!)
            prepPanel = new GameObject("LeftObjectivesPanel");
            prepPanel.transform.SetParent(go.transform, false);
            RectTransform pRt = prepPanel.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 0.5f); pRt.anchorMax = new Vector2(0f, 0.5f);
            pRt.pivot = new Vector2(0f, 0.5f);
            pRt.anchoredPosition = new Vector2(24f, 80f);
            pRt.sizeDelta = new Vector2(465f, 224f);
            prepPanel.AddComponent<Image>().color = new Color(0.055f, 0.075f, 0.115f, 0.88f);

            GameObject accent = new GameObject("GoldStrip");
            accent.transform.SetParent(prepPanel.transform, false);
            RectTransform aRt = accent.AddComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0f, 0f); aRt.anchorMax = new Vector2(0f, 1f);
            aRt.pivot = new Vector2(0f, 0.5f);
            aRt.sizeDelta = new Vector2(5f, 0f);
            accent.AddComponent<Image>().color = new Color(0.98f, 0.80f, 0.28f, 1f);

            prepHeaderText = MakeText(prepPanel.transform, "Header", font, 17, FontStyle.Bold,
                new Color(0.98f, 0.84f, 0.44f), TextAnchor.MiddleLeft, new Vector2(0.05f, 0.80f), new Vector2(0.96f, 0.96f));
            prepChimeText = MakeText(prepPanel.transform, "ChimeLine", font, 13, FontStyle.Bold,
                new Color(0.45f, 0.94f, 0.68f), TextAnchor.MiddleLeft, new Vector2(0.05f, 0.64f), new Vector2(0.96f, 0.79f));
            rowBottleText = MakeText(prepPanel.transform, "RowBottle", font, 14, FontStyle.Bold,
                Color.white, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.42f), new Vector2(0.96f, 0.62f));
            rowLibraryText = MakeText(prepPanel.transform, "RowLibrary", font, 14, FontStyle.Bold,
                Color.white, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.22f), new Vector2(0.96f, 0.42f));
            prepSubHintText = MakeText(prepPanel.transform, "SubHint", font, 13, FontStyle.Bold,
                new Color(0.62f, 0.86f, 1f), TextAnchor.MiddleLeft, new Vector2(0.05f, 0.03f), new Vector2(0.96f, 0.20f));

            rushBanner = new GameObject("BellRushBanner");
            rushBanner.transform.SetParent(prepPanel.transform, false);
            RectTransform rRt = rushBanner.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.03f, 0.04f); rRt.anchorMax = new Vector2(0.97f, 0.82f);
            rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
            rushBanner.AddComponent<Image>().color = new Color(0.58f, 0.09f, 0.10f, 0.96f);
            MakeText(rushBanner.transform, "RushTxt", font, 19, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f)).text =
                "SCHOOL BELL RANG!\nSPRINT TO THE EXAM HALL (NORTH END)!\n(Doors are UNLOCKED!)";
            rushBanner.SetActive(false);

            // 3. EXAM PHASE METERS (Top-Left)
            examPanel = new GameObject("ExamMetersPanel");
            examPanel.transform.SetParent(go.transform, false);
            RectTransform eRt = examPanel.AddComponent<RectTransform>();
            eRt.anchorMin = new Vector2(0f, 1f); eRt.anchorMax = new Vector2(0f, 1f);
            eRt.pivot = new Vector2(0f, 1f);
            eRt.anchoredPosition = new Vector2(22f, -20f);
            eRt.sizeDelta = new Vector2(445f, 246f);
            examPanel.AddComponent<Image>().color = new Color(0.055f, 0.075f, 0.115f, 0.88f);

            (scoreFill, scoreLabel) = CreateMeterBar(examPanel.transform, font, "ExamScore", 0.72f, 0.92f, new Color(0.20f, 0.82f, 0.56f));
            (memoryFill, memoryLabel) = CreateMeterBar(examPanel.transform, font, "BrainBuffer", 0.45f, 0.65f, new Color(0.96f, 0.78f, 0.26f));
            (suspicionFill, suspicionLabel) = CreateMeterBar(examPanel.transform, font, "Suspicion", 0.18f, 0.38f, new Color(1f, 0.36f, 0.24f));
            teacherStatusText = MakeText(examPanel.transform, "TeacherStatus", font, 14, FontStyle.Bold,
                new Color(0.75f, 0.95f, 0.80f), TextAnchor.MiddleLeft, new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.15f));

            // 4. ACTIVE QUESTION & MIRROR-HINT CARD (Top-Right during Exam!)
            questionCard = new GameObject("QuestionCard");
            questionCard.transform.SetParent(go.transform, false);
            RectTransform qRt = questionCard.AddComponent<RectTransform>();
            qRt.anchorMin = new Vector2(1f, 1f); qRt.anchorMax = new Vector2(1f, 1f);
            qRt.pivot = new Vector2(1f, 1f);
            qRt.anchoredPosition = new Vector2(-22f, -20f);
            qRt.sizeDelta = new Vector2(490f, 224f);
            questionCard.AddComponent<Image>().color = new Color(0.055f, 0.075f, 0.115f, 0.90f);

            qHeaderText = MakeText(questionCard.transform, "QHdr", font, 15, FontStyle.Bold, new Color(0.98f, 0.84f, 0.44f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.96f));
            qPromptText = MakeText(questionCard.transform, "QPrompt", font, 17, FontStyle.Bold, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.80f));
            qFeedbackText = MakeText(questionCard.transform, "QFeedback", font, 14, FontStyle.Bold, new Color(0.45f, 0.92f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.54f));
            qCoverNoteText = MakeText(questionCard.transform, "QCover", font, 13, FontStyle.Normal, new Color(0.98f, 0.90f, 0.62f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.34f));
            qBlocksStripText = MakeText(questionCard.transform, "QStrip", font, 13, FontStyle.Bold, new Color(0.74f, 0.82f, 0.92f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.16f));

            // 5. KAI DESK FAVOR BANNER (Mid-Left under Exam Meters)
            kaiBanner = new GameObject("KaiBanner");
            kaiBanner.transform.SetParent(go.transform, false);
            RectTransform kRt = kaiBanner.AddComponent<RectTransform>();
            kRt.anchorMin = new Vector2(0f, 1f); kRt.anchorMax = new Vector2(0f, 1f);
            kRt.pivot = new Vector2(0f, 1f);
            kRt.anchoredPosition = new Vector2(22f, -276f);
            kRt.sizeDelta = new Vector2(445f, 52f);
            kaiBanner.AddComponent<Image>().color = new Color(0.14f, 0.34f, 0.56f, 0.94f);
            kaiBannerText = MakeText(kaiBanner.transform, "KTxt", font, 14, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f));
            kaiBanner.SetActive(false);

            // 6. HAND-IN EARLY PILL (Top-Center below timer once >= 60!)
            handInPill = new GameObject("HandInPill");
            handInPill.transform.SetParent(go.transform, false);
            RectTransform hiRt = handInPill.AddComponent<RectTransform>();
            hiRt.anchorMin = new Vector2(0.5f, 1f); hiRt.anchorMax = new Vector2(0.5f, 1f);
            hiRt.pivot = new Vector2(0.5f, 1f);
            hiRt.anchoredPosition = new Vector2(0f, -106f);
            hiRt.sizeDelta = new Vector2(460f, 40f);
            handInPill.AddComponent<Image>().color = new Color(0.12f, 0.56f, 0.34f, 0.95f);
            handInText = MakeText(handInPill.transform, "HITxt", font, 16, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            handInPill.SetActive(false);

            // 7. WASHROOM PASS REQUEST CHOICES PANEL (Center)
            passRequestPanel = new GameObject("PassRequestPanel");
            passRequestPanel.transform.SetParent(go.transform, false);
            RectTransform prRt = passRequestPanel.AddComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0.5f, 0.42f); prRt.anchorMax = new Vector2(0.5f, 0.42f);
            prRt.sizeDelta = new Vector2(880f, 130f);
            passRequestPanel.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.14f, 0.95f);
            passRequestText = MakeText(passRequestPanel.transform, "PRTxt", font, 19, FontStyle.Bold, new Color(0.98f, 0.94f, 0.72f),
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
            passRequestPanel.SetActive(false);

            // 8. EXAM PHASE HOTBAR (Bottom-Center)
            hotbarRoot = new GameObject("ExamHotbar");
            hotbarRoot.transform.SetParent(go.transform, false);
            RectTransform hRt = hotbarRoot.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0f); hRt.anchorMax = new Vector2(0.5f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 20f);
            hRt.sizeDelta = new Vector2(860f, 74f);

            string[] keys = { "SPACE", "AD", "1", "4", "H", "F", "S" };
            float slotW = 114f, gap = 9f;
            float startX = -((keys.Length * slotW + (keys.Length - 1) * gap) * 0.5f) + slotW * 0.5f;
            for (int i = 0; i < keys.Length; i++)
            {
                GameObject sGO = new GameObject($"Slot_{keys[i]}");
                sGO.transform.SetParent(hotbarRoot.transform, false);
                RectTransform sr = sGO.AddComponent<RectTransform>();
                sr.anchorMin = new Vector2(0.5f, 0.5f); sr.anchorMax = new Vector2(0.5f, 0.5f);
                sr.anchoredPosition = new Vector2(startX + i * (slotW + gap), 0f);
                sr.sizeDelta = new Vector2(slotW, 66f);
                Image bg = sGO.AddComponent<Image>();
                bg.color = new Color(0.08f, 0.11f, 0.16f, 0.88f);
                Text lbl = MakeText(sGO.transform, "Lbl", font, 14, FontStyle.Bold, Color.white,
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
                hotbarSlots[keys[i]] = (bg, lbl);
            }

            // 9. TOAST BANNER
            toastPanel = new GameObject("ToastBanner");
            toastPanel.transform.SetParent(go.transform, false);
            RectTransform tsRt = toastPanel.AddComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(0.5f, 1f); tsRt.anchorMax = new Vector2(0.5f, 1f);
            tsRt.pivot = new Vector2(0.5f, 1f);
            tsRt.anchoredPosition = new Vector2(0f, -156f);
            tsRt.sizeDelta = new Vector2(720f, 44f);
            toastPanel.AddComponent<Image>().color = new Color(0.08f, 0.28f, 0.18f, 0.94f);
            toastText = MakeText(toastPanel.transform, "ToastTxt", font, 16, FontStyle.Bold,
                new Color(0.86f, 1f, 0.88f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            toastPanel.SetActive(false);

            go.SetActive(false);
        }

        private static (Image fill, Text label) CreateMeterBar(Transform parent, Font font, string name, float yBot, float yTop, Color fillCol)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, yBot); rt.anchorMax = new Vector2(0.95f, yTop);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            Text lbl = MakeText(root.transform, "Label", font, 13, FontStyle.Bold, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0f, 0.48f), new Vector2(1f, 1f));

            GameObject bg = new GameObject("BarBG");
            bg.transform.SetParent(root.transform, false);
            RectTransform bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.04f); bgRt.anchorMax = new Vector2(1f, 0.44f);
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.14f);

            GameObject fGO = new GameObject("Fill");
            fGO.transform.SetParent(bg.transform, false);
            RectTransform fRt = fGO.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            Image fill = fGO.AddComponent<Image>();
            fill.sprite = CreateWhiteSprite();
            fill.color = fillCol;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;

            return (fill, lbl);
        }

        private static Sprite CreateWhiteSprite()
        {
            if (cachedWhiteSprite != null) return cachedWhiteSprite;
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            t.Apply();
            cachedWhiteSprite = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            return cachedWhiteSprite;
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
