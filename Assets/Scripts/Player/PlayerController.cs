using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.Gameplay;

namespace ExamPanic.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 4.6f;
        public float sprintSpeed = 7.0f;
        public float gravity = -20f;

        [Header("Look")]
        public Transform cameraHolder;
        public float mouseSensitivity = 0.15f;
        public float minPitch = -80f;
        public float maxPitch = 80f;

        [Header("Head Bob")]
        public float bobFrequency = 9.5f;
        public float bobAmplitude = 0.032f;

        private CharacterController controller;
        private float pitch;
        private float verticalVelocity;
        private float baseCameraY = 1.62f;
        private float bobTimer;
        private bool cursorLocked;
        private int framesSinceLock;
        private GameObject clickToPlayBanner;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraHolder == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraHolder = cam.transform;
            }
            if (cameraHolder != null)
                baseCameraY = cameraHolder.localPosition.y;

            BuildClickToPlayOverlay();
        }

        private void Start()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Browsers block pointer lock outside an explicit user click gesture
            SetCursorLock(false);
#else
            SetCursorLock(true);
#endif
        }

        private void Update()
        {
            // When UI modal / cutscene / seating chart / results needs mouse, keep cursor unlocked & banner hidden
            if (GameFlowManager.Instance != null && GameFlowManager.Instance.IsCursorNeededForUI())
            {
                if (Cursor.lockState != CursorLockMode.None)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                cursorLocked = false;
                if (clickToPlayBanner != null) clickToPlayBanner.SetActive(false);
                return;
            }

            // During Exam Phase, yield to ExamPhaseController ONLY while seated/requesting pass;
            // during AwayInWashroom / ReturningToSeat, PlayerController drives normal WASD walking!
            if (GameFlowManager.Instance != null &&
                GameFlowManager.Instance.CurrentPhase == GamePhase.ExamPhase &&
                !GameFlowManager.Instance.IsPlayerMovementAllowed())
            {
                if (clickToPlayBanner != null) clickToPlayBanner.SetActive(false);
                return;
            }

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            // Keep state strictly synced with browser-native Esc pointer unlock
            bool actuallyLocked = Cursor.lockState == CursorLockMode.Locked;
            if (cursorLocked != actuallyLocked)
            {
                cursorLocked = actuallyLocked;
                Cursor.visible = !cursorLocked;
                UpdateClickBanner();
            }

            // The pause menu owns [ESC] whenever it is up or has just toggled, so one press never
            // opens the menu and unlocks the cursor in the same frame.
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !ExamPanic.Gameplay.PauseMenuUI.OwnsEscape)
            {
                SetCursorLock(!cursorLocked);
            }
            else if (!cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                SetCursorLock(true);
            }

            if (!cursorLocked) return;

            framesSinceLock++;
            HandleLook(mouse);
            HandleMovement(kb);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                cursorLocked = false;
                Cursor.visible = true;
                UpdateClickBanner();
            }
        }

        private void SetCursorLock(bool locked)
        {
            cursorLocked = locked;
            framesSinceLock = 0;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            UpdateClickBanner();
        }

        private void UpdateClickBanner()
        {
            if (clickToPlayBanner != null)
                clickToPlayBanner.SetActive(!cursorLocked);
        }

        private void HandleLook(Mouse mouse)
        {
            if (mouse == null || cameraHolder == null) return;

            // Ignore initial 2 frames after pointer lock to avoid browser jump spikes
            if (framesSinceLock <= 2) return;

            Vector2 delta = mouse.delta.ReadValue();
            delta.x = Mathf.Clamp(delta.x, -80f, 80f);
            delta.y = Mathf.Clamp(delta.y, -80f, 80f);

            transform.Rotate(Vector3.up * (delta.x * mouseSensitivity));
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
            cameraHolder.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMovement(Keyboard kb)
        {
            if (kb == null) return;

            float x = 0f;
            float z = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) z += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) z -= 1f;

            Vector3 moveDir = transform.right * x + transform.forward * z;
            bool isMoving = moveDir.sqrMagnitude > 0.01f;
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            bool sprinting = kb.leftShiftKey.isPressed;
            float speed = sprinting ? sprintSpeed : walkSpeed;

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((moveDir * speed + Vector3.up * verticalVelocity) * Time.deltaTime);

            // Subtle realistic walking head-bob
            if (cameraHolder != null)
            {
                if (isMoving && controller.isGrounded)
                {
                    bobTimer += Time.deltaTime * (sprinting ? bobFrequency * 1.32f : bobFrequency);
                    float yOff = Mathf.Sin(bobTimer) * (sprinting ? bobAmplitude * 1.25f : bobAmplitude);
                    Vector3 p = cameraHolder.localPosition;
                    p.y = Mathf.Lerp(p.y, baseCameraY + yOff, Time.deltaTime * 12f);
                    cameraHolder.localPosition = p;
                }
                else
                {
                    bobTimer = 0f;
                    Vector3 p = cameraHolder.localPosition;
                    p.y = Mathf.Lerp(p.y, baseCameraY, Time.deltaTime * 10f);
                    cameraHolder.localPosition = p;
                }
            }
        }

        private void BuildClickToPlayOverlay()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject canvasGO = new GameObject("ClickToPlay_Canvas");
            Canvas c = canvasGO.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 50;

            CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            clickToPlayBanner = new GameObject("ClickToPlay_Banner");
            clickToPlayBanner.transform.SetParent(canvasGO.transform, false);
            RectTransform rt = clickToPlayBanner.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(680f, 112f);

            Image bg = clickToPlayBanner.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.12f, 0.86f);
            bg.raycastTarget = false;

            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(clickToPlayBanner.transform, false);
            RectTransform tRt = titleGO.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.45f);
            tRt.anchorMax = new Vector2(1f, 0.95f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            Text title = titleGO.AddComponent<Text>();
            title.font = font;
            title.text = "CLICK ANYWHERE TO PLAY";
            title.fontSize = 28;
            title.fontStyle = FontStyle.Bold;
            title.color = new Color(0.98f, 0.95f, 0.78f);
            title.alignment = TextAnchor.MiddleCenter;
            title.raycastTarget = false;

            GameObject subGO = new GameObject("Controls");
            subGO.transform.SetParent(clickToPlayBanner.transform, false);
            RectTransform sRt = subGO.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.08f);
            sRt.anchorMax = new Vector2(1f, 0.48f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            Text sub = subGO.AddComponent<Text>();
            sub.font = font;
            sub.text = "WASD Move   |   Shift Sprint   |   Mouse Look   |   E Open Doors   |   Esc Pause";
            sub.fontSize = 17;
            sub.color = new Color(0.84f, 0.88f, 0.94f);
            sub.alignment = TextAnchor.MiddleCenter;
            sub.raycastTarget = false;

            clickToPlayBanner.SetActive(false);
        }
    }
}
