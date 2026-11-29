using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    public enum ActivePrepPuzzle
    {
        None,
        KaiBottle,
        LibraryCart
    }

    /// <summary>
    /// Reusable Prep Phase Puzzle Panel hosting both featured School Run favors:
    /// 1) Kai's Fizzy Bottle (Class 102): Q Brace (latches), E Turn (3 notches), Vent hiss when foam hits line, 2s blot penalty on splash, dry early bonus -> Mirror 3 clue!
    /// 2) Library Returns Cart: Swap 3 books (1-3 or click) using 2 handwritten clues to join bookmark ink -> exact dealt exam answer + optional 4s bonus 2nd trace before chime!
    /// Preserves partial progress if player cancels, keeps 90s prep clock live, and closes cleanly on the Prep Bell.
    /// </summary>
    public class PrepPuzzleUI : MonoBehaviour
    {
        public static PrepPuzzleUI Instance { get; private set; }

        public bool IsOpen => activePuzzle != ActivePrepPuzzle.None;
        public ActivePrepPuzzle ActivePuzzle => activePuzzle;

        private ActivePrepPuzzle activePuzzle = ActivePrepPuzzle.None;
        private Canvas canvas;
        private Text clockText;
        private Text chimeBadgeText;
        private Text titleText;
        private Text subtitleText;

        // --- KAI BOTTLE STATE (persists across cancel within same run!) ---
        private GameObject bottleRoot;
        private int bottleNotchesOpened;   // 0..3
        private bool bottleBraced;
        private float bottleFoam;          // 0..1 (embossed line at 0.72)
        private bool bottleHissing;
        private bool bottleSpilled;
        private float bottleBlotTimer;     // 2s blot penalty if hammered during hiss
        private int bottleFoamPattern;     // 0 = hiss after turn 1, 1 = hiss after turn 2
        private bool bottleSolved;

        private Image foamFillImg;
        private Text bottleNotchText;
        private Text bottleStatusText;
        private Text bottlePatternTag;
        private Button btnBrace, btnTurn, btnVent;
        private Image btnBraceBg, btnTurnBg, btnVentBg;

        // --- LIBRARY CART STATE (persists across cancel within same run!) ---
        private GameObject libraryRoot;
        private readonly string[] bookOrder = new string[3];
        private bool libraryInitialized;
        private int selectedBookSlot = -1;
        private bool librarySolved;
        private bool tracingBonus;
        private float bonusTraceProgress; // 0..4s
        private bool bonusTraceDone;
        private int libraryVariant;       // 0 = Sequence (24), 1 = Angle (90 deg)

        private readonly Button[] bookButtons = new Button[3];
        private readonly Image[] bookBgs = new Image[3];
        private readonly Text[] bookTexts = new Text[3];
        private readonly Text[] bookmarkFrags = new Text[3];
        private Image clue1Bg, clue2Bg;
        private Text clue1Text, clue2Text;
        private Text libraryStatusText;
        private Button btnCheckBooks;
        private GameObject bonusTracePanel;
        private Image bonusTraceFill;
        private Text bonusTraceLabel;
        private Button btnStartBonusTrace;

        private static Sprite whiteSprite;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildPuzzleUI();
        }

        public void ResetForNewRun(ExamPaperDeal deal)
        {
            Close();
            bottleNotchesOpened = 0;
            bottleBraced = false;
            bottleFoam = 0.18f;
            bottleHissing = false;
            bottleSpilled = false;
            bottleBlotTimer = 0f;
            bottleSolved = false;
            bottleFoamPattern = deal != null ? deal.BottleFoamPattern : 1;

            libraryInitialized = false;
            selectedBookSlot = -1;
            librarySolved = false;
            tracingBonus = false;
            bonusTraceProgress = 0f;
            bonusTraceDone = false;
            libraryVariant = deal != null ? deal.LibraryDealVariant : 0;
            InitLibraryDeal();
        }

        public void OpenKaiBottle()
        {
            if (bottleSolved) return;
            activePuzzle = ActivePrepPuzzle.KaiBottle;
            canvas.gameObject.SetActive(true);
            bottleRoot.SetActive(true);
            libraryRoot.SetActive(false);

            titleText.text = "KAI'S REVISION BOTTLE — CLASS 102";
            subtitleText.text = "\"Open it without giving my notes a shower and the strip's yours!\"";
            bottlePatternTag.text = bottleFoamPattern == 0
                ? "BOTTLE TELEGRAPH: SHAKEN HARD — Foam surges early (after Turn 1)!"
                : "BOTTLE TELEGRAPH: FIZZY PRESSURE — Foam surges late (after Turn 2)!";

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioManager.Instance?.PlayVoiceKaiBottleAsk();
            RefreshBottleUI();
        }

        public void OpenLibraryCart()
        {
            if (librarySolved && (bonusTraceDone || IsEarlyChimePassed())) return;
            if (!libraryInitialized) InitLibraryDeal();

            activePuzzle = ActivePrepPuzzle.LibraryCart;
            canvas.gameObject.SetActive(true);
            bottleRoot.SetActive(false);
            libraryRoot.SetActive(true);

            titleText.text = "LIBRARY RETURNS CART — BOOK ORDER DEDUCTION";
            subtitleText.text = "\"Put these 3 sleeves back in order before collection and I'll trace the bookmark for you!\"";

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (!librarySolved) AudioManager.Instance?.PlayVoiceLibraryAsk();
            RefreshLibraryUI();
        }

        public void Close()
        {
            activePuzzle = ActivePrepPuzzle.None;
            tracingBonus = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        public void ForceCloseOnBell()
        {
            if (!IsOpen) return;
            Close();
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (GameFlowManager.Instance != null && GameFlowManager.Instance.IsClockPaused) return;

            UpdateClockHeader();

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            if (activePuzzle == ActivePrepPuzzle.KaiBottle)
                UpdateBottlePuzzle(kb);
            else if (activePuzzle == ActivePrepPuzzle.LibraryCart)
                UpdateLibraryPuzzle(kb);
        }

        private void UpdateClockHeader()
        {
            if (GameFlowManager.Instance == null) return;
            float left = GameFlowManager.Instance.PrepTimeRemaining;
            int m = Mathf.FloorToInt(left / 60f);
            int s = Mathf.FloorToInt(left % 60f);
            clockText.text = $"PREP CLOCK: {m:00}:{s:00}";
            clockText.color = left <= 15f ? new Color(1f, 0.34f, 0.30f) : new Color(0.98f, 0.86f, 0.45f);

            float earlyLeft = GameFlowManager.Instance.EarlyChimeRemaining;
            if (earlyLeft > 0f)
            {
                chimeBadgeText.text = $"EARLY BONUS WINDOW: {Mathf.CeilToInt(earlyLeft)}s left";
                chimeBadgeText.color = new Color(0.45f, 0.94f, 0.68f);
            }
            else
            {
                chimeBadgeText.text = "Practice chime passed — standard favor still available!";
                chimeBadgeText.color = new Color(0.82f, 0.84f, 0.88f);
            }
        }

        private bool IsEarlyChimePassed() =>
            GameFlowManager.Instance != null && GameFlowManager.Instance.EarlyChimePassed;

        // ==================== FAVOR 1: KAI'S BOTTLE ====================

        private void UpdateBottlePuzzle(Keyboard kb)
        {
            float dt = Time.deltaTime;

            if (bottleBlotTimer > 0f)
            {
                bottleBlotTimer = Mathf.Max(0f, bottleBlotTimer - dt);
                bottleFoam = Mathf.MoveTowards(bottleFoam, 0.35f, dt * 0.40f);
                if (bottleBlotTimer <= 0f)
                {
                    bottleHissing = false;
                    bottleStatusText.text = "Margin blotted! Your completed notches stayed open — finish carefully!";
                }
                RefreshBottleUI();
                return;
            }

            // Natural foam bubbles settling slowly when venting/idle
            if (bottleHissing)
            {
                // Foam gently stays high until player vents!
                bottleFoam = Mathf.Clamp(bottleFoam + Mathf.Sin(Time.time * 12f) * 0.008f, 0.72f, 0.95f);
            }
            else
            {
                bottleFoam = Mathf.MoveTowards(bottleFoam, 0.16f + bottleNotchesOpened * 0.07f, dt * 0.12f);
            }

            if (kb != null)
            {
                if (kb.qKey.wasPressedThisFrame) OnClickBrace();
                else if (kb.eKey.wasPressedThisFrame) OnClickTurn();
                else if (kb.spaceKey.wasPressedThisFrame || kb.vKey.wasPressedThisFrame) OnClickVent();
            }

            RefreshBottleUI();
        }

        private void OnClickBrace()
        {
            if (bottleBlotTimer > 0f || bottleSolved) return;
            bottleBraced = true;
            AudioManager.Instance?.PlayDialogueBlip();
            bottleStatusText.text = "Bottle braced cleanly! Press [E] or click TURN to twist the cap.";
            RefreshBottleUI();
        }

        private void OnClickVent()
        {
            if (bottleBlotTimer > 0f || bottleSolved) return;
            if (!bottleHissing)
            {
                bottleStatusText.text = "No pressure hiss right now — safe to TURN [E]!";
                return;
            }
            bottleHissing = false;
            bottleFoam = 0.28f;
            AudioManager.Instance?.PlayPaperRustle();
            bottleStatusText.text = "Psssssh! Pressure vented cleanly below the line — finish twisting [E]!";
            RefreshBottleUI();
        }

        private void OnClickTurn()
        {
            if (bottleBlotTimer > 0f || bottleSolved) return;

            if (!bottleBraced)
            {
                AudioManager.Instance?.PlayTeacherAlert();
                bottleStatusText.text = "Bottle slipped! Tap [Q] (or click BRACE) once to grip the bottle first!";
                return;
            }

            if (bottleHissing)
            {
                // Splashed the margin! 2-second blot penalty; completed notches stay open!
                bottleSpilled = true;
                bottleBlotTimer = 2.0f;
                bottleFoam = 0.96f;
                AudioManager.Instance?.PlayTeacherAlert();
                bottleStatusText.text = "SPLASH! Foam wet the margin! Blotting dry (2.0s)... Notches stayed open!";
                RefreshBottleUI();
                return;
            }

            bottleNotchesOpened++;
            AudioManager.Instance?.PlayDialogueBlip();

            if (bottleNotchesOpened >= 3)
            {
                CompleteBottleFavor();
                return;
            }

            // Trigger pressure surge on the authored pattern turn (0 -> after turn 1, 1 -> after turn 2)
            int hissTurn = bottleFoamPattern == 0 ? 1 : 2;
            if (bottleNotchesOpened == hissTurn)
            {
                bottleHissing = true;
                bottleFoam = 0.86f;
                AudioManager.Instance?.PlayPaperRustle();
                bottleStatusText.text = "FIZZ!! Foam hit the embossed line & seal is HISSING! Click VENT (or [SPACE]) before turning!";
            }
            else
            {
                bottleFoam = 0.44f;
                bottleStatusText.text = $"Notch {bottleNotchesOpened}/3 opened cleanly — foam is below the line. Turn again [E]!";
            }

            RefreshBottleUI();
        }

        private void CompleteBottleFavor()
        {
            bottleSolved = true;
            bool dryEarly = !bottleSpilled && !IsEarlyChimePassed();

            ExamPaperDeal deal = GameFlowManager.Instance?.CurrentDeal;
            int blockIdx = deal != null ? deal.BottleBlockIndex : 3;
            string answerText = (deal != null && blockIdx >= 0 && blockIdx < deal.Blocks.Length)
                ? $"Q{blockIdx + 1}: {deal.Blocks[blockIdx].question.clueText}"
                : "Q4 Formula Strip";

            CheatInventory.Instance?.UnlockBottleReward(blockIdx, dryEarly);
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.Ledger.SolvedKaiBottle = true;
                GameFlowManager.Instance.Ledger.BottleDryEarlyBonus = dryEarly;
                GameFlowManager.Instance.Ledger.BottleBlockIndex = blockIdx;
            }

            AudioManager.Instance?.PlayPickupSuccess();
            AudioManager.Instance?.PlayVoiceKaiBottleThanks();
            Close();

            string msg = dryEarly
                ? $"Dry cap lift! Kai handed over the label ({answerText}) PLUS his transparent scrap: 'RIGHT / MIRROR' (Mirror 3 bonus slip unlocked)!"
                : $"Cap opened! Kai peeled off the revision strip ({answerText}) for your bottle ([4] in the Exam)!";
            DialogueUI.Instance?.ShowInnerThought("KAI", msg, 4.8f);
        }

        private void RefreshBottleUI()
        {
            string n1 = bottleNotchesOpened >= 1 ? "●" : "○";
            string n2 = bottleNotchesOpened >= 2 ? "●" : "○";
            string n3 = bottleNotchesOpened >= 3 ? "●" : "○";
            bottleNotchText.text = $"CAP NOTCHES:  {n1}   {n2}   {n3}   ({bottleNotchesOpened}/3)";

            if (foamFillImg != null)
            {
                foamFillImg.fillAmount = Mathf.Clamp01(bottleFoam);
                foamFillImg.color = bottleBlotTimer > 0f ? new Color(1f, 0.30f, 0.25f) :
                                    bottleHissing ? new Color(1f, 0.72f, 0.20f) :
                                                    new Color(0.32f, 0.82f, 0.96f);
            }

            btnBraceBg.color = bottleBraced ? new Color(0.16f, 0.58f, 0.34f) : new Color(0.24f, 0.44f, 0.74f);
            btnTurnBg.color  = bottleHissing ? new Color(0.74f, 0.26f, 0.22f) : new Color(0.18f, 0.56f, 0.84f);
            btnVentBg.color  = bottleHissing ? new Color(0.92f, 0.64f, 0.16f) : new Color(0.22f, 0.26f, 0.32f);
        }

        // ==================== FAVOR 2: LIBRARY RETURNS CART ====================

        private void InitLibraryDeal()
        {
            libraryInitialized = true;
            if (libraryVariant == 0)
            {
                // Worked Deal 1: Start Diagrams · Atlas · Tables -> Solution: Atlas · Tables · Diagrams -> Triangles / 3, 6, 12 / 24
                bookOrder[0] = "Diagrams";
                bookOrder[1] = "Atlas";
                bookOrder[2] = "Tables";
            }
            else
            {
                // Worked Deal 2: Start Atlas · Tables · Diagrams -> Solution: Diagrams · Atlas · Tables -> Quarter-turn / 90°
                bookOrder[0] = "Atlas";
                bookOrder[1] = "Tables";
                bookOrder[2] = "Diagrams";
            }
        }

        private void UpdateLibraryPuzzle(Keyboard kb)
        {
            if (tracingBonus)
            {
                if (IsEarlyChimePassed())
                {
                    // Chime took the bonus sheet mid-trace! First tracing stays safely committed!
                    tracingBonus = false;
                    AudioManager.Instance?.PlayTeacherAlert();
                    libraryStatusText.text = "Cart chime rang — bonus 2nd sheet collected! Your 1st tracing is safely in your pocket!";
                    RefreshLibraryUI();
                    return;
                }

                bonusTraceProgress += Time.deltaTime;
                bonusTraceFill.fillAmount = Mathf.Clamp01(bonusTraceProgress / 4.0f);
                bonusTraceLabel.text = $"Tracing 2nd Block... {Mathf.Max(0f, 4.0f - bonusTraceProgress):F1}s";
                if (bonusTraceProgress >= 4.0f)
                {
                    tracingBonus = false;
                    bonusTraceDone = true;
                    ExamPaperDeal deal = GameFlowManager.Instance?.CurrentDeal;
                    int b2 = deal != null ? deal.LibraryBlockIndex2 : 1;
                    CheatInventory.Instance?.UnlockLibrarySecondBlock(b2);
                    if (GameFlowManager.Instance != null)
                    {
                        GameFlowManager.Instance.Ledger.LibraryBonusSecondTrace = true;
                        GameFlowManager.Instance.Ledger.LibraryBlockIndex2 = b2;
                    }
                    AudioManager.Instance?.PlayPickupSuccess();
            AudioManager.Instance?.PlayVoiceLibraryThanks();
                    Close();
                    DialogueUI.Instance?.ShowInnerThought("YOU", $"Traced a SECOND exam block (Q{b2 + 1}) before the cart rolled away! My crib sheet is stacked!", 4.2f);
                }
                return;
            }

            if (kb != null && !librarySolved)
            {
                if (kb.digit1Key.wasPressedThisFrame) OnClickBookSlot(0);
                else if (kb.digit2Key.wasPressedThisFrame) OnClickBookSlot(1);
                else if (kb.digit3Key.wasPressedThisFrame) OnClickBookSlot(2);
                else if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) OnClickCheckBooks();
            }
        }

        private void OnClickBookSlot(int idx)
        {
            if (librarySolved) return;
            clue1Bg.color = new Color(0.14f, 0.17f, 0.24f, 0.95f);
            clue2Bg.color = new Color(0.14f, 0.17f, 0.24f, 0.95f);

            if (selectedBookSlot == -1)
            {
                selectedBookSlot = idx;
                AudioManager.Instance?.PlayDialogueBlip();
            }
            else if (selectedBookSlot == idx)
            {
                selectedBookSlot = -1;
            }
            else
            {
                (bookOrder[selectedBookSlot], bookOrder[idx]) = (bookOrder[idx], bookOrder[selectedBookSlot]);
                selectedBookSlot = -1;
                AudioManager.Instance?.PlayPaperRustle();
            }
            RefreshLibraryUI();
        }

        private void OnClickCheckBooks()
        {
            if (librarySolved) return;

            bool c1Ok, c2Ok;
            if (libraryVariant == 0)
            {
                // Clue 1: Diagrams went back last (index 2)
                // Clue 2: Atlas went back before Tables
                c1Ok = bookOrder[2] == "Diagrams";
                c2Ok = Array.IndexOf(bookOrder, "Atlas") < Array.IndexOf(bookOrder, "Tables");
            }
            else
            {
                // Clue 1: Tables came back last (index 2)
                // Clue 2: Diagrams came back before Atlas
                c1Ok = bookOrder[2] == "Tables";
                c2Ok = Array.IndexOf(bookOrder, "Diagrams") < Array.IndexOf(bookOrder, "Atlas");
            }

            if (!c1Ok || !c2Ok)
            {
                AudioManager.Instance?.PlayTeacherAlert();
                // Circle ONE contradicted clue in red and leave books in place!
                if (!c1Ok) clue1Bg.color = new Color(0.68f, 0.16f, 0.16f, 0.96f);
                else       clue2Bg.color = new Color(0.68f, 0.16f, 0.16f, 0.96f);
                libraryStatusText.text = "Not quite! Look at the red-highlighted clue and swap two books.";
                return;
            }

            // Solved! Commit 1st tracing IMMEDIATELY!
            librarySolved = true;
            ExamPaperDeal deal = GameFlowManager.Instance?.CurrentDeal;
            int b1 = deal != null ? deal.LibraryBlockIndex1 : 0;
            CheatInventory.Instance?.UnlockLibraryReward(b1);
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.Ledger.SolvedLibraryCart = true;
                GameFlowManager.Instance.Ledger.LibraryBlockIndex1 = b1;
            }

            AudioManager.Instance?.PlayPickupSuccess();
            AudioManager.Instance?.PlayVoiceLibraryThanks();

            string clueStr = (deal != null && b1 >= 0 && b1 < deal.Blocks.Length)
                ? deal.Blocks[b1].question.clueText
                : (libraryVariant == 0 ? "Triangles / 3, 6, 12 / 24" : "Quarter-turn / 90°");

            if (!IsEarlyChimePassed())
            {
                libraryStatusText.text = $"BOOKMARK JOINED: [{clueStr}] -> Saved to [1] Crib Sheet!\nBonus sheet still on cart — spend 4s to trace a 2nd block or press ESC to run!";
                RefreshLibraryUI();
            }
            else
            {
                Close();
                DialogueUI.Instance?.ShowInnerThought("YOU", $"Bookmark matched: {clueStr}! Tucked the tracing into my pocket ([1] Crib Sheet in the Exam)!", 4.5f);
            }
        }

        private void OnClickStartBonusTrace()
        {
            if (!librarySolved || bonusTraceDone || IsEarlyChimePassed() || tracingBonus) return;
            tracingBonus = true;
            bonusTraceProgress = 0f;
            AudioManager.Instance?.PlayPaperRustle();
        }

        private void RefreshLibraryUI()
        {
            if (libraryVariant == 0)
            {
                clue1Text.text = "CLUE 1:  \"Diagrams went back LAST.\"";
                clue2Text.text = "CLUE 2:  \"Atlas went back BEFORE Tables.\"";
            }
            else
            {
                clue1Text.text = "CLUE 1:  \"Tables came back LAST.\"";
                clue2Text.text = "CLUE 2:  \"Diagrams came back BEFORE Atlas.\"";
            }

            for (int i = 0; i < 3; i++)
            {
                string title = bookOrder[i];
                bookTexts[i].text = $"[{i + 1}]\n{title}";
                bookBgs[i].color = (selectedBookSlot == i)
                    ? new Color(0.95f, 0.72f, 0.18f)
                    : (title == "Atlas" ? new Color(0.18f, 0.42f, 0.68f) :
                       title == "Tables" ? new Color(0.24f, 0.54f, 0.36f) :
                                           new Color(0.58f, 0.28f, 0.38f));

                // Physical ink fragments along bottom edge join when books are in solution order!
                if (libraryVariant == 0)
                {
                    bookmarkFrags[i].text = title == "Atlas" ? "Triangles /" :
                                            title == "Tables" ? "3, 6, 12 /" : "24";
                }
                else
                {
                    bookmarkFrags[i].text = title == "Diagrams" ? "Quarter-" :
                                            title == "Atlas" ? "turn  =" : "90°";
                }
            }

            btnCheckBooks.gameObject.SetActive(!librarySolved);
            bool showBonus = librarySolved && !bonusTraceDone && !IsEarlyChimePassed();
            bonusTracePanel.SetActive(showBonus);
        }

        // ==================== UI BUILDER ====================

        private void BuildPuzzleUI()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject go = new GameObject("PrepPuzzle_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 82;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Backdrop (subtle ink scrim — keeps top-right clock readable!)
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            GameObject bg = new GameObject("Dim");
            bg.transform.SetParent(go.transform, false);
            RectTransform bRt = bg.AddComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = th.WithAlpha(th.ink, 0.62f);

            // Main Westwood Academy Scrapbook Cream & Brass Workbench Card!
            GameObject card = new GameObject("PuzzleCard");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(920f, 620f);
            Image cardBg = card.AddComponent<Image>();
            cardBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 16, 4);
            cardBg.type = Image.Type.Sliced;

            // Top Navy Header Bar
            GameObject topBar = new GameObject("TopNavyBar");
            topBar.transform.SetParent(card.transform, false);
            RectTransform trRt = topBar.AddComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.006f, 0.875f); trRt.anchorMax = new Vector2(0.994f, 0.992f);
            trRt.offsetMin = Vector2.zero; trRt.offsetMax = Vector2.zero;
            Image trImg = topBar.AddComponent<Image>(); trImg.color = AcademyUIArt.Navy; trImg.raycastTarget = false;

            // Live Real Prep Clock Header
            clockText = MakeTxt(topBar.transform, "Clock", th.displayFont, 24, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.08f), new Vector2(0.38f, 0.92f));
            chimeBadgeText = MakeTxt(topBar.transform, "Chime", th.uiFont, 17, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleRight, new Vector2(0.38f, 0.08f), new Vector2(0.84f, 0.92f));

            Button closeBtn = MakeBtn(topBar.transform, "CloseBtn", th.uiFont, AcademyUIArt.AlertRed,
                new Vector2(0.86f, 0.16f), new Vector2(0.975f, 0.84f), "CLOSE", out _);
            closeBtn.onClick.AddListener(Close);

            titleText = MakeTxt(card.transform, "Title", th.displayFont, 34, FontStyle.Bold, AcademyUIArt.Navy,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.79f), new Vector2(0.96f, 0.865f));
            subtitleText = MakeTxt(card.transform, "Sub", th.uiFont, 19, FontStyle.Bold, new Color(0.28f, 0.34f, 0.42f),
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.725f), new Vector2(0.95f, 0.79f));

            // --- BUILD BOTTLE SUBPANEL ---
            bottleRoot = new GameObject("BottleSubpanel");
            bottleRoot.transform.SetParent(card.transform, false);
            RectTransform brRt = bottleRoot.AddComponent<RectTransform>();
            brRt.anchorMin = new Vector2(0.05f, 0.05f); brRt.anchorMax = new Vector2(0.95f, 0.71f);
            brRt.offsetMin = Vector2.zero; brRt.offsetMax = Vector2.zero;

            bottlePatternTag = MakeTxt(bottleRoot.transform, "PatternTag", font, 17, FontStyle.Bold, new Color(0.14f, 0.38f, 0.56f),
                TextAnchor.MiddleCenter, new Vector2(0f, 0.88f), new Vector2(1f, 1f));

            bottleNotchText = MakeTxt(bottleRoot.transform, "Notches", th.displayFont, 28, FontStyle.Bold, AcademyUIArt.Navy,
                TextAnchor.MiddleCenter, new Vector2(0f, 0.72f), new Vector2(1f, 0.86f));

            // Illustrated Soda Bottle sprite on the left of the pressure gauge!
            Sprite bottleSp = AcademyUIArt.GetMinigameSprite("Prop_Bottle");
            if (bottleSp != null)
            {
                GameObject bIcon = new GameObject("IllustratedBottle");
                bIcon.transform.SetParent(bottleRoot.transform, false);
                RectTransform biRt = bIcon.AddComponent<RectTransform>();
                biRt.anchorMin = new Vector2(0.01f, 0.28f); biRt.anchorMax = new Vector2(0.17f, 0.86f);
                biRt.offsetMin = biRt.offsetMax = Vector2.zero;
                Image biImg = bIcon.AddComponent<Image>();
                biImg.sprite = bottleSp;
                biImg.preserveAspect = true;
                biImg.raycastTarget = false;
            }

            // Chamfered Navy & Brass Foam Pressure Tube
            GameObject neckBg = new GameObject("BottleNeck");
            neckBg.transform.SetParent(bottleRoot.transform, false);
            RectTransform nRt = neckBg.AddComponent<RectTransform>();
            nRt.anchorMin = new Vector2(bottleSp != null ? 0.19f : 0.12f, 0.44f); nRt.anchorMax = new Vector2(0.94f, 0.66f);
            nRt.offsetMin = Vector2.zero; nRt.offsetMax = Vector2.zero;
            Image nbImg = neckBg.AddComponent<Image>();
            nbImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 10, 3);
            nbImg.type = Image.Type.Sliced;

            GameObject fGO = new GameObject("FoamFill");
            fGO.transform.SetParent(neckBg.transform, false);
            RectTransform fRt = fGO.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.01f, 0.08f); fRt.anchorMax = new Vector2(0.99f, 0.92f);
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            foamFillImg = fGO.AddComponent<Image>();
            foamFillImg.sprite = GetWhiteSprite();
            foamFillImg.type = Image.Type.Filled;
            foamFillImg.fillMethod = Image.FillMethod.Horizontal;

            // Embossed Brass/Red Danger Line at 72%
            GameObject lineGO = new GameObject("EmbossedLine");
            lineGO.transform.SetParent(neckBg.transform, false);
            RectTransform lRt = lineGO.AddComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.72f, 0f); lRt.anchorMax = new Vector2(0.735f, 1f);
            lRt.offsetMin = Vector2.zero; lRt.offsetMax = Vector2.zero;
            lineGO.AddComponent<Image>().color = AcademyUIArt.AlertRed;

            MakeTxt(neckBg.transform, "GaugeLbl", font, 16, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = "FIZZ PRESSURE  —  VENT BEFORE FOAM HITS THE RED LINE";

            bottleStatusText = MakeTxt(bottleRoot.transform, "BottleStatus", font, 19, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.02f, 0.24f), new Vector2(0.98f, 0.42f));
            bottleStatusText.text = "Brace the bottle first, twist through 3 notches, and vent whenever the cap hisses.";

            btnBrace = MakeBtn(bottleRoot.transform, "BtnBrace", font, AcademyUIArt.Navy,
                new Vector2(0.04f, 0.02f), new Vector2(0.34f, 0.20f), "BRACE (Q)", out btnBraceBg);
            btnBrace.onClick.AddListener(OnClickBrace);

            btnTurn = MakeBtn(bottleRoot.transform, "BtnTurn", font, new Color(0.16f, 0.44f, 0.64f),
                new Vector2(0.36f, 0.02f), new Vector2(0.66f, 0.20f), "TWIST CAP (E)", out btnTurnBg);
            btnTurn.onClick.AddListener(OnClickTurn);

            btnVent = MakeBtn(bottleRoot.transform, "BtnVent", font, new Color(0.84f, 0.66f, 0.22f),
                new Vector2(0.68f, 0.02f), new Vector2(0.96f, 0.20f), "VENT HISS (SPACE)", out btnVentBg);
            btnVent.onClick.AddListener(OnClickVent);

            // --- BUILD LIBRARY SUBPANEL ---
            libraryRoot = new GameObject("LibrarySubpanel");
            libraryRoot.transform.SetParent(card.transform, false);
            RectTransform lrRt = libraryRoot.AddComponent<RectTransform>();
            lrRt.anchorMin = new Vector2(0.05f, 0.05f); lrRt.anchorMax = new Vector2(0.95f, 0.71f);
            lrRt.offsetMin = Vector2.zero; lrRt.offsetMax = Vector2.zero;

            // Two Pinned Cream Librarian Clue Cards
            GameObject c1 = new GameObject("Clue1");
            c1.transform.SetParent(libraryRoot.transform, false);
            RectTransform c1Rt = c1.AddComponent<RectTransform>();
            c1Rt.anchorMin = new Vector2(0.02f, 0.82f); c1Rt.anchorMax = new Vector2(0.49f, 0.98f);
            c1Rt.offsetMin = Vector2.zero; c1Rt.offsetMax = Vector2.zero;
            clue1Bg = c1.AddComponent<Image>();
            clue1Bg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 8, 2);
            clue1Bg.type = Image.Type.Sliced;
            clue1Text = MakeTxt(c1.transform, "T", font, 17, FontStyle.Bold, AcademyUIArt.PostItYellow, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            GameObject c2 = new GameObject("Clue2");
            c2.transform.SetParent(libraryRoot.transform, false);
            RectTransform c2Rt = c2.AddComponent<RectTransform>();
            c2Rt.anchorMin = new Vector2(0.51f, 0.82f); c2Rt.anchorMax = new Vector2(0.98f, 0.98f);
            c2Rt.offsetMin = Vector2.zero; c2Rt.offsetMax = Vector2.zero;
            clue2Bg = c2.AddComponent<Image>();
            clue2Bg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 8, 2);
            clue2Bg.type = Image.Type.Sliced;
            clue2Text = MakeTxt(c2.transform, "T", font, 17, FontStyle.Bold, AcademyUIArt.PostItYellow, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);

            // 3 Swappable Antique Book Sleeves + Torn Cream Bookmark Ink Fragments!
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                float x0 = 0.05f + i * 0.315f;
                GameObject bk = new GameObject($"BookSlot_{i}");
                bk.transform.SetParent(libraryRoot.transform, false);
                RectTransform bkRt = bk.AddComponent<RectTransform>();
                bkRt.anchorMin = new Vector2(x0, 0.34f); bkRt.anchorMax = new Vector2(x0 + 0.27f, 0.78f);
                bkRt.offsetMin = Vector2.zero; bkRt.offsetMax = Vector2.zero;
                bookBgs[i] = bk.AddComponent<Image>();
                bookBgs[i].sprite = AcademyUIArt.GetChamferedPanel(Color.white, AcademyUIArt.BrassGold, 8, 3);
                bookBgs[i].type = Image.Type.Sliced;
                bookButtons[i] = bk.AddComponent<Button>();
                bookButtons[i].targetGraphic = bookBgs[i];
                bookButtons[i].onClick.AddListener(() => OnClickBookSlot(slot));

                bookTexts[i] = MakeTxt(bk.transform, "Title", th.displayFont, 26, FontStyle.Bold, AcademyUIArt.PaperCream,
                    TextAnchor.MiddleCenter, new Vector2(0.05f, 0.28f), new Vector2(0.95f, 0.94f));

                GameObject frag = new GameObject("BookmarkEdge");
                frag.transform.SetParent(bk.transform, false);
                RectTransform frRt = frag.AddComponent<RectTransform>();
                frRt.anchorMin = new Vector2(0.04f, 0.04f); frRt.anchorMax = new Vector2(0.96f, 0.26f);
                frRt.offsetMin = Vector2.zero; frRt.offsetMax = Vector2.zero;
                frag.AddComponent<Image>().color = new Color(0.98f, 0.95f, 0.84f, 1f);
                bookmarkFrags[i] = MakeTxt(frag.transform, "Frag", font, 17, FontStyle.Bold, AcademyUIArt.Navy,
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            }

            libraryStatusText = MakeTxt(libraryRoot.transform, "LibStatus", font, 18, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.32f));
            libraryStatusText.text = "Click two books to swap their places, then check the alignment.";

            btnCheckBooks = MakeBtn(libraryRoot.transform, "CheckBooksBtn", font, new Color(0.18f, 0.56f, 0.36f),
                new Vector2(0.28f, 0.02f), new Vector2(0.72f, 0.16f), "CHECK ALIGNMENT", out _);
            btnCheckBooks.onClick.AddListener(OnClickCheckBooks);

            // Optional 4-second Bonus 2nd Trace Panel
            bonusTracePanel = new GameObject("BonusTracePanel");
            bonusTracePanel.transform.SetParent(libraryRoot.transform, false);
            RectTransform btRt = bonusTracePanel.AddComponent<RectTransform>();
            btRt.anchorMin = new Vector2(0.14f, 0.01f); btRt.anchorMax = new Vector2(0.86f, 0.17f);
            btRt.offsetMin = Vector2.zero; btRt.offsetMax = Vector2.zero;

            btnStartBonusTrace = MakeBtn(bonusTracePanel.transform, "BonusTraceBtn", font, AcademyUIArt.Navy,
                new Vector2(0f, 0.25f), new Vector2(1f, 1f), "TRACE BONUS SECOND CLUE (4s)", out _);
            btnStartBonusTrace.onClick.AddListener(OnClickStartBonusTrace);
            bonusTraceLabel = btnStartBonusTrace.GetComponentInChildren<Text>();

            GameObject btBg = new GameObject("BTFillBG");
            btBg.transform.SetParent(bonusTracePanel.transform, false);
            RectTransform btbRt = btBg.AddComponent<RectTransform>();
            btbRt.anchorMin = new Vector2(0f, 0f); btbRt.anchorMax = new Vector2(1f, 0.20f);
            btbRt.offsetMin = Vector2.zero; btbRt.offsetMax = Vector2.zero;
            btBg.AddComponent<Image>().color = new Color(0.10f, 0.17f, 0.28f, 0.25f);

            GameObject btF = new GameObject("BTFill");
            btF.transform.SetParent(btBg.transform, false);
            RectTransform btfRt = btF.AddComponent<RectTransform>();
            btfRt.anchorMin = Vector2.zero; btfRt.anchorMax = Vector2.one;
            btfRt.offsetMin = Vector2.zero; btfRt.offsetMax = Vector2.zero;
            bonusTraceFill = btF.AddComponent<Image>();
            bonusTraceFill.sprite = GetWhiteSprite();
            bonusTraceFill.color = AcademyUIArt.BrassGold;
            bonusTraceFill.type = Image.Type.Filled;
            bonusTraceFill.fillMethod = Image.FillMethod.Horizontal;
            bonusTraceFill.fillAmount = 0f;
            bonusTracePanel.SetActive(false);

            go.SetActive(false);
        }

        private static Sprite GetWhiteSprite()
        {
            if (whiteSprite != null) return whiteSprite;
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            t.Apply();
            whiteSprite = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            return whiteSprite;
        }

        private static Button MakeBtn(Transform parent, string name, Font font, Color col,
            Vector2 aMin, Vector2 aMax, string label, out Image bg)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            bg = go.AddComponent<Image>();
            bg.sprite = AcademyUIArt.GetRoundedPill(col, AcademyUIArt.BrassGold, 16, 2);
            bg.type = Image.Type.Sliced;
            Button b = go.AddComponent<Button>();
            b.targetGraphic = bg;
            MakeTxt(go.transform, "Txt", font, 19, FontStyle.Bold, AcademyUIArt.PaperCream, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = label;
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
            return t;
        }
    }
}
