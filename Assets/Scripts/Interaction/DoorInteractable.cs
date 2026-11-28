using UnityEngine;
using ExamPanic.Player;

namespace ExamPanic.Interaction
{
    public enum DoorKind
    {
        Openable,
        DoubleDoor,
        Locked
    }

    public class DoorInteractable : MonoBehaviour
    {
        public string roomName = "Room";
        public DoorKind doorKind = DoorKind.Openable;
        public float openAngle = 98f;
        public float swingDegreesPerSec = 240f;
        public DoorInteractable linkedWing;

        private bool isOpen;
        private Quaternion closedRotation;
        private Quaternion openRotation;
        private Collider doorCollider;
        private float lockedNoticeTimer;

        private void Awake()
        {
            closedRotation = transform.localRotation;
            openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
            doorCollider = GetComponent<Collider>();
        }

        private void Update()
        {
            if (lockedNoticeTimer > 0f)
                lockedNoticeTimer -= Time.deltaTime;

            if (doorKind == DoorKind.Locked)
                return;

            Quaternion target = isOpen ? openRotation : closedRotation;
            if (Quaternion.Angle(transform.localRotation, target) > 0.15f)
            {
                // Make collider non-blocking while swinging so the door NEVER snags or lags against the player!
                if (doorCollider != null) doorCollider.isTrigger = true;
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, target, swingDegreesPerSec * Time.deltaTime);
            }
            else
            {
                transform.localRotation = target;
                // Keep solid when closed, non-blocking trigger when swung open so player walks cleanly through doorways!
                if (doorCollider != null) doorCollider.isTrigger = isOpen;
            }
        }

        public string GetPrompt()
        {
            if (doorKind == DoorKind.Locked)
                return lockedNoticeTimer > 0f ? $"{roomName} — Locked (Cannot Open)" : $"{roomName} — Locked";

            return isOpen ? $"[E] Close {roomName}" : $"[E] Open {roomName}";
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (doorKind == DoorKind.Locked)
            {
                lockedNoticeTimer = 1.4f;
                return;
            }

            bool nextState = !isOpen;
            SetOpenState(nextState);
            if (linkedWing != null)
                linkedWing.SetOpenState(nextState);
        }

        public void SetOpenState(bool open)
        {
            isOpen = open;
        }
    }
}
