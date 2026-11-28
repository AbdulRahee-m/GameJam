using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Interactive Teacher's Room Seating Chart Popup:
    /// Lets the player swap their lonely corner seat (A1) to Seat B2 right beside Class Topper Maya (99% GPA)!
    /// </summary>
    public class SeatingChartUI : MonoBehaviour
    {
        public static SeatingChartUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private Text statusText;
        private Button swapBtn;
        private Text swapBtnText;
        private Image seatA1Bg;
        private Text seatA1Text;
        private Image seatB2Bg;
        private Text seatB2Text;

        private Action onCompletedSwap;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureEventSystem();
            BuildSeatingUI();
        }

        private void Update()
        {
            if (!IsOpen) return;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                Close();
        }

        public void Open(Action onSwapped = null)
        {
            onCompletedSwap = onSwapped;
            IsOpen = true;
            RefreshSeatCells();
            canvas.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            IsOpen = false;
            canvas.gameObject.SetActive(false);
        }

        private void OnClickSwap()
        {
            if (CheatInventory.Instance == null) return;
            if (!CheatInventory.Instance.Has(CheatTool.SeatingChartSwapped))
            {
                CheatInventory.Instance.Unlock(CheatTool.SeatingChartSwapped);
                AudioManager.Instance?.PlayPickupSuccess();
                RefreshSeatCells();
                onCompletedSwap?.Invoke();

                DialogueUI.Instance?.ShowInnerThought(
                    "YOU",
                    "Hehehe... swapped myself into Seat B2 right beside Maya (99% GPA)! Nobody noticed a thing!",
                    4.2f
                );
            }
            Close();
        }

        private void RefreshSeatCells()
        {
            bool swapped = CheatInventory.Instance != null && CheatInventory.Instance.Has(CheatTool.SeatingChartSwapped);

            if (swapped)
            {
                seatA1Bg.color = new Color(0.18f, 0.22f, 0.28f, 1f);
                seatA1Text.text = "A1\nAlex\n(Slacker)";
                seatB2Bg.color = new Color(0.16f, 0.56f, 0.90f, 1f);
                seatB2Text.text = "B2\n★ YOU ★\n(Rigged!)";
                statusText.text = "Seating Chart RIGGED! You are now seated right beside Class Topper Maya (B3)!";
                statusText.color = new Color(0.45f, 0.95f, 0.58f);
                swapBtnText.text = "DONE (CLOSE)";
            }
            else
            {
                seatA1Bg.color = new Color(0.16f, 0.56f, 0.90f, 1f);
                seatA1Text.text = "A1\n★ YOU ★\n(Front Corner)";
                seatB2Bg.color = new Color(0.24f, 0.28f, 0.36f, 1f);
                seatB2Text.text = "B2\nAlex\n(Open Swap)";
                statusText.text = "Your current seat (A1) is right under the Invigilator's nose! Swap with B2 to sit beside Maya (99% GPA)!";
                statusText.color = new Color(0.98f, 0.88f, 0.52f);
                swapBtnText.text = "SWAP MY SEAT: A1  <->  B2 (BESIDE MAYA!)";
            }
        }

        private void BuildSeatingUI()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject go = new GameObject("SeatingChart_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Dimmed backdrop
            GameObject dim = new GameObject("Dim");
            dim.transform.SetParent(go.transform, false);
            RectTransform dRt = dim.AddComponent<RectTransform>();
            dRt.anchorMin = Vector2.zero; dRt.anchorMax = Vector2.one;
            dRt.offsetMin = Vector2.zero; dRt.offsetMax = Vector2.zero;
            dim.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.78f);

            // Center clipboard card
            GameObject card = new GameObject("ClipboardCard");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(880f, 620f);
            card.AddComponent<Image>().color = new Color(0.08f, 0.11f, 0.16f, 0.98f);

            // Header
            Text hdr = MakeTxt(card.transform, "Hdr", font, 28, FontStyle.Bold, new Color(0.98f, 0.84f, 0.44f),
                new Vector2(0.04f, 0.87f), new Vector2(0.96f, 0.96f));
            hdr.text = "TEACHER'S EXAM HALL SEATING CHART (CONFIDENTIAL)";

            // Podium label
            GameObject pod = new GameObject("Podium");
            pod.transform.SetParent(card.transform, false);
            RectTransform pRt = pod.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.32f, 0.78f); pRt.anchorMax = new Vector2(0.68f, 0.85f);
            pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
            pod.AddComponent<Image>().color = new Color(0.58f, 0.18f, 0.18f, 0.9f);
            MakeTxt(pod.transform, "PodTxt", font, 16, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one).text = "INVIGILATOR PODIUM";

            // 4x3 Desk Grid
            string[] rows = { "A", "B", "C" };
            string[,] names =
            {
                { "YOU", "Sam\n(C-)", "Leo\n(B)", "Mia\n(B-)" },
                { "Kai\n(C)", "Alex\n(Open)", "MAYA ★\n99% GPA!", "Zoe\n(B)" },
                { "Noah\n(D)", "Eva\n(C+)", "Liam\n(B-)", "Chloe\n(B)" }
            };

            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    string code = $"{rows[r]}{c + 1}";
                    GameObject cell = new GameObject($"Seat_{code}");
                    cell.transform.SetParent(card.transform, false);
                    RectTransform sr = cell.AddComponent<RectTransform>();
                    float x0 = 0.06f + c * 0.225f;
                    float yTop = 0.74f - r * 0.175f;
                    sr.anchorMin = new Vector2(x0, yTop - 0.15f);
                    sr.anchorMax = new Vector2(x0 + 0.205f, yTop);
                    sr.offsetMin = Vector2.zero; sr.offsetMax = Vector2.zero;

                    Image img = cell.AddComponent<Image>();
                    bool isMaya = (code == "B3");
                    img.color = isMaya ? new Color(0.14f, 0.52f, 0.28f, 1f) : new Color(0.16f, 0.20f, 0.26f, 1f);

                    Text t = MakeTxt(cell.transform, "T", font, 16, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one);
                    t.text = $"{code}\n{names[r, c]}";

                    if (code == "A1") { seatA1Bg = img; seatA1Text = t; }
                    if (code == "B2") { seatB2Bg = img; seatB2Text = t; }
                }
            }

            // Status hint
            statusText = MakeTxt(card.transform, "Status", font, 17, FontStyle.Bold, new Color(0.98f, 0.88f, 0.52f),
                new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.23f));

            // Swap Button
            swapBtn = CreateButton(card.transform, "SwapBtn", font, new Color(0.16f, 0.62f, 0.36f),
                new Vector2(0.14f, 0.03f), new Vector2(0.68f, 0.12f), out swapBtnText);
            swapBtn.onClick.AddListener(OnClickSwap);

            // Cancel Button
            Button closeBtn = CreateButton(card.transform, "CloseBtn", font, new Color(0.32f, 0.36f, 0.44f),
                new Vector2(0.71f, 0.03f), new Vector2(0.88f, 0.12f), out Text closeTxt);
            closeTxt.text = "CLOSE";
            closeBtn.onClick.AddListener(Close);

            go.SetActive(false);
        }

        private static Button CreateButton(Transform parent, string name, Font font, Color bgCol,
            Vector2 aMin, Vector2 aMax, out Text label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = bgCol;
            Button b = go.AddComponent<Button>();
            b.targetGraphic = img;
            label = MakeTxt(go.transform, "Label", font, 18, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one);
            return b;
        }

        private static Text MakeTxt(Transform parent, string name, Font font, int size, FontStyle style,
            Color col, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Text t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style;
            t.color = col; t.alignment = TextAnchor.MiddleCenter;
            return t;
        }

        public static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
    }
}
