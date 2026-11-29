using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Stylized Academy Scrapbook Cutscene Manager:
    /// - Replaces the old flat blue placeholder card with an expressive Persona-inspired
    ///   tilted Polaroid comic storyboard card (brass paperclip, torn yellow tape headline,
    ///   cream torn-paper dialogue caption, brushed brass-gold progress bar, and clean keycap skip pill).
    /// - Loads bespoke illustrated comic panels from Assets/Resources/UI/Cutscenes/ while still
    ///   supporting optional VideoClip / WebGL video URL playback if assigned in the Inspector.
    /// </summary>
    public class CutsceneManager : MonoBehaviour
    {
        public static CutsceneManager Instance { get; private set; }

        [Header("Assign Your Cutscene Video Clips Later (Optional)")]
        public VideoClip introCutsceneClip;
        public VideoClip seatingCutsceneClip;

        [Header("Optional WebGL Video URLs (e.g. StreamingAssets/intro.mp4)")]
        public string introVideoUrl = "";
        public string seatingVideoUrl = "";

        [Header("Storyboard Card Duration (seconds)")]
        public float placeholderDuration = 4.2f;

        public bool IsPlaying { get; private set; }

        private Canvas cutsceneCanvas;
        private CanvasGroup canvasGroup;
        private RawImage videoDisplay;
        private GameObject storyboardRoot;
        private RawImage bgArtEcho;
        private RectTransform polaroidRt;
        private RawImage comicArtDisplay;
        private Text headlineText;
        private Text speakerBadgeText;
        private Text captionText;
        private Text skipHintText;
        private Image progressFill;

        private Texture2D introArtTex;
        private Texture2D seatingArtTex;

        private VideoPlayer videoPlayer;
        private RenderTexture videoRT;
        private Action activeOnComplete;
        private Coroutine activeRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            introArtTex   = Resources.Load<Texture2D>("UI/Cutscenes/Cutscene_IntroWakeup");
            seatingArtTex = Resources.Load<Texture2D>("UI/Cutscenes/Cutscene_ExamHallDoors");
            BuildCutsceneUI();
        }

        public void HideImmediate()
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeRoutine = null;
            activeOnComplete = null;
            IsPlaying = false;
            if (videoPlayer != null) videoPlayer.Stop();
            if (cutsceneCanvas != null) cutsceneCanvas.gameObject.SetActive(false);
        }

        public void PlayIntroCutscene(Action onComplete)
        {
            int day = PermanentRecord.ExamDayNumber;
            string dayTitle = day == 1 ? "EXAM DAY 1  —  THE WAKE-UP CALL"
                            : day == 2 ? "EXAM DAY 2  —  THE CRACKDOWN"
                            : day == 3 ? "EXAM DAY 3  —  FINAL SHOWDOWN"
                            : $"EXAM DAY {day}  —  OVERTIME FINALS";
            string line = day == 1
                ? "\"Hey, wake up! The first final exam starts in five minutes and you haven't studied a single page!\""
                : day == 2
                ? "\"Bad news! Principal Hale locked down a wing after yesterday's exam. Five minutes to the bell!\""
                : "\"This is it — the final paper before graduation! Mr. Sterling is watching like a hawk today!\"";
            PlayCutsceneInternal(
                introCutsceneClip,
                introVideoUrl,
                introArtTex,
                dayTitle,
                "TESSA",
                line,
                onComplete
            );
        }

        public void PlaySeatingCutscene(string seatCode, bool swappedNextToTopper, Action onComplete)
        {
            string caption = swappedNextToTopper
                ? $"You slide smoothly into Seat {seatCode} right next to Class Topper Maya as Proctor Mr. Sterling seals the Exam Hall doors!"
                : $"You sprint into Seat {seatCode} just before Proctor Mr. Sterling slams the heavy oak doors shut. Eyes forward!";

            PlayCutsceneInternal(
                seatingCutsceneClip,
                seatingVideoUrl,
                seatingArtTex,
                $"ENTERING EXAM HALL  —  SEAT {seatCode}",
                "PROCTOR MR. STERLING",
                caption,
                onComplete
            );
        }

        private void PlayCutsceneInternal(VideoClip clip, string url, Texture2D panelArt,
            string headline, string speaker, string caption, Action onComplete)
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeOnComplete = onComplete;
            IsPlaying = true;
            cutsceneCanvas.gameObject.SetActive(true);
            canvasGroup.alpha = 1f;

            bool hasVideo = clip != null || !string.IsNullOrEmpty(url);
            if (hasVideo)
                activeRoutine = StartCoroutine(RunVideoRoutine(clip, url));
            else
                activeRoutine = StartCoroutine(RunStoryboardRoutine(panelArt, headline, speaker, caption));
        }

        private IEnumerator RunVideoRoutine(VideoClip clip, string url)
        {
            storyboardRoot.SetActive(false);
            videoDisplay.gameObject.SetActive(true);
            skipHintText.text = "[SPACE] / [CLICK]   SKIP";

            if (videoPlayer == null)
            {
                videoPlayer = gameObject.AddComponent<VideoPlayer>();
                videoPlayer.playOnAwake = false;
                videoPlayer.renderMode = VideoRenderMode.RenderTexture;
                videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            }
            if (videoRT == null)
            {
                videoRT = new RenderTexture(1280, 720, 0);
                videoPlayer.targetTexture = videoRT;
                videoDisplay.texture = videoRT;
            }

            if (clip != null)
            {
                videoPlayer.source = VideoSource.VideoClip;
                videoPlayer.clip = clip;
            }
            else
            {
                videoPlayer.source = VideoSource.Url;
                videoPlayer.url = url;
            }

            bool finished = false;
            void OnEnd(VideoPlayer vp) => finished = true;
            videoPlayer.loopPointReached += OnEnd;

            videoPlayer.Prepare();
            float prepWait = 0f;
            while (!videoPlayer.isPrepared && prepWait < 4f)
            {
                prepWait += Time.unscaledDeltaTime;
                if (SkipPressed()) { finished = true; break; }
                yield return null;
            }

            if (!finished)
            {
                videoPlayer.Play();
                while (!finished)
                {
                    if (SkipPressed()) break;
                    yield return null;
                }
            }

            videoPlayer.Stop();
            videoPlayer.loopPointReached -= OnEnd;
            yield return FadeOutAndComplete();
        }

        private IEnumerator RunStoryboardRoutine(Texture2D panelArt, string headline, string speaker, string caption)
        {
            videoDisplay.gameObject.SetActive(false);
            storyboardRoot.SetActive(true);

            if (comicArtDisplay != null)
            {
                comicArtDisplay.texture = panelArt;
                comicArtDisplay.color = panelArt != null ? Color.white : AcademyUIArt.Navy;
            }
            if (bgArtEcho != null)
            {
                bgArtEcho.texture = panelArt;
                bgArtEcho.color = panelArt != null ? new Color(0.24f, 0.34f, 0.52f, 0.34f) : new Color(0.06f, 0.11f, 0.20f, 0f);
            }

            headlineText.text = headline;
            speakerBadgeText.text = speaker;
            captionText.text = caption;
            skipHintText.text = "[SPACE] / [CLICK]   CONTINUE";

            float elapsed = 0f;
            while (elapsed < placeholderDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / placeholderDuration);

                if (progressFill != null)
                    progressFill.fillAmount = u;

                // Gentle Academy Scrapbook polaroid entrance spring + subtle drift
                if (polaroidRt != null)
                {
                    float pop = Mathf.SmoothStep(0.93f, 1.015f, Mathf.Clamp01(elapsed / 0.42f));
                    float drift = 1f + u * 0.02f;
                    polaroidRt.localScale = Vector3.one * (pop * drift);
                    polaroidRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-2.6f, -1.2f, Mathf.Clamp01(elapsed / 0.5f)));
                }

                if (elapsed > 0.32f && SkipPressed())
                    break;

                yield return null;
            }

            yield return FadeOutAndComplete();
        }

        private IEnumerator FadeOutAndComplete()
        {
            float t = 0f;
            while (t < 0.32f)
            {
                t += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, t / 0.32f);
                yield return null;
            }

            cutsceneCanvas.gameObject.SetActive(false);
            IsPlaying = false;
            Action cb = activeOnComplete;
            activeOnComplete = null;
            activeRoutine = null;
            cb?.Invoke();
        }

        private bool SkipPressed()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) ||
                   (mouse != null && mouse.leftButton.wasPressedThisFrame);
        }

        private void BuildCutsceneUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            Font dispFont = th.displayFont != null ? th.displayFont : th.uiFont;
            Font uiFont   = th.uiFont != null ? th.uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject go = new GameObject("Cutscene_Canvas");
            go.transform.SetParent(transform, false);
            cutsceneCanvas = go.AddComponent<Canvas>();
            cutsceneCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            cutsceneCanvas.sortingOrder = 90;

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            canvasGroup = go.AddComponent<CanvasGroup>();

            // 1. Deep Academy Navy Backdrop
            GameObject bg = new GameObject("AcademyNavyBackdrop");
            bg.transform.SetParent(go.transform, false);
            Stretch(bg);
            bg.AddComponent<Image>().color = AcademyUIArt.NavyDeep;

            // 2. Fullscreen Video RawImage (optional real MP4 clip support)
            GameObject vid = new GameObject("VideoRawImage");
            vid.transform.SetParent(go.transform, false);
            Stretch(vid);
            videoDisplay = vid.AddComponent<RawImage>();
            vid.SetActive(false);

            // 3. Academy Scrapbook Storyboard Root
            storyboardRoot = new GameObject("AcademyScrapbookStoryboard");
            storyboardRoot.transform.SetParent(go.transform, false);
            Stretch(storyboardRoot);

            // Soft zoomed comic echo in background (locked 16:9 EnvelopeParent so it never stretches!)
            GameObject echoGO = new GameObject("BackdropArtEcho");
            echoGO.transform.SetParent(storyboardRoot.transform, false);
            RectTransform eRt = echoGO.AddComponent<RectTransform>();
            eRt.anchorMin = Vector2.zero;
            eRt.anchorMax = Vector2.one;
            eRt.offsetMin = Vector2.zero; eRt.offsetMax = Vector2.zero;
            bgArtEcho = echoGO.AddComponent<RawImage>();
            bgArtEcho.color = new Color(0.24f, 0.34f, 0.52f, 0.30f);
            AspectRatioFitter echoArf = echoGO.AddComponent<AspectRatioFitter>();
            echoArf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            echoArf.aspectRatio = 16f / 9f;

            // Subtle dark navy vignette wash over echo
            GameObject scrim = new GameObject("VignetteWash");
            scrim.transform.SetParent(storyboardRoot.transform, false);
            Stretch(scrim);
            scrim.AddComponent<Image>().color = new Color(0.05f, 0.09f, 0.17f, 0.62f);

            // 4. Centerpiece Tilted Cream Polaroid Frame
            GameObject polaroid = new GameObject("ScrapbookPolaroid");
            polaroid.transform.SetParent(storyboardRoot.transform, false);
            polaroidRt = polaroid.AddComponent<RectTransform>();
            polaroidRt.anchorMin = new Vector2(0.5f, 0.56f);
            polaroidRt.anchorMax = new Vector2(0.5f, 0.56f);
            polaroidRt.sizeDelta = new Vector2(960f, 595f);
            polaroidRt.localRotation = Quaternion.Euler(0f, 0f, -1.4f);

            Image polBg = polaroid.AddComponent<Image>();
            polBg.color = AcademyUIArt.PaperCream;
            AddShadow(polaroid, 10f, -12f);

            // Inner Comic Artwork Window
            GameObject artFrame = new GameObject("ComicArtWindow");
            artFrame.transform.SetParent(polaroid.transform, false);
            RectTransform afRt = artFrame.AddComponent<RectTransform>();
            afRt.anchorMin = new Vector2(0.032f, 0.085f);
            afRt.anchorMax = new Vector2(0.968f, 0.935f);
            afRt.offsetMin = Vector2.zero; afRt.offsetMax = Vector2.zero;
            artFrame.AddComponent<Image>().color = AcademyUIArt.Navy;

            GameObject artImg = new GameObject("ComicArtImage");
            artImg.transform.SetParent(artFrame.transform, false);
            RectTransform aiRt = artImg.AddComponent<RectTransform>();
            aiRt.anchorMin = Vector2.zero; aiRt.anchorMax = Vector2.one;
            aiRt.offsetMin = new Vector2(4f, 4f); aiRt.offsetMax = new Vector2(-4f, -4f);
            comicArtDisplay = artImg.AddComponent<RawImage>();
            AspectRatioFitter artArf = artImg.AddComponent<AspectRatioFitter>();
            artArf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            artArf.aspectRatio = 16f / 9f;

            // Brass Paperclip pinned at Top-Left corner
            GameObject clip = new GameObject("BrassPaperclip");
            clip.transform.SetParent(polaroid.transform, false);
            RectTransform cpRt = clip.AddComponent<RectTransform>();
            cpRt.anchorMin = new Vector2(0.03f, 0.85f);
            cpRt.anchorMax = new Vector2(0.11f, 1.07f);
            cpRt.offsetMin = Vector2.zero; cpRt.offsetMax = Vector2.zero;
            cpRt.localRotation = Quaternion.Euler(0f, 0f, -14f);
            Image cpImg = clip.AddComponent<Image>();
            cpImg.sprite = AcademyUIArt.GetPaperclipSprite();
            cpImg.preserveAspect = true;

            // Translucent Yellow Masking Tape at Top-Right corner
            GameObject tape = new GameObject("CornerMaskingTape");
            tape.transform.SetParent(polaroid.transform, false);
            RectTransform tpRt = tape.AddComponent<RectTransform>();
            tpRt.anchorMin = new Vector2(0.86f, 0.86f);
            tpRt.anchorMax = new Vector2(1.04f, 0.98f);
            tpRt.offsetMin = Vector2.zero; tpRt.offsetMax = Vector2.zero;
            tpRt.localRotation = Quaternion.Euler(0f, 0f, -34f);
            tape.AddComponent<Image>().color = new Color(0.96f, 0.84f, 0.34f, 0.72f);

            // Overlapping Torn Yellow Tape Headline Banner across top-center of Polaroid
            GameObject headTape = new GameObject("YellowHeadlineTape");
            headTape.transform.SetParent(polaroid.transform, false);
            RectTransform htRt = headTape.AddComponent<RectTransform>();
            htRt.anchorMin = new Vector2(0.12f, 0.88f);
            htRt.anchorMax = new Vector2(0.88f, 1.04f);
            htRt.offsetMin = Vector2.zero; htRt.offsetMax = Vector2.zero;
            htRt.localRotation = Quaternion.Euler(0f, 0f, 1.6f);
            Image htImg = headTape.AddComponent<Image>();
            htImg.sprite = AcademyUIArt.GetTornPaper(AcademyUIArt.PostItYellow, AcademyUIArt.BrassGold, 19);
            AddShadow(headTape, 4f, -5f);

            headlineText = MakeTxt(headTape.transform, "HeadlineText", dispFont, 40, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));

            // 5. Bottom Torn Cream Paper Dialogue Strip (Matches Paper-Scrap Dialogue UI!)
            GameObject capStrip = new GameObject("TornCaptionStrip");
            capStrip.transform.SetParent(storyboardRoot.transform, false);
            RectTransform csRt = capStrip.AddComponent<RectTransform>();
            csRt.anchorMin = new Vector2(0.14f, 0.115f);
            csRt.anchorMax = new Vector2(0.86f, 0.255f);
            csRt.offsetMin = Vector2.zero; csRt.offsetMax = Vector2.zero;
            Image csImg = capStrip.AddComponent<Image>();
            csImg.sprite = AcademyUIArt.GetTornPaper(AcademyUIArt.PaperCream, new Color(0.84f, 0.79f, 0.69f), 31);
            AddShadow(capStrip, 6f, -8f);

            // Tilted Yellow Speaker Tag overlapping Top-Left of Caption Strip
            GameObject spTag = new GameObject("SpeakerTag");
            spTag.transform.SetParent(capStrip.transform, false);
            RectTransform stRt = spTag.AddComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.02f, 0.78f);
            stRt.anchorMax = new Vector2(0.28f, 1.18f);
            stRt.offsetMin = Vector2.zero; stRt.offsetMax = Vector2.zero;
            stRt.localRotation = Quaternion.Euler(0f, 0f, 1.8f);
            Image stImg = spTag.AddComponent<Image>();
            stImg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PostItYellow, AcademyUIArt.InkDark, 6, 3);
            stImg.type = Image.Type.Sliced;

            speakerBadgeText = MakeTxt(spTag.transform, "SpeakerText", dispFont, 24, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f));

            captionText = MakeTxt(capStrip.transform, "CaptionText", uiFont, 27, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.80f));
            captionText.lineSpacing = 1.18f;

            // 6. Bottom Brass-Gold Progress Bar
            GameObject pbBg = new GameObject("BrassProgressBG");
            pbBg.transform.SetParent(storyboardRoot.transform, false);
            RectTransform pbRt = pbBg.AddComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.25f, 0.048f);
            pbRt.anchorMax = new Vector2(0.68f, 0.072f);
            pbRt.offsetMin = Vector2.zero; pbRt.offsetMax = Vector2.zero;
            Image pbBgImg = pbBg.AddComponent<Image>();
            pbBgImg.sprite = AcademyUIArt.GetRoundedPill(new Color(0.08f, 0.13f, 0.22f, 0.92f), AcademyUIArt.BrassGold, 12, 2);
            pbBgImg.type = Image.Type.Sliced;

            GameObject pbFill = new GameObject("BrassProgressFill");
            pbFill.transform.SetParent(pbBg.transform, false);
            RectTransform pfRt = pbFill.AddComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0.008f, 0.16f);
            pfRt.anchorMax = new Vector2(0.992f, 0.84f);
            pfRt.offsetMin = Vector2.zero; pfRt.offsetMax = Vector2.zero;
            progressFill = pbFill.AddComponent<Image>();
            progressFill.sprite = ExamPanicUITheme.WhiteSprite;
            progressFill.color = AcademyUIArt.BrassGold;
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;

            // 7. Bottom-Right Keycap Continue Pill
            GameObject skipPill = new GameObject("SkipHintPill");
            skipPill.transform.SetParent(go.transform, false);
            RectTransform skRt = skipPill.AddComponent<RectTransform>();
            skRt.anchorMin = new Vector2(0.73f, 0.032f);
            skRt.anchorMax = new Vector2(0.965f, 0.086f);
            skRt.offsetMin = Vector2.zero; skRt.offsetMax = Vector2.zero;
            Image skBg = skipPill.AddComponent<Image>();
            skBg.sprite = AcademyUIArt.GetRoundedPill(new Color(0.08f, 0.13f, 0.22f, 0.94f), AcademyUIArt.BrassGold, 18, 2);
            skBg.type = Image.Type.Sliced;

            skipHintText = MakeTxt(skipPill.transform, "SkipHintText", uiFont, 20, FontStyle.Bold, AcademyUIArt.PaperCream,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));

            go.SetActive(false);
        }

        private static void Stretch(GameObject go)
        {
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void AddShadow(GameObject go, float x, float y)
        {
            Shadow s = go.AddComponent<Shadow>();
            s.effectColor = new Color(0.02f, 0.04f, 0.09f, 0.56f);
            s.effectDistance = new Vector2(x, y);
        }

        private static Text MakeTxt(Transform parent, string name, Font font, int size, FontStyle style,
            Color col, TextAnchor align, Vector2 aMin, Vector2 aMax)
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

        private void OnDestroy()
        {
            if (videoRT != null) videoRT.Release();
        }
    }
}
