using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    public enum MiniPuzzleKind
    {
        None,
        DeskPaperShuffle,   // 1. Physical Drag-to-Clear messy folders off oak desk blotter
        LoungeCoffeeHints,  // 2. Mouse-Scrub napkin wipe to clear 3 espresso puddles
        PerforatedNoteTear, // 3. Smooth vertical mouse trace-tear down spiral notebook seam
        LostPhoneSearch,    // 4. Hot/Cold wireless signal radar across 6 hiding pockets
        IceCreamScoop,      // 5. 3-Scoop swinging pendulum balance stack onto waffle cone
        PetSchoolCat,       // 6. 3 UNIQUE pet modes: Mochi (slow stroke), Shadow (treat match), Barnaby (small fast catch ring!)
        MixScienceUVInk     // 7. 3-Beaker hold-to-pour chemical ratio inside graduated glass flask
    }

    /// <summary>
    /// Helper for tactile click-and-drag papers on the Room 102 Teacher's Desk minigame.
    /// </summary>
    public class DraggableDeskPaper : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public int paperIndex;
        public Action<int> onCleared;
        public RectTransform deskBounds;

        private RectTransform rt;
        private Vector2 homePos;
        private bool cleared;
        private Vector2 dragOffset;

        private void Awake()
        {
            rt = GetComponent<RectTransform>();
        }

        public void ResetPaper(Vector2 pos, float rotZ)
        {
            if (rt == null) rt = GetComponent<RectTransform>();
            cleared = false;
            homePos = pos;
            rt.anchoredPosition = pos;
            rt.localRotation = Quaternion.Euler(0f, 0f, rotZ);
            rt.localScale = Vector3.one;
            gameObject.SetActive(true);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (cleared || deskBounds == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(deskBounds, eventData.position, eventData.pressEventCamera, out Vector2 local);
            dragOffset = rt.anchoredPosition - local;
            rt.SetAsLastSibling();
            AudioManager.Instance?.PlayPaperRustle();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (cleared || deskBounds == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(deskBounds, eventData.position, eventData.pressEventCamera, out Vector2 local);
            rt.anchoredPosition = local + dragOffset;
            if (Vector2.Distance(rt.anchoredPosition, homePos) >= 155f)
            {
                cleared = true;
                gameObject.SetActive(false);
                onCleared?.Invoke(paperIndex);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (cleared) return;
            if (Vector2.Distance(rt.anchoredPosition, homePos) >= 115f)
            {
                cleared = true;
                gameObject.SetActive(false);
                onCleared?.Invoke(paperIndex);
            }
            else
            {
                rt.anchoredPosition = homePos;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // Quick-fling accessibility if player clicks sharply without dragging
            if (cleared || eventData.dragging) return;
            cleared = true;
            gameObject.SetActive(false);
            onCleared?.Invoke(paperIndex);
        }
    }

    /// <summary>
    /// Helper for press-and-hold chemical dropper buttons in Science Lab UV Ink minigame.
    /// </summary>
    public class HoldDropperButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsHeld { get; private set; }
        public void OnPointerDown(PointerEventData eventData) => IsHeld = true;
        public void OnPointerUp(PointerEventData eventData)   => IsHeld = false;
        public void OnPointerExit(PointerEventData eventData) => IsHeld = false;
        public void ResetHold() => IsHeld = false;
    }

    /// <summary>
    /// Completely Redesigned Westwood Academy Scrapbook Minigame Suite:
    /// ZERO repetitive generic timing bars — EVERY Prep & Pet activity has its own tactile mechanic,
    /// custom Academy paper/wood/brass visual styling, and clean natural AAA story feedback!
    /// </summary>
    public class InteractiveCheatMiniUI : MonoBehaviour
    {
        public static InteractiveCheatMiniUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private RectTransform mainCardRt;
        private Text headerBadgeText;
        private Text instructionText;
        private Text feedbackText;

        private MiniPuzzleKind activeKind = MiniPuzzleKind.None;
        private Action onSuccess;
        private string activePetName = "Mochi";

        // ===================== 1. DESK DRAG-TO-CLEAR =====================
        private GameObject deskRoot;
        private RectTransform deskSurfaceRt;
        private readonly DraggableDeskPaper[] deskPapers = new DraggableDeskPaper[3];
        private Button examSlipBtn;
        private Image examSlipBg;
        private Text examSlipTxt;
        private int deskClearedCount;

        // ===================== 2. COFFEE NAPKIN SCRUB =====================
        private GameObject coffeeRoot;
        private RectTransform coffeePadRt;
        private readonly RectTransform[] stainRts = new RectTransform[3];
        private readonly Image[] stainImgs = new Image[3];
        private readonly Text[] stainHintTxts = new Text[3];
        private readonly float[] stainCleanProgress = new float[3];
        private RectTransform napkinCursorRt;
        private Vector2 lastMousePos;

        // ===================== 3. SPIRAL NOTEBOOK TRACE-TEAR =====================
        private GameObject tearRoot;
        private RectTransform tearSeamRt;
        private RectTransform tearHandleRt;
        private Image tearProgressBar;
        private Image tearSeamGlow;
        private float tearProgress;
        private float tearDriftX;
        private bool isTracingTear;

        // ===================== 4. SCIENCE LAB 3-BEAKER POUR =====================
        private GameObject uvRoot;
        private readonly Image[] uvLayerFills = new Image[3];
        private readonly float[] uvLayerValues = new float[3];
        private readonly HoldDropperButton[] uvDroppers = new HoldDropperButton[3];
        private readonly Image[] uvDropperBgs = new Image[3];
        private int uvActiveStage;
        private bool uvOverfilled;

        // ===================== 5. ICE CREAM PENDULUM STACK =====================
        private GameObject iceRoot;
        private RectTransform iceStageRt;
        private RectTransform iceSwingerRt;
        private Image iceSwingerImg;
        private readonly RectTransform[] iceStackedScoops = new RectTransform[3];
        private readonly Image[] iceStackedImgs = new Image[3];
        private int iceScoopsLanded;
        private float iceSwingPhase;
        private float iceStackCenterX;
        private bool iceDropping;
        private float iceDropX;
        private float iceDropY;

        // ===================== 6. LOST PHONE SIGNAL RADAR =====================
        private GameObject radarRoot;
        private RectTransform radarAreaRt;
        private readonly Button[] radarPocketBtns = new Button[6];
        private readonly RectTransform[] radarPocketRts = new RectTransform[6];
        private readonly Image[] radarPocketBgs = new Image[6];
        private readonly Image[] radarSignalBars = new Image[4];
        private RectTransform radarRingRt;
        private Image radarRingImg;
        private int radarHiddenPocket;
        private float radarPulseTimer;

        // ===================== 7. THREE DIFFERENT PET MINIGAMES =====================
        private GameObject petRoot;
        private Text petBadgeTitle;
        private Image petMeterFill;
        // Mode 7A: Mochi (Gentle Back-Stroke — wide soft pink stroke path!)
        private GameObject mochiModeObj;
        private RectTransform mochiZoneRt;
        private float mochiPurrProgress;
        private float mochiStartleCooldown;
        // Mode 7B: Shadow (Picky Cat — Sniff & Treat Bowl Match!)
        private GameObject shadowModeObj;
        private Text shadowCravingText;
        private readonly Button[] shadowBowlBtns = new Button[3];
        private readonly Image[] shadowBowlBgs = new Image[3];
        private int shadowWantedBowl;
        private int shadowRoundsDone;
        // Mode 7C: Barnaby (Hyper Dog — Small Fast Golden Catch Ring!)
        private GameObject barnabyModeObj;
        private RectTransform barnabyTreatRt;
        private RectTransform barnabyRingRt;
        private float barnabyTreatPhase;
        private float barnabyRingCenter;
        private int barnabyCatches;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildAllAcademyMinigamesUI();
        }

        public void Open(MiniPuzzleKind kind, Action onCompleted, string extraLabel = "")
        {
            activeKind = kind;
            onSuccess = onCompleted;
            activePetName = string.IsNullOrEmpty(extraLabel) ? "Mochi" : extraLabel;
            IsOpen = true;

            HideAllPanels();
            feedbackText.text = "";

            switch (kind)
            {
                case MiniPuzzleKind.DeskPaperShuffle:   OpenDeskDrag(); break;
                case MiniPuzzleKind.LoungeCoffeeHints:  OpenCoffeeWipe(); break;
                case MiniPuzzleKind.PerforatedNoteTear: OpenNotebookTear(); break;
                case MiniPuzzleKind.MixScienceUVInk:    OpenScienceUVPour(); break;
                case MiniPuzzleKind.IceCreamScoop:      OpenIceCreamStack(); break;
                case MiniPuzzleKind.LostPhoneSearch:    OpenPhoneRadar(); break;
                case MiniPuzzleKind.PetSchoolCat:       OpenUniquePetMode(); break;
            }

            canvas.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (Mouse.current != null) lastMousePos = Mouse.current.position.ReadValue();
            AudioManager.Instance?.PlayDialogueBlip();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            activeKind = MiniPuzzleKind.None;
            isTracingTear = false;
            for (int i = 0; i < 3; i++) uvDroppers[i]?.ResetHold();
            canvas.gameObject.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void CompleteSuccess()
        {
            Action cb = onSuccess;
            Close();
            cb?.Invoke();
        }

        private void HideAllPanels()
        {
            deskRoot.SetActive(false);
            coffeeRoot.SetActive(false);
            tearRoot.SetActive(false);
            uvRoot.SetActive(false);
            iceRoot.SetActive(false);
            radarRoot.SetActive(false);
            petRoot.SetActive(false);
        }

        // ==================== MODE 1: DRAG DESK CLUTTER ====================
        private void OpenDeskDrag()
        {
            deskRoot.SetActive(true);
            headerBadgeText.text = "MS. NAIR'S DESK";
            instructionText.text = "Drag the messy papers off the desk mat to uncover today's exam slip.";
            deskClearedCount = 0;

            Vector2[] homes = { new Vector2(-85f, 24f), new Vector2(58f, -14f), new Vector2(-12f, -38f) };
            float[] rots = { -9f, 7f, -4f };
            for (int i = 0; i < 3; i++)
                deskPapers[i].ResetPaper(homes[i], rots[i]);

            examSlipBtn.interactable = false;
            examSlipBg.color = new Color(0.86f, 0.82f, 0.72f, 0.65f);
            examSlipTxt.text = "COVERED BY PAPERS";
        }

        private void OnDeskPaperCleared(int idx)
        {
            deskClearedCount++;
            AudioManager.Instance?.PlayPaperRustle();
            if (deskClearedCount >= 3)
            {
                examSlipBtn.interactable = true;
                examSlipBg.color = AcademyUIArt.PaperCream;
                examSlipTxt.text = "CONFIDENTIAL EXAM SLIP\nClick to read today's subject";
                feedbackText.text = "There it is! Click the stamped Exam Slip.";
                AudioManager.Instance?.PlayPickupSuccess();
            }
            else
            {
                feedbackText.text = $"Cleared {deskClearedCount} of 3 messy folders...";
            }
        }

        // ==================== MODE 2: NAPKIN SCRUB COFFEE STAINS ====================
        private void OpenCoffeeWipe()
        {
            coffeeRoot.SetActive(true);
            headerBadgeText.text = "FACULTY NOTEPAD";
            instructionText.text = "Hold left click and scrub back and forth across each coffee stain to read the notes.";
            string[] previews = { "Checking margin note...", "Checking formula tip...", "Checking question hint..." };
            for (int i = 0; i < 3; i++)
            {
                stainCleanProgress[i] = 0f;
                stainImgs[i].color = new Color(0.32f, 0.19f, 0.10f, 0.96f);
                stainRts[i].localScale = Vector3.one;
                stainHintTxts[i].text = previews[i];
                stainHintTxts[i].color = new Color(0.10f, 0.17f, 0.28f, 0.25f);
            }
        }

        // ==================== MODE 3: PERFORATED NOTEBOOK TRACE-TEAR ====================
        private void OpenNotebookTear()
        {
            tearRoot.SetActive(true);
            headerBadgeText.text = "REVISION NOTEBOOK";
            instructionText.text = "Hold left click and trace down the glowing dotted seam without straying into the red margins.";
            tearProgress = 0f;
            tearDriftX = 0f;
            isTracingTear = false;
            tearProgressBar.fillAmount = 0f;
            tearHandleRt.anchoredPosition = new Vector2(0f, 150f);
        }

        // ==================== MODE 4: SCIENCE LAB 3-BEAKER POUR ====================
        private void OpenScienceUVPour()
        {
            uvRoot.SetActive(true);
            headerBadgeText.text = "SCIENCE LAB BEAKER";
            instructionText.text = "Hold buttons 1, 2, and 3 in order to pour each reagent right up to the glowing brass line.";
            uvActiveStage = 0;
            uvOverfilled = false;
            for (int i = 0; i < 3; i++)
            {
                uvLayerValues[i] = 0f;
                uvLayerFills[i].fillAmount = 0f;
                uvDroppers[i].ResetHold();
            }
            RefreshUVDropperHighlights();
        }

        private void RefreshUVDropperHighlights()
        {
            Color[] baseCols = { new Color(0.18f, 0.68f, 0.88f), new Color(0.56f, 0.82f, 0.94f), AcademyUIArt.BrassGold };
            for (int i = 0; i < 3; i++)
            {
                uvDropperBgs[i].color = i == uvActiveStage ? baseCols[i]
                    : (i < uvActiveStage ? new Color(0.20f, 0.56f, 0.36f) : new Color(0.20f, 0.25f, 0.34f));
            }
        }

        // ==================== MODE 5: ICE CREAM PENDULUM BALANCE STACK ====================
        private void OpenIceCreamStack()
        {
            iceRoot.SetActive(true);
            headerBadgeText.text = "WESTWOOD CANTEEN";
            instructionText.text = "Press SPACE or click DROP SCOOP to stack all three swinging scoops cleanly onto the cone.";
            iceScoopsLanded = 0;
            iceSwingPhase = 0f;
            iceStackCenterX = 0f;
            iceDropping = false;
            Color[] flavors = { new Color(0.98f, 0.94f, 0.82f), new Color(0.96f, 0.64f, 0.72f), new Color(0.64f, 0.92f, 0.76f) };
            for (int i = 0; i < 3; i++)
            {
                iceStackedScoops[i].gameObject.SetActive(false);
                iceStackedImgs[i].color = flavors[i];
            }
            iceSwingerImg.color = flavors[0];
            iceSwingerRt.anchoredPosition = new Vector2(0f, 130f);
        }

        // ==================== MODE 6: LOST PHONE SIGNAL RADAR ====================
        private void OpenPhoneRadar()
        {
            radarRoot.SetActive(true);
            headerBadgeText.text = "SIGNAL RADAR SEARCH";
            instructionText.text = "Move your cursor across the hiding spots. Watch the signal bars spike, then click the ringing phone!";
            radarHiddenPocket = UnityEngine.Random.Range(0, 6);
            radarPulseTimer = 0f;
            for (int i = 0; i < 6; i++)
            {
                radarPocketBtns[i].interactable = true;
                radarPocketBgs[i].color = AcademyUIArt.Navy;
            }
        }

        // ==================== MODE 7: THREE COMPLETELY DIFFERENT PET MECHANICS ====================
        private void OpenUniquePetMode()
        {
            petRoot.SetActive(true);
            mochiModeObj.SetActive(false);
            shadowModeObj.SetActive(false);
            barnabyModeObj.SetActive(false);
            petMeterFill.fillAmount = 0f;

            string lower = (activePetName ?? "").ToLowerInvariant();
            if (lower.Contains("barnaby"))
            {
                // BARNABY (Playful Dog): Small, snappy golden treat-catch ring!
                headerBadgeText.text = "BARNABY THE OFFICE DOG";
                instructionText.text = "Barnaby is super energetic! Press SPACE or click when the biscuit crosses the small golden ring.";
                petBadgeTitle.text = "BARNABY  —  TREAT CATCH (SMALL FAST RING)";
                barnabyModeObj.SetActive(true);
                barnabyCatches = 0;
                barnabyTreatPhase = 0f;
                barnabyRingCenter = 0.55f;
                barnabyRingRt.anchorMin = new Vector2(barnabyRingCenter - 0.085f, 0.25f);
                barnabyRingRt.anchorMax = new Vector2(barnabyRingCenter + 0.085f, 0.75f);
                barnabyRingRt.offsetMin = Vector2.zero;
                barnabyRingRt.offsetMax = Vector2.zero;
            }
            else if (lower.Contains("shadow"))
            {
                // SHADOW (Picky Library Cat): Sniff & match her favorite treat bowl!
                headerBadgeText.text = "SHADOW THE LIBRARY CAT";
                instructionText.text = "Shadow is picky! Watch which flavor she sniffs for, then click the matching ceramic bowl.";
                petBadgeTitle.text = "SHADOW  —  SNIFF & TREAT MATCH";
                shadowModeObj.SetActive(true);
                shadowRoundsDone = 0;
                PickNextShadowCraving();
            }
            else
            {
                // MOCHI (Shy Lounge Cat): Wide, cozy, gentle mouse back-stroke!
                headerBadgeText.text = "MOCHI THE LOUNGE CAT";
                instructionText.text = "Move your cursor gently back and forth inside the wide pink stroke band to make Mochi purr.";
                petBadgeTitle.text = "MOCHI  —  GENTLE BACK-STROKE (WIDE COZY ZONE)";
                mochiModeObj.SetActive(true);
                mochiPurrProgress = 0f;
                mochiStartleCooldown = 0f;
            }
        }

        private void PickNextShadowCraving()
        {
            shadowWantedBowl = UnityEngine.Random.Range(0, 3);
            string[] hints =
            {
                "Shadow twitches her whiskers toward the pink SALMON dish...",
                "Shadow licks her lips eyeing the golden TUNA flakes...",
                "Shadow pads softly toward the crispy SARDINE bowl..."
            };
            shadowCravingText.text = hints[shadowWantedBowl];
            for (int i = 0; i < 3; i++)
                shadowBowlBgs[i].color = i == shadowWantedBowl ? new Color(0.98f, 0.90f, 0.62f) : AcademyUIArt.PaperCream;
        }

        private void OnClickShadowBowl(int idx)
        {
            if (!IsOpen || activeKind != MiniPuzzleKind.PetSchoolCat) return;
            if (idx == shadowWantedBowl)
            {
                shadowRoundsDone++;
                petMeterFill.fillAmount = shadowRoundsDone / 2f;
                AudioManager.Instance?.PlayCatMeow();
                feedbackText.text = shadowRoundsDone >= 2 ? "Shadow purrs happily!" : "She loved that treat! One more bowl...";
                if (shadowRoundsDone >= 2) CompleteSuccess();
                else PickNextShadowCraving();
            }
            else
            {
                AudioManager.Instance?.PlayDialogueBlip();
                feedbackText.text = "Shadow sniffs and turns away — try the dish she is eyeing!";
            }
        }

        // ==================== LIVE PER-FRAME UPDATES ====================

        private void Update()
        {
            if (!IsOpen) return;

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            Vector2 curMouse = mouse != null ? mouse.position.ReadValue() : lastMousePos;
            Vector2 mouseDelta = curMouse - lastMousePos;
            lastMousePos = curMouse;
            float dt = Time.deltaTime;

            switch (activeKind)
            {
                case MiniPuzzleKind.LoungeCoffeeHints:  UpdateCoffeeScrub(mouse, curMouse, mouseDelta); break;
                case MiniPuzzleKind.PerforatedNoteTear: UpdateNotebookTear(kb, mouse, curMouse, dt); break;
                case MiniPuzzleKind.MixScienceUVInk:    UpdateScienceUVPour(kb, dt); break;
                case MiniPuzzleKind.IceCreamScoop:      UpdateIceCreamStack(kb, dt); break;
                case MiniPuzzleKind.LostPhoneSearch:    UpdatePhoneRadar(curMouse, dt); break;
                case MiniPuzzleKind.PetSchoolCat:       UpdateUniquePetMode(kb, mouse, curMouse, mouseDelta, dt); break;
            }
        }

        private void UpdateCoffeeScrub(Mouse mouse, Vector2 curMouse, Vector2 delta)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(coffeePadRt, curMouse, null, out Vector2 local))
                napkinCursorRt.anchoredPosition = local;

            bool holding = mouse != null && mouse.leftButton.isPressed;
            float speed = delta.magnitude;
            if (holding && speed > 1.5f)
            {
                int cleanedAll = 0;
                string[] revealed = { "Hint 1: Watch the first word!", "Hint 2: Avoid the decoy middle!", "Hint 3: Check the back of your notes!" };
                for (int i = 0; i < 3; i++)
                {
                    if (stainCleanProgress[i] >= 1f) { cleanedAll++; continue; }
                    if (Vector2.Distance(local, stainRts[i].anchoredPosition) <= 88f)
                    {
                        stainCleanProgress[i] = Mathf.Clamp01(stainCleanProgress[i] + speed / 340f);
                        float rem = 1f - stainCleanProgress[i];
                        stainImgs[i].color = new Color(0.32f, 0.19f, 0.10f, rem * 0.96f);
                        stainRts[i].localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, rem);
                        stainHintTxts[i].color = new Color(0.10f, 0.17f, 0.28f, Mathf.Lerp(0.25f, 1f, stainCleanProgress[i]));
                        if (stainCleanProgress[i] >= 1f)
                        {
                            stainHintTxts[i].text = revealed[i];
                            AudioManager.Instance?.PlayPickupSuccess();
                            cleanedAll++;
                        }
                    }
                }
                feedbackText.text = cleanedAll >= 3 ? "All three notes revealed!" : $"Scrubbing stains... {cleanedAll} of 3 clean";
                if (cleanedAll >= 3) CompleteSuccess();
            }
        }

        private void UpdateNotebookTear(Keyboard kb, Mouse mouse, Vector2 curMouse, float dt)
        {
            // Mouse trace down vertical seam OR steady [S] / DownArrow key hold!
            bool keyTrace = kb != null && (kb.sKey.isPressed || kb.downArrowKey.isPressed || kb.spaceKey.isPressed);
            if (mouse != null && mouse.leftButton.isPressed)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(tearSeamRt, curMouse, null, out Vector2 loc))
                {
                    // Seam height runs +150 (top) down to -150 (bottom)
                    float targetProg = Mathf.InverseLerp(150f, -150f, loc.y);
                    bool insideSeam = Mathf.Abs(loc.x) <= 56f;
                    if (insideSeam && targetProg > tearProgress - 0.05f)
                    {
                        isTracingTear = true;
                        float step = Mathf.Min(targetProg - tearProgress, dt * 1.35f);
                        if (step > 0.002f)
                        {
                            tearProgress = Mathf.Clamp01(tearProgress + step);
                            tearSeamGlow.color = AcademyUIArt.PostItYellow;
                            feedbackText.text = "Steady hands... tearing cleanly down the seam!";
                        }
                    }
                    else if (!insideSeam && isTracingTear)
                    {
                        tearSeamGlow.color = AcademyUIArt.AlertRed;
                        feedbackText.text = "Careful! Stay inside the golden dotted seam!";
                    }
                }
            }
            else if (keyTrace)
            {
                tearDriftX += Mathf.Sin(Time.time * 4.5f) * dt * 0.45f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) tearDriftX -= dt * 1.1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) tearDriftX += dt * 1.1f;
                tearDriftX = Mathf.Clamp(tearDriftX, -1f, 1f);
                if (Mathf.Abs(tearDriftX) < 0.55f)
                {
                    tearProgress = Mathf.Clamp01(tearProgress + dt * 0.48f);
                    tearSeamGlow.color = AcademyUIArt.PostItYellow;
                    feedbackText.text = "Tearing smoothly...";
                }
                else
                {
                    tearSeamGlow.color = AcademyUIArt.AlertRed;
                    feedbackText.text = "Steer back to center with A / D!";
                }
            }

            tearProgressBar.fillAmount = tearProgress;
            tearHandleRt.anchoredPosition = new Vector2(tearDriftX * 42f, Mathf.Lerp(150f, -150f, tearProgress));

            if (tearProgress >= 0.96f)
            {
                AudioManager.Instance?.PlayPageRip();
                CompleteSuccess();
            }
        }

        private void UpdateScienceUVPour(Keyboard kb, float dt)
        {
            if (uvOverfilled) return;

            bool holding = uvDroppers[uvActiveStage].IsHeld ||
                (kb != null && ((uvActiveStage == 0 && (kb.digit1Key.isPressed || kb.spaceKey.isPressed)) ||
                                (uvActiveStage == 1 && (kb.digit2Key.isPressed || kb.spaceKey.isPressed)) ||
                                (uvActiveStage == 2 && (kb.digit3Key.isPressed || kb.spaceKey.isPressed))));

            if (holding)
            {
                uvLayerValues[uvActiveStage] += dt * 0.62f;
                uvLayerFills[uvActiveStage].fillAmount = Mathf.Clamp01(uvLayerValues[uvActiveStage]);

                if (uvLayerValues[uvActiveStage] > 1.04f)
                {
                    uvOverfilled = true;
                    uvLayerValues[uvActiveStage] = 0f;
                    uvLayerFills[uvActiveStage].fillAmount = 0f;
                    AudioManager.Instance?.PlayTeacherAlert();
                    feedbackText.text = "Overfilled! Layer fizzed out — pour carefully up to the gold line!";
                    Invoke(nameof(ClearUVOverfill), 0.75f);
                }
                else if (uvLayerValues[uvActiveStage] >= 0.76f)
                {
                    feedbackText.text = "Perfect level! Release now to lock the reagent!";
                }
                else
                {
                    feedbackText.text = "Pouring reagent... stop inside the brass line!";
                }
            }
            else if (uvLayerValues[uvActiveStage] >= 0.74f && uvLayerValues[uvActiveStage] <= 1.04f)
            {
                uvLayerValues[uvActiveStage] = 0.88f;
                uvLayerFills[uvActiveStage].fillAmount = 0.88f;
                uvActiveStage++;
                AudioManager.Instance?.PlayPickupSuccess();
                if (uvActiveStage >= 3)
                {
                    CompleteSuccess();
                }
                else
                {
                    RefreshUVDropperHighlights();
                    feedbackText.text = $"Reagent locked! Now pour Dropper {uvActiveStage + 1}.";
                }
            }
        }

        private void ClearUVOverfill() => uvOverfilled = false;

        private void UpdateIceCreamStack(Keyboard kb, float dt)
        {
            if (!iceDropping)
            {
                float speed = 2.0f + iceScoopsLanded * 0.75f;
                iceSwingPhase += dt * speed;
                float swingX = Mathf.Sin(iceSwingPhase) * 210f;
                iceSwingerRt.anchoredPosition = new Vector2(swingX, 130f);

                if (kb != null && kb.spaceKey.wasPressedThisFrame)
                    DropCurrentScoop();
            }
            else
            {
                iceDropY -= dt * 620f;
                float targetY = -75f + iceScoopsLanded * 48f;
                iceSwingerRt.anchoredPosition = new Vector2(iceDropX, iceDropY);
                if (iceDropY <= targetY)
                {
                    iceDropping = false;
                    float tolerance = 64f - iceScoopsLanded * 8f;
                    if (Mathf.Abs(iceDropX - iceStackCenterX) <= tolerance)
                    {
                        iceStackedScoops[iceScoopsLanded].gameObject.SetActive(true);
                        iceStackedScoops[iceScoopsLanded].anchoredPosition = new Vector2(iceDropX, targetY);
                        iceStackCenterX = Mathf.Lerp(iceStackCenterX, iceDropX, 0.55f);
                        iceScoopsLanded++;
                        AudioManager.Instance?.PlayPickupSuccess();
                        feedbackText.text = iceScoopsLanded >= 3 ? "Triple-scoop masterpiece!" : $"Nice catch! Stack scoop {iceScoopsLanded + 1} of 3!";
                        if (iceScoopsLanded >= 3)
                        {
                            CompleteSuccess();
                            return;
                        }
                        Color[] flavors = { new Color(0.98f, 0.94f, 0.82f), new Color(0.96f, 0.64f, 0.72f), new Color(0.64f, 0.92f, 0.76f) };
                        iceSwingerImg.color = flavors[iceScoopsLanded];
                    }
                    else
                    {
                        AudioManager.Instance?.PlayTeacherAlert();
                        feedbackText.text = "Splat! Missed the cone — time your drop right over the center!";
                    }
                }
            }
        }

        private void DropCurrentScoop()
        {
            if (iceDropping || !IsOpen || activeKind != MiniPuzzleKind.IceCreamScoop) return;
            iceDropping = true;
            iceDropX = iceSwingerRt.anchoredPosition.x;
            iceDropY = 130f;
            AudioManager.Instance?.PlayDialogueBlip();
        }

        private void UpdatePhoneRadar(Vector2 curMouse, float dt)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(radarAreaRt, curMouse, null, out Vector2 loc))
                return;

            radarRingRt.anchoredPosition = loc;
            Vector2 targetPos = radarPocketRts[radarHiddenPocket].anchoredPosition;
            float dist = Vector2.Distance(loc, targetPos);
            float closeness = Mathf.Clamp01(1f - dist / 460f);

            int bars = closeness > 0.82f ? 4 : (closeness > 0.58f ? 3 : (closeness > 0.34f ? 2 : 1));
            for (int i = 0; i < 4; i++)
                radarSignalBars[i].color = i < bars
                    ? (bars >= 4 ? AcademyUIArt.PostItYellow : new Color(0.32f, 0.82f, 0.58f))
                    : new Color(0.24f, 0.30f, 0.38f, 0.5f);

            float pulseFreq = Mathf.Lerp(2.2f, 11f, closeness);
            float s = 0.85f + Mathf.Sin(Time.time * pulseFreq) * 0.25f;
            radarRingRt.localScale = Vector3.one * s;
            radarRingImg.color = bars >= 4 ? AcademyUIArt.PostItYellow : new Color(0.35f, 0.80f, 0.94f, 0.65f);

            radarPulseTimer -= dt;
            if (bars >= 4 && radarPulseTimer <= 0f)
            {
                radarPulseTimer = 0.48f;
                AudioManager.Instance?.PlayPhoneRing(0.30f);
                feedbackText.text = "Strong vibration right here! Click this pocket!";
            }
            else if (bars == 3)
            {
                feedbackText.text = "Getting warmer... signal is rising!";
            }
            else if (bars <= 2)
            {
                feedbackText.text = "Weak signal... sweep across the other pockets.";
            }
        }

        private void OnClickRadarPocket(int idx)
        {
            if (!IsOpen || activeKind != MiniPuzzleKind.LostPhoneSearch) return;
            if (idx == radarHiddenPocket)
            {
                radarPocketBgs[idx].color = new Color(0.22f, 0.64f, 0.40f);
                AudioManager.Instance?.PlayPickupSuccess();
                CompleteSuccess();
            }
            else
            {
                radarPocketBtns[idx].interactable = false;
                radarPocketBgs[idx].color = new Color(0.22f, 0.24f, 0.28f, 0.55f);
                AudioManager.Instance?.PlayDialogueBlip();
                feedbackText.text = "Empty pocket — follow the 4-bar golden signal!";
            }
        }

        private void UpdateUniquePetMode(Keyboard kb, Mouse mouse, Vector2 curMouse, Vector2 delta, float dt)
        {
            if (mochiModeObj.activeSelf)
            {
                if (mochiStartleCooldown > 0f) mochiStartleCooldown -= dt;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(mochiZoneRt, curMouse, null, out Vector2 loc))
                {
                    bool inside = Mathf.Abs(loc.x) <= 220f && Mathf.Abs(loc.y) <= 75f;
                    float speed = delta.magnitude / Mathf.Max(0.004f, dt);
                    if (inside && speed > 40f)
                    {
                        if (speed > 1750f)
                        {
                            if (mochiStartleCooldown <= 0f)
                            {
                                mochiStartleCooldown = 0.8f;
                                AudioManager.Instance?.PlayDialogueBlip();
                                feedbackText.text = "Too fast! Stroke Mochi slowly and gently.";
                            }
                        }
                        else
                        {
                            mochiPurrProgress = Mathf.Clamp01(mochiPurrProgress + dt * 0.44f);
                            petMeterFill.fillAmount = mochiPurrProgress;
                            feedbackText.text = "Mochi closes her eyes and purrs softly...";
                            if (mochiPurrProgress >= 1f)
                            {
                                AudioManager.Instance?.PlayCatMeow();
                                CompleteSuccess();
                            }
                        }
                    }
                }
            }
            else if (barnabyModeObj.activeSelf)
            {
                barnabyTreatPhase += dt * (2.6f + barnabyCatches * 0.65f);
                float pos01 = 0.5f + Mathf.Sin(barnabyTreatPhase) * 0.44f;
                float arcY = Mathf.Abs(Mathf.Cos(barnabyTreatPhase)) * 52f;
                barnabyTreatRt.anchorMin = new Vector2(pos01, 0.5f);
                barnabyTreatRt.anchorMax = new Vector2(pos01, 0.5f);
                barnabyTreatRt.anchoredPosition = new Vector2(0f, arcY - 12f);

                bool pressed = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) ||
                               (mouse != null && mouse.leftButton.wasPressedThisFrame);
                if (pressed)
                {
                    if (Mathf.Abs(pos01 - barnabyRingCenter) <= 0.095f)
                    {
                        barnabyCatches++;
                        petMeterFill.fillAmount = barnabyCatches / 2f;
                        AudioManager.Instance?.PlayDogBark();
                        if (barnabyCatches >= 2)
                        {
                            CompleteSuccess();
                            return;
                        }
                        barnabyRingCenter = barnabyRingCenter > 0.5f ? 0.36f : 0.66f;
                        barnabyRingRt.anchorMin = new Vector2(barnabyRingCenter - 0.080f, 0.25f);
                        barnabyRingRt.anchorMax = new Vector2(barnabyRingCenter + 0.080f, 0.75f);
                        barnabyRingRt.offsetMin = Vector2.zero;
                        barnabyRingRt.offsetMax = Vector2.zero;
                        feedbackText.text = "Good boy! One more snappy catch!";
                    }
                    else
                    {
                        AudioManager.Instance?.PlayTeacherAlert();
                        feedbackText.text = "Too eager! Wait for the treat to hit the small golden ring!";
                    }
                }
            }
        }

        // ==================== BUILD WESTWOOD ACADEMY SCRAPBOOK UI ====================

        private void BuildAllAcademyMinigamesUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            Font disp = th.displayFont != null ? th.displayFont : th.uiFont;
            Font ui   = th.uiFont;

            GameObject go = new GameObject("InteractiveMiniPuzzle_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 84;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Warm dark navy backdrop wash
            GameObject dim = new GameObject("Dim");
            dim.transform.SetParent(go.transform, false);
            Stretch(dim);
            dim.AddComponent<Image>().color = new Color(0.05f, 0.09f, 0.16f, 0.78f);

            // Westwood Academy Scrapbook Frame (Chamfered Navy + Brass Gold Outer Border!)
            GameObject card = new GameObject("AcademyWorkbenchCard");
            card.transform.SetParent(go.transform, false);
            mainCardRt = card.AddComponent<RectTransform>();
            mainCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            mainCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            mainCardRt.sizeDelta = new Vector2(960f, 620f);
            Image cardImg = card.AddComponent<Image>();
            cardImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 16, 4);
            cardImg.type = Image.Type.Sliced;

            // Top Navy Header Bar
            GameObject topBar = new GameObject("TopNavyBar");
            topBar.transform.SetParent(card.transform, false);
            RectTransform tbRt = topBar.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0.006f, 0.855f); tbRt.anchorMax = new Vector2(0.994f, 0.992f);
            tbRt.offsetMin = Vector2.zero; tbRt.offsetMax = Vector2.zero;
            topBar.AddComponent<Image>().color = AcademyUIArt.Navy;

            // Overlapping Yellow Masking-Tape Title Pill
            GameObject tape = new GameObject("YellowTitleTape");
            tape.transform.SetParent(card.transform, false);
            RectTransform tpRt = tape.AddComponent<RectTransform>();
            tpRt.anchorMin = new Vector2(0.04f, 0.895f); tpRt.anchorMax = new Vector2(0.54f, 1.025f);
            tpRt.offsetMin = Vector2.zero; tpRt.offsetMax = Vector2.zero;
            tpRt.localRotation = Quaternion.Euler(0f, 0f, -1.2f);
            Image tpImg = tape.AddComponent<Image>();
            tpImg.sprite = AcademyUIArt.GetTornPaper(AcademyUIArt.PostItYellow, AcademyUIArt.BrassGold, 17);

            headerBadgeText = MakeTxt(tape.transform, "HeaderBadge", disp, 30, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));

            Button closeBtn = MakePillBtn(topBar.transform, "CloseBtn", ui, AcademyUIArt.AlertRed, AcademyUIArt.PaperCream,
                new Vector2(0.86f, 0.18f), new Vector2(0.975f, 0.82f), "CLOSE");
            closeBtn.onClick.AddListener(Close);

            instructionText = MakeTxt(card.transform, "Instruction", ui, 22, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.755f), new Vector2(0.96f, 0.845f));

            feedbackText = MakeTxt(card.transform, "Feedback", ui, 21, FontStyle.Bold, new Color(0.14f, 0.36f, 0.28f),
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.025f), new Vector2(0.96f, 0.095f));

            // Playfield container
            GameObject stage = new GameObject("Playfield");
            stage.transform.SetParent(card.transform, false);
            RectTransform stRt = stage.AddComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.04f, 0.11f); stRt.anchorMax = new Vector2(0.96f, 0.745f);
            stRt.offsetMin = Vector2.zero; stRt.offsetMax = Vector2.zero;

            BuildDeskDragPanel(stage.transform, disp, ui);
            BuildCoffeeScrubPanel(stage.transform, disp, ui);
            BuildNotebookTearPanel(stage.transform, disp, ui);
            BuildScienceUVPanel(stage.transform, disp, ui);
            BuildIceCreamPanel(stage.transform, disp, ui);
            BuildPhoneRadarPanel(stage.transform, disp, ui);
            BuildUniquePetPanel(stage.transform, disp, ui);

            go.SetActive(false);
        }

        private void BuildDeskDragPanel(Transform parent, Font disp, Font ui)
        {
            deskRoot = new GameObject("DeskDragRoot");
            deskRoot.transform.SetParent(parent, false);
            deskSurfaceRt = Stretch(deskRoot);
            Image wood = deskRoot.AddComponent<Image>();
            wood.sprite = AcademyUIArt.GetChamferedPanel(new Color(0.45f, 0.29f, 0.17f), AcademyUIArt.BrassGold, 10, 3);
            wood.type = Image.Type.Sliced;

            // Hidden Stamped Exam Slip underneath in center
            GameObject slip = new GameObject("ExamSlipTarget");
            slip.transform.SetParent(deskRoot.transform, false);
            RectTransform slRt = slip.AddComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0.5f, 0.5f); slRt.anchorMax = new Vector2(0.5f, 0.5f);
            slRt.sizeDelta = new Vector2(320f, 175f);
            examSlipBg = slip.AddComponent<Image>();
            examSlipBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.AlertRed, 8, 4);
            examSlipBg.type = Image.Type.Sliced;
            examSlipBtn = slip.AddComponent<Button>();
            examSlipBtn.onClick.AddListener(() => { if (deskClearedCount >= 3) CompleteSuccess(); });
            examSlipTxt = MakeTxt(slip.transform, "SlipTxt", disp, 26, FontStyle.Bold, AcademyUIArt.AlertRed,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));

            string[] names = { "DETENTION SLIPS\n(Drag aside)", "RED GRADING FOLDER\n(Drag aside)", "STAFF LUNCH MENU\n(Drag aside)" };
            Color[] cols = { new Color(0.95f, 0.87f, 0.62f), new Color(0.76f, 0.26f, 0.24f), new Color(0.92f, 0.91f, 0.84f) };
            Color[] tCols = { AcademyUIArt.InkDark, AcademyUIArt.PaperCream, AcademyUIArt.InkDark };

            for (int i = 0; i < 3; i++)
            {
                GameObject p = new GameObject($"MessyPaper_{i}");
                p.transform.SetParent(deskRoot.transform, false);
                RectTransform pRt = p.AddComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0.5f, 0.5f); pRt.anchorMax = new Vector2(0.5f, 0.5f);
                pRt.sizeDelta = new Vector2(285f, 185f);
                Image img = p.AddComponent<Image>();
                img.sprite = AcademyUIArt.GetChamferedPanel(cols[i], AcademyUIArt.InkDark, 6, 2);
                img.type = Image.Type.Sliced;
                MakeTxt(p.transform, "Lbl", ui, 22, FontStyle.Bold, tCols[i], TextAnchor.MiddleCenter,
                    new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.90f)).text = names[i];

                DraggableDeskPaper drag = p.AddComponent<DraggableDeskPaper>();
                drag.paperIndex = i;
                drag.deskBounds = deskSurfaceRt;
                drag.onCleared = OnDeskPaperCleared;
                deskPapers[i] = drag;
            }
        }

        private void BuildCoffeeScrubPanel(Transform parent, Font disp, Font ui)
        {
            coffeeRoot = new GameObject("CoffeeScrubRoot");
            coffeeRoot.transform.SetParent(parent, false);
            coffeePadRt = Stretch(coffeeRoot);
            Image pad = coffeeRoot.AddComponent<Image>();
            pad.sprite = AcademyUIArt.GetChamferedPanel(new Color(0.98f, 0.96f, 0.89f), AcademyUIArt.Navy, 10, 3);
            pad.type = Image.Type.Sliced;

            Vector2[] pos = { new Vector2(-245f, 10f), new Vector2(0f, -18f), new Vector2(245f, 16f) };
            for (int i = 0; i < 3; i++)
            {
                GameObject slot = new GameObject($"HintSlot_{i}");
                slot.transform.SetParent(coffeeRoot.transform, false);
                RectTransform sRt = slot.AddComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0.5f, 0.5f); sRt.anchorMax = new Vector2(0.5f, 0.5f);
                sRt.anchoredPosition = pos[i];
                sRt.sizeDelta = new Vector2(215f, 175f);
                slot.AddComponent<Image>().color = new Color(0.95f, 0.92f, 0.82f);

                stainHintTxts[i] = MakeTxt(slot.transform, "HintTxt", ui, 20, FontStyle.Bold, AcademyUIArt.InkDark,
                    TextAnchor.MiddleCenter, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));

                GameObject stain = new GameObject($"CoffeeStain_{i}");
                stain.transform.SetParent(coffeeRoot.transform, false);
                stainRts[i] = stain.AddComponent<RectTransform>();
                stainRts[i].anchorMin = new Vector2(0.5f, 0.5f); stainRts[i].anchorMax = new Vector2(0.5f, 0.5f);
                stainRts[i].anchoredPosition = pos[i];
                stainRts[i].sizeDelta = new Vector2(165f, 155f);
                stainImgs[i] = stain.AddComponent<Image>();
                stainImgs[i].sprite = AcademyUIArt.GetRoundedPill(new Color(0.32f, 0.19f, 0.10f), new Color(0.22f, 0.12f, 0.05f), 46, 4);
                stainImgs[i].raycastTarget = false;
            }

            // Folded white napkin visual cursor
            GameObject nap = new GameObject("NapkinCursor");
            nap.transform.SetParent(coffeeRoot.transform, false);
            napkinCursorRt = nap.AddComponent<RectTransform>();
            napkinCursorRt.anchorMin = new Vector2(0.5f, 0.5f); napkinCursorRt.anchorMax = new Vector2(0.5f, 0.5f);
            napkinCursorRt.sizeDelta = new Vector2(72f, 56f);
            napkinCursorRt.localRotation = Quaternion.Euler(0f, 0f, -15f);
            Image napImg = nap.AddComponent<Image>();
            napImg.sprite = AcademyUIArt.GetChamferedPanel(Color.white, new Color(0.75f, 0.78f, 0.82f), 4, 2);
            napImg.raycastTarget = false;
        }

        private void BuildNotebookTearPanel(Transform parent, Font disp, Font ui)
        {
            tearRoot = new GameObject("NotebookTearRoot");
            tearRoot.transform.SetParent(parent, false);
            tearSeamRt = Stretch(tearRoot);
            Image nb = tearRoot.AddComponent<Image>();
            nb.sprite = AcademyUIArt.GetChamferedPanel(new Color(0.98f, 0.96f, 0.90f), AcademyUIArt.Navy, 8, 3);
            nb.type = Image.Type.Sliced;

            // Left spiral binding rings
            for (int i = 0; i < 8; i++)
            {
                GameObject ring = new GameObject($"Ring_{i}");
                ring.transform.SetParent(tearRoot.transform, false);
                RectTransform rRt = ring.AddComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0.02f, 0.08f + i * 0.112f);
                rRt.anchorMax = new Vector2(0.075f, 0.135f + i * 0.112f);
                rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
                ring.AddComponent<Image>().color = new Color(0.32f, 0.36f, 0.42f);
            }

            // Subtle red warning margins flanking the dotted seam
            GameObject redL = new GameObject("MarginL"); redL.transform.SetParent(tearRoot.transform, false);
            RectTransform rl = redL.AddComponent<RectTransform>(); rl.anchorMin = new Vector2(0.41f, 0.05f); rl.anchorMax = new Vector2(0.418f, 0.95f); rl.offsetMin = rl.offsetMax = Vector2.zero;
            redL.AddComponent<Image>().color = new Color(0.84f, 0.28f, 0.26f, 0.65f);

            GameObject redR = new GameObject("MarginR"); redR.transform.SetParent(tearRoot.transform, false);
            RectTransform rr = redR.AddComponent<RectTransform>(); rr.anchorMin = new Vector2(0.582f, 0.05f); rr.anchorMax = new Vector2(0.59f, 0.95f); rr.offsetMin = rr.offsetMax = Vector2.zero;
            redR.AddComponent<Image>().color = new Color(0.84f, 0.28f, 0.26f, 0.65f);

            // Glowing vertical perforation seam corridor
            GameObject seam = new GameObject("PerforationSeam");
            seam.transform.SetParent(tearRoot.transform, false);
            RectTransform smRt = seam.AddComponent<RectTransform>();
            smRt.anchorMin = new Vector2(0.46f, 0.08f); smRt.anchorMax = new Vector2(0.54f, 0.92f);
            smRt.offsetMin = smRt.offsetMax = Vector2.zero;
            tearSeamGlow = seam.AddComponent<Image>();
            tearSeamGlow.color = new Color(0.96f, 0.81f, 0.34f, 0.48f);

            GameObject fill = new GameObject("TearFill");
            fill.transform.SetParent(seam.transform, false);
            RectTransform flRt = fill.AddComponent<RectTransform>();
            flRt.anchorMin = new Vector2(0.38f, 0f); flRt.anchorMax = new Vector2(0.62f, 1f);
            flRt.offsetMin = flRt.offsetMax = Vector2.zero;
            tearProgressBar = fill.AddComponent<Image>();
            tearProgressBar.sprite = ExamPanicUITheme.WhiteSprite;
            tearProgressBar.color = AcademyUIArt.Navy;
            tearProgressBar.type = Image.Type.Filled;
            tearProgressBar.fillMethod = Image.FillMethod.Vertical;
            tearProgressBar.fillOrigin = (int)Image.OriginVertical.Top;

            // Draggable tear pointer
            GameObject hdl = new GameObject("TearHandle");
            hdl.transform.SetParent(tearRoot.transform, false);
            tearHandleRt = hdl.AddComponent<RectTransform>();
            tearHandleRt.anchorMin = new Vector2(0.5f, 0.5f); tearHandleRt.anchorMax = new Vector2(0.5f, 0.5f);
            tearHandleRt.sizeDelta = new Vector2(130f, 38f);
            Image hImg = hdl.AddComponent<Image>();
            hImg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.PostItYellow, AcademyUIArt.InkDark, 14, 2);
            hImg.type = Image.Type.Sliced;
            MakeTxt(hdl.transform, "HdlTxt", ui, 17, FontStyle.Bold, AcademyUIArt.InkDark, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = "DRAG DOWN";
        }

        private void BuildScienceUVPanel(Transform parent, Font disp, Font ui)
        {
            uvRoot = new GameObject("ScienceUVRoot");
            uvRoot.transform.SetParent(parent, false);
            Stretch(uvRoot);
            Image tray = uvRoot.AddComponent<Image>();
            tray.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 12, 3);
            tray.type = Image.Type.Sliced;

            // Central Glass Beaker
            GameObject beaker = new GameObject("GlassBeaker");
            beaker.transform.SetParent(uvRoot.transform, false);
            RectTransform bkRt = beaker.AddComponent<RectTransform>();
            bkRt.anchorMin = new Vector2(0.36f, 0.28f); bkRt.anchorMax = new Vector2(0.64f, 0.92f);
            bkRt.offsetMin = bkRt.offsetMax = Vector2.zero;
            Image bkBg = beaker.AddComponent<Image>();
            bkBg.sprite = AcademyUIArt.GetChamferedPanel(new Color(0.11f, 0.19f, 0.30f), new Color(0.75f, 0.88f, 0.96f), 10, 3);
            bkBg.type = Image.Type.Sliced;

            Color[] liquidCols = { new Color(0.20f, 0.82f, 0.96f, 0.92f), new Color(0.68f, 0.90f, 0.98f, 0.88f), new Color(0.96f, 0.80f, 0.32f, 0.94f) };
            string[] bandNames = { "1. LUMINOL", "2. PEROXIDE", "3. CATALYST" };

            for (int i = 0; i < 3; i++)
            {
                float y0 = 0.05f + i * 0.30f;
                float y1 = y0 + 0.28f;
                GameObject band = new GameObject($"LiquidBand_{i}");
                band.transform.SetParent(beaker.transform, false);
                RectTransform bRt = band.AddComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.06f, y0); bRt.anchorMax = new Vector2(0.94f, y1);
                bRt.offsetMin = bRt.offsetMax = Vector2.zero;
                uvLayerFills[i] = band.AddComponent<Image>();
                uvLayerFills[i].sprite = ExamPanicUITheme.WhiteSprite;
                uvLayerFills[i].color = liquidCols[i];
                uvLayerFills[i].type = Image.Type.Filled;
                uvLayerFills[i].fillMethod = Image.FillMethod.Vertical;

                // Etched target fill line
                GameObject line = new GameObject($"TargetLine_{i}");
                line.transform.SetParent(beaker.transform, false);
                RectTransform lRt = line.AddComponent<RectTransform>();
                lRt.anchorMin = new Vector2(0.02f, y0 + 0.24f); lRt.anchorMax = new Vector2(0.98f, y0 + 0.255f);
                lRt.offsetMin = lRt.offsetMax = Vector2.zero;
                line.AddComponent<Image>().color = AcademyUIArt.PostItYellow;

                // Hold-to-pour Dropper button at bottom
                float bx0 = 0.08f + i * 0.295f;
                GameObject btnGO = new GameObject($"Dropper_{i}");
                btnGO.transform.SetParent(uvRoot.transform, false);
                RectTransform dRt = btnGO.AddComponent<RectTransform>();
                dRt.anchorMin = new Vector2(bx0, 0.05f); dRt.anchorMax = new Vector2(bx0 + 0.25f, 0.22f);
                dRt.offsetMin = dRt.offsetMax = Vector2.zero;
                uvDropperBgs[i] = btnGO.AddComponent<Image>();
                uvDropperBgs[i].sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.NavyDeep, AcademyUIArt.BrassGold, 16, 2);
                uvDropperBgs[i].type = Image.Type.Sliced;
                uvDroppers[i] = btnGO.AddComponent<HoldDropperButton>();
                MakeTxt(btnGO.transform, "Lbl", ui, 20, FontStyle.Bold, AcademyUIArt.PaperCream,
                    TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = $"HOLD {bandNames[i]}";
            }
        }

        private void BuildIceCreamPanel(Transform parent, Font disp, Font ui)
        {
            iceRoot = new GameObject("IceCreamRoot");
            iceRoot.transform.SetParent(parent, false);
            iceStageRt = Stretch(iceRoot);
            Image bg = iceRoot.AddComponent<Image>();
            bg.sprite = AcademyUIArt.GetChamferedPanel(new Color(0.95f, 0.92f, 0.85f), AcademyUIArt.Navy, 10, 3);
            bg.type = Image.Type.Sliced;

            // Golden Waffle Cone at bottom center
            GameObject cone = new GameObject("WaffleCone");
            cone.transform.SetParent(iceRoot.transform, false);
            RectTransform cRt = cone.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = new Vector2(0f, -135f);
            cRt.sizeDelta = new Vector2(90f, 105f);
            Image cImg = cone.AddComponent<Image>();
            cImg.sprite = AcademyUIArt.GetChamferedPanel(new Color(0.84f, 0.63f, 0.32f), new Color(0.55f, 0.38f, 0.16f), 14, 3);
            cImg.type = Image.Type.Sliced;
            MakeTxt(cone.transform, "ConeLbl", ui, 16, FontStyle.Bold, AcademyUIArt.InkDark, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = "CONE";

            for (int i = 0; i < 3; i++)
            {
                GameObject sc = new GameObject($"StackedScoop_{i}");
                sc.transform.SetParent(iceRoot.transform, false);
                iceStackedScoops[i] = sc.AddComponent<RectTransform>();
                iceStackedScoops[i].anchorMin = new Vector2(0.5f, 0.5f); iceStackedScoops[i].anchorMax = new Vector2(0.5f, 0.5f);
                iceStackedScoops[i].sizeDelta = new Vector2(78f, 64f);
                iceStackedImgs[i] = sc.AddComponent<Image>();
                iceStackedImgs[i].sprite = AcademyUIArt.GetRoundedPill(Color.white, AcademyUIArt.InkDark, 28, 2);
                sc.SetActive(false);
            }

            // Swinging overhead scoop
            GameObject sw = new GameObject("SwingingScoop");
            sw.transform.SetParent(iceRoot.transform, false);
            iceSwingerRt = sw.AddComponent<RectTransform>();
            iceSwingerRt.anchorMin = new Vector2(0.5f, 0.5f); iceSwingerRt.anchorMax = new Vector2(0.5f, 0.5f);
            iceSwingerRt.sizeDelta = new Vector2(78f, 64f);
            iceSwingerImg = sw.AddComponent<Image>();
            iceSwingerImg.sprite = AcademyUIArt.GetRoundedPill(Color.white, AcademyUIArt.InkDark, 28, 3);

            Button dropBtn = MakePillBtn(iceRoot.transform, "DropScoopBtn", disp, AcademyUIArt.PostItYellow, AcademyUIArt.InkDark,
                new Vector2(0.68f, 0.08f), new Vector2(0.95f, 0.28f), "DROP SCOOP");
            dropBtn.onClick.AddListener(DropCurrentScoop);
        }

        private void BuildPhoneRadarPanel(Transform parent, Font disp, Font ui)
        {
            radarRoot = new GameObject("PhoneRadarRoot");
            radarRoot.transform.SetParent(parent, false);
            radarAreaRt = Stretch(radarRoot);
            Image bg = radarRoot.AddComponent<Image>();
            bg.sprite = AcademyUIArt.GetChamferedPanel(new Color(0.11f, 0.18f, 0.29f), AcademyUIArt.BrassGold, 10, 3);
            bg.type = Image.Type.Sliced;

            // 4-Bar Wireless Signal Meter at Top-Right
            for (int b = 0; b < 4; b++)
            {
                GameObject bar = new GameObject($"SigBar_{b}");
                bar.transform.SetParent(radarRoot.transform, false);
                RectTransform br = bar.AddComponent<RectTransform>();
                br.anchorMin = new Vector2(0.83f + b * 0.035f, 0.82f);
                br.anchorMax = new Vector2(0.855f + b * 0.035f, 0.87f + b * 0.025f);
                br.offsetMin = br.offsetMax = Vector2.zero;
                radarSignalBars[b] = bar.AddComponent<Image>();
            }
            MakeTxt(radarRoot.transform, "SigLbl", ui, 17, FontStyle.Bold, AcademyUIArt.BrassGold,
                TextAnchor.MiddleRight, new Vector2(0.58f, 0.82f), new Vector2(0.81f, 0.96f)).text = "SIGNAL STRENGTH";

            string[] pockets = { "UPPER LOCKER SHELF", "UNZIPPED BACKPACK", "COAT POCKET", "SOFA CUSHION", "GYM BAG", "BOTTOM CRATE" };
            Vector2[] grid =
            {
                new Vector2(-260f,  55f), new Vector2(0f,  55f), new Vector2(260f,  55f),
                new Vector2(-260f, -85f), new Vector2(0f, -85f), new Vector2(260f, -85f)
            };

            for (int i = 0; i < 6; i++)
            {
                GameObject pk = new GameObject($"Pocket_{i}");
                pk.transform.SetParent(radarRoot.transform, false);
                radarPocketRts[i] = pk.AddComponent<RectTransform>();
                radarPocketRts[i].anchorMin = new Vector2(0.5f, 0.5f); radarPocketRts[i].anchorMax = new Vector2(0.5f, 0.5f);
                radarPocketRts[i].anchoredPosition = grid[i];
                radarPocketRts[i].sizeDelta = new Vector2(220f, 108f);
                radarPocketBgs[i] = pk.AddComponent<Image>();
                radarPocketBgs[i].sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 8, 2);
                radarPocketBgs[i].type = Image.Type.Sliced;

                radarPocketBtns[i] = pk.AddComponent<Button>();
                int captured = i;
                radarPocketBtns[i].onClick.AddListener(() => OnClickRadarPocket(captured));
                MakeTxt(pk.transform, "Lbl", ui, 19, FontStyle.Bold, AcademyUIArt.PaperCream,
                    TextAnchor.MiddleCenter, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f)).text = pockets[i];
            }

            // Pulsing Radar Cursor Ring
            GameObject ring = new GameObject("RadarCursorRing");
            ring.transform.SetParent(radarRoot.transform, false);
            radarRingRt = ring.AddComponent<RectTransform>();
            radarRingRt.anchorMin = new Vector2(0.5f, 0.5f); radarRingRt.anchorMax = new Vector2(0.5f, 0.5f);
            radarRingRt.sizeDelta = new Vector2(88f, 88f);
            radarRingImg = ring.AddComponent<Image>();
            radarRingImg.sprite = AcademyUIArt.GetDoubleGoldMinimapRing(128);
            radarRingImg.raycastTarget = false;
        }

        private void BuildUniquePetPanel(Transform parent, Font disp, Font ui)
        {
            petRoot = new GameObject("UniquePetRoot");
            petRoot.transform.SetParent(parent, false);
            Stretch(petRoot);
            Image polaroid = petRoot.AddComponent<Image>();
            polaroid.sprite = AcademyUIArt.GetChamferedPanel(new Color(0.99f, 0.97f, 0.92f), AcademyUIArt.BrassGold, 12, 3);
            polaroid.type = Image.Type.Sliced;

            petBadgeTitle = MakeTxt(petRoot.transform, "PetBadge", disp, 26, FontStyle.Bold, AcademyUIArt.Navy,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.96f));

            // Shared Heart/Trust Progress Meter at bottom
            GameObject mBg = new GameObject("PetMeterBG");
            mBg.transform.SetParent(petRoot.transform, false);
            RectTransform mb = mBg.AddComponent<RectTransform>();
            mb.anchorMin = new Vector2(0.14f, 0.06f); mb.anchorMax = new Vector2(0.86f, 0.14f);
            mb.offsetMin = mb.offsetMax = Vector2.zero;
            mBg.AddComponent<Image>().color = new Color(0.16f, 0.22f, 0.30f, 0.25f);
            GameObject mFill = new GameObject("PetMeterFill");
            mFill.transform.SetParent(mBg.transform, false);
            Stretch(mFill);
            petMeterFill = mFill.AddComponent<Image>();
            petMeterFill.sprite = ExamPanicUITheme.WhiteSprite;
            petMeterFill.color = new Color(0.94f, 0.42f, 0.56f);
            petMeterFill.type = Image.Type.Filled;
            petMeterFill.fillMethod = Image.FillMethod.Horizontal;

            // --- 7A: MOCHI (Wide Gentle Stroke Path) ---
            mochiModeObj = new GameObject("MochiGentleStroke");
            mochiModeObj.transform.SetParent(petRoot.transform, false);
            RectTransform mRt = mochiModeObj.AddComponent<RectTransform>();
            mRt.anchorMin = new Vector2(0.08f, 0.20f); mRt.anchorMax = new Vector2(0.92f, 0.80f);
            mRt.offsetMin = mRt.offsetMax = Vector2.zero;
            mochiZoneRt = mRt;

            GameObject pinkBand = new GameObject("WidePinkStrokeBand");
            pinkBand.transform.SetParent(mochiModeObj.transform, false);
            RectTransform pb = pinkBand.AddComponent<RectTransform>();
            pb.anchorMin = new Vector2(0.12f, 0.24f); pb.anchorMax = new Vector2(0.88f, 0.76f);
            pb.offsetMin = pb.offsetMax = Vector2.zero;
            Image pbImg = pinkBand.AddComponent<Image>();
            pbImg.sprite = AcademyUIArt.GetRoundedPill(new Color(0.98f, 0.78f, 0.84f, 0.85f), new Color(0.86f, 0.44f, 0.58f), 42, 3);
            pbImg.type = Image.Type.Sliced;
            MakeTxt(pinkBand.transform, "MochiLbl", ui, 24, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = "SLIDE CURSOR SLOWLY ACROSS MOCHI'S BACK";

            // --- 7B: SHADOW (Sniff & Treat Bowl Match) ---
            shadowModeObj = new GameObject("ShadowTreatMatch");
            shadowModeObj.transform.SetParent(petRoot.transform, false);
            RectTransform shRt = shadowModeObj.AddComponent<RectTransform>();
            shRt.anchorMin = new Vector2(0.06f, 0.20f); shRt.anchorMax = new Vector2(0.94f, 0.80f);
            shRt.offsetMin = shRt.offsetMax = Vector2.zero;

            shadowCravingText = MakeTxt(shadowModeObj.transform, "Craving", ui, 24, FontStyle.Bold, AcademyUIArt.Navy,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.66f), new Vector2(0.96f, 0.94f));

            string[] bowls = { "FRESH SALMON", "GOLDEN TUNA", "CRISPY SARDINE" };
            for (int i = 0; i < 3; i++)
            {
                float x0 = 0.05f + i * 0.315f;
                GameObject b = new GameObject($"Bowl_{i}");
                b.transform.SetParent(shadowModeObj.transform, false);
                RectTransform br = b.AddComponent<RectTransform>();
                br.anchorMin = new Vector2(x0, 0.12f); br.anchorMax = new Vector2(x0 + 0.27f, 0.58f);
                br.offsetMin = br.offsetMax = Vector2.zero;
                shadowBowlBgs[i] = b.AddComponent<Image>();
                shadowBowlBgs[i].sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 22, 3);
                shadowBowlBgs[i].type = Image.Type.Sliced;
                shadowBowlBtns[i] = b.AddComponent<Button>();
                int captured = i;
                shadowBowlBtns[i].onClick.AddListener(() => OnClickShadowBowl(captured));
                MakeTxt(b.transform, "Lbl", disp, 24, FontStyle.Bold, AcademyUIArt.InkDark, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = bowls[i];
            }

            // --- 7C: BARNABY (Small Snappy Golden Catch Ring!) ---
            barnabyModeObj = new GameObject("BarnabyTreatCatch");
            barnabyModeObj.transform.SetParent(petRoot.transform, false);
            RectTransform bnRt = barnabyModeObj.AddComponent<RectTransform>();
            bnRt.anchorMin = new Vector2(0.08f, 0.22f); bnRt.anchorMax = new Vector2(0.92f, 0.78f);
            bnRt.offsetMin = bnRt.offsetMax = Vector2.zero;

            GameObject track = new GameObject("CatchTrack");
            track.transform.SetParent(barnabyModeObj.transform, false);
            RectTransform tr = track.AddComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.04f, 0.34f); tr.anchorMax = new Vector2(0.96f, 0.66f);
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            Image trBg = track.AddComponent<Image>();
            trBg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 26, 3);
            trBg.type = Image.Type.Sliced;

            GameObject ring = new GameObject("SmallCatchRing");
            ring.transform.SetParent(track.transform, false);
            barnabyRingRt = ring.AddComponent<RectTransform>();
            Image ringImg = ring.AddComponent<Image>();
            ringImg.sprite = AcademyUIArt.GetRoundedPill(new Color(0.96f, 0.81f, 0.34f, 0.35f), AcademyUIArt.PostItYellow, 18, 4);
            ringImg.type = Image.Type.Sliced;

            GameObject treat = new GameObject("BouncingBiscuit");
            treat.transform.SetParent(track.transform, false);
            barnabyTreatRt = treat.AddComponent<RectTransform>();
            barnabyTreatRt.sizeDelta = new Vector2(72f, 36f);
            Image treatImg = treat.AddComponent<Image>();
            treatImg.sprite = AcademyUIArt.GetRoundedPill(new Color(0.88f, 0.68f, 0.38f), AcademyUIArt.InkDark, 14, 2);
            treatImg.type = Image.Type.Sliced;
            MakeTxt(treat.transform, "TreatTxt", ui, 15, FontStyle.Bold, AcademyUIArt.InkDark, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = "TREAT";
        }

        private static RectTransform Stretch(GameObject go)
        {
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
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

        private static Button MakePillBtn(Transform parent, string name, Font font, Color bg, Color txtCol, Vector2 aMin, Vector2 aMax, string label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.sprite = AcademyUIArt.GetRoundedPill(bg, AcademyUIArt.BrassGold, 16, 2);
            img.type = Image.Type.Sliced;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            MakeTxt(go.transform, "Lbl", font, 20, FontStyle.Bold, txtCol, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = label;
            return btn;
        }
    }
}
