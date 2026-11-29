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
        public string voiceKey;
        public bool isPlayerVoice;
        public string vrmModelKey;

        public DialogueLine(string speaker, string text, string voiceKey = "", bool isPlayerVoice = false, string vrmModelKey = "")
        {
            this.speaker = speaker;
            this.text = text;
            this.voiceKey = voiceKey;
            this.isPlayerVoice = isPlayerVoice;
            this.vrmModelKey = vrmModelKey;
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
        public bool IsAnyDialogueVisible => canvas != null && canvas.gameObject.activeSelf;

        private Canvas canvas;
        private CanvasGroup group;
        private GameObject topBannerRoot;
        private Text topStatusPillText;
        private Image cardBgImg;
        private Image cardTopAccentImg;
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

        public void ShowInnerThought(string speaker, string text, float duration = 3.6f, string portraitModelKey = "")
        {
            if (IsModalActive) return;
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            isShowingInnerThought = true;
            activeRoutine = StartCoroutine(RunInnerThoughtRoutine(speaker, text, duration, portraitModelKey, false));
        }

        /// <summary>
        /// Dramatic Pitch-Dark Crimson Dialogue Card exclusively for Principal Margaret Hale's sinister blackout smirk!
        /// </summary>
        public void ShowDramaticBlackoutDialogue(string speaker, string text, float duration = 5.4f)
        {
            if (IsModalActive) return;
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            isShowingInnerThought = true;
            activeRoutine = StartCoroutine(RunInnerThoughtRoutine(speaker, text, duration, "", true));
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
                topStatusPillText.text = $"Exam Day {PermanentRecord.ExamDayNumber}   ·   Best Grade: {PermanentRecord.BestGrade}   ·   Streak: {PermanentRecord.WinStreak}";
        }

        private void SetSpeakerBadge(string speaker, string portraitModelKey = "", bool evilBlackout = false)
        {
            string resolved = PlayerProfileManager.ResolveSpeakerName(speaker);
            speakerText.text = resolved;
            bool warn = evilBlackout || AcademyUIArt.IsWarningSpeaker(resolved);

            if (cardBgImg != null)
            {
                cardBgImg.sprite = evilBlackout
                    ? AcademyUIArt.GetRoundedCard(AcademyUIArt.EvilDarkBg, new Color(0.851f, 0.294f, 0.263f, 0.72f), 14, 2)
                    : AcademyUIArt.GetRoundedCard(AcademyUIArt.PaperCream, AcademyUIArt.Hairline, 14, 2);
                cardBgImg.type = Image.Type.Sliced;
            }
            if (cardTopAccentImg != null)
            {
                cardTopAccentImg.color = warn ? AcademyUIArt.AlertRed : AcademyUIArt.Navy;
            }
            if (bodyText != null)
            {
                bodyText.color = evilBlackout ? new Color(0.97f, 0.91f, 0.91f, 1f) : AcademyUIArt.InkDark;
                bodyText.fontStyle = evilBlackout ? FontStyle.BoldAndItalic : FontStyle.Bold;
            }
            if (portraitFaceImg != null)
            {
                Sprite sp = evilBlackout
                    ? AcademyUIArt.GetEvilPrincipalPortraitSprite()
                    : AcademyUIArt.GetSpeakerPortraitSprite(speaker, portraitModelKey);
                portraitFaceImg.sprite = sp;
                portraitFaceImg.enabled = sp != null;
                portraitFaceImg.color = Color.white;
                portraitFaceImg.preserveAspect = true;
            }
            if (portraitFrameImg != null)
            {
                portraitFrameImg.sprite = AcademyUIArt.GetRoundedCard(
                    evilBlackout ? new Color(0.14f, 0.05f, 0.07f, 1f) : AcademyUIArt.PaperMuted,
                    warn ? AcademyUIArt.AlertRed : AcademyUIArt.Hairline,
                    12, 2);
                portraitFrameImg.type = Image.Type.Sliced;
            }
            if (speakerTagBgImg != null)
            {
                speakerTagBgImg.sprite = AcademyUIArt.GetRoundedPill(
                    evilBlackout ? new Color(0.851f, 0.294f, 0.263f, 0.22f)
                        : warn ? AcademyUIArt.AlertRed
                        : AcademyUIArt.PaperMuted,
                    evilBlackout ? AcademyUIArt.AlertRed : (warn ? AcademyUIArt.AlertRed : AcademyUIArt.Hairline),
                    12, 1);
                speakerText.color = evilBlackout ? new Color(1.0f, 0.48f, 0.45f)
                    : warn ? Color.white
                    : AcademyUIArt.InkDark;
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
                AudioManager.Instance?.StopAllVoices();
                SetSpeakerBadge(line.speaker, line.vrmModelKey);
                bodyText.text = "";
                continueHintText.text = "▼";
                advanceRequested = false;

                bool hasVoiceClip = !string.IsNullOrEmpty(line.voiceKey);
                if (hasVoiceClip)
                {
                    if (line.isPlayerVoice)
                        AudioManager.Instance?.PlayPlayerVoice(line.voiceKey, VoicePriority.StoryAndEasterEgg);
                    else
                        AudioManager.Instance?.PlayNamedVoice(line.voiceKey, VoicePriority.StoryAndEasterEgg);
                }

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
                        if (!hasVoiceClip && visible % 3 == 0) AudioManager.Instance?.PlayDialogueBlip();
                    }
                    yield return null;
                }

                advanceRequested = false;
                while (!advanceRequested) yield return null;
                advanceRequested = false;
            }

            AudioManager.Instance?.StopAllVoices();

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

        private IEnumerator RunInnerThoughtRoutine(string speaker, string text, float duration, string portraitModelKey = "", bool evilBlackout = false)
        {
            canvas.gameObject.SetActive(true);
            RefreshTopStatus(false);
            continueHintText.gameObject.SetActive(false);
            SetSpeakerBadge(speaker, portraitModelKey, evilBlackout);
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
            float speed = evilBlackout ? 44f : 82f;
            while (visible < text.Length)
            {
                charTimer += Time.unscaledDeltaTime * speed;
                int next = Mathf.Min(text.Length, Mathf.FloorToInt(charTimer));
                if (next > visible)
                {
                    visible = next;
                    bodyText.text = text.Substring(0, visible);
                    if (!evilBlackout && visible % 4 == 0) AudioManager.Instance?.PlayDialogueBlip();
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

            // Top-left Sleek Frosted Status Pill (shown during opening story dialogue)
            topBannerRoot = new GameObject("TopDialogueHeader");
            topBannerRoot.transform.SetParent(go.transform, false);
            RectTransform tbRt = topBannerRoot.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f); tbRt.anchorMax = new Vector2(0f, 1f);
            tbRt.pivot = new Vector2(0f, 1f);
            tbRt.anchoredPosition = new Vector2(36f, -28f);
            tbRt.sizeDelta = new Vector2(660f, 52f);

            Image plImg = topBannerRoot.AddComponent<Image>();
            plImg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.FrostedSlate, AcademyUIArt.HairlineDark, 14, 1);
            plImg.type = Image.Type.Sliced;
            plImg.raycastTarget = false;
            topStatusPillText = MakeTxt(topBannerRoot.transform, "PillTxt", th.uiFont, 17, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));

            // Bottom-Center Westwood Atelier Alabaster Stationery Dialogue Card (strictly clear of minimap & prompt!)
            GameObject card = new GameObject("AtelierDialogueCard");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f); cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 28f);
            cRt.sizeDelta = new Vector2(860f, 152f);
            cardBgImg = card.AddComponent<Image>();
            cardBgImg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.PaperCream, AcademyUIArt.Hairline, 14, 2);
            cardBgImg.type = Image.Type.Sliced;
            cardBgImg.raycastTarget = false;
            Shadow csSh = card.AddComponent<Shadow>();
            csSh.effectColor = new Color(0.04f, 0.06f, 0.11f, 0.42f);
            csSh.effectDistance = new Vector2(0f, -8f);

            // Clean 4px Top Accent Strip (Ink Slate normally, Crimson for Warnings & Evil Principal Blackout!)
            GameObject accent = new GameObject("TopAccentStrip");
            accent.transform.SetParent(card.transform, false);
            RectTransform acRt = accent.AddComponent<RectTransform>();
            acRt.anchorMin = new Vector2(0.015f, 0.965f); acRt.anchorMax = new Vector2(0.985f, 1.00f);
            acRt.offsetMin = Vector2.zero; acRt.offsetMax = Vector2.zero;
            cardTopAccentImg = accent.AddComponent<Image>();
            cardTopAccentImg.color = AcademyUIArt.Navy;
            cardTopAccentImg.raycastTarget = false;

            // Clean Rounded-Square 1:1 Character Portrait on Left (zero tilt, zero stretch!)
            GameObject iconBox = new GameObject("SpeakerPortraitFrame");
            iconBox.transform.SetParent(card.transform, false);
            RectTransform ibRt = iconBox.AddComponent<RectTransform>();
            ibRt.anchorMin = new Vector2(0.028f, 0.14f); ibRt.anchorMax = new Vector2(0.160f, 0.86f);
            ibRt.offsetMin = Vector2.zero; ibRt.offsetMax = Vector2.zero;
            AspectRatioFitter ibArf = iconBox.AddComponent<AspectRatioFitter>();
            ibArf.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            ibArf.aspectRatio = 1.0f;
            portraitFrameImg = iconBox.AddComponent<Image>();
            portraitFrameImg.sprite = AcademyUIArt.GetRoundedCard(AcademyUIArt.PaperMuted, AcademyUIArt.Hairline, 12, 2);
            portraitFrameImg.type = Image.Type.Sliced;
            portraitFrameImg.raycastTarget = false;

            GameObject faceGO = new GameObject("PortraitFace");
            faceGO.transform.SetParent(iconBox.transform, false);
            RectTransform fRt = faceGO.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.05f, 0.05f); fRt.anchorMax = new Vector2(0.95f, 0.95f);
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            portraitFaceImg = faceGO.AddComponent<Image>();
            portraitFaceImg.preserveAspect = true;
            portraitFaceImg.raycastTarget = false;

            // Clean Inline Speaker Name Pill (top-left of text column, matching Westwood Atelier Board Panel 03!)
            GameObject tag = new GameObject("SpeakerTagPill");
            tag.transform.SetParent(card.transform, false);
            RectTransform tgRt = tag.AddComponent<RectTransform>();
            tgRt.anchorMin = new Vector2(0.185f, 0.68f); tgRt.anchorMax = new Vector2(0.60f, 0.89f);
            tgRt.offsetMin = Vector2.zero; tgRt.offsetMax = Vector2.zero;
            speakerTagBgImg = tag.AddComponent<Image>();
            speakerTagBgImg.sprite = AcademyUIArt.GetRoundedPill(AcademyUIArt.PaperMuted, AcademyUIArt.Hairline, 12, 1);
            speakerTagBgImg.type = Image.Type.Sliced;
            speakerTagBgImg.raycastTarget = false;

            speakerText = MakeTxt(tag.transform, "SpeakerName", th.displayFont, 19, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));

            // Generous Crisp Dialogue Body Copy
            bodyText = MakeTxt(card.transform, "DialogueBody", th.uiFont, 21, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.UpperLeft, new Vector2(0.185f, 0.12f), new Vector2(0.955f, 0.64f));
            bodyText.lineSpacing = 1.18f;

            // Subtle corner advance chevron
            GameObject contGO = new GameObject("ContinueArrow");
            contGO.transform.SetParent(card.transform, false);
            continueRt = contGO.AddComponent<RectTransform>();
            continueRt.anchorMin = new Vector2(0.95f, 0f); continueRt.anchorMax = new Vector2(0.95f, 0f);
            continueRt.anchoredPosition = new Vector2(0f, 14f);
            continueRt.sizeDelta = new Vector2(40f, 24f);
            continueHintText = contGO.AddComponent<Text>();
            continueHintText.font = th.uiFont;
            continueHintText.fontSize = 17;
            continueHintText.fontStyle = FontStyle.Bold;
            continueHintText.color = AcademyUIArt.MutedSlate;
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
