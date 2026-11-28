using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Editorial Left-Edge Start Menu:
    /// Narrow matte Ink (#162F39) horizontal fade scrim on the left 34% of the live 3D corridor,
    /// Archivo Narrow Bold two-line title, one short tagline, and two plain rows ("Sit the exam", "School run")
    /// with ivory pointer + short ochre underline, full keyboard (Up/Down/Enter/Space) and mouse support.
    /// </summary>
    public class StartMenuUI : MonoBehaviour
    {
        public static StartMenuUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        private Canvas canvas;
        private int selectedIndex;
        private bool activatedThisOpen;
        private float openGuardTimer;

        private readonly Text[] rowPointers = new Text[2];
        private readonly Text[] rowLabels = new Text[2];
        private readonly Image[] rowUnderlines = new Image[2];

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildStartMenuUI();
        }

        public void Show(ExamScenarioKind ignoredScenario)
        {
            IsOpen = true;
            activatedThisOpen = false;
            openGuardTimer = 0.16f;
            selectedIndex = 0; // Restore clean focus to "Sit the exam"
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            RefreshRowSelection();
            canvas.gameObject.SetActive(true);
        }

        public void Hide()
        {
            IsOpen = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen || activatedThisOpen) return;
            if (openGuardTimer > 0f) { openGuardTimer -= Time.unscaledDeltaTime; return; }

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                SetSelected(1);
            else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                SetSelected(0);
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                ActivateSelected();
        }

        private void SetSelected(int idx)
        {
            idx = Mathf.Clamp(idx, 0, 1);
            if (selectedIndex == idx) return;
            selectedIndex = idx;
            AudioManager.Instance?.PlayDialogueBlip();
            RefreshRowSelection();
        }

        private void ActivateRow(int idx)
        {
            if (!IsOpen || activatedThisOpen || openGuardTimer > 0f) return;
            selectedIndex = Mathf.Clamp(idx, 0, 1);
            ActivateSelected();
        }

        private void ActivateSelected()
        {
            if (activatedThisOpen) return;
            activatedThisOpen = true;
            AudioManager.Instance?.PlayDialogueBlip();

            if (selectedIndex == 0)
                GameFlowManager.Instance?.StartInstantExamRun();
            else
                GameFlowManager.Instance?.StartSchoolRun();
        }

        private void RefreshRowSelection()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            for (int i = 0; i < 2; i++)
            {
                bool active = (i == selectedIndex);
                if (rowPointers[i] != null)
                {
                    rowPointers[i].text = active ? "▸" : "";
                    rowPointers[i].color = th.ivory;
                }
                if (rowLabels[i] != null)
                {
                    rowLabels[i].color = active ? th.ivory : th.sage;
                    rowLabels[i].fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
                }
                if (rowUnderlines[i] != null)
                {
                    rowUnderlines[i].enabled = active;
                    rowUnderlines[i].color = th.ochre;
                }
            }
        }

        private void BuildStartMenuUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;

            GameObject go = new GameObject("StartMenu_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 98;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Left-edge matte Ink horizontal gradient scrim (left 37%, fading smoothly into the sunlit corridor!)
            GameObject scrim = new GameObject("LeftInkScrim");
            scrim.transform.SetParent(go.transform, false);
            RectTransform scRt = scrim.AddComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0f, 0f);
            scRt.anchorMax = new Vector2(0.40f, 1f);
            scRt.offsetMin = Vector2.zero;
            scRt.offsetMax = Vector2.zero;
            RawImage scImg = scrim.AddComponent<RawImage>();
            scImg.texture = CreateLeftFadeTexture(th.ink);
            scImg.raycastTarget = false;

            // Left-anchored content column (~5% inset from left = 96px at 1920x1080)
            GameObject col = new GameObject("MenuColumn");
            col.transform.SetParent(go.transform, false);
            RectTransform cRt = col.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.05f, 0.22f);
            cRt.anchorMax = new Vector2(0.35f, 0.80f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            // Two-line Archivo Narrow Bold title
            GameObject tGO = new GameObject("Title");
            tGO.transform.SetParent(col.transform, false);
            RectTransform tRt = tGO.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.62f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            Text title = tGO.AddComponent<Text>();
            title.font = th.displayFont;
            title.text = "EXAM\nPANIC";
            title.fontSize = 104;
            title.lineSpacing = 0.86f;
            title.fontStyle = FontStyle.Bold;
            title.color = th.ivory;
            title.alignment = TextAnchor.LowerLeft;
            title.raycastTarget = false;

            // One short tagline below title
            GameObject subGO = new GameObject("Tagline");
            subGO.transform.SetParent(col.transform, false);
            RectTransform subRt = subGO.AddComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0f, 0.49f);
            subRt.anchorMax = new Vector2(1f, 0.60f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            Text sub = subGO.AddComponent<Text>();
            sub.font = th.uiFont;
            sub.text = "Two minutes to pass. One hall pass to gamble.";
            sub.fontSize = 22;
            sub.color = th.sage;
            sub.alignment = TextAnchor.UpperLeft;
            sub.raycastTarget = false;

            // Two plain interactive rows (68px hit targets!)
            BuildMenuRow(col.transform, 0, "Sit the exam", new Vector2(0f, 0.29f), new Vector2(0.86f, 0.41f), th);
            BuildMenuRow(col.transform, 1, "School run",   new Vector2(0f, 0.14f), new Vector2(0.86f, 0.26f), th);

            // Subtle minimal keyboard hint at bottom of left column
            GameObject hintGO = new GameObject("NavHint");
            hintGO.transform.SetParent(col.transform, false);
            RectTransform hRt = hintGO.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 0f);
            hRt.anchorMax = new Vector2(1f, 0.08f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;
            Text hint = hintGO.AddComponent<Text>();
            hint.font = th.uiFont;
            hint.text = "Up / Down · Enter or click";
            hint.fontSize = 16;
            hint.color = th.WithAlpha(th.sage, 0.72f);
            hint.alignment = TextAnchor.LowerLeft;
            hint.raycastTarget = false;

            RefreshRowSelection();
            go.SetActive(false);
        }

        private void BuildMenuRow(Transform parent, int index, string label, Vector2 aMin, Vector2 aMax, ExamPanicUITheme th)
        {
            GameObject row = new GameObject($"Row_{index}");
            row.transform.SetParent(parent, false);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            // Transparent hit target (full 64-72px row clickable!)
            Image hit = row.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.001f);
            Button btn = row.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            int captured = index;
            btn.onClick.AddListener(() => ActivateRow(captured));

            EventTrigger et = row.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => SetSelected(captured));
            et.triggers.Add(enter);

            // Selection pointer (▸)
            GameObject pGO = new GameObject("Pointer");
            pGO.transform.SetParent(row.transform, false);
            RectTransform pRt = pGO.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0f, 0.14f); pRt.anchorMax = new Vector2(0.08f, 0.92f);
            pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
            Text pTxt = pGO.AddComponent<Text>();
            pTxt.font = th.uiFont;
            pTxt.fontSize = 30;
            pTxt.color = th.ivory;
            pTxt.alignment = TextAnchor.MiddleLeft;
            pTxt.raycastTarget = false;
            rowPointers[index] = pTxt;

            // Row label (sentence case!)
            GameObject lGO = new GameObject("Label");
            lGO.transform.SetParent(row.transform, false);
            RectTransform lRt = lGO.AddComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.09f, 0.14f); lRt.anchorMax = new Vector2(1f, 0.92f);
            lRt.offsetMin = Vector2.zero; lRt.offsetMax = Vector2.zero;
            Text lTxt = lGO.AddComponent<Text>();
            lTxt.font = th.uiFont;
            lTxt.text = label;
            lTxt.fontSize = 34;
            lTxt.color = th.ivory;
            lTxt.alignment = TextAnchor.MiddleLeft;
            lTxt.raycastTarget = false;
            rowLabels[index] = lTxt;

            // Short ochre underline beneath active label
            GameObject uGO = new GameObject("OchreUnderline");
            uGO.transform.SetParent(row.transform, false);
            RectTransform uRt = uGO.AddComponent<RectTransform>();
            uRt.anchorMin = new Vector2(0.09f, 0.04f); uRt.anchorMax = new Vector2(0.56f, 0.09f);
            uRt.offsetMin = Vector2.zero; uRt.offsetMax = Vector2.zero;
            Image uImg = uGO.AddComponent<Image>();
            uImg.color = th.ochre;
            uImg.raycastTarget = false;
            rowUnderlines[index] = uImg;
        }

        private static Texture2D CreateLeftFadeTexture(Color ink)
        {
            int w = 96;
            Texture2D tex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < w; x++)
            {
                float nx = x / (float)(w - 1);
                // Solid matte ink on left 55%, then soft feather into corridor!
                float a = nx < 0.52f ? 0.92f : Mathf.Pow(1f - (nx - 0.52f) / 0.48f, 1.55f) * 0.92f;
                tex.SetPixel(x, 0, new Color(ink.r, ink.g, ink.b, a));
            }
            tex.Apply();
            return tex;
        }
    }
}
