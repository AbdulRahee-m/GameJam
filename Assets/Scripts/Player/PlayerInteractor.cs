using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.Gameplay;
using ExamPanic.Interaction;

namespace ExamPanic.Player
{
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera playerCamera;
        public float interactDistance = 3.6f;
        public LayerMask interactMask = ~0;

        private DoorInteractable currentDoor;
        private PrepInteractable currentPrep;
        private float holdProgress;

        private GameObject crosshairDot;
        private GameObject promptBox;
        private Text promptText;
        private GameObject holdBarBg;
        private Image holdBarFill;

        private void Awake()
        {
            if (playerCamera == null)
                playerCamera = GetComponentInChildren<Camera>();

            BuildMinimalDoorPromptUI();
        }

        private void Update()
        {
            if (GameFlowManager.Instance != null && !GameFlowManager.Instance.IsPlayerMovementAllowed())
            {
                holdProgress = 0f;
                SetPrompt("", false, 0f);
                if (crosshairDot != null) crosshairDot.SetActive(false);
                return;
            }

            if (crosshairDot != null) crosshairDot.SetActive(true);

            ScanForInteractable();

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (currentPrep != null && currentPrep.IsAvailable())
            {
                if (currentPrep.IsMirrorSlip)
                {
                    if (kb.eKey.isPressed)
                    {
                        bool isM3 = currentPrep.kind == PrepInteractionKind.WashroomMirror3BonusSlip;
                        ExamPhaseController.Instance?.TickMirrorNoteRead(isM3, Time.deltaTime);
                        float prog = ExamPhaseController.Instance != null ? ExamPhaseController.Instance.MirrorReadProgress : 0f;
                        SetPrompt(currentPrep.GetPrompt(), false, prog);
                    }
                    else
                    {
                        ExamPhaseController.Instance?.ReleaseMirrorNoteRead();
                    }
                }
                else if (currentPrep.holdDuration <= 0.1f)
                {
                    if (kb.eKey.wasPressedThisFrame)
                        currentPrep.CompleteInteraction();
                }
                else
                {
                    if (kb.eKey.wasPressedThisFrame && !currentPrep.CanStartHold())
                    {
                        holdProgress = 0f;
                        return;
                    }

                    if (kb.eKey.isPressed && currentPrep.CanStartHold())
                    {
                        holdProgress += Time.deltaTime / currentPrep.holdDuration;
                        SetPrompt(currentPrep.GetPrompt(), false, Mathf.Clamp01(holdProgress));
                        if (holdProgress >= 1f)
                        {
                            holdProgress = 0f;
                            currentPrep.CompleteInteraction();
                        }
                    }
                    else
                    {
                        holdProgress = 0f;
                    }
                }
            }
            else
            {
                ExamPhaseController.Instance?.ReleaseMirrorNoteRead();
                if (currentDoor != null && kb.eKey.wasPressedThisFrame)
                {
                    holdProgress = 0f;
                    currentDoor.Interact(this);
                }
                else
                {
                    holdProgress = 0f;
                }
            }
        }

        private void ScanForInteractable()
        {
            currentDoor = null;
            currentPrep = null;
            if (playerCamera == null) return;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, interactDistance, interactMask, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (RaycastHit hit in hits)
            {
                PrepInteractable prep = hit.collider.GetComponentInParent<PrepInteractable>();
                if (prep != null && prep.IsAvailable())
                {
                    currentPrep = prep;
                    SetPrompt(prep.GetPrompt(), false, holdProgress);
                    return;
                }

                DoorInteractable door = hit.collider.GetComponentInParent<DoorInteractable>();
                if (door != null)
                {
                    currentDoor = door;
                    bool isLockedStyle = door.doorKind == DoorKind.Locked || door.GetPrompt().Contains("Locked");
                    SetPrompt(door.GetPrompt(), isLockedStyle, 0f);
                    return;
                }

                // Stop at solid opaque wall if it wasn't an interactable
                if (!hit.collider.isTrigger) break;
            }

            // Fallback gentle proximity check for nearby small props right in front of the crosshair
            PrepInteractable[] allPreps = FindObjectsByType<PrepInteractable>(FindObjectsSortMode.None);
            float bestScore = 0.85f;
            PrepInteractable bestPrep = null;
            foreach (var p in allPreps)
            {
                if (!p.IsAvailable()) continue;
                Vector3 toProp = (p.transform.position + Vector3.up * 0.25f) - playerCamera.transform.position;
                float dist = toProp.magnitude;
                if (dist > 2.65f) continue;
                float dot = Vector3.Dot(playerCamera.transform.forward, toProp.normalized);
                if (dot > bestScore)
                {
                    bestScore = dot;
                    bestPrep = p;
                }
            }

            if (bestPrep != null)
            {
                currentPrep = bestPrep;
                SetPrompt(bestPrep.GetPrompt(), false, holdProgress);
                return;
            }

            SetPrompt("", false, 0f);
        }

