using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Unified Gameplay HUD:
    /// - Top-Center Countdown Timer & Phase Banner
    /// - Left-Side Dynamic Objective Checklist (Prep Phase & Bell Rush)
    /// - Exam Phase Progress, Brain Memory Buffer, Teacher Suspicion Meter, Danger Vignette & Cheat Hotbar
    /// </summary>
    public class ObjectiveHUD : MonoBehaviour
    {
        public static ObjectiveHUD Instance { get; private set; }

        private Canvas canvas;

        // Top Timer Pill
        private GameObject timerPill;
        private Image timerBorder;
        private Text phaseTitleText;
        private Text timerText;

        // Left-Side Prep Objectives Card
        private GameObject prepPanel;
        private Text prepHeaderText;
        private Text prepSubHintText;
        private readonly Dictionary<CheatTool, Text> objectiveRows = new Dictionary<CheatTool, Text>();
        private GameObject rushBanner;

        // Exam Phase HUD
        private GameObject examPanel;
        private Image scoreFill;
        private Text scoreLabel;
        private Image memoryFill;
        private Text memoryLabel;
        private Image suspicionFill;
        private Text suspicionLabel;
        private Text teacherStatusText;
        private GameObject hotbarRoot;
        private readonly Dictionary<string, (Image bg, Text label)> hotbarSlots = new Dictionary<string, (Image, Text)>();
        private Image dangerVignette;

        // Toast Banner (when collecting a cheat tool!)
        private GameObject toastPanel;
        private Text toastText;
        private float toastTimer;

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
                if (toastTimer <= 0f && toastPanel != null)
                    toastPanel.SetActive(false);
            }

            if (phase == GamePhase.ExamPhase && ExamPhaseController.Instance != null)
            {
                UpdateExamMeters();
            }
            else if (dangerVignette != null)
            {
                dangerVignette.color = new Color(0.85f, 0.08f, 0.08f, 0f);
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            bool showHud = phase == GamePhase.PrepPhase || phase == GamePhase.BellRush || phase == GamePhase.ExamPhase;
            if (canvas != null) canvas.gameObject.SetActive(showHud);
            if (!showHud) return;

            prepPanel.SetActive(phase == GamePhase.PrepPhase || phase == GamePhase.BellRush);
            rushBanner.SetActive(phase == GamePhase.BellRush);
            examPanel.SetActive(phase == GamePhase.ExamPhase);
            hotbarRoot.SetActive(phase == GamePhase.ExamPhase);

            if (phase == GamePhase.PrepPhase)
            {
                phaseTitleText.text = "PREP PHASE — GATHER CHEAT TOOLS";
                prepHeaderText.text = "CHEATING OBJECTIVES";
                RefreshObjectiveChecklist();
            }
            else if (phase == GamePhase.BellRush)
            {
                phaseTitleText.text = "BELL RANG — RUSH TO EXAM HALL!";
                prepHeaderText.text = "URGENT OBJECTIVE";
            }
            else if (phase == GamePhase.ExamPhase)
            {
                phaseTitleText.text = "FINAL EXAM — REACH 100% (PASS: 60%)";
                RefreshExamHotbarLocks();
            }
        }

        private void UpdateTimerDisplay(GamePhase phase)
        {
            float secs = 0f;
            Color accent = new Color(0.98f, 0.82f, 0.30f);

            if (phase == GamePhase.PrepPhase)
            {
                secs = GameFlowManager.Instance.PrepTimeRemaining;
                accent = secs <= 20f ? new Color(1f, 0.32f, 0.28f) :
                         secs <= 60f ? new Color(1f, 0.68f, 0.22f) :
                                       new Color(0.98f, 0.82f, 0.30f);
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
            timerText.text = $"{m:00}:{s:00}";

            bool pulse = secs <= 20f || phase == GamePhase.BellRush;
            float p = pulse ? (0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 7f))) : 1f;
            timerText.color = Color.Lerp(Color.white, accent, pulse ? 0.65f : 0.15f);
            timerBorder.color = new Color(accent.r, accent.g, accent.b, 0.9f * p);
        }

        public void RefreshObjectiveChecklist()
        {
            if (CheatInventory.Instance == null) return;
            CheatInventory inv = CheatInventory.Instance;

            SetRow(CheatTool.SeatingChartSwapped, inv.Has(CheatTool.SeatingChartSwapped),
                "Teacher's Room: Rig Seating Chart (Next to Maya)");
            SetRow(CheatTool.PrincipalExamPeek, inv.Has(CheatTool.PrincipalExamPeek),
                "Principal's Office: Peek at Exam Master Paper");
            SetRow(CheatTool.LibraryRippedPage, inv.Has(CheatTool.LibraryRippedPage),
                "Library: Tear Out Formula Page from Textbook");
            SetRow(CheatTool.ScienceLabUVInk, inv.Has(CheatTool.ScienceLabUVInk),
                "Science Lab: Mix Invisible UV Ink on Wrist");
            SetRow(CheatTool.LoungePrankRemote, inv.Has(CheatTool.LoungePrankRemote),
                "Student Lounge: Grab Prank Alarm Remote");
            SetRow(CheatTool.Class102WaterBottle, inv.Has(CheatTool.Class102WaterBottle),
                "Classroom 102: Copy Water-Bottle Cheat Strip");
            SetRow(CheatTool.WashroomCalmNerves, inv.Has(CheatTool.WashroomCalmNerves),
                "Bonus — Washroom: Splash Water (-25% Suspicion)");

            int done = inv.MainObjectivesCompleted;
            if (inv.TotalToolsUnlocked >= 1)
                prepSubHintText.text = $"Tools Ready: {done}/6   |   Press [R] to Ring Bell Early";
            else
                prepSubHintText.text = "Tools Ready: 0/6   |   Explore rooms & press [E] on glowing clues!";
        }

        private void SetRow(CheatTool tool, bool done, string label)
        {
            if (!objectiveRows.TryGetValue(tool, out Text txt)) return;
            txt.text = (done ? "✓  " : "○  ") + label;
            txt.color = done ? new Color(0.45f, 0.94f, 0.56f, 0.95f) : new Color(0.92f, 0.94f, 0.98f, 0.96f);
        }

        private void HandleToolUnlockedToast(CheatTool tool)
        {
            string msg = tool switch
            {
                CheatTool.SeatingChartSwapped => "SEATING RIGGED! You'll sit in Seat B2 right beside Class Topper Maya!",
                CheatTool.PrincipalExamPeek   => "EXAM PREVIEWED! +25% Head-Start locked in for the Final Exam!",
                CheatTool.LibraryRippedPage   => "CHEAT PAGE RIPPED! Unlocked [1] Pocket Crib Sheet for the Exam!",
                CheatTool.ScienceLabUVInk     => "UV INK CRAFTED! Unlocked [2] Silent UV Penlight for the Exam!",
                CheatTool.LoungePrankRemote   => "PRANK REMOTE GRABBED! Unlocked [3] Back-Cabinet Distraction (x2)!",
                CheatTool.Class102WaterBottle => "CHEAT BOTTLE READY! Unlocked [4] Stealth Water-Bottle Peek!",
                CheatTool.WashroomCalmNerves  => "ICE-COLD NERVES! Passive -25% Teacher Suspicion gain active!",
                _ => "CHEAT TOOL ACQUIRED!"
            };
            ShowToast(msg, 4.2f);
        }

        public void ShowToast(string msg, float duration = 3.5f)
        {
            if (toastPanel == null || toastText == null) return;
            toastText.text = msg;
            toastPanel.SetActive(true);
            toastTimer = duration;
        }

        private void UpdateExamMeters()
        {
            ExamPhaseController ex = ExamPhaseController.Instance;
            float score = Mathf.Clamp01(ex.ExamScorePercent / 100f);
            float mem   = Mathf.Clamp01(ex.MemoryBuffer);
            float susp  = Mathf.Clamp01(ex.SuspicionPercent / 100f);

            scoreFill.fillAmount = score;
            scoreLabel.text = $"EXAM PROGRESS: {Mathf.RoundToInt(ex.ExamScorePercent)}%  (Pass: 60%)";

            memoryFill.fillAmount = mem;
            memoryLabel.text = mem > 0.05f
                ? $"BRAIN BUFFER: {Mathf.RoundToInt(mem * 100f)}%  — Hold [SPACE] to Write Fast!"
                : "BRAIN BUFFER: EMPTY  — Peek or Check Cheat to Load Answers!";

            suspicionFill.fillAmount = susp;
            suspicionFill.color = susp >= 0.70f ? new Color(1f, 0.18f, 0.18f) :
                                  susp >= 0.40f ? new Color(1f, 0.58f, 0.16f) :
                                                  new Color(0.98f, 0.82f, 0.25f);
            suspicionLabel.text = $"TEACHER SUSPICION: {Mathf.RoundToInt(ex.SuspicionPercent)}%";

            InvigilatorAI ai = InvigilatorAI.Instance;
            if (ai != null)
            {
                teacherStatusText.text = ai.GetHudStatusLabel();
                teacherStatusText.color = ai.GetHudStatusColor();
            }

            // Active action highlight in hotbar
            RefreshExamHotbarLocks();
            HighlightSlot("SPACE", ex.CurrentAction == ExamAction.Writing);
            HighlightSlot("AD",    ex.CurrentAction == ExamAction.PeekingLeft || ex.CurrentAction == ExamAction.PeekingRight);
            HighlightSlot("1",     ex.CurrentAction == ExamAction.CribSheet);
            HighlightSlot("2",     ex.CurrentAction == ExamAction.UVPenlight);
            HighlightSlot("4",     ex.CurrentAction == ExamAction.WaterBottle);
            HighlightSlot("S",     ex.CurrentAction == ExamAction.ActInnocent);

            // Heartbeat danger screen-edge vignette above 35% suspicion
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
            if (inv == null) return;

            SetSlotState("SPACE", true,  "[SPACE]\nWrite");
            SetSlotState("AD",    true,  inv.Has(CheatTool.SeatingChartSwapped) ? "[A / D]\nPeek Maya" : "[A / D]\nPeek Side");
            SetSlotState("1",     inv.Has(CheatTool.LibraryRippedPage),   "[1]\nCrib Sheet");
            SetSlotState("2",     inv.Has(CheatTool.ScienceLabUVInk),     "[2]\nUV Wrist");
            SetSlotState("3",     inv.DistractionCharges > 0,             $"[3]\nPrank (x{inv.DistractionCharges})");
            SetSlotState("4",     inv.Has(CheatTool.Class102WaterBottle), "[4]\nBottle");
            SetSlotState("S",     true,  "[S]\nInnocent");
        }

        private void SetSlotState(string key, bool available, string text)
        {
            if (!hotbarSlots.TryGetValue(key, out var slot)) return;
            slot.label.text = text;
            slot.label.color = available ? Color.white : new Color(0.55f, 0.58f, 0.64f, 0.55f);
            slot.bg.color = available ? new Color(0.08f, 0.11f, 0.16f, 0.88f) : new Color(0.05f, 0.06f, 0.08f, 0.45f);
        }

        private void HighlightSlot(string key, bool active)
        {
            if (!active || !hotbarSlots.TryGetValue(key, out var slot)) return;
            slot.bg.color = new Color(0.16f, 0.56f, 0.88f, 0.95f);
        }

        // ---------------- UI CONSTRUCTION ----------------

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

            // 1. TOP-CENTER TIMER & PHASE PILL
            timerPill = new GameObject("TimerPill");
            timerPill.transform.SetParent(go.transform, false);
            RectTransform tRt = timerPill.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -18f);
            tRt.sizeDelta = new Vector2(460f, 84f);

            timerBorder = timerPill.AddComponent<Image>();
            timerBorder.color = new Color(0.98f, 0.82f, 0.30f, 0.9f);

            GameObject timerInner = new GameObject("Inner");
            timerInner.transform.SetParent(timerPill.transform, false);
            RectTransform tiRt = timerInner.AddComponent<RectTransform>();
            tiRt.anchorMin = Vector2.zero; tiRt.anchorMax = Vector2.one;
            tiRt.offsetMin = new Vector2(3f, 3f); tiRt.offsetMax = new Vector2(-3f, -3f);
            Image tiImg = timerInner.AddComponent<Image>();
            tiImg.color = new Color(0.06f, 0.08f, 0.12f, 0.92f);

            phaseTitleText = MakeText(timerInner.transform, "PhaseTitle", font, 14, FontStyle.Bold,
                new Color(0.98f, 0.85f, 0.45f), TextAnchor.MiddleCenter,
                new Vector2(0f, 0.62f), new Vector2(1f, 0.96f));
            timerText = MakeText(timerInner.transform, "TimerVal", font, 38, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.04f), new Vector2(1f, 0.66f));

            // 2. LEFT-SIDE OBJECTIVES PANEL (Prep & Bell Rush)
            prepPanel = new GameObject("LeftObjectivesPanel");
            prepPanel.transform.SetParent(go.transform, false);
            RectTransform pRt = prepPanel.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 0.5f);
            pRt.anchorMax = new Vector2(0f, 0.5f);
            pRt.pivot = new Vector2(0f, 0.5f);
            pRt.anchoredPosition = new Vector2(24f, 60f);
            pRt.sizeDelta = new Vector2(410f, 344f);
            Image pBg = prepPanel.AddComponent<Image>();
            pBg.color = new Color(0.055f, 0.075f, 0.115f, 0.86f);

            // Left gold accent bar
            GameObject accent = new GameObject("GoldStrip");
            accent.transform.SetParent(prepPanel.transform, false);
            RectTransform aRt = accent.AddComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0f, 0f); aRt.anchorMax = new Vector2(0f, 1f);
            aRt.pivot = new Vector2(0f, 0.5f);
            aRt.sizeDelta = new Vector2(5f, 0f);
            accent.AddComponent<Image>().color = new Color(0.98f, 0.80f, 0.28f, 1f);

            prepHeaderText = MakeText(prepPanel.transform, "Header", font, 17, FontStyle.Bold,
                new Color(0.98f, 0.84f, 0.44f), TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.87f), new Vector2(0.96f, 0.97f));

            CheatTool[] order =
            {
                CheatTool.SeatingChartSwapped,
                CheatTool.PrincipalExamPeek,
                CheatTool.LibraryRippedPage,
                CheatTool.ScienceLabUVInk,
                CheatTool.LoungePrankRemote,
                CheatTool.Class102WaterBottle,
                CheatTool.WashroomCalmNerves
            };
            for (int i = 0; i < order.Length; i++)
            {
                float yTop = 0.84f - i * 0.098f;
                float yBot = yTop - 0.092f;
                Text row = MakeText(prepPanel.transform, $"Obj_{order[i]}", font, 14, FontStyle.Normal,
                    Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.05f, yBot), new Vector2(0.97f, yTop));
                objectiveRows[order[i]] = row;
            }

            prepSubHintText = MakeText(prepPanel.transform, "SubHint", font, 13, FontStyle.Bold,
                new Color(0.62f, 0.86f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.02f), new Vector2(0.97f, 0.13f));

            // Bell Rush Urgent Overlay inside Prep Panel
            rushBanner = new GameObject("BellRushBanner");
            rushBanner.transform.SetParent(prepPanel.transform, false);
            RectTransform rRt = rushBanner.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.03f, 0.04f); rRt.anchorMax = new Vector2(0.97f, 0.86f);
            rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
            rushBanner.AddComponent<Image>().color = new Color(0.58f, 0.09f, 0.10f, 0.96f);
            Text rushTxt = MakeText(rushBanner.transform, "RushTxt", font, 21, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));
            rushTxt.text = "SCHOOL BELL RANG!\n\nSPRINT TO THE EXAM HALL\nAT THE NORTH END OF THE CORRIDOR!\n\n(Doors are now UNLOCKED!)";
            rushBanner.SetActive(false);

            // 3. EXAM PHASE METERS (Top-Left)
            examPanel = new GameObject("ExamMetersPanel");
            examPanel.transform.SetParent(go.transform, false);
            RectTransform eRt = examPanel.AddComponent<RectTransform>();
            eRt.anchorMin = new Vector2(0f, 1f);
            eRt.anchorMax = new Vector2(0f, 1f);
            eRt.pivot = new Vector2(0f, 1f);
            eRt.anchoredPosition = new Vector2(24f, -24f);
            eRt.sizeDelta = new Vector2(430f, 250f);
            examPanel.AddComponent<Image>().color = new Color(0.055f, 0.075f, 0.115f, 0.88f);

            (scoreFill, scoreLabel) = CreateMeterBar(examPanel.transform, font, "ExamScore", 0.72f, 0.92f, new Color(0.20f, 0.82f, 0.56f));
            (memoryFill, memoryLabel) = CreateMeterBar(examPanel.transform, font, "BrainBuffer", 0.45f, 0.65f, new Color(0.96f, 0.78f, 0.26f));
            (suspicionFill, suspicionLabel) = CreateMeterBar(examPanel.transform, font, "Suspicion", 0.18f, 0.38f, new Color(1f, 0.36f, 0.24f));

            teacherStatusText = MakeText(examPanel.transform, "TeacherStatus", font, 15, FontStyle.Bold,
                new Color(0.75f, 0.95f, 0.80f), TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.15f));

            // 4. EXAM PHASE HOTBAR (Bottom-Center)
            hotbarRoot = new GameObject("ExamHotbar");
            hotbarRoot.transform.SetParent(go.transform, false);
            RectTransform hRt = hotbarRoot.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0f);
            hRt.anchorMax = new Vector2(0.5f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 22f);
            hRt.sizeDelta = new Vector2(860f, 76f);

            string[] keys = { "SPACE", "AD", "1", "2", "3", "4", "S" };
            float slotW = 114f;
            float gap = 9f;
            float startX = -((keys.Length * slotW + (keys.Length - 1) * gap) * 0.5f) + slotW * 0.5f;
            for (int i = 0; i < keys.Length; i++)
            {
                GameObject sGO = new GameObject($"Slot_{keys[i]}");
                sGO.transform.SetParent(hotbarRoot.transform, false);
                RectTransform sr = sGO.AddComponent<RectTransform>();
                sr.anchorMin = new Vector2(0.5f, 0.5f);
                sr.anchorMax = new Vector2(0.5f, 0.5f);
                sr.anchoredPosition = new Vector2(startX + i * (slotW + gap), 0f);
                sr.sizeDelta = new Vector2(slotW, 68f);
                Image bg = sGO.AddComponent<Image>();
                bg.color = new Color(0.08f, 0.11f, 0.16f, 0.88f);
                Text lbl = MakeText(sGO.transform, "Lbl", font, 14, FontStyle.Bold, Color.white,
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
                hotbarSlots[keys[i]] = (bg, lbl);
            }

            // 5. TOP-CENTER ACQUIRED TOAST BANNER
            toastPanel = new GameObject("ToastBanner");
            toastPanel.transform.SetParent(go.transform, false);
            RectTransform tsRt = toastPanel.AddComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(0.5f, 1f);
            tsRt.anchorMax = new Vector2(0.5f, 1f);
            tsRt.pivot = new Vector2(0.5f, 1f);
            tsRt.anchoredPosition = new Vector2(0f, -114f);
            tsRt.sizeDelta = new Vector2(740f, 48f);
            toastPanel.AddComponent<Image>().color = new Color(0.08f, 0.28f, 0.18f, 0.94f);
            toastText = MakeText(toastPanel.transform, "ToastTxt", font, 17, FontStyle.Bold,
                new Color(0.86f, 1f, 0.88f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            toastPanel.SetActive(false);

            go.SetActive(false);
        }

        private static (Image fill, Text label) CreateMeterBar(Transform parent, Font font, string name, float yBot, float yTop, Color fillCol)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, yBot);
            rt.anchorMax = new Vector2(0.95f, yTop);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            Text lbl = MakeText(root.transform, "Label", font, 14, FontStyle.Bold, Color.white,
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

        private static Sprite cachedWhiteSprite;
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
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private static Sprite CreateVignetteSprite()
        {
            const int s = 128;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float ny = (y / (float)(s - 1)) * 2f - 1f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) - 0.55f) / 0.85f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }
    }
}
