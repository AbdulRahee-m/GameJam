using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    public enum MiniPuzzleKind
    {
        None,
        DeskPaperShuffle,   // Peel 3 messy papers off Class 102 teacher's desk to uncover the Exam Slip!
        LoungeCoffeeHints,  // Wipe/lift 3 coffee-stained sticky notes in Teachers' Lounge to learn 3 real exam hints!
        PerforatedNoteTear, // Hit the green timing window twice to cleanly rip Class 102 revision notes!
        LostPhoneSearch,    // Flip 3 cushions/compartments to uncover the hidden smartphone!
        IceCreamScoop,      // Scoop 3 times on the rhythm bar at Lounge snack table to grab Brain-Freeze Ice Cream!
        PetSchoolCat        // Offer a treat & pet a school cat to fill the Purr Meter (Easter Egg!)
    }

    /// <summary>
    /// Tactile 4-6 second interactive micro-puzzles so NO prep reward is ever a boring static "Press E -> get reward"!
    /// Every interaction demands your hands, eyes, or timing while the Prep Clock ticks down.
    /// </summary>
    public class InteractiveCheatMiniUI : MonoBehaviour
    {
        public static InteractiveCheatMiniUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private Text titleText;
        private Text subtitleText;
        private Text feedbackText;

        // Mode A: 4 clickable layered cards / items (Desk Shuffle, Lounge Hints, Phone Search)
        private GameObject cardLayerRoot;
        private readonly Button[] itemBtns = new Button[4];
        private readonly Image[] itemBgs = new Image[4];
        private readonly Text[] itemTexts = new Text[4];
        private int hiddenTargetIdx;
        private int itemsCleared;

        // Mode B: Rhythm / Timing Bar (Note Tear, Ice Cream Scoop, Cat Pet)
        private GameObject rhythmRoot;
        private RectTransform rhythmSweetRect;
        private RectTransform rhythmCursorRect;
        private Image rhythmProgressFill;
        private Text rhythmPromptText;
        private Button rhythmActionBtn;
        private Text rhythmActionBtnTxt;

        private MiniPuzzleKind activeKind;
        private Action onSuccess;
        private float cursorPos;
        private float cursorDir = 1f;
        private float cursorSpeed = 1.15f;
        private int hitsCompleted;
        private int hitsNeeded = 2;
        private string activeCatName = "Mochi";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildUI();
        }

        public void Open(MiniPuzzleKind kind, Action onCompleted, string extraLabel = "")
        {
            activeKind = kind;
            onSuccess = onCompleted;
            activeCatName = string.IsNullOrEmpty(extraLabel) ? "Mochi" : extraLabel;
            IsOpen = true;
            itemsCleared = 0;
            hitsCompleted = 0;
            cursorPos = 0.1f;
            cursorDir = 1f;

            cardLayerRoot.SetActive(false);
            rhythmRoot.SetActive(false);

            switch (kind)
            {
                case MiniPuzzleKind.DeskPaperShuffle:
                    SetupCards("TEACHER'S DESK — FIND THE EXAM SLIP",
                        "Click the messy folders out of the way to expose today's stamped Exam Paper Slip!",
                        new[] { "DETENTION SLIPS\n(Click to slide aside)", "RED GRADING FOLDER\n(Click to move)", "STAFF LUNCH MENU\n(Click to toss)", "STAMPED EXAM SLIP\n(Underneath!)" },
                        3);
                    break;

                case MiniPuzzleKind.LoungeCoffeeHints:
                    SetupCards("TEACHERS' LOUNGE — COFFEE-STAINED NOTES",
                        "Lift all 3 coffee-stained sticky notes to uncover which questions she's setting today!",
                        new[] { "COFFEE MUG RING\n(Click to lift)", "YELLOW STICKY NOTE\n(Click to read)", "PRACTICE QUIZ SCRAP\n(Click to inspect)", "TEACHER'S MARGIN NOTE\n(Click to copy)" },
                        -1);
                    break;

                case MiniPuzzleKind.LostPhoneSearch:
                    SetupCards("SEARCHING FOR THE LOST PHONE",
                        "Check each hiding spot quickly — find the phone before someone walks in!",
                        new[] { "LEFT COMPARTMENT\n(Click to rummage)", "MIDDLE CUSHION\n(Click to lift)", "BACK POCKET\n(Click to check)", "BOTTOM CRATE\n(Click to peek)" },
                        UnityEngine.Random.Range(0, 4));
                    break;

                case MiniPuzzleKind.PerforatedNoteTear:
                    SetupRhythm("CLASS 102 — TEAR OUT REVISION NOTES",
                        "Press [SPACE] or click TEAR inside the green zone twice without ripping the formula!",
                        "TEAR CLEANLY [SPACE]", 2, 1.35f);
                    break;

                case MiniPuzzleKind.IceCreamScoop:
                    SetupRhythm("STUDENT LOUNGE — BRAIN-FREEZE ICE CREAM",
                        "Scoop 3 times on the rhythm bar to grab a freezing cone for the Sneezer!",
                        "SCOOP CONE [SPACE]", 3, 1.45f);
                    break;

                case MiniPuzzleKind.PetSchoolCat:
                    SetupRhythm($"SCHOOL PET · {activeCatName.ToUpper()}",
                        $"Offer treats & pet {activeCatName} in the green zone to calm your nerves and reduce exam stress!",
                        "PET & FEED TREAT [SPACE]", 2, 1.05f);
                    break;
            }

            canvas.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioManager.Instance?.PlayDialogueBlip();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            activeKind = MiniPuzzleKind.None;
            canvas.gameObject.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void SetupCards(string title, string sub, string[] labels, int targetIdx)
        {
            titleText.text = title;
            subtitleText.text = sub;
            feedbackText.text = "";
            hiddenTargetIdx = targetIdx;
            cardLayerRoot.SetActive(true);

            Color[] palette =
            {
                new Color(0.24f, 0.34f, 0.40f),
                new Color(0.54f, 0.28f, 0.24f),
                new Color(0.58f, 0.46f, 0.22f),
                new Color(0.20f, 0.44f, 0.36f)
            };

            for (int i = 0; i < 4; i++)
            {
                itemBtns[i].gameObject.SetActive(true);
                itemBtns[i].interactable = true;
                itemTexts[i].text = labels[i];
                itemBgs[i].color = palette[i % palette.Length];
            }

            // For DeskPaperShuffle, hide the Exam Slip button until the 3 messy papers are cleared!
            if (activeKind == MiniPuzzleKind.DeskPaperShuffle)
            {
                itemBtns[3].interactable = false;
                itemBgs[3].color = new Color(0.16f, 0.20f, 0.24f, 0.6f);
                itemTexts[3].text = "??? (Clear the 3 papers on top first!)";
            }
        }

        private void OnClickCardItem(int idx)
        {
            if (!IsOpen) return;

            if (activeKind == MiniPuzzleKind.DeskPaperShuffle)
            {
                if (idx < 3)
                {
                    itemBtns[idx].interactable = false;
                    itemBgs[idx].color = new Color(0.12f, 0.16f, 0.18f, 0.35f);
                    itemTexts[idx].text = "MOVED ASIDE ✓";
                    itemsCleared++;
                    AudioManager.Instance?.PlayPaperRustle();

                    if (itemsCleared >= 3)
                    {
                        itemBtns[3].interactable = true;
                        itemBgs[3].color = new Color(0.74f, 0.56f, 0.20f, 1f);
                        itemTexts[3].text = "STAMPED EXAM SLIP!\n(Click to read today's paper!)";
                        feedbackText.text = "There it is! Click the Stamped Exam Slip!";
                    }
                }
                else if (itemsCleared >= 3)
                {
                    CompleteSuccess();
                }
                return;
            }

            if (activeKind == MiniPuzzleKind.LoungeCoffeeHints)
            {
                itemBtns[idx].interactable = false;
                itemBgs[idx].color = new Color(0.20f, 0.48f, 0.38f, 0.95f);
                itemTexts[idx].text = "HINT COPIED ✓";
                itemsCleared++;
                AudioManager.Instance?.PlayPaperRustle();
                feedbackText.text = $"Uncovered {itemsCleared} / 3 teacher hints...";
                if (itemsCleared >= 3)
                    CompleteSuccess();
                return;
            }

            if (activeKind == MiniPuzzleKind.LostPhoneSearch)
            {
                if (idx == hiddenTargetIdx)
                {
                    itemBgs[idx].color = new Color(0.20f, 0.62f, 0.38f, 1f);
                    itemTexts[idx].text = "FOUND THE SMARTPHONE!!";
                    CompleteSuccess();
                }
                else
                {
                    itemBtns[idx].interactable = false;
                    itemBgs[idx].color = new Color(0.20f, 0.18f, 0.18f, 0.5f);
                    itemTexts[idx].text = "Just lint & old wrappers...";
                    AudioManager.Instance?.PlayDialogueBlip();
                    feedbackText.text = "Not there — check another spot quickly!";
                }
            }
        }

        private void SetupRhythm(string title, string sub, string btnLabel, int needed, float speed)
        {
            titleText.text = title;
            subtitleText.text = sub;
            feedbackText.text = $"0 / {needed} clean hits";
            hitsNeeded = needed;
            cursorSpeed = speed;
            rhythmActionBtnTxt.text = btnLabel;
            rhythmProgressFill.fillAmount = 0f;
            rhythmRoot.SetActive(true);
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

            if (rhythmRoot.activeSelf)
            {
                cursorPos += cursorDir * cursorSpeed * Time.deltaTime;
                if (cursorPos >= 0.96f) { cursorPos = 0.96f; cursorDir = -1f; }
                else if (cursorPos <= 0.04f) { cursorPos = 0.04f; cursorDir = 1f; }

                rhythmCursorRect.anchorMin = new Vector2(cursorPos, 0f);
                rhythmCursorRect.anchorMax = new Vector2(cursorPos, 1f);

                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
                    OnClickRhythmAction();
            }
        }

        private void OnClickRhythmAction()
        {
            if (!IsOpen || !rhythmRoot.activeSelf) return;

            bool inGreen = cursorPos >= 0.36f && cursorPos <= 0.64f;
            if (inGreen)
            {
                hitsCompleted++;
                rhythmProgressFill.fillAmount = hitsCompleted / (float)hitsNeeded;
                AudioManager.Instance?.PlayPickupSuccess();
                feedbackText.text = activeKind == MiniPuzzleKind.PetSchoolCat
                    ? $"*Purrrr!* {activeCatName} loves that! ({hitsCompleted}/{hitsNeeded})"
                    : $"CLEAN HIT! ({hitsCompleted}/{hitsNeeded})";
                if (hitsCompleted >= hitsNeeded)
                    CompleteSuccess();
            }
            else
            {
                AudioManager.Instance?.PlayTeacherAlert();
                feedbackText.text = activeKind == MiniPuzzleKind.PetSchoolCat
                    ? $"{activeCatName} blinked skeptically — wait for the green zone!"
                    : "SLIPPED! Wait for the needle to cross the green zone!";
            }
        }

        private void CompleteSuccess()
        {
            Action cb = onSuccess;
            Close();
            cb?.Invoke();
        }

        private void BuildUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            Font font = th.uiFont;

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

            GameObject dim = new GameObject("Dim");
            dim.transform.SetParent(go.transform, false);
            RectTransform dRt = dim.AddComponent<RectTransform>();
            dRt.anchorMin = Vector2.zero; dRt.anchorMax = Vector2.one;
            dRt.offsetMin = Vector2.zero; dRt.offsetMax = Vector2.zero;
            dim.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.07f, 0.78f);

            GameObject card = new GameObject("Card");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(820f, 520f);
            card.AddComponent<Image>().color = th.ink;

            titleText = MakeTxt(card.transform, "Title", th.displayFont, 32, FontStyle.Bold, th.ochre,
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.84f), new Vector2(0.84f, 0.96f));
            subtitleText = MakeTxt(card.transform, "Sub", font, 17, FontStyle.Normal, th.ivory,
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.84f));

            Button escBtn = MakeBtn(card.transform, "EscBtn", font, th.brickRed,
                new Vector2(0.85f, 0.86f), new Vector2(0.96f, 0.94f), "ESC");
            escBtn.onClick.AddListener(Close);

            // Card Layer Mode
            cardLayerRoot = new GameObject("CardLayerRoot");
            cardLayerRoot.transform.SetParent(card.transform, false);
            RectTransform clRt = cardLayerRoot.AddComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.05f, 0.16f); clRt.anchorMax = new Vector2(0.95f, 0.70f);
            clRt.offsetMin = Vector2.zero; clRt.offsetMax = Vector2.zero;

            for (int i = 0; i < 4; i++)
            {
                int r = i / 2;
                int c = i % 2;
                float x0 = c * 0.52f;
                float yTop = 0.98f - r * 0.52f;
                Button b = MakeBtn(cardLayerRoot.transform, $"MiniItem_{i}", font, th.teal,
                    new Vector2(x0, yTop - 0.45f), new Vector2(x0 + 0.48f, yTop), $"Item {i}");
                int cap = i;
                b.onClick.AddListener(() => OnClickCardItem(cap));
                itemBtns[i] = b;
                itemBgs[i] = b.GetComponent<Image>();
                itemTexts[i] = b.GetComponentInChildren<Text>();
            }

            // Rhythm Mode
            rhythmRoot = new GameObject("RhythmRoot");
            rhythmRoot.transform.SetParent(card.transform, false);
            RectTransform rrRt = rhythmRoot.AddComponent<RectTransform>();
            rrRt.anchorMin = new Vector2(0.06f, 0.16f); rrRt.anchorMax = new Vector2(0.94f, 0.70f);
            rrRt.offsetMin = Vector2.zero; rrRt.offsetMax = Vector2.zero;

            GameObject track = new GameObject("Track");
            track.transform.SetParent(rhythmRoot.transform, false);
            RectTransform trRt = track.AddComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.04f, 0.62f); trRt.anchorMax = new Vector2(0.96f, 0.84f);
            trRt.offsetMin = Vector2.zero; trRt.offsetMax = Vector2.zero;
            track.AddComponent<Image>().color = new Color(0.06f, 0.10f, 0.13f, 1f);

            GameObject sweet = new GameObject("GreenZone");
            sweet.transform.SetParent(track.transform, false);
            rhythmSweetRect = sweet.AddComponent<RectTransform>();
            rhythmSweetRect.anchorMin = new Vector2(0.36f, 0f); rhythmSweetRect.anchorMax = new Vector2(0.64f, 1f);
            rhythmSweetRect.offsetMin = Vector2.zero; rhythmSweetRect.offsetMax = Vector2.zero;
            sweet.AddComponent<Image>().color = new Color(0.22f, 0.72f, 0.42f, 0.78f);

            GameObject cur = new GameObject("Needle");
            cur.transform.SetParent(track.transform, false);
            rhythmCursorRect = cur.AddComponent<RectTransform>();
            rhythmCursorRect.sizeDelta = new Vector2(12f, 0f);
            cur.AddComponent<Image>().color = th.ochre;

            GameObject pBg = new GameObject("ProgBg");
            pBg.transform.SetParent(rhythmRoot.transform, false);
            RectTransform pbRt = pBg.AddComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.04f, 0.45f); pbRt.anchorMax = new Vector2(0.96f, 0.54f);
            pbRt.offsetMin = Vector2.zero; pbRt.offsetMax = Vector2.zero;
            pBg.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

            GameObject pFill = new GameObject("ProgFill");
            pFill.transform.SetParent(pBg.transform, false);
            RectTransform pfRt = pFill.AddComponent<RectTransform>();
            pfRt.anchorMin = Vector2.zero; pfRt.anchorMax = Vector2.one;
            pfRt.offsetMin = Vector2.zero; pfRt.offsetMax = Vector2.zero;
            rhythmProgressFill = pFill.AddComponent<Image>();
            rhythmProgressFill.sprite = ExamPanicUITheme.WhiteSprite;
            rhythmProgressFill.type = Image.Type.Filled;
            rhythmProgressFill.fillMethod = Image.FillMethod.Horizontal;
            rhythmProgressFill.color = th.lightTeal;

            rhythmActionBtn = MakeBtn(rhythmRoot.transform, "ActionBtn", font, th.ochre,
                new Vector2(0.22f, 0.08f), new Vector2(0.78f, 0.34f), "ACTION [SPACE]");
            rhythmActionBtnTxt = rhythmActionBtn.GetComponentInChildren<Text>();
            rhythmActionBtnTxt.color = th.ink;
            rhythmActionBtnTxt.fontSize = 22;
            rhythmActionBtn.onClick.AddListener(OnClickRhythmAction);

            feedbackText = MakeTxt(card.transform, "Feedback", font, 17, FontStyle.Bold, th.sage,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.14f));

            go.SetActive(false);
        }

        private static Button MakeBtn(Transform parent, string name, Font font, Color col, Vector2 aMin, Vector2 aMax, string label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = col;
            Button b = go.AddComponent<Button>();
            b.targetGraphic = img;
            MakeTxt(go.transform, "Txt", font, 17, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = label;
            return b;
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
