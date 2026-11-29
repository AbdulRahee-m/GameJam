using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    [Serializable]
    public struct DialogueLine
    {
        public string speaker;
        public string text;

        public DialogueLine(string speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
        }
    }

    /// <summary>
    /// Redesigned Academy Paper-Scrap Dialogue UI matching Reference Image #2:
    /// - Bottom-center warm Cream Paper scrap card with Brass Paperclip & Dark-Navy Speaker Icon square
    /// - Overlapping Post-It Yellow Chamfered Speaker Nameplate centered at top edge
    /// - Crisp Dark-Navy bold dialogue copy + animated bouncing ▼ arrow
    /// - Compact Top-Left mini Exam Panic badge + status pill during modal story dialogue
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }

        public bool IsModalActive { get; private set; }

        private Canvas canvas;
        private CanvasGroup group;
        private GameObject topBannerRoot;
        private Text topStatusPillText;
        private Text speakerText;
        private Text bodyText;
        private Image portraitFrameImg;
        private Image portraitFaceImg;
        private Image speakerTagBgImg;
        private Text continueHintText;
        private RectTransform continueRt;

        private Coroutine activeRoutine;
        private bool advanceRequested;
        private bool isShowingInnerThought;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildPaperScrapDialogueUI();
        }

        private void Update()
        {
            if (!canvas.gameObject.activeSelf) return;

            if (continueRt != null && continueRt.gameObject.activeSelf)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 5.2f) * 4.0f;
                continueRt.anchoredPosition = new Vector2(0f, 12f + bob);
            }

            if (IsModalActive)
            {
                Keyboard kb = Keyboard.current;
                Mouse mouse = Mouse.current;
                if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) ||
                    (mouse != null && mouse.leftButton.wasPressedThisFrame))
                {
                    advanceRequested = true;
                }
            }
        }

        public void PlaySequence(DialogueLine[] lines, bool lockPlayerControl, Action onComplete)
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            isShowingInnerThought = false;
            IsModalActive = lockPlayerControl;
            activeRoutine = StartCoroutine(RunSequenceRoutine(lines, onComplete));
        }

        public void ShowInnerThought(string speaker, string text, float duration = 3.6f)
        {
            if (IsModalActive) return;
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            isShowingInnerThought = true;
            activeRoutine = StartCoroutine(RunInnerThoughtRoutine(speaker, text, duration));
        }

        public void HideImmediate()
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeRoutine = null;
            IsModalActive = false;
            isShowingInnerThought = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        private void RefreshTopStatus(bool show)
        {
            if (topBannerRoot != null) topBannerRoot.SetActive(show);
            if (show && topStatusPillText != null)
                topStatusPillText.text = $"Exam Day {PermanentRecord.ExamDayNumber}   |   Best Grade: {PermanentRecord.BestGrade}   |   Streak: {PermanentRecord.WinStreak}";
        }

        private void SetSpeakerBadge(string speaker)
        {
            speakerText.text = speaker;
            bool warn = AcademyUIArt.IsWarningSpeaker(speaker);
            if (portraitFaceImg != null)
            {
                Sprite sp = AcademyUIArt.GetSpeakerPortraitSprite(speaker);
                portraitFaceImg.sprite = sp;
                portraitFaceImg.enabled = sp != null;
                portraitFaceImg.color = Color.white;
            }
            if (portraitFrameImg != null)
            {
                portraitFrameImg.sprite = AcademyUIArt.GetChamferedPanel(
                    AcademyUIArt.Navy,
                    warn ? AcademyUIArt.AlertRed : AcademyUIArt.BrassGold,
                    8, 3);
            }
            if (speakerTagBgImg != null)
            {
                speakerTagBgImg.sprite = AcademyUIArt.GetChamferedPanel(
                    warn ? AcademyUIArt.AlertRed : AcademyUIArt.PostItYellow,
                    AcademyUIArt.InkDark, 8, 2);
                speakerText.color = warn ? Color.white : AcademyUIArt.InkDark;
            }
        }

        private IEnumerator RunSequenceRoutine(DialogueLine[] lines, Action onComplete)
        {
            canvas.gameObject.SetActive(true);
            RefreshTopStatus(true);
            group.alpha = 0f;
            continueHintText.gameObject.SetActive(true);

            float ft = 0f;
            while (ft < 0.20f)
            {
                ft += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(ft / 0.20f);
                yield return null;
            }

            foreach (DialogueLine line in lines)
            {
                SetSpeakerBadge(line.speaker);
                bodyText.text = "";
                continueHintText.text = "▼";
                advanceRequested = false;

                yield return new WaitForSecondsRealtime(0.10f);
                advanceRequested = false;

                float charTimer = 0f;
                int visible = 0;
                const float charsPerSec = 58f;
                while (visible < line.text.Length)
                {
                    if (advanceRequested)
                    {
                        advanceRequested = false;
                        visible = line.text.Length;
                        bodyText.text = line.text;
                        break;
                    }
                    charTimer += Time.unscaledDeltaTime * charsPerSec;
                    int next = Mathf.Min(line.text.Length, Mathf.FloorToInt(charTimer));
                    if (next > visible)
                    {
                        visible = next;
                        bodyText.text = line.text.Substring(0, visible);
                        if (visible % 3 == 0) AudioManager.Instance?.PlayDialogueBlip();
                    }
                    yield return null;
                }

                advanceRequested = false;
                while (!advanceRequested) yield return null;
                advanceRequested = false;
            }

            ft = 0f;
            while (ft < 0.20f)
            {
                ft += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(ft / 0.20f);
                yield return null;
            }

            canvas.gameObject.SetActive(false);
            IsModalActive = false;
            activeRoutine = null;
            onComplete?.Invoke();
        }

        private IEnumerator RunInnerThoughtRoutine(string speaker, string text, float duration)
        {
            canvas.gameObject.SetActive(true);
            RefreshTopStatus(false);
            continueHintText.gameObject.SetActive(false);
            SetSpeakerBadge(speaker);
            bodyText.text = "";
            group.alpha = 0f;

            float ft = 0f;
            while (ft < 0.16f)
            {
                ft += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(ft / 0.16f);
                yield return null;
            }

            float charTimer = 0f;
            int visible = 0;
            while (visible < text.Length)
            {
                charTimer += Time.unscaledDeltaTime * 82f;
                int next = Mathf.Min(text.Length, Mathf.FloorToInt(charTimer));
                if (next > visible)
                {
                    visible = next;
                    bodyText.text = text.Substring(0, visible);
                    if (visible % 4 == 0) AudioManager.Instance?.PlayDialogueBlip();
                }
                yield return null;
            }

            yield return new WaitForSecondsRealtime(duration);

            ft = 0f;
            while (ft < 0.26f)
            {
                ft += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(ft / 0.26f);
                yield return null;
            }

            if (isShowingInnerThought)
            {
                canvas.gameObject.SetActive(false);
                isShowingInnerThought = false;
            }
            activeRoutine = null;
        }

        private void BuildPaperScrapDialogueUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;

            GameObject go = new GameObject("PaperScrapDialogue_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 75;

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;
            group = go.AddComponent<CanvasGroup>();

            // Top-left Mini Logo + Status Pill (shown during opening story dialogue, matching Image #2!)
            topBannerRoot = new GameObject("TopDialogueHeader");
            topBannerRoot.transform.SetParent(go.transform, false);
            RectTransform tbRt = topBannerRoot.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f); tbRt.anchorMax = new Vector2(0f, 1f);
            tbRt.pivot = new Vector2(0f, 1f);
            tbRt.anchoredPosition = new Vector2(32f, -24f);
            tbRt.sizeDelta = new Vector2(980f, 76f);

            GameObject miniBadge = new GameObject("MiniLogo");
            miniBadge.transform.SetParent(topBannerRoot.transform, false);
            RectTransform mbRt = miniBadge.AddComponent<RectTransform>();
            mbRt.anchorMin = new Vector2(0f, -0.08f); mbRt.anchorMax = new Vector2(0.19f, 1.06f);
            mbRt.offsetMin = Vector2.zero; mbRt.offsetMax = Vector2.zero;
            Image mbImg = miniBadge.AddComponent<Image>();
            Sprite logoSp = AcademyUIArt.GetOfficialLogoSprite();
            if (logoSp != null)
            {
                mbImg.sprite = logoSp;
                mbImg.preserveAspect = true;
                mbImg.color = Color.white;
            }
            else
            {
                mbImg.sprite = AcademyUIArt.GetTornPaper(AcademyUIArt.PostItYellow, AcademyUIArt.BrassGold, 19);
                MakeTxt(miniBadge.transform, "LogoTxt", th.displayFont, 24, FontStyle.Bold, AcademyUIArt.InkDark, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = "EXAM\nPANIC";
            }
            mbImg.raycastTarget = false;

            GameObject pill = new GameObject("TopStatusPill");
            pill.transform.SetParent(topBannerRoot.transform, false);
            RectTransform plRt = pill.AddComponent<RectTransform>();
            plRt.anchorMin = new Vector2(0.19f, 0.14f); plRt.anchorMax = new Vector2(0.98f, 0.86f);
            plRt.offsetMin = Vector2.zero; plRt.offsetMax = Vector2.zero;
            Image plImg = pill.AddComponent<Image>();
            plImg.sprite = AcademyUIArt.GetRoundedPill(new Color(0.08f, 0.14f, 0.22f, 0.90f), new Color(0.75f, 0.80f, 0.86f, 0.55f), 22, 2);
            plImg.type = Image.Type.Sliced;
            plImg.raycastTarget = false;
            topStatusPillText = MakeTxt(pill.transform, "PillTxt", th.uiFont, 18, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f));

            // Bottom-Center Torn Cream Paper Scrap Dialogue Card (strictly clear of bottom-left minimap & bottom-right prompt!)
            GameObject card = new GameObject("PaperScrapCard");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f); cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 24f);
            cRt.sizeDelta = new Vector2(820f, 152f);
            Image cImg = card.AddComponent<Image>();
            cImg.sprite = AcademyUIArt.GetTornPaper(AcademyUIArt.PaperCream, new Color(0.84f, 0.79f, 0.69f), 31);
            cImg.raycastTarget = false;
            Shadow csSh = card.AddComponent<Shadow>();
            csSh.effectColor = new Color(0.04f, 0.07f, 0.12f, 0.55f);
            csSh.effectDistance = new Vector2(0f, -6f);

            // Brass Paperclip on Top-Left of Paper Card
            GameObject clip = new GameObject("Paperclip");
            clip.transform.SetParent(card.transform, false);
            RectTransform cpRt = clip.AddComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0.01f, 0.56f); cpRt.anchorMax = new Vector2(0.07f, 1.06f);
            cpRt.offsetMin = Vector2.zero; cpRt.offsetMax = Vector2.zero;
            cpRt.localRotation = Quaternion.Euler(0f, 0f, -24f);
            Image cpImg = clip.AddComponent<Image>();
            cpImg.sprite = AcademyUIArt.GetPaperclipSprite();
            cpImg.preserveAspect = true;
            cpImg.raycastTarget = false;

            // Framed Character Portrait Polaroid on Left (replaces empty emoji square!)
            GameObject iconBox = new GameObject("SpeakerPortraitFrame");
            iconBox.transform.SetParent(card.transform, false);
            RectTransform ibRt = iconBox.AddComponent<RectTransform>();
            ibRt.anchorMin = new Vector2(0.032f, 0.14f); ibRt.anchorMax = new Vector2(0.162f, 0.88f);
            ibRt.offsetMin = Vector2.zero; ibRt.offsetMax = Vector2.zero;
            ibRt.localRotation = Quaternion.Euler(0f, 0f, -2.0f);
            portraitFrameImg = iconBox.AddComponent<Image>();
            portraitFrameImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 8, 3);
            portraitFrameImg.type = Image.Type.Sliced;
            portraitFrameImg.raycastTarget = false;

            GameObject faceGO = new GameObject("PortraitFace");
            faceGO.transform.SetParent(iconBox.transform, false);
            RectTransform fRt = faceGO.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.07f, 0.07f); fRt.anchorMax = new Vector2(0.93f, 0.93f);
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            portraitFaceImg = faceGO.AddComponent<Image>();
            portraitFaceImg.preserveAspect = true;
            portraitFaceImg.raycastTarget = false;

            // Overlapping Chamfered Speaker Nameplate centered at Top Edge!
            GameObject tag = new GameObject("YellowSpeakerTag");
            tag.transform.SetParent(card.transform, false);
            RectTransform tgRt = tag.AddComponent<RectTransform>();
            tgRt.anchorMin = new Vector2(0.52f, 1f); tgRt.anchorMax = new Vector2(0.52f, 1f);
            tgRt.pivot = new Vector2(0.5f, 0.5f);
            tgRt.anchoredPosition = new Vector2(0f, 6f);
            tgRt.sizeDelta = new Vector2(360f, 44f);
            speakerTagBgImg = tag.AddComponent<Image>();
            speakerTagBgImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PostItYellow, AcademyUIArt.InkDark, 8, 2);
            speakerTagBgImg.type = Image.Type.Sliced;
            speakerTagBgImg.raycastTarget = false;

            speakerText = MakeTxt(tag.transform, "SpeakerName", th.displayFont, 25, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0f), new Vector2(0.95f, 1f));

            // Crisp Dark-Navy Dialogue Body
            bodyText = MakeTxt(card.transform, "DialogueBody", th.uiFont, 22, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleLeft, new Vector2(0.185f, 0.16f), new Vector2(0.955f, 0.82f));
            bodyText.lineSpacing = 1.15f;

            // Bouncing dark-navy ▼ chevron at bottom center
            GameObject contGO = new GameObject("ContinueArrow");
            contGO.transform.SetParent(card.transform, false);
            continueRt = contGO.AddComponent<RectTransform>();
            continueRt.anchorMin = new Vector2(0.5f, 0f); continueRt.anchorMax = new Vector2(0.5f, 0f);
            continueRt.anchoredPosition = new Vector2(0f, 12f);
            continueRt.sizeDelta = new Vector2(60f, 24f);
            continueHintText = contGO.AddComponent<Text>();
            continueHintText.font = th.uiFont;
            continueHintText.fontSize = 18;
            continueHintText.fontStyle = FontStyle.Bold;
            continueHintText.color = AcademyUIArt.InkDark;
            continueHintText.alignment = TextAnchor.MiddleCenter;
            continueHintText.raycastTarget = false;

            go.SetActive(false);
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
