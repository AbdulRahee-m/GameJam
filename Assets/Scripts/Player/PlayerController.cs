using UnityEngine;
using UnityEngine.InputSystem;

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
        private bool cursorLocked = true;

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
        }

        private void Start()
        {
            SetCursorLock(true);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                SetCursorLock(!cursorLocked);
            else if (!cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetCursorLock(true);

            if (!cursorLocked) return;

            HandleLook(mouse);
            HandleMovement(kb);
        }

        private void SetCursorLock(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void HandleLook(Mouse mouse)
        {
            if (mouse == null || cameraHolder == null) return;

            Vector2 delta = mouse.delta.ReadValue();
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
    }
}
