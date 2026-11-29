using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// [ESC] pause menu, and the only place in the game that explains how any of the cheating
    /// actually works. Everything else teaches by one-off popup, which is gone the moment you
    /// look away — this is the page you can come back to mid-run and read properly.
    ///
    /// Opens only when nothing else owns the screen, so it never fights the paper, the phone,
    /// the laptop or a minigame for [ESC].
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        public static PauseMenuUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        /// <summary>True while this menu owns [ESC], so the player controller leaves it alone.</summary>
        public static bool OwnsEscape => Instance != null && (Instance.IsOpen || Instance.escapeGuard > 0f);

        private enum Tab { Cheats, Controls }

        private Canvas canvas;
        private RectTransform scrollContent;
        private Text bodyText;
        private Text tabTitle;
        private Image cheatsTabBg;
        private Image controlsTabBg;
        private Tab activeTab = Tab.Cheats;
        private float escapeGuard;
        private float scrollY;
        private float maxScroll;
        private float savedTimeScale = 1f;

        // ===================== THE REFERENCE =====================
        // Written as "what it is / how you set it up / how you use it / what it costs", because
        // the question players actually have is never "what is this", it is "what do I do next".

        private static readonly (string title, string body)[] CheatEntries =
        {
            ("TODAY'S THEORY — START HERE",
             "Every exam day uses one of five absurd theories, and the paper draws 8 questions from that theory's 10.\n" +
             "SET UP: Class 102 teacher's desk — search it for the exam slip.\n" +
             "WHY IT MATTERS: Almost nothing else works until you know this. The right textbook, the right notes and " +
             "the UV crib all depend on knowing which theory is being set. Grab a book without reading the slip and " +
             "you are picking one of five at random."),

            ("COFFEE-STAINED LOUNGE NOTES",
             "The three questions she has definitely decided to set today.\n" +
             "SET UP: Teachers' Room coffee desk. Hold the LEFT MOUSE BUTTON and scrub the napkin across the three " +
             "espresso puddles — you have to keep the mouse moving, not just hold it still.\n" +
             "USE: Nothing to press. The three questions stay on a card in your prep HUD until the bell, and those " +
             "pages are STARRED in the library textbook when you open it.\n" +
             "WHY: The textbook has 10 passages and you have 5 minutes. This tells you which 3 to actually read. " +
             "It skips any question you already have an answer for from another favour."),

            ("THE LIBRARY TEXTBOOK",
             "Five books on the library shelf, one per theory, each with a passage for all 10 of its questions.\n" +
             "SET UP: Take the one matching today's theory. [B] reads it while you carry it. Then either hide it " +
             "behind the Washroom Bin, or simply still be holding it at the bell — it gets taped under your desk.\n" +
             "USE: Hidden in the washroom, read it on your pass. Taped under the desk, [B] reads it in your seat, " +
             "which the invigilator can see the whole time.\n" +
             "COSTS: One look only. The passages state facts in prose and NEVER name an answer box — you still have " +
             "to remember the figure and tick the box yourself. The wrong book is worth nothing."),

            ("THE BATHROOM PHONE",
             "The only thing in the game that hands you a literal answer, and the worst thing to operate.\n" +
             "SET UP: Find the lost phone — it moves each day between the lounge sofa, the corridor lockers and " +
             "Class 102. Then hide it in the Washroom Toilet Cistern before the bell. Carry it in on a Bag Sweep " +
             "day and it is confiscated at the door.\n" +
             "USE: Take a washroom pass, pull it out, and fight through the pop-up ads — the real close button is " +
             "tiny and there is a decoy next to it that opens another ad. Incoming calls ring LOUDER over 2.6 " +
             "seconds; decline them or the corridor hears it.\n" +
             "COSTS: 3 answers of battery. Your pass clock runs the whole time. If the pass expires while the " +
             "phone is out, there is no talking your way out of it."),

            ("UV INK CRIB",
             "Answers written on your own forearm in ink only a penlight can see.\n" +
             "SET UP: Two steps. Mix the ink at Science Lab Bench 3, THEN go to Washroom Mirror 1 and write — and " +
             "writing is only possible if you have read the exam slip, because otherwise you do not know what to " +
             "write. Two questions go on your arm.\n" +
             "USE: Hold [2] at the desk.\n" +
             "COSTS: One look. The invigilator standing near your desk while it is lit is very bad."),

            ("BRIBING A CLASSMATE",
             "Pay someone to help, and hope they do not go straight to the office.\n" +
             "SET UP: Principal's Laptop (lure her out of the office first). The register shows every classmate's " +
             "average AND their disciplinary rating. The rating is both how likely they are to accept and how " +
             "likely they are to betray you — the brilliant delinquent is the most tempting and the most dangerous.\n" +
             "USE: [G] makes them angle their paper toward you. [T] taps out a question number and they tap the " +
             "answer back, which you count BY EAR — nothing is displayed, and miscounting means marking the wrong box.\n" +
             "COSTS: 3 favours shared between [G] and [T], 20 seconds apart. They can betray you the moment you " +
             "pay, or on any request, and a betrayal ends the run on the spot."),

            ("SEATING & DESK MIRRORS",
             "Decide where you sit and what you can see from there.\n" +
             "SET UP: Principal's Laptop, seating tab. Move yourself to any free desk — each one shows its " +
             "neighbours, its sightlines and how often the invigilator walks past. You can also stick up to two " +
             "compact mirrors on other students' desks.\n" +
             "USE: [M] in the exam looks into a placed mirror. The reflection is blurred — drive the focus ring " +
             "with the mouse wheel against the drift until the boxes resolve.\n" +
             "COSTS: An Overcast notice makes the blur far worse. A mirror on a desk she walks past gets found."),

            ("THE SNEEZING CLASSMATE",
             "A distraction on a timer, which is really a rhythm to work to.\n" +
             "SET UP: Take an ice cream from the lounge snack table and assign it to a classmate on the laptop.\n" +
             "USE: Nothing. They sneeze every 20-30 seconds all exam, and the invigilator looks away for about 5 " +
             "seconds each time. Listen for the sniff two seconds before and time your peek to land inside it."),

            ("PAID DISTRACTIONS & THE PRANK REMOTE",
             "SET UP: Pay a loud, low-discipline classmate on the laptop to cause a scene, or take the prank remote " +
             "from the staff lounge.\n" +
             "USE: The paid scene fires on its own cue. The remote is [3] at the desk.\n" +
             "WHY: Some things need a longer window than one distraction buys. Stack them."),

            ("WASHROOM PASS",
             "Your only trip out of the hall, and everything out there depends on it.\n" +
             "USE: [H] raises your hand, then pick an excuse — each one works once per run, and she weighs how " +
             "long the exam has been running, how often you have asked, and how suspicious you already are.\n" +
             "COSTS: 30 seconds, which the ads, the mirror slips and your stash all eat out of."),

            ("AT THE DESK",
             "[P] opens the question paper and you tick the boxes. Ticking scores NOTHING — put the paper down and " +
             "hold [SPACE] to ink each answer in, 1.35s each, and an interrupted line is scrubbed out.\n" +
             "[S] acts innocent and bleeds suspicion back down.\n" +
             "[A]/[D] lean to peek at a neighbour's paper.\n" +
             "[ENTER] hands in early once you are clear of a fail, and unused prep seconds are already banked as " +
             "bonus marks — leaving prep early is worth up to +10."),

            ("GRADES",
             "8 questions, 12.5 marks each, all or nothing per question.\n" +
             "45 marks or fewer is an F, and so is getting caught, missing the late bell, or being absent when " +
             "papers are collected.\n" +
             "C above 45 · B at 62.5 · A at 87.5 · S at 100 with no warnings."),
        };

        private static readonly (string keys, string what)[] ControlRows =
        {
            ("W A S D", "Move"),
            ("Mouse", "Look"),
            ("E", "Interact — hold for some things"),
            ("Q", "Swap which carried item is in your hands"),
            ("B", "Read the textbook you are carrying or hid under the desk"),
            ("R", "End prep early and run for the hall (banks bonus marks)"),
            ("P", "Open the question paper and tick answers"),
            ("SPACE", "Hold to ink a ticked answer onto the sheet"),
            ("TAB", "Jump to the next unanswered question"),
            ("H", "Raise your hand for a washroom pass"),
            ("G", "Bribed classmate angles their paper"),
            ("T", "Tap code — count their taps by ear"),
            ("M", "Look into a placed desk mirror"),
            ("1 / 2 / 4", "Hold — crib sheet / UV penlight / bottle label"),
            ("3", "Prank remote distraction"),
            ("F", "Kai's pencil-case scene"),
            ("K", "Hold — read her answer key while she is distracted"),
            ("S", "Act innocent"),
            ("ENTER", "Hand in and leave early"),
            ("ESC", "This menu"),
        };

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildUI();
        }

        private void OnDisable()
        {
            // Never leave the game frozen because this object went away while paused.
            if (IsOpen) { IsOpen = false; Time.timeScale = savedTimeScale <= 0f ? 1f : savedTimeScale; }
        }

        private void Update()
        {
            if (escapeGuard > 0f) escapeGuard -= Time.unscaledDeltaTime;

            // Belt and braces: a zero time scale with no menu up is always a bug, and an
            // unrecoverable one for the player.
            if (!IsOpen && Time.timeScale <= 0f) Time.timeScale = 1f;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (IsOpen)
            {
                if (kb.escapeKey.wasPressedThisFrame && escapeGuard <= 0f) Close();

                Mouse mouse = Mouse.current;
                if (mouse != null)
                {
                    float wheel = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(wheel) > 0.01f) ScrollBy(-wheel * 0.5f);
                }
                if (kb.downArrowKey.isPressed) ScrollBy(620f * Time.unscaledDeltaTime);
                if (kb.upArrowKey.isPressed) ScrollBy(-620f * Time.unscaledDeltaTime);
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame && escapeGuard <= 0f && CanOpenNow()) Open();
        }

        /// <summary>Pause is for the world, not for a dialog. Anything already modal keeps [ESC].</summary>
        private static bool CanOpenNow()
        {
            GameFlowManager flow = GameFlowManager.Instance;
            if (flow == null) return false;
            if (flow.CurrentPhase != GamePhase.PrepPhase &&
                flow.CurrentPhase != GamePhase.BellRush &&
                flow.CurrentPhase != GamePhase.ExamPhase) return false;

            if (CutsceneManager.Instance != null && CutsceneManager.Instance.IsPlaying) return false;
            if (StartMenuUI.Instance != null && StartMenuUI.Instance.IsOpen) return false;
            if (SeatingChartUI.Instance != null && SeatingChartUI.Instance.IsOpen) return false;
            if (PrepPuzzleUI.Instance != null && PrepPuzzleUI.Instance.IsOpen) return false;
            if (InteractiveCheatMiniUI.Instance != null && InteractiveCheatMiniUI.Instance.IsOpen) return false;
            if (BathroomPhoneUI.Instance != null && BathroomPhoneUI.Instance.IsOpen) return false;
            if (MirrorFocusUI.Instance != null && MirrorFocusUI.Instance.IsOpen) return false;
            if (ExamPaperUI.Instance != null && ExamPaperUI.Instance.IsOpen) return false;
            if (TheoryBookReader.Instance != null && TheoryBookReader.Instance.IsOpen) return false;
            return true;
        }

        public void Open()
        {
            IsOpen = true;
            escapeGuard = 0.25f;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            canvas.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SetTab(activeTab);
            AudioManager.Instance?.PlayDialogueBlip();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            escapeGuard = 0.25f;
            Time.timeScale = savedTimeScale <= 0f ? 1f : savedTimeScale;

            canvas.gameObject.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void ScrollBy(float delta)
        {
            scrollY = Mathf.Clamp(scrollY + delta, 0f, Mathf.Max(0f, maxScroll));
            if (scrollContent != null) scrollContent.anchoredPosition = new Vector2(0f, scrollY);
        }

        private void SetTab(Tab tab)
        {
            activeTab = tab;
            ExamPanicUITheme th = ExamPanicUITheme.Current;

            cheatsTabBg.color = tab == Tab.Cheats ? AcademyUIArt.PostItYellow : new Color(1f, 1f, 1f, 0.07f);
            controlsTabBg.color = tab == Tab.Controls ? AcademyUIArt.PostItYellow : new Color(1f, 1f, 1f, 0.07f);

            if (tab == Tab.Cheats)
            {
                tabTitle.text = "HOW THE CHEATING WORKS";
                List<string> parts = new List<string>();
                foreach (var e in CheatEntries)
                    parts.Add($"<b>{e.title}</b>\n{e.body}");
                bodyText.text = string.Join("\n\n\n", parts);
            }
            else
            {
                tabTitle.text = "CONTROLS";
                List<string> parts = new List<string>();
                foreach (var r in ControlRows)
                    parts.Add($"<b>{r.keys}</b>\n{r.what}");
                bodyText.text = string.Join("\n\n", parts);
            }

            // Let the layout settle, then size the scroll range to the text we just set.
            Canvas.ForceUpdateCanvases();
            float h = bodyText.preferredHeight;
            scrollContent.sizeDelta = new Vector2(scrollContent.sizeDelta.x, h + 40f);
            maxScroll = Mathf.Max(0f, h + 40f - 612f);
            scrollY = 0f;
            scrollContent.anchoredPosition = Vector2.zero;
        }

        // ===================== BUILD =====================

        private void BuildUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            Font disp = th.displayFont != null ? th.displayFont : th.uiFont;
            Font ui = th.uiFont;

            GameObject go = new GameObject("PauseMenu_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 94;
            go.AddComponent<GraphicRaycaster>();
            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Dimmed world behind, so the card reads as a page held up rather than a floating box.
            GameObject dim = new GameObject("Dim");
            dim.transform.SetParent(go.transform, false);
            Stretch(dim.AddComponent<RectTransform>());
            dim.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.07f, 0.82f);

            GameObject card = new GameObject("Card");
            card.transform.SetParent(go.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(1280f, 800f);
            cardRt.anchoredPosition = Vector2.zero;
            Image cardImg = card.AddComponent<Image>();
            cardImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 18, 4);
            cardImg.type = Image.Type.Sliced;
            Shadow sh = card.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
            sh.effectDistance = new Vector2(0f, -10f);

            // Masthead
            GameObject head = new GameObject("Masthead");
            head.transform.SetParent(card.transform, false);
            RectTransform hRt = head.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0.886f); hRt.anchorMax = new Vector2(1f, 1f);
            hRt.offsetMin = new Vector2(4f, 0f); hRt.offsetMax = new Vector2(-4f, -4f);
            Image hImg = head.AddComponent<Image>();
            hImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 16, 3);
            hImg.type = Image.Type.Sliced;

            MakeTxt(head.transform, "Title", disp, 36, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0f), new Vector2(0.7f, 1f)).text = "PAUSED";
            MakeTxt(head.transform, "Sub", ui, 16, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleRight, new Vector2(0.55f, 0f), new Vector2(0.97f, 1f))
                .text = "WESTWOOD ACADEMY  ·  [ESC] resume  ·  wheel / arrows scroll";

            // Left rail
            BuildRailButton(card.transform, ui, "TabCheats", 0.735f, 0.845f, "HOW TO CHEAT", out cheatsTabBg,
                () => SetTab(Tab.Cheats));
            BuildRailButton(card.transform, ui, "TabControls", 0.610f, 0.720f, "CONTROLS", out controlsTabBg,
                () => SetTab(Tab.Controls));

            Image ignored;
            BuildRailButton(card.transform, ui, "BtnResume", 0.120f, 0.230f, "RESUME  [ESC]", out ignored, Close);
            BuildRailButton(card.transform, ui, "BtnRestart", 0.020f, 0.110f, "RESTART RUN", out ignored,
                () => { Time.timeScale = 1f; IsOpen = false; canvas.gameObject.SetActive(false); GameFlowManager.Instance?.RestartFullRun(); });

            // Reading pane
            GameObject pane = new GameObject("Pane");
            pane.transform.SetParent(card.transform, false);
            RectTransform pRt = pane.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.255f, 0.028f); pRt.anchorMax = new Vector2(0.975f, 0.870f);
            pRt.offsetMin = pRt.offsetMax = Vector2.zero;
            Image pImg = pane.AddComponent<Image>();
            pImg.sprite = AcademyUIArt.GetRoundedCard(new Color(1f, 1f, 1f, 0.55f), AcademyUIArt.HairlineDark, 12, 1);
            pImg.type = Image.Type.Sliced;

            tabTitle = MakeTxt(pane.transform, "PaneTitle", disp, 22, FontStyle.Bold, AcademyUIArt.Navy,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.935f), new Vector2(0.97f, 0.995f));

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(pane.transform, false);
            RectTransform vRt = viewport.AddComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.03f, 0.02f); vRt.anchorMax = new Vector2(0.97f, 0.925f);
            vRt.offsetMin = vRt.offsetMax = Vector2.zero;
            viewport.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewport.AddComponent<Mask>().showMaskGraphic = false;

            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            scrollContent = content.AddComponent<RectTransform>();
            scrollContent.anchorMin = new Vector2(0f, 1f); scrollContent.anchorMax = new Vector2(1f, 1f);
            scrollContent.pivot = new Vector2(0.5f, 1f);
            scrollContent.sizeDelta = new Vector2(0f, 2400f);
            scrollContent.anchoredPosition = Vector2.zero;

            bodyText = content.AddComponent<Text>();
            bodyText.font = ui;
            bodyText.fontSize = 17;
            bodyText.color = AcademyUIArt.Navy;
            bodyText.alignment = TextAnchor.UpperLeft;
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.lineSpacing = 1.22f;
            bodyText.supportRichText = true;

            canvas.gameObject.SetActive(false);
        }

        private void BuildRailButton(Transform parent, Font ui, string name, float y0, float y1,
                                     string label, out Image bg, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.028f, y0); rt.anchorMax = new Vector2(0.235f, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            bg = go.AddComponent<Image>();
            bg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 14, 2);
            bg.type = Image.Type.Sliced;
            bg.color = new Color(1f, 1f, 1f, 0.07f);

            go.AddComponent<Button>().onClick.AddListener(onClick);
            MakeTxt(go.transform, "Lbl", ui, 18, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0f), new Vector2(0.95f, 1f)).text = label;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static Text MakeTxt(Transform parent, string name, Font font, int size, FontStyle style,
                                    Color col, TextAnchor anchor, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Text t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style; t.color = col;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