        private void SetPrompt(string msg, bool isLocked, float progress)
        {
            if (promptBox == null || promptText == null) return;
            bool show = !string.IsNullOrEmpty(msg);
            promptBox.SetActive(show);
            if (show)
            {
                promptText.text = msg;
                promptText.color = isLocked ? new Color(1f, 0.55f, 0.48f) : new Color(0.98f, 0.94f, 0.78f);
                if (holdBarBg != null && holdBarFill != null)
                {
                    holdBarBg.SetActive(progress > 0.01f);
                    holdBarFill.fillAmount = progress;
                }
            }
        }

        private void BuildMinimalDoorPromptUI()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject canvasGO = new GameObject("ExplorationUI_Canvas");
            Canvas c = canvasGO.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 15;
            CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Subtle center crosshair dot
            crosshairDot = new GameObject("CrosshairDot");
            crosshairDot.transform.SetParent(canvasGO.transform, false);
            RectTransform dRt = crosshairDot.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.5f);
            dRt.anchorMax = new Vector2(0.5f, 0.5f);
            dRt.sizeDelta = new Vector2(6, 6);
            Image dImg = crosshairDot.AddComponent<Image>();
            dImg.color = new Color(1f, 1f, 1f, 0.85f);
            dImg.raycastTarget = false;

            // Prompt Pill (wide enough for clear Prep hints!)
            promptBox = new GameObject("DoorPromptPill");
            promptBox.transform.SetParent(canvasGO.transform, false);
            RectTransform pRt = promptBox.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.16f);
            pRt.anchorMax = new Vector2(0.5f, 0.16f);
            pRt.sizeDelta = new Vector2(680, 56);
            Image pBg = promptBox.AddComponent<Image>();
            pBg.color = new Color(0.06f, 0.08f, 0.11f, 0.88f);
            pBg.raycastTarget = false;

            GameObject txtGO = new GameObject("PromptText");
            txtGO.transform.SetParent(promptBox.transform, false);
            RectTransform tRt = txtGO.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.03f, 0.18f);
            tRt.anchorMax = new Vector2(0.97f, 0.96f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            promptText = txtGO.AddComponent<Text>();
            promptText.font = font;
            promptText.fontSize = 20;
            promptText.fontStyle = FontStyle.Bold;
            promptText.alignment = TextAnchor.MiddleCenter;
            promptText.raycastTarget = false;

            // Hold-[E] golden fill bar along bottom edge of prompt pill
            holdBarBg = new GameObject("HoldBarBG");
            holdBarBg.transform.SetParent(promptBox.transform, false);
            RectTransform hbRt = holdBarBg.AddComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0.04f, 0.04f);
            hbRt.anchorMax = new Vector2(0.96f, 0.16f);
            hbRt.offsetMin = Vector2.zero;
            hbRt.offsetMax = Vector2.zero;
            holdBarBg.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.18f);

            GameObject fillGO = new GameObject("Fill");
            fillGO.transform.SetParent(holdBarBg.transform, false);
            RectTransform fRt = fillGO.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            holdBarFill = fillGO.AddComponent<Image>();
            Texture2D wt = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            wt.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            wt.Apply();
            holdBarFill.sprite = Sprite.Create(wt, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
            holdBarFill.color = new Color(0.98f, 0.82f, 0.28f, 1f);
            holdBarFill.type = Image.Type.Filled;
            holdBarFill.fillMethod = Image.FillMethod.Horizontal;
            holdBarBg.SetActive(false);

            promptBox.SetActive(false);
        }
    }
}
