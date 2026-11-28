using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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
    /// Genshin Impact-style cinematic bottom dialogue overlay:
    /// Soft dark bottom gradient, golden speaker title, diamond-ornament divider,
    /// crisp typewriter reveal with soft blip ticks, bouncing gold chevron,
    /// plus a non-blocking inner-thought banner for mid-exploration quips.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }

        public bool IsModalActive { get; private set; }

        private Canvas canvas;
        private CanvasGroup group;
        private Text speakerText;
        private Text bodyText;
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
            BuildGenshinDialogueUI();
        }

        private void Update()
        {
            if (!canvas.gameObject.activeSelf) return;

            // Gentle floating bounce on the golden ▼ chevron
            if (continueRt != null && continueRt.gameObject.activeSelf)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 5.2f) * 4.5f;
                continueRt.anchoredPosition = new Vector2(0f, 22f + bob);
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
            // Never interrupt a blocking story sequence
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

        private IEnumerator RunSequenceRoutine(DialogueLine[] lines, Action onComplete)
        {
            canvas.gameObject.SetActive(true);
            group.alpha = 0f;
            continueHintText.gameObject.SetActive(true);

            // Smooth fade-in
            float ft = 0f;
            while (ft < 0.22f)
            {
                ft += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(ft / 0.22f);
                yield return null;
            }

            foreach (DialogueLine line in lines)
            {
                speakerText.text = line.speaker;
                bodyText.text = "";
                continueHintText.text = "▼   Click or press [SPACE]";
                advanceRequested = false;

                // Small debounce so prior click doesn't skip line instantly
                yield return new WaitForSecondsRealtime(0.10f);
                advanceRequested = false;

                // Typewriter reveal
                float charTimer = 0f;
                int visible = 0;
                const float charsPerSec = 52f;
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

                // Wait for player click/space to advance to next line
                advanceRequested = false;
                while (!advanceRequested)
                    yield return null;
                advanceRequested = false;
            }

            // Smooth fade-out
            ft = 0f;
            while (ft < 0.22f)
            {
                ft += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(ft / 0.22f);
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
            continueHintText.gameObject.SetActive(false);
            speakerText.text = speaker;
            bodyText.text = "";
            group.alpha = 0f;

            float ft = 0f;
            while (ft < 0.18f)
            {
                ft += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(ft / 0.18f);
                yield return null;
            }

            float charTimer = 0f;
            int visible = 0;
            while (visible < text.Length)
            {
                charTimer += Time.unscaledDeltaTime * 75f;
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
            while (ft < 0.30f)
            {
                ft += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(ft / 0.30f);
                yield return null;
            }

            if (isShowingInnerThought)
            {
                canvas.gameObject.SetActive(false);
                isShowingInnerThought = false;
            }
            activeRoutine = null;
        }

        private void BuildGenshinDialogueUI()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject go = new GameObject("GenshinDialogue_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 75;

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            group = go.AddComponent<CanvasGroup>();

            // Bottom Genshin-style soft dark gradient band
            GameObject band = new GameObject("GradientBand");
            band.transform.SetParent(go.transform, false);
            RectTransform bRt = band.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0f);
            bRt.anchorMax = new Vector2(1f, 0.31f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            RawImage gradImg = band.AddComponent<RawImage>();
            gradImg.texture = CreateBottomGradientTexture();
            gradImg.raycastTarget = false;

            // Golden speaker name (centered like Genshin Impact!)
            GameObject spkGO = new GameObject("SpeakerName");
            spkGO.transform.SetParent(band.transform, false);
            RectTransform sRt = spkGO.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.66f);
            sRt.anchorMax = new Vector2(0.5f, 0.66f);
            sRt.sizeDelta = new Vector2(720f, 44f);
            speakerText = spkGO.AddComponent<Text>();
            speakerText.font = font;
            speakerText.fontSize = 31;
            speakerText.fontStyle = FontStyle.Bold;
            speakerText.color = new Color(0.98f, 0.84f, 0.44f, 1f);
            speakerText.alignment = TextAnchor.MiddleCenter;
            speakerText.raycastTarget = false;
            AddShadow(spkGO);

            // Signature Genshin golden horizontal ornament line
            GameObject divGO = new GameObject("GoldenDivider");
            divGO.transform.SetParent(band.transform, false);
            RectTransform dRt = divGO.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.57f);
            dRt.anchorMax = new Vector2(0.5f, 0.57f);
            dRt.sizeDelta = new Vector2(540f, 3f);
            Image divImg = divGO.AddComponent<Image>();
            divImg.color = new Color(0.98f, 0.84f, 0.44f, 0.72f);
            divImg.raycastTarget = false;

            // Subtle diamond center jewel on divider
            GameObject gemGO = new GameObject("CenterDiamond");
            gemGO.transform.SetParent(divGO.transform, false);
            RectTransform gRt = gemGO.AddComponent<RectTransform>();
            gRt.anchorMin = new Vector2(0.5f, 0.5f);
            gRt.anchorMax = new Vector2(0.5f, 0.5f);
            gRt.sizeDelta = new Vector2(10f, 10f);
            gRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image gemImg = gemGO.AddComponent<Image>();
            gemImg.color = new Color(1f, 0.91f, 0.58f, 1f);
            gemImg.raycastTarget = false;

            // Dialogue text body
            GameObject bodyGO = new GameObject("DialogueBody");
            bodyGO.transform.SetParent(band.transform, false);
            RectTransform bdRt = bodyGO.AddComponent<RectTransform>();
            bdRt.anchorMin = new Vector2(0.16f, 0.16f);
            bdRt.anchorMax = new Vector2(0.84f, 0.53f);
            bdRt.offsetMin = Vector2.zero;
            bdRt.offsetMax = Vector2.zero;
            bodyText = bodyGO.AddComponent<Text>();
            bodyText.font = font;
            bodyText.fontSize = 27;
            bodyText.lineSpacing = 1.18f;
            bodyText.color = new Color(0.97f, 0.98f, 1f, 1f);
            bodyText.alignment = TextAnchor.UpperCenter;
            bodyText.raycastTarget = false;
            AddShadow(bodyGO);

            // Bouncing golden chevron prompt
            GameObject contGO = new GameObject("ContinuePrompt");
            contGO.transform.SetParent(band.transform, false);
            continueRt = contGO.AddComponent<RectTransform>();
            continueRt.anchorMin = new Vector2(0.5f, 0f);
            continueRt.anchorMax = new Vector2(0.5f, 0f);
            continueRt.anchoredPosition = new Vector2(0f, 22f);
            continueRt.sizeDelta = new Vector2(400f, 34f);
            continueHintText = contGO.AddComponent<Text>();
            continueHintText.font = font;
            continueHintText.fontSize = 18;
            continueHintText.fontStyle = FontStyle.Bold;
            continueHintText.color = new Color(0.98f, 0.86f, 0.48f, 0.92f);
            continueHintText.alignment = TextAnchor.MiddleCenter;
            continueHintText.raycastTarget = false;

            go.SetActive(false);
        }

        private static void AddShadow(GameObject go)
        {
            Shadow s = go.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.78f);
            s.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static Texture2D CreateBottomGradientTexture()
        {
            int h = 64;
            Texture2D tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1); // 0 bottom, 1 top
                float alpha = Mathf.Pow(1f - ny, 1.35f) * 0.88f;
                tex.SetPixel(0, y, new Color(0.03f, 0.045f, 0.075f, alpha));
            }
            tex.Apply();
            return tex;
        }
    }
}
