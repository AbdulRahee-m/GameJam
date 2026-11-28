using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.Gameplay;
using ExamPanic.Interaction;
using ExamPanic.UI;

namespace ExamPanic.Player
{
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera playerCamera;
        public float interactDistance = 3.6f;
        public LayerMask interactMask = ~0;

        private DoorInteractable currentDoor;
        private PrepInteractable currentPrep;
        private NPCVoiceReactor currentNpc;
        private WorldPropInteractable currentWorldProp;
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
                holdProgress = 0f;
                if (kb.eKey.wasPressedThisFrame)
                {
                    if (currentNpc != null && currentNpc.CanTalkDirectly())
                        currentNpc.Interact();
                    else if (currentWorldProp != null && currentWorldProp.IsAvailable())
                        currentWorldProp.Interact();
                    else if (currentDoor != null)
                        currentDoor.Interact(this);
                }
            }
        }

        private void ScanForInteractable()
        {
            currentDoor = null;
            currentPrep = null;
            currentNpc = null;
            currentWorldProp = null;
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

                NPCVoiceReactor npc = hit.collider.GetComponentInParent<NPCVoiceReactor>();
                if (npc != null && npc.CanTalkDirectly())
                {
                    currentNpc = npc;
                    SetPrompt(npc.GetPrompt(), false, 0f);
                    return;
                }

                WorldPropInteractable prop = hit.collider.GetComponentInParent<WorldPropInteractable>();
                if (prop != null && prop.IsAvailable())
                {
                    currentWorldProp = prop;
                    SetPrompt(prop.GetPrompt(), false, 0f);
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
                ExamPanicUITheme th = ExamPanicUITheme.Current;
                promptText.text = msg;
                promptText.color = isLocked ? th.lightRed : th.ivory;
                if (holdBarBg != null && holdBarFill != null)
                {
                    holdBarBg.SetActive(progress > 0.01f);
                    holdBarFill.fillAmount = progress;
                }
            }
        }

        private void BuildMinimalDoorPromptUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;

            GameObject canvasGO = new GameObject("ExplorationUI_Canvas");
            Canvas c = canvasGO.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 28;
            CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Subtle ivory center crosshair dot
            crosshairDot = new GameObject("CrosshairDot");
            crosshairDot.transform.SetParent(canvasGO.transform, false);
            RectTransform dRt = crosshairDot.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.5f);
            dRt.anchorMax = new Vector2(0.5f, 0.5f);
            dRt.sizeDelta = new Vector2(5, 5);
            Image dImg = crosshairDot.AddComponent<Image>();
            dImg.color = th.WithAlpha(th.ivory, 0.85f);
            dImg.raycastTarget = false;

            // Chamfered Academy Navy + Brass-Gold Interaction Prompt Pill (matches Image #3!)
            promptBox = new GameObject("DoorPromptPill");
            promptBox.transform.SetParent(canvasGO.transform, false);
            RectTransform pRt = promptBox.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 0f);
            pRt.anchorMax = new Vector2(1f, 0f);
            pRt.pivot = new Vector2(1f, 0f);
            pRt.anchoredPosition = new Vector2(-36f, 132f);
            pRt.sizeDelta = new Vector2(580, 60);
            Image pBg = promptBox.AddComponent<Image>();
            pBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 10, 3);
            pBg.type = Image.Type.Sliced;
            pBg.raycastTarget = false;

            // Yellow left accent chip
            GameObject acc = new GameObject("OchreBar");
            acc.transform.SetParent(promptBox.transform, false);
            RectTransform aRt = acc.AddComponent<RectTransform>();
            aRt.anchorMin = new Vector2(0.018f, 0.18f); aRt.anchorMax = new Vector2(0.032f, 0.82f);
            aRt.offsetMin = Vector2.zero; aRt.offsetMax = Vector2.zero;
            Image aImg = acc.AddComponent<Image>();
            aImg.color = AcademyUIArt.PostItYellow;
            aImg.raycastTarget = false;

            GameObject txtGO = new GameObject("PromptText");
            txtGO.transform.SetParent(promptBox.transform, false);
            RectTransform tRt = txtGO.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.04f, 0.18f);
            tRt.anchorMax = new Vector2(0.95f, 0.96f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            promptText = txtGO.AddComponent<Text>();
            promptText.font = th.uiFont;
            promptText.fontSize = 24;
            promptText.fontStyle = FontStyle.Bold;
            promptText.alignment = TextAnchor.MiddleRight;
            promptText.raycastTarget = false;

            holdBarBg = new GameObject("HoldBarBG");
            holdBarBg.transform.SetParent(promptBox.transform, false);
            RectTransform hbRt = holdBarBg.AddComponent<RectTransform>();
            hbRt.anchorMin = new Vector2(0.04f, 0.06f);
            hbRt.anchorMax = new Vector2(0.95f, 0.16f);
            hbRt.offsetMin = Vector2.zero;
            hbRt.offsetMax = Vector2.zero;
            Image hbImg = holdBarBg.AddComponent<Image>();
            hbImg.color = th.WithAlpha(th.teal, 0.45f);
            hbImg.raycastTarget = false;

            GameObject fillGO = new GameObject("Fill");
            fillGO.transform.SetParent(holdBarBg.transform, false);
            RectTransform fRt = fillGO.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            holdBarFill = fillGO.AddComponent<Image>();
            holdBarFill.sprite = ExamPanicUITheme.WhiteSprite;
            holdBarFill.color = th.ochre;
            holdBarFill.type = Image.Type.Filled;
            holdBarFill.fillMethod = Image.FillMethod.Horizontal;
            holdBarFill.raycastTarget = false;
            holdBarBg.SetActive(false);

            promptBox.SetActive(false);
        }
    }
}
