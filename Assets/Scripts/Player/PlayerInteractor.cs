using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.Interaction;

namespace ExamPanic.Player
{
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera playerCamera;
        public float interactDistance = 3.5f;
        public LayerMask interactMask = ~0;

        private DoorInteractable currentDoor;
        private GameObject promptBox;
        private Text promptText;

        private void Awake()
        {
            if (playerCamera == null)
                playerCamera = GetComponentInChildren<Camera>();

            BuildMinimalDoorPromptUI();
        }

        private void Update()
        {
            ScanForDoor();

            Keyboard kb = Keyboard.current;
            if (currentDoor != null && kb != null && kb.eKey.wasPressedThisFrame)
            {
                currentDoor.Interact(this);
            }
        }

        private void ScanForDoor()
        {
            currentDoor = null;
            if (playerCamera == null) return;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactMask, QueryTriggerInteraction.Collide))
            {
                DoorInteractable door = hit.collider.GetComponentInParent<DoorInteractable>();
                if (door != null)
                {
                    currentDoor = door;
                    SetPrompt(door.GetPrompt(), door.doorKind == DoorKind.Locked);
                    return;
                }
            }

            SetPrompt("", false);
        }

        private void SetPrompt(string msg, bool isLocked)
        {
            if (promptBox == null || promptText == null) return;
            bool show = !string.IsNullOrEmpty(msg);
            promptBox.SetActive(show);
            if (show)
            {
                promptText.text = msg;
                promptText.color = isLocked ? new Color(1f, 0.55f, 0.48f) : new Color(0.98f, 0.94f, 0.78f);
            }
        }

        private void BuildMinimalDoorPromptUI()
        {
            Font font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI Semibold", "Segoe UI", "Arial" }, 22);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject canvasGO = new GameObject("ExplorationUI_Canvas");
            Canvas c = canvasGO.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 5;
            CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Subtle center crosshair dot
            GameObject dot = new GameObject("CrosshairDot");
            dot.transform.SetParent(canvasGO.transform, false);
            RectTransform dRt = dot.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.5f);
            dRt.anchorMax = new Vector2(0.5f, 0.5f);
            dRt.sizeDelta = new Vector2(6, 6);
            Image dImg = dot.AddComponent<Image>();
            dImg.color = new Color(1f, 1f, 1f, 0.8f);
            dImg.raycastTarget = false;

            // Minimal Door Prompt Pill
            promptBox = new GameObject("DoorPromptPill");
            promptBox.transform.SetParent(canvasGO.transform, false);
            RectTransform pRt = promptBox.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.16f);
            pRt.anchorMax = new Vector2(0.5f, 0.16f);
            pRt.sizeDelta = new Vector2(440, 48);
            Image pBg = promptBox.AddComponent<Image>();
            pBg.color = new Color(0.06f, 0.08f, 0.11f, 0.84f);
            pBg.raycastTarget = false;

            GameObject txtGO = new GameObject("PromptText");
            txtGO.transform.SetParent(promptBox.transform, false);
            RectTransform tRt = txtGO.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            promptText = txtGO.AddComponent<Text>();
            promptText.font = font;
            promptText.fontSize = 22;
            promptText.fontStyle = FontStyle.Bold;
            promptText.alignment = TextAnchor.MiddleCenter;
            promptText.raycastTarget = false;

            promptBox.SetActive(false);
        }
    }
}
