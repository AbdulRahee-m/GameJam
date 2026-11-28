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

        private static readonly string[] AdTitles =
        {
            "CONGRATS!! YOU ARE VISITOR #999,999!",
            "PRINCIPALS HATE THIS ONE WEIRD TRICK!",
            "FREE SCIENTIFIC CALCULATOR — CLICK NOW!",
            "HOT SINGLE TEXTBOOKS IN YOUR AREA!",
            "DOWNLOAD 64GB MORE MEMORY INSTANTLY!",
            "URGENT: YOUR PENCIL WARRANTY EXPIRED!",
            "SPIN THE WHEEL FOR AN INSTANT A+!!"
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

            adHeadline.text = AdTitles[Random.Range(0, AdTitles.Length)];
            adSubtext.text = "Find the REAL tiny [X] to close — watch out for the fake decoy [x]!";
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
                    ? $"Q{i + 1}: {blk.question.shortPrompt}  →  [{blk.question.playerBox}] {blk.question.correctValue} (KNOWN)"
                    : $"Q{i + 1}: {blk.question.shortPrompt}   [TAP TO LOOK UP]";
            }
        }

        private void OnClickLookupQuestion(int idx)
        {
            CheatInventory inv = CheatInventory.Instance;
            ExamPhaseController ex = ExamPhaseController.Instance;
            if (inv == null || ex == null || ex.ActiveDeal == null) return;
            if (!inv.ConsumePhoneBattery())
            {
                statusText.text = "PHONE DEAD! 0% battery — stash it and run back!";
                AudioManager.Instance?.PlayTeacherAlert();
                return;
            }

            answersPulledThisRun++;
            ExamBlockState blk = ex.ActiveDeal.BlockAt(idx);
            if (blk != null)
            {
                blk.unwrittenMemory = ExamPaperDeal.MarksPerBlock;
                AudioManager.Instance?.PlayPickupSuccess();
                statusText.text = $"ANSWER FOUND! Q{idx + 1} = Box {blk.question.playerBox} ({blk.question.correctValue})! Memorized!";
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

            // Phone Bezel centered
            GameObject bezel = new GameObject("PhoneBezel");
            bezel.transform.SetParent(go.transform, false);
            RectTransform bRt = bezel.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0.5f); bRt.anchorMax = new Vector2(0.5f, 0.5f);
            bRt.sizeDelta = new Vector2(540f, 820f);
            bezel.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.12f, 0.98f);

            // Top Phone Status Bar
            batteryText = MakeTxt(bezel.transform, "Battery", font, 17, FontStyle.Bold, new Color(0.5f, 0.94f, 0.65f),
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.93f), new Vector2(0.75f, 0.985f));
            Button escBtn = MakeBtn(bezel.transform, "ClosePhone", font, th.brickRed,
                new Vector2(0.78f, 0.935f), new Vector2(0.95f, 0.985f), "HIDE [ESC]");
            escBtn.onClick.AddListener(Close);

            // Answers Panel
            answersPanel = new GameObject("AnswersPanel");
            answersPanel.transform.SetParent(bezel.transform, false);
            RectTransform apRt = answersPanel.AddComponent<RectTransform>();
            apRt.anchorMin = new Vector2(0.04f, 0.10f); apRt.anchorMax = new Vector2(0.96f, 0.91f);
            apRt.offsetMin = Vector2.zero; apRt.offsetMax = Vector2.zero;

            for (int i = 0; i < ExamPaperDeal.BlockCount; i++)
            {
                float yTop = 0.98f - i * 0.12f;
                Button qb = MakeBtn(answersPanel.transform, $"PhoneQ_{i}", font, new Color(0.14f, 0.24f, 0.30f),
                    new Vector2(0f, yTop - 0.105f), new Vector2(1f, yTop), $"Q{i + 1}");
                Text qt = qb.GetComponentInChildren<Text>();
                qt.fontSize = 14;
                qt.alignment = TextAnchor.MiddleLeft;
                qt.GetComponent<RectTransform>().offsetMin = new Vector2(10f, 0f);
                int cap = i;
                qb.onClick.AddListener(() => OnClickLookupQuestion(cap));
                qButtons[i] = qb;
                qBtnTexts[i] = qt;
            }

            // Pop-up Ad Overlay
            adPanel = new GameObject("PopupAdPanel");
            adPanel.transform.SetParent(bezel.transform, false);
            RectTransform adRt = adPanel.AddComponent<RectTransform>();
            adRt.anchorMin = new Vector2(0.04f, 0.10f); adRt.anchorMax = new Vector2(0.96f, 0.91f);
            adRt.offsetMin = Vector2.zero; adRt.offsetMax = Vector2.zero;
            adBg = adPanel.AddComponent<Image>();
            adBg.color = new Color(0.85f, 0.25f, 0.20f);

            adHeadline = MakeTxt(adPanel.transform, "AdTitle", th.displayFont, 34, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.50f), new Vector2(0.92f, 0.80f));
            adSubtext = MakeTxt(adPanel.transform, "AdSub", font, 17, FontStyle.Bold, new Color(1f, 0.96f, 0.72f),
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.48f));
            adCountText = MakeTxt(adPanel.transform, "AdCount", font, 15, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.14f));

            // Real X (tiny 24x24 button!)
            Button realX = MakeBtn(adPanel.transform, "RealX", font, new Color(0.12f, 0.12f, 0.14f, 0.92f),
                Vector2.zero, Vector2.zero, "X");
            realXRect = realX.GetComponent<RectTransform>();
            realXRect.sizeDelta = new Vector2(26f, 26f);
            realX.GetComponentInChildren<Text>().fontSize = 14;
            realX.onClick.AddListener(OnClickRealCloseAd);

            // Decoy X (slightly paler x that spawns another ad!)
            Button decoyX = MakeBtn(adPanel.transform, "DecoyX", font, new Color(0.28f, 0.22f, 0.24f, 0.86f),
                Vector2.zero, Vector2.zero, "x");
            decoyXRect = decoyX.GetComponent<RectTransform>();
            decoyXRect.sizeDelta = new Vector2(26f, 26f);
            decoyX.GetComponentInChildren<Text>().fontSize = 13;
            decoyX.onClick.AddListener(OnClickDecoyAd);

            // Incoming Call Overlay (covers screen!)
            callPanel = new GameObject("IncomingCallPanel");
            callPanel.transform.SetParent(bezel.transform, false);
            RectTransform cpRt = callPanel.AddComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0.04f, 0.10f); cpRt.anchorMax = new Vector2(0.96f, 0.91f);
            cpRt.offsetMin = Vector2.zero; cpRt.offsetMax = Vector2.zero;
            callPanel.AddComponent<Image>().color = new Color(0.08f, 0.14f, 0.18f, 0.98f);

            MakeTxt(callPanel.transform, "CallLbl", font, 20, FontStyle.Bold, th.ochre,
                TextAnchor.MiddleCenter, new Vector2(0.1f, 0.72f), new Vector2(0.9f, 0.84f)).text = "INCOMING CALL!!";
            callCallerText = MakeTxt(callPanel.transform, "Caller", th.displayFont, 38, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.54f), new Vector2(0.92f, 0.72f));
            callTimerText = MakeTxt(callPanel.transform, "CallTimer", font, 17, FontStyle.Bold, new Color(1f, 0.42f, 0.36f),
                TextAnchor.MiddleCenter, new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.52f));

            Button declineBtn = MakeBtn(callPanel.transform, "DeclineBtn", font, th.brickRed,
                new Vector2(0.18f, 0.14f), new Vector2(0.82f, 0.30f), "DECLINE CALL NOW!");
            declineBtn.GetComponentInChildren<Text>().fontSize = 22;
            declineBtn.onClick.AddListener(OnClickDeclineCall);
            callPanel.SetActive(false);

            statusText = MakeTxt(bezel.transform, "Status", font, 15, FontStyle.Bold, th.ivory,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.015f), new Vector2(0.96f, 0.09f));
            statusText.text = "Clear ads fast — watch out for incoming calls!";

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
            MakeTxt(go.transform, "Txt", font, 15, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = label;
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
