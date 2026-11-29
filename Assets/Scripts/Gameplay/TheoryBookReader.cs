using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// A physical textbook the player holds up and reads, built from primitives and world-space
    /// pages rather than a screen-space panel, so it lives in the scene and stays visible to the
    /// invigilator when read at the desk.
    ///
    /// The book grants NOTHING mechanically. Each spread states a fact in plain prose - "the
    /// Curvature Constant settled at 0.84 peels" - and never names an answer box. The player has
    /// to read it, remember the figure, open the question paper and tick the matching option
    /// themselves. Reading the right book is what makes that possible; reading the wrong theory's
    /// book is a lot of charming prose about socks that answers nothing on today's paper.
    /// </summary>
    public class TheoryBookReader : MonoBehaviour
    {
        public static TheoryBookReader Instance { get; private set; }

        public bool IsOpen { get; private set; }

        /// <summary>True while the book is open AT THE DESK, which the invigilator can see.</summary>
        public bool IsOpenAtDesk { get; private set; }

        public string OpenTheoryId { get; private set; } = "";

        private Transform bookRoot;
        private Text leftHeading, leftBody, rightHeading, rightBody;
        private Text footerText;

        private readonly List<Spread> spreads = new List<Spread>();
        private int spreadIndex;
        private float reopenGuard;

        /// <summary>
        /// The frame Open() ran. ExamPhaseController opens us from ITS Update, which the scene runs
        /// before ours, and Keyboard.wasPressedThisFrame stays true for every reader that frame — so
        /// without this the very [B] that opened the book would also close it, same frame, invisibly.
        /// </summary>
        private int openedFrame = -1;
        private float bobTimer;

        private struct Spread
        {
            public string leftHeading, leftBody, rightHeading, rightBody;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            if (reopenGuard > 0f) reopenGuard -= Time.unscaledDeltaTime;
            if (!IsOpen) return;
            if (Time.frameCount == openedFrame) return; // Never act on the keypress that opened us.

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame) { Close(); return; }
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) TurnPage(1);
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) TurnPage(-1);
            }

            // Gentle hold sway so it reads as a held object rather than a billboard.
            if (bookRoot != null)
            {
                bobTimer += Time.deltaTime;
                float sway = Mathf.Sin(bobTimer * 1.6f) * 0.9f;
                float lift = Mathf.Sin(bobTimer * 2.1f) * 0.004f;
                bookRoot.localRotation = Quaternion.Euler(24f + sway * 0.4f, 180f + sway, 0f);
                bookRoot.localPosition = new Vector3(0f, -0.17f + lift, 0.46f);
            }
        }

        public bool CanOpen => reopenGuard <= 0f;

        /// <summary>Open a theory's book. atDesk=true means the invigilator can see you reading it.</summary>
        public void Open(string theoryId, bool atDesk)
        {
            if (!CanOpen || string.IsNullOrEmpty(theoryId)) return;

            ExamTheory theory = ExamTheoryBank.ById(theoryId);
            if (theory == null) return;

            EnsureBuilt();
            BuildSpreads(theory);

            OpenTheoryId = theoryId;
            IsOpen = true;
            openedFrame = Time.frameCount;
            IsOpenAtDesk = atDesk;
            spreadIndex = 0;
            bobTimer = 0f;

            bookRoot.gameObject.SetActive(true);
            RefreshSpread();
            AudioManager.Instance?.PlayPaperRustle();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            IsOpenAtDesk = false;
            OpenTheoryId = "";
            reopenGuard = 0.3f;
            if (bookRoot != null) bookRoot.gameObject.SetActive(false);
            AudioManager.Instance?.PlayPaperRustle();
        }

        public void HideImmediate()
        {
            IsOpen = false;
            IsOpenAtDesk = false;
            if (bookRoot != null) bookRoot.gameObject.SetActive(false);
        }

        private void TurnPage(int dir)
        {
            int next = Mathf.Clamp(spreadIndex + dir, 0, Mathf.Max(0, spreads.Count - 1));
            if (next == spreadIndex) return;
            spreadIndex = next;
            RefreshSpread();
            AudioManager.Instance?.PlayPaperRustle();
        }

        private void BuildSpreads(ExamTheory theory)
        {
            spreads.Clear();

            // Entry 0 is the title page; entries 1..N are one topic each.
            List<(string h, string b)> entries = new List<(string, string)>
            {
                (theory.bookTitle.ToUpperInvariant(), $"{theory.professor}\n\n{theory.bookBlurb}\n\n\n[A] / [D] turn pages     [B] or [ESC] close")
            };
            // If you wiped the coffee stains in the Teachers' Room, the pages she circled are
            // marked here. That is the whole point of the lounge favour: ten passages, 300
            // seconds, and now you know which three to actually read.
            CheatInventory inv = CheatInventory.Instance;
            foreach (ExamQuestionItem q in theory.questions)
            {
                bool circled = inv != null && inv.IsCircledByTeacher(q.id);
                string heading = circled
                    ? "* " + q.shapeWordTab.ToUpperInvariant() + " *"
                    : q.shapeWordTab.ToUpperInvariant();
                string body = circled
                    ? q.bookPassage + "\n\n(She circled this one in her notes.)"
                    : q.bookPassage;
                entries.Add((heading, body));
            }

            for (int i = 0; i < entries.Count; i += 2)
            {
                (string h, string b) left = entries[i];
                bool hasRight = i + 1 < entries.Count;
                (string h, string b) right = hasRight ? entries[i + 1] : (h: "", b: "");
                spreads.Add(new Spread
                {
                    leftHeading = left.h,
                    leftBody = left.b,
                    rightHeading = right.h,
                    rightBody = right.b
                });
            }
        }

        private void RefreshSpread()
        {
            if (spreads.Count == 0) return;
            Spread s = spreads[Mathf.Clamp(spreadIndex, 0, spreads.Count - 1)];
            leftHeading.text = s.leftHeading;
            leftBody.text = s.leftBody;
            rightHeading.text = s.rightHeading;
            rightBody.text = s.rightBody;
            footerText.text = $"page {spreadIndex * 2 + 1}-{spreadIndex * 2 + 2} of {spreads.Count * 2}      [A] / [D] turn      [B] close";
        }

        // ==================== BUILD THE PHYSICAL BOOK ====================

        private void EnsureBuilt()
        {
            if (bookRoot != null) return;

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) cam = p.GetComponentInChildren<Camera>();
            }
            if (cam == null) return;

            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            GameObject root = new GameObject("TheoryBook");
            root.transform.SetParent(cam.transform, false);
            root.transform.localPosition = new Vector3(0f, -0.17f, 0.46f);
            root.transform.localRotation = Quaternion.Euler(24f, 180f, 0f);
            bookRoot = root.transform;

            // Hard cover slab behind the pages
            GameObject cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.name = "Cover";
            cover.transform.SetParent(root.transform, false);
            cover.transform.localPosition = new Vector3(0f, 0f, 0.008f);
            cover.transform.localScale = new Vector3(0.40f, 0.27f, 0.014f);
            DestroyImmediate(cover.GetComponent<Collider>());
            cover.GetComponent<Renderer>().sharedMaterial = MakeMat(lit, new Color(0.26f, 0.13f, 0.09f), 0.1f);

            // Spine ridge
            GameObject spine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spine.name = "Spine";
            spine.transform.SetParent(root.transform, false);
            spine.transform.localPosition = new Vector3(0f, 0f, 0.0005f);
            spine.transform.localScale = new Vector3(0.012f, 0.262f, 0.018f);
            DestroyImmediate(spine.GetComponent<Collider>());
            spine.GetComponent<Renderer>().sharedMaterial = MakeMat(lit, new Color(0.17f, 0.08f, 0.05f), 0.1f);

            BuildPage(root.transform, lit, font, -0.098f, out leftHeading, out leftBody);
            BuildPage(root.transform, lit, font, 0.098f, out rightHeading, out rightBody);

            // Footer across the gutter
            GameObject fGo = new GameObject("Footer");
            fGo.transform.SetParent(root.transform, false);
            fGo.transform.localPosition = new Vector3(0f, -0.118f, -0.004f);
            fGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Canvas fc = fGo.AddComponent<Canvas>();
            fc.renderMode = RenderMode.WorldSpace;
            fc.worldCamera = cam;
            RectTransform fRt = fGo.GetComponent<RectTransform>();
            fRt.sizeDelta = new Vector2(760f, 46f);
            fGo.transform.localScale = Vector3.one * 0.00042f;
            footerText = MakeText(fGo.transform, "FooterTxt", font, 22, FontStyle.Normal,
                new Color(0.40f, 0.33f, 0.24f), TextAnchor.MiddleCenter);

            root.SetActive(false);
        }

        private void BuildPage(Transform parent, Shader lit, Font font, float xOffset,
            out Text heading, out Text body)
        {
            GameObject page = GameObject.CreatePrimitive(PrimitiveType.Quad);
            page.name = xOffset < 0f ? "PageLeft" : "PageRight";
            page.transform.SetParent(parent, false);
            page.transform.localPosition = new Vector3(xOffset, 0f, -0.0005f);
            page.transform.localScale = new Vector3(0.188f, 0.252f, 1f);
            DestroyImmediate(page.GetComponent<Collider>());
            page.GetComponent<Renderer>().sharedMaterial = MakeMat(lit, new Color(0.95f, 0.92f, 0.83f), 0.0f);

            Camera cam = parent.GetComponentInParent<Camera>();

            GameObject canvasGo = new GameObject(page.name + "_Text");
            canvasGo.transform.SetParent(parent, false);
            canvasGo.transform.localPosition = new Vector3(xOffset, 0.012f, -0.004f);
            canvasGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.worldCamera = cam;
            RectTransform rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400f, 540f);
            canvasGo.transform.localScale = Vector3.one * 0.00042f;

            heading = MakeText(canvasGo.transform, "Heading", font, 26, FontStyle.Bold,
                new Color(0.42f, 0.15f, 0.12f), TextAnchor.UpperCenter);
            RectTransform hRt = heading.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.06f, 0.78f);
            hRt.anchorMax = new Vector2(0.94f, 0.99f);
            hRt.offsetMin = Vector2.zero; hRt.offsetMax = Vector2.zero;

            body = MakeText(canvasGo.transform, "Body", font, 21, FontStyle.Normal,
                new Color(0.16f, 0.14f, 0.11f), TextAnchor.UpperLeft);
            RectTransform bRt = body.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.07f, 0.04f);
            bRt.anchorMax = new Vector2(0.93f, 0.76f);
            bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
            body.lineSpacing = 1.15f;
        }

        private static Material MakeMat(Shader s, Color col, float smooth)
        {
            Material m = new Material(s);
            m.SetColor("_BaseColor", col);
            m.SetColor("_Color", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            return m;
        }

        private static Text MakeText(Transform parent, string name, Font font, int size,
            FontStyle style, Color col, TextAnchor anchor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }
    }
}
