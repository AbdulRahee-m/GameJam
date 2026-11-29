using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Plan v3 §5.1 — The Bathroom Phone:
    /// - Gives you ANY literal answer directly from the cistern during your washroom pass.
    /// - The cost is OPERATING it: 2-5 obnoxious pop-up ads with tiny random-corner X buttons + decoy X traps,
    ///   incoming spam calls with a climbing ringtone (decline within 2.5s or Invigilator marches straight to washroom!),
    ///   and a 3-answer battery limit while your pass clock keeps ticking!
    /// </summary>
    public class BathroomPhoneUI : MonoBehaviour
    {
        public static BathroomPhoneUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private Text batteryText;

        /// <summary>
        /// The pass clock, repeated on the phone screen. The HUD already counts it down, but this
        /// canvas sits at sortingOrder 86 against the HUD's 25 and covers the screen — so the one
        /// moment the player most needs to see the clock was the one moment it was hidden.
        /// </summary>
        private Text passClockText;
        private Text statusText;
        private GameObject answersPanel;
        private readonly Button[] qButtons = new Button[ExamPaperDeal.BlockCount];
        private readonly Text[] qBtnTexts = new Text[ExamPaperDeal.BlockCount];

        // Pop-up Ad overlay
        private GameObject adPanel;
        private Image adBg;
        private Text adHeadline;
        private Text adSubtext;
        private Text adCountText;
        private readonly GameObject[] adArt = new GameObject[6];
        private RectTransform realXRect;
        private RectTransform decoyXRect;
        private int adsRemaining;
        private int answersPulledThisRun;

        // Incoming Call overlay
        private GameObject callPanel;
        private Text callCallerText;
        private Text callTimerText;
        private bool callActive;
        private float callRingElapsed;
        private float nextCallTimer;
        private float ringBeepTimer;

        /// <summary>Headline, subtitle and which illustration goes with it.</summary>
        private static readonly (string title, string sub)[] Ads =
        {
            ("SPIN FOR AN INSTANT A+",  "One free spin remaining! Definitely not rigged!"),
            ("FREE CALCULATOR APP",     "Does sums! Probably! Download 400MB to find out!"),
            ("!! VIRUS DETECTED !!",    "Your phone has 1,308 problems. Tap anywhere to make it worse."),
            ("HOT TEXTBOOKS NEAR YOU",  "3 unread books in your area want to meet!"),
            ("BANANA LOAN APPROVED",    "You are pre-approved for 6,000 peels at only 480% APR!"),
            ("64GB MORE MEMORY",        "Download extra brain storage! Works on exams! It does not!"),
        };

        private static readonly string[] Callers =
        {
            "MOM (Calling...)",
            "SPAM LIKELY",
            "DENTIST REMINDER",
            "EXTENDED CAR WARRANTY",
            "UNKNOWN NUMBER"
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildPhoneUI();
        }

        public void Open()
        {
            CheatInventory inv = CheatInventory.Instance;
            if (inv == null || !inv.HasStashedPhone) return;

            IsOpen = true;
            callActive = false;
            callRingElapsed = 0f;
            nextCallTimer = Random.Range(7f, 13f);
            adsRemaining = Mathf.Clamp(2 + answersPulledThisRun, 2, 5);

            RefreshAnswersList();
            ShowNextAd();

            canvas.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioManager.Instance?.PlayDialogueBlip();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            callActive = false;
            canvas.gameObject.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (!IsOpen) return;

            RefreshPassClock();

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            float dt = Time.deltaTime;

            // Incoming call tension loop!
            if (!callActive)
            {
                nextCallTimer -= dt;
                if (nextCallTimer <= 0f)
                    TriggerIncomingCall();
            }
            else
            {
                callRingElapsed += dt;
                ringBeepTimer -= dt;
                if (ringBeepTimer <= 0f)
                {
                    ringBeepTimer = 0.42f;
                    float loud = Mathf.Lerp(0.28f, 1.0f, callRingElapsed / 2.6f);
                    AudioManager.Instance?.PlayPhoneRing(loud);
                }

                float left = Mathf.Max(0f, 2.6f - callRingElapsed);
                callTimerText.text = $"RINGING LOUDER! Decline in {left:0.0}s before the corridor hears!";

                if (callRingElapsed >= 2.6f)
                {
                    // Ringtone echoed down the corridor — Invigilator marches straight to Washroom!
                    callActive = false;
                    callPanel.SetActive(false);
                    AudioManager.Instance?.PlayTeacherAlert();
                    DialogueUI.Instance?.ShowInnerThought("INVIGILATOR", "IS THAT A PHONE RINGING IN THE RESTROOM?! I'm coming right there!", 4.0f);
                    GameObject player = GameObject.FindWithTag("Player");
                    if (player != null) InvigilatorAI.Instance?.StartOverdueWashroomSearch(player.transform);
                    Close();
                }
            }
        }

        // ===================== AD ARTWORK =====================
        // Six illustrations, each composed from rounded primitives, built once and shown one at a
        // time. A wall of red text reads as a placeholder; a rigged prize wheel reads as a scam,
        // which is the joke.

        /// <summary>One rounded rectangle in the ad's art area. Centre-anchored, degrees clockwise.</summary>
        private static Image Shape(Transform parent, string name, Vector2 pos, Vector2 size,
                                   Color col, float rotZ = 0f, int radius = 0)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            rt.localRotation = Quaternion.Euler(0f, 0f, rotZ);

            Image img = go.AddComponent<Image>();
            if (radius > 0)
            {
                img.sprite = AcademyUIArt.GetRoundedPill(Color.white, new Color(0f, 0f, 0f, 0f), radius, 0);
                img.type = Image.Type.Sliced;
            }
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private static Image Disc(Transform parent, string name, Vector2 pos, float d, Color col) =>
            Shape(parent, name, pos, new Vector2(d, d), col, 0f, Mathf.RoundToInt(d * 0.5f));

        private GameObject NewArtGroup(Transform parent, int index, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 150f);
            rt.sizeDelta = new Vector2(360f, 210f);
            go.SetActive(false);
            adArt[index] = go;
            return go;
        }

        private void BuildAdArtwork(Transform parent)
        {
            Color cream = AcademyUIArt.PaperCream;
            Color gold = AcademyUIArt.PostItYellow;
            Color navy = AcademyUIArt.NavyDeep;

            // 0. Prize wheel — eight wedges, a hub and a pointer.
            {
                Transform g = NewArtGroup(parent, 0, "Art_Wheel").transform;
                Disc(g, "Rim", Vector2.zero, 184f, cream);
                Color[] wedge = {
                    new Color(0.93f, 0.33f, 0.28f), new Color(0.98f, 0.76f, 0.26f),
                    new Color(0.32f, 0.74f, 0.52f), new Color(0.35f, 0.62f, 0.90f)
                };
                for (int i = 0; i < 8; i++)
                    Shape(g, $"Wedge{i}", Vector2.zero, new Vector2(26f, 164f), wedge[i % 4], i * 22.5f, 6);
                Disc(g, "Hub", Vector2.zero, 52f, navy);
                Disc(g, "HubDot", Vector2.zero, 20f, gold);
                Shape(g, "Pointer", new Vector2(0f, 104f), new Vector2(26f, 26f), gold, 45f, 4);
            }

            // 1. Calculator — body, screen, keypad.
            {
                Transform g = NewArtGroup(parent, 1, "Art_Calculator").transform;
                Shape(g, "Body", Vector2.zero, new Vector2(150f, 196f), navy, 0f, 16);
                Shape(g, "Screen", new Vector2(0f, 62f), new Vector2(116f, 48f), new Color(0.58f, 0.86f, 0.62f), 0f, 8);
                Shape(g, "Digits", new Vector2(22f, 62f), new Vector2(54f, 14f), new Color(0.12f, 0.26f, 0.18f), 0f, 4);
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 3; c++)
                        Shape(g, $"Key{r}{c}", new Vector2(-38f + c * 38f, 12f - r * 36f),
                              new Vector2(30f, 26f), (r == 3 && c == 2) ? gold : cream, 0f, 6);
            }

            // 2. Virus warning — shield, exclamation, scan line.
            {
                Transform g = NewArtGroup(parent, 2, "Art_Virus").transform;
                Shape(g, "Shield", new Vector2(0f, 6f), new Vector2(150f, 176f), new Color(0.88f, 0.22f, 0.20f), 0f, 48);
                Shape(g, "ShieldIn", new Vector2(0f, 6f), new Vector2(120f, 146f), cream, 0f, 40);
                Shape(g, "BangBar", new Vector2(0f, 26f), new Vector2(22f, 76f), new Color(0.88f, 0.22f, 0.20f), 0f, 8);
                Disc(g, "BangDot", new Vector2(0f, -36f), 24f, new Color(0.88f, 0.22f, 0.20f));
                Shape(g, "Scan", new Vector2(0f, -94f), new Vector2(250f, 12f), gold, 0f, 6);
                Shape(g, "ScanFill", new Vector2(-55f, -94f), new Vector2(140f, 12f), new Color(0.93f, 0.33f, 0.28f), 0f, 6);
            }

            // 3. Dating-app textbooks — three spines and a heart.
            {
                Transform g = NewArtGroup(parent, 3, "Art_Books").transform;
                Shape(g, "B1", new Vector2(-66f, -10f), new Vector2(46f, 150f), new Color(0.86f, 0.70f, 0.16f), -9f, 6);
                Shape(g, "B2", new Vector2(-10f, 0f), new Vector2(50f, 166f), new Color(0.42f, 0.55f, 0.78f), 3f, 6);
                Shape(g, "B3", new Vector2(48f, -8f), new Vector2(46f, 152f), new Color(0.52f, 0.36f, 0.68f), 11f, 6);
                Disc(g, "HeartL", new Vector2(86f, 74f), 42f, new Color(0.95f, 0.38f, 0.48f));
                Disc(g, "HeartR", new Vector2(116f, 74f), 42f, new Color(0.95f, 0.38f, 0.48f));
                Shape(g, "HeartTip", new Vector2(101f, 56f), new Vector2(42f, 42f), new Color(0.95f, 0.38f, 0.48f), 45f, 4);
            }

            // 4. Banana loan — a banana made of three arcs, plus coins.
            {
                Transform g = NewArtGroup(parent, 4, "Art_Banana").transform;
                Shape(g, "Peel1", new Vector2(-44f, 16f), new Vector2(104f, 44f), new Color(0.96f, 0.82f, 0.26f), 38f, 22);
                Shape(g, "Peel2", new Vector2(6f, -22f), new Vector2(124f, 46f), new Color(0.98f, 0.86f, 0.32f), 4f, 23);
                Shape(g, "Peel3", new Vector2(62f, 10f), new Vector2(100f, 44f), new Color(0.96f, 0.82f, 0.26f), -40f, 22);
                Shape(g, "Stem", new Vector2(-86f, 52f), new Vector2(26f, 30f), new Color(0.44f, 0.34f, 0.14f), 30f, 8);
                Disc(g, "Coin1", new Vector2(-96f, -60f), 46f, gold);
                Disc(g, "Coin2", new Vector2(-58f, -70f), 46f, gold);
                Disc(g, "Coin3", new Vector2(-20f, -60f), 46f, gold);
            }

            // 5. Memory upgrade — a RAM stick with contacts and a loading bar.
            {
                Transform g = NewArtGroup(parent, 5, "Art_Memory").transform;
                Shape(g, "Stick", new Vector2(0f, 24f), new Vector2(250f, 92f), new Color(0.22f, 0.62f, 0.52f), 0f, 10);
                for (int i = 0; i < 5; i++)
                    Shape(g, $"Chip{i}", new Vector2(-96f + i * 48f, 32f), new Vector2(36f, 44f), navy, 0f, 4);
                for (int i = 0; i < 14; i++)
                    Shape(g, $"Pin{i}", new Vector2(-110f + i * 17f, -28f), new Vector2(10f, 20f), gold, 0f, 2);
                Shape(g, "BarBg", new Vector2(0f, -78f), new Vector2(250f, 20f), cream, 0f, 10);
                Shape(g, "BarFill", new Vector2(-62f, -78f), new Vector2(126f, 20f), new Color(0.32f, 0.74f, 0.52f), 0f, 10);
            }
        }

        private void RefreshPassClock()
        {
            ExamPhaseController ex = ExamPhaseController.Instance;
            if (passClockText == null || ex == null) return;

            if (ex.PassOverdueTriggered)
            {
                passClockText.text = "PASS EXPIRED — HE IS ON HIS WAY. PUT IT AWAY.";
                passClockText.color = AcademyUIArt.AlertRed;
                return;
            }

            float left = Mathf.Max(0f, ex.PassTimeRemaining);
            passClockText.text = $"WASHROOM PASS   {left:0.0}s";
            passClockText.color = left <= 10f ? AcademyUIArt.AlertRed : AcademyUIArt.PostItYellow;
        }

        private void TriggerIncomingCall()
        {
            callActive = true;
            callRingElapsed = 0f;
            ringBeepTimer = 0f;
            callCallerText.text = Callers[Random.Range(0, Callers.Length)];
            callPanel.SetActive(true);
        }

        private void OnClickDeclineCall()
        {
            callActive = false;
            callPanel.SetActive(false);
            nextCallTimer = Random.Range(11f, 18f);
            AudioManager.Instance?.PlayDialogueBlip();
            statusText.text = "Whew! Declined the call before anyone heard it!";
        }

        private void ShowNextAd()
        {
            if (adsRemaining <= 0)
            {
                adPanel.SetActive(false);
                answersPanel.SetActive(true);
                RefreshAnswersList();
                return;
            }

            answersPanel.SetActive(false);
            adPanel.SetActive(true);

            int ad = Random.Range(0, Ads.Length);
            for (int i = 0; i < adArt.Length; i++)
                if (adArt[i] != null) adArt[i].SetActive(i == ad);

            adHeadline.text = Ads[ad].title;
            adSubtext.text = Ads[ad].sub;
            adCountText.text = $"Pop-up Ad ({adsRemaining} left before Answer Browser loads)";
            adBg.color = Color.HSVToRGB(Random.Range(0f, 1f), 0.72f, 0.78f);

            // Place real X at random corner (tiny 20x20px target!) & decoy X dangerously close!
            Vector2[] corners =
            {
                new Vector2(0.06f, 0.90f),
                new Vector2(0.92f, 0.90f),
                new Vector2(0.06f, 0.14f),
                new Vector2(0.92f, 0.14f)
            };
            int cIdx = Random.Range(0, corners.Length);
            Vector2 realAnchor = corners[cIdx];
            Vector2 decoyAnchor = new Vector2(
                Mathf.Clamp(realAnchor.x + (realAnchor.x > 0.5f ? -0.09f : 0.09f), 0.05f, 0.95f),
                realAnchor.y
            );

            realXRect.anchorMin = realAnchor; realXRect.anchorMax = realAnchor;
            realXRect.anchoredPosition = Vector2.zero;

            decoyXRect.anchorMin = decoyAnchor; decoyXRect.anchorMax = decoyAnchor;
            decoyXRect.anchoredPosition = Vector2.zero;
        }

        private void OnClickRealCloseAd()
        {
            adsRemaining--;
            AudioManager.Instance?.PlayDialogueBlip();
            ShowNextAd();
        }

        private void OnClickDecoyAd()
        {
            adsRemaining = Mathf.Min(6, adsRemaining + 1);
            AudioManager.Instance?.PlayTeacherAlert();
            ShowNextAd();
        }

        private void RefreshAnswersList()
        {
            CheatInventory inv = CheatInventory.Instance;
            ExamPaperDeal deal = ExamPhaseController.Instance != null ? ExamPhaseController.Instance.ActiveDeal : null;
            int bat = inv != null ? inv.PhoneBatteryAnswersLeft : 0;
            batteryText.text = $"BATTERY: {bat} / 3 ANSWERS LEFT";
            batteryText.color = bat <= 1 ? new Color(0.96f, 0.45f, 0.40f) : new Color(0.50f, 0.94f, 0.65f);

            if (deal == null) return;
            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                ExamBlockState blk = deal.BlockAt(i);
                if (blk == null) continue;
                bool known = blk.IsAnswerKnown || blk.IsInked;
                qButtons[i].interactable = bat > 0 && !known;
                qBtnTexts[i].text = known
                    ? $"Question {i + 1}: {blk.question.correctValue} (Memorized)"
                    : $"Question {i + 1}: {blk.question.shortPrompt}  —  Tap to look up";
            }
        }

        private void OnClickLookupQuestion(int idx)
        {
            CheatInventory inv = CheatInventory.Instance;
            ExamPhaseController ex = ExamPhaseController.Instance;
            if (inv == null || ex == null || ex.ActiveDeal == null) return;
            if (!inv.ConsumePhoneBattery())
            {
                statusText.text = "Battery dead! Hide the phone and get back to your seat!";
                AudioManager.Instance?.PlayTeacherAlert();
                return;
            }

            answersPulledThisRun++;
            ExamBlockState blk = ex.ActiveDeal.BlockAt(idx);
            if (blk != null)
            {
                blk.unwrittenMemory = ExamPaperDeal.MarksPerBlock;
                AudioManager.Instance?.PlayPickupSuccess();
                statusText.text = $"Got it! Question {idx + 1} is \"{blk.question.correctValue}\".";
            }

            if (inv.PhoneBatteryAnswersLeft > 0)
            {
                adsRemaining = Mathf.Clamp(2 + answersPulledThisRun, 2, 5);
                ShowNextAd();
            }
            else
            {
                RefreshAnswersList();
            }
        }

        private void BuildPhoneUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            Font font = th.uiFont;

            GameObject go = new GameObject("BathroomPhone_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 86;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Sleek Rounded Smartphone Frame with Brass Accent Bezel!
            GameObject bezel = new GameObject("PhoneBezel");
            bezel.transform.SetParent(go.transform, false);
            RectTransform bRt = bezel.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0.5f); bRt.anchorMax = new Vector2(0.5f, 0.5f);
            bRt.sizeDelta = new Vector2(540f, 840f);
            Image bzImg = bezel.AddComponent<Image>();
            bzImg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.NavyDeep, AcademyUIArt.BrassGold, 44, 4);
            bzImg.type = Image.Type.Sliced;

            // Top Phone Speaker Notch
            GameObject notch = new GameObject("SpeakerNotch");
            notch.transform.SetParent(bezel.transform, false);
            RectTransform nRt = notch.AddComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.36f, 0.962f); nRt.anchorMax = new Vector2(0.64f, 0.980f);
            nRt.offsetMin = nRt.offsetMax = Vector2.zero;
            notch.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.09f);

            // Top Phone Status Bar
            batteryText = MakeTxt(bezel.transform, "Battery", font, 17, FontStyle.Bold, new Color(0.52f, 0.94f, 0.68f),
                TextAnchor.MiddleLeft, new Vector2(0.06f, 0.91f), new Vector2(0.72f, 0.958f));
            Button escBtn = MakeBtn(bezel.transform, "ClosePhone", font, AcademyUIArt.AlertRed,
                new Vector2(0.74f, 0.915f), new Vector2(0.94f, 0.956f), "HIDE");
            escBtn.onClick.AddListener(Close);

            // The pass clock, full width under the status bar. Ads and calls eat this, not game time.
            passClockText = MakeTxt(bezel.transform, "PassClock", font, 22, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.860f), new Vector2(0.94f, 0.906f));

            // Answers Panel (Warm Cream App Feed!)
            answersPanel = new GameObject("AnswersPanel");
            answersPanel.transform.SetParent(bezel.transform, false);
            RectTransform apRt = answersPanel.AddComponent<RectTransform>();
            apRt.anchorMin = new Vector2(0.045f, 0.105f); apRt.anchorMax = new Vector2(0.955f, 0.90f);
            apRt.offsetMin = Vector2.zero; apRt.offsetMax = Vector2.zero;
            Image apBg = answersPanel.AddComponent<Image>();
            apBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.Navy, 10, 2);
            apBg.type = Image.Type.Sliced;

            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                float yTop = 0.975f - i * 0.12f;
                Button qb = MakeBtn(answersPanel.transform, $"PhoneQ_{i}", font, AcademyUIArt.Navy,
                    new Vector2(0.03f, yTop - 0.105f), new Vector2(0.97f, yTop), $"Question {i + 1}");
                Text qt = qb.GetComponentInChildren<Text>();
                qt.fontSize = 15;
                qt.alignment = TextAnchor.MiddleLeft;
                qt.GetComponent<RectTransform>().offsetMin = new Vector2(12f, 0f);
                int cap = i;
                qb.onClick.AddListener(() => OnClickLookupQuestion(cap));
                qButtons[i] = qb;
                qBtnTexts[i] = qt;
            }

            // Comic Pop-Up Ad Overlay
            adPanel = new GameObject("PopupAdPanel");
            adPanel.transform.SetParent(bezel.transform, false);
            RectTransform adRt = adPanel.AddComponent<RectTransform>();
            adRt.anchorMin = new Vector2(0.045f, 0.105f); adRt.anchorMax = new Vector2(0.955f, 0.90f);
            adRt.offsetMin = Vector2.zero; adRt.offsetMax = Vector2.zero;
            adBg = adPanel.AddComponent<Image>();
            adBg.sprite = AcademyUIArt.GetChamferedPanel(new Color(0.86f, 0.28f, 0.24f), AcademyUIArt.PostItYellow, 14, 4);
            adBg.type = Image.Type.Sliced;

            adHeadline = MakeTxt(adPanel.transform, "AdTitle", th.displayFont, 34, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.46f));
            adSubtext = MakeTxt(adPanel.transform, "AdSub", font, 18, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.15f), new Vector2(0.94f, 0.29f));
            adCountText = MakeTxt(adPanel.transform, "AdCount", font, 16, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.14f));

            BuildAdArtwork(adPanel.transform);

            Button realX = MakeBtn(adPanel.transform, "RealX", font, AcademyUIArt.AlertRed,
                Vector2.zero, Vector2.zero, "X");
            realXRect = realX.GetComponent<RectTransform>();
            realXRect.sizeDelta = new Vector2(30f, 30f);
            realX.GetComponentInChildren<Text>().fontSize = 15;
            realX.onClick.AddListener(OnClickRealCloseAd);

            Button decoyX = MakeBtn(adPanel.transform, "DecoyX", font, new Color(0.32f, 0.24f, 0.26f, 0.88f),
                Vector2.zero, Vector2.zero, "x");
            decoyXRect = decoyX.GetComponent<RectTransform>();
            decoyXRect.sizeDelta = new Vector2(28f, 28f);
            decoyX.GetComponentInChildren<Text>().fontSize = 13;
            decoyX.onClick.AddListener(OnClickDecoyAd);

            // Incoming Call Overlay
            callPanel = new GameObject("IncomingCallPanel");
            callPanel.transform.SetParent(bezel.transform, false);
            RectTransform cpRt = callPanel.AddComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0.045f, 0.105f); cpRt.anchorMax = new Vector2(0.955f, 0.90f);
            cpRt.offsetMin = Vector2.zero; cpRt.offsetMax = Vector2.zero;
            Image cpImg = callPanel.AddComponent<Image>();
            cpImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.AlertRed, 14, 4);
            cpImg.type = Image.Type.Sliced;

            MakeTxt(callPanel.transform, "CallLbl", font, 21, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleCenter, new Vector2(0.1f, 0.72f), new Vector2(0.9f, 0.84f)).text = "INCOMING CALL";
            callCallerText = MakeTxt(callPanel.transform, "Caller", th.displayFont, 38, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.54f), new Vector2(0.92f, 0.72f));
            callTimerText = MakeTxt(callPanel.transform, "CallTimer", font, 18, FontStyle.Bold, AcademyUIArt.AlertRed,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.52f));

            Button declineBtn = MakeBtn(callPanel.transform, "DeclineBtn", font, AcademyUIArt.AlertRed,
                new Vector2(0.16f, 0.14f), new Vector2(0.84f, 0.30f), "DECLINE CALL");
            declineBtn.GetComponentInChildren<Text>().fontSize = 22;
            declineBtn.onClick.AddListener(OnClickDeclineCall);
            callPanel.SetActive(false);

            statusText = MakeTxt(bezel.transform, "Status", font, 16, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.095f));
            statusText.text = "Close pop-up ads quickly and silence incoming calls!";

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
            img.sprite = AcademyUIArt.GetRoundedPill(col, AcademyUIArt.BrassGold, 12, 2);
            img.type = Image.Type.Sliced;
            Button b = go.AddComponent<Button>();
            b.targetGraphic = img;
            MakeTxt(go.transform, "Txt", font, 15, FontStyle.Bold, AcademyUIArt.PaperCream, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = label;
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
