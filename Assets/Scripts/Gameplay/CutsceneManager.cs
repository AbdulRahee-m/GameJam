using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// Handles Intro & Exam-Seating cutscenes.
    /// Drop real VideoClips (or WebGL StreamingAssets URLs) into Inspector later;
    /// until then plays sleek, skippable stylized placeholder storyboard cards.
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

        [Header("Placeholder Card Duration (seconds)")]
        public float placeholderDuration = 3.2f;

        public bool IsPlaying { get; private set; }

        private Canvas cutsceneCanvas;
        private CanvasGroup canvasGroup;
        private RawImage videoDisplay;
        private GameObject placeholderPanel;
        private Text titleText;
        private Text subtitleText;
        private Text skipHintText;
        private Image progressFill;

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
            PlayCutsceneInternal(
                introCutsceneClip,
                introVideoUrl,
                $"EXAM DAY #{day} — TIME IS RUNNING OUT!",
                "\"HEY! WAKE UP!!\"\nYour classmate shakes you awake in the corridor — the Final Exam bell rings in 5 MINUTES and you haven't studied a single page!",
                onComplete
            );
        }

        public void PlaySeatingCutscene(string seatCode, bool swappedNextToTopper, Action onComplete)
        {
            string desc = swappedNextToTopper
                ? $"SEATING CUTSCENE PLACEHOLDER\nYou slide smoothly into Seat {seatCode} right next to Class Topper Maya!"
                : $"SEATING CUTSCENE PLACEHOLDER\nYou rush to your assigned desk (Seat {seatCode}) as the Invigilator slams the doors shut!";

            PlayCutsceneInternal(
                seatingCutsceneClip,
                seatingVideoUrl,
                "ENTERING EXAM HALL",
                desc,
                onComplete
            );
        }

        private void PlayCutsceneInternal(VideoClip clip, string url, string title, string subtitle, Action onComplete)
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeOnComplete = onComplete;
            IsPlaying = true;
            cutsceneCanvas.gameObject.SetActive(true);
            canvasGroup.alpha = 1f;

            bool hasVideo = clip != null || !string.IsNullOrEmpty(url);
            if (hasVideo)
            {
                activeRoutine = StartCoroutine(RunVideoRoutine(clip, url));
            }
            else
            {
                activeRoutine = StartCoroutine(RunPlaceholderRoutine(title, subtitle));
            }
        }

        private IEnumerator RunVideoRoutine(VideoClip clip, string url)
        {
            placeholderPanel.SetActive(false);
            videoDisplay.gameObject.SetActive(true);
            skipHintText.text = "Press [SPACE] or [CLICK] to Skip Cutscene";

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

        private IEnumerator RunPlaceholderRoutine(string title, string subtitle)
        {
            videoDisplay.gameObject.SetActive(false);
            placeholderPanel.SetActive(true);
            titleText.text = title;
            subtitleText.text = subtitle;
            skipHintText.text = "Press [SPACE] or [CLICK] to Continue";

            float elapsed = 0f;
            // Wait 0.25s before accepting skip so previous click doesn't accidentally skip
            while (elapsed < placeholderDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (progressFill != null)
                    progressFill.fillAmount = Mathf.Clamp01(elapsed / placeholderDuration);

                if (elapsed > 0.30f && SkipPressed())
                    break;

                yield return null;
            }

            yield return FadeOutAndComplete();
        }

        private IEnumerator FadeOutAndComplete()
        {
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, t / 0.35f);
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
            return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) ||
                   (mouse != null && mouse.leftButton.wasPressedThisFrame);
        }

        private void BuildCutsceneUI()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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

            // Solid dark cinematic background
            GameObject bg = new GameObject("Backdrop");
            bg.transform.SetParent(go.transform, false);
            RectTransform bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.04f, 0.055f, 0.085f, 1f);

            // Fullscreen Video RawImage
            GameObject vid = new GameObject("VideoRawImage");
            vid.transform.SetParent(go.transform, false);
            RectTransform vRt = vid.AddComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero; vRt.anchorMax = Vector2.one;
            vRt.offsetMin = Vector2.zero; vRt.offsetMax = Vector2.zero;
            videoDisplay = vid.AddComponent<RawImage>();
            vid.SetActive(false);

            // Placeholder Center Storyboard Card
            placeholderPanel = new GameObject("PlaceholderCard");
            placeholderPanel.transform.SetParent(go.transform, false);
            RectTransform pRt = placeholderPanel.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.5f);
            pRt.anchorMax = new Vector2(0.5f, 0.5f);
            pRt.sizeDelta = new Vector2(1060f, 340f);

            Image cardBg = placeholderPanel.AddComponent<Image>();
            cardBg.color = new Color(0.08f, 0.11f, 0.17f, 0.96f);

            // Gold accent top bar
            GameObject bar = new GameObject("GoldBar");
            bar.transform.SetParent(placeholderPanel.transform, false);
            RectTransform bRt = bar.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f); bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(0.5f, 1f);
            bRt.sizeDelta = new Vector2(0f, 6f);
            Image barImg = bar.AddComponent<Image>();
            barImg.color = new Color(0.98f, 0.80f, 0.28f, 1f);

            // Title
            GameObject tGO = new GameObject("Title");
            tGO.transform.SetParent(placeholderPanel.transform, false);
            RectTransform tRt = tGO.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.05f, 0.56f); tRt.anchorMax = new Vector2(0.95f, 0.90f);
            tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
            titleText = tGO.AddComponent<Text>();
            titleText.font = font;
            titleText.fontSize = 52;
            titleText.fontStyle = FontStyle.Bold;
            titleText.color = new Color(0.99f, 0.89f, 0.52f);
            titleText.alignment = TextAnchor.MiddleCenter;

            // Subtitle
            GameObject sGO = new GameObject("Subtitle");
            sGO.transform.SetParent(placeholderPanel.transform, false);
            RectTransform sRt = sGO.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.06f, 0.22f); sRt.anchorMax = new Vector2(0.94f, 0.56f);
            sRt.offsetMin = Vector2.zero; sRt.offsetMax = Vector2.zero;
            subtitleText = sGO.AddComponent<Text>();
            subtitleText.font = font;
            subtitleText.fontSize = 24;
            subtitleText.color = new Color(0.88f, 0.92f, 0.97f);
            subtitleText.alignment = TextAnchor.MiddleCenter;

            // Progress bar bg
            GameObject pbBg = new GameObject("ProgressBG");
            pbBg.transform.SetParent(placeholderPanel.transform, false);
            RectTransform pbRt = pbBg.AddComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.15f, 0.10f); pbRt.anchorMax = new Vector2(0.85f, 0.135f);
            pbRt.offsetMin = Vector2.zero; pbRt.offsetMax = Vector2.zero;
            Image pbBgImg = pbBg.AddComponent<Image>();
            pbBgImg.color = new Color(1f, 1f, 1f, 0.15f);

            GameObject pbFill = new GameObject("ProgressFill");
            pbFill.transform.SetParent(pbBg.transform, false);
            RectTransform pfRt = pbFill.AddComponent<RectTransform>();
            pfRt.anchorMin = Vector2.zero; pfRt.anchorMax = Vector2.one;
            pfRt.offsetMin = Vector2.zero; pfRt.offsetMax = Vector2.zero;
            progressFill = pbFill.AddComponent<Image>();
            Texture2D wt = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            wt.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            wt.Apply();
            progressFill.sprite = Sprite.Create(wt, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            progressFill.color = new Color(0.26f, 0.76f, 1f, 1f);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;

            // Bottom Skip Hint
            GameObject skipGO = new GameObject("SkipHint");
            skipGO.transform.SetParent(go.transform, false);
            RectTransform skRt = skipGO.AddComponent<RectTransform>();
            skRt.anchorMin = new Vector2(0.5f, 0.06f); skRt.anchorMax = new Vector2(0.5f, 0.06f);
            skRt.sizeDelta = new Vector2(560f, 40f);
            skipHintText = skipGO.AddComponent<Text>();
            skipHintText.font = font;
            skipHintText.fontSize = 20;
            skipHintText.color = new Color(0.75f, 0.80f, 0.88f, 0.9f);
            skipHintText.alignment = TextAnchor.MiddleCenter;

            go.SetActive(false);
        }

        private void OnDestroy()
        {
            if (videoRT != null) videoRT.Release();
        }
    }
}
