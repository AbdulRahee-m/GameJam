using UnityEngine;
using ExamPanic.Gameplay;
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

        public string roomLabel => roomName;
        public bool IsOpen => isOpen;

        private bool isOpen;
        private bool prepLocked;
        private bool facilityClosed;
        private string facilityClosedReason = "";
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
            if (prepLocked)
            {
                float left = GameFlowManager.Instance != null ? GameFlowManager.Instance.PrepTimeRemaining : 0f;
                int m = Mathf.FloorToInt(left / 60f);
                int s = Mathf.FloorToInt(left % 60f);
                return $"{roomName} — Locked Until Prep Bell ({m:00}:{s:00} left)";
            }

            if (facilityClosed)
                return string.IsNullOrEmpty(facilityClosedReason) ? $"{roomName} — Closed Today" : facilityClosedReason;

            if (doorKind == DoorKind.Locked)
                return lockedNoticeTimer > 0f ? $"{roomName} — Locked" : $"[E] Knock on {roomName} (Locked)";

            return isOpen ? $"[E] Close {roomName}" : $"[E] Open {roomName}";
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (prepLocked)
            {
                lockedNoticeTimer = 1.4f;
                AudioManager.Instance?.PlayTeacherAlert();
                DialogueUI.Instance?.ShowInnerThought("YOU", "The Exam Hall is locked until the Prep Bell rings! Let me gather cheat tools first (or press [R] when ready)!", 3.2f);
                return;
            }

            if (facilityClosed)
            {
                lockedNoticeTimer = 1.4f;
                AudioManager.Instance?.PlayDoorClick();
                DialogueUI.Instance?.ShowInnerThought("NOTICE ON DOOR", $"{facilityClosedReason}. I'll have to plan another route today!", 3.2f);
                return;
            }

            if (doorKind == DoorKind.Locked)
            {
                lockedNoticeTimer = 1.8f;
                AudioManager.Instance?.PlayDoorKnock();
                ShowLockedDoorReaction();
                return;
            }

            AudioManager.Instance?.PlayDoorClick();
            bool nextState = !isOpen;
            SetOpenState(nextState);
            if (linkedWing != null)
                linkedWing.SetOpenState(nextState);
        }

        private void ShowLockedDoorReaction()
        {
            string lower = (roomName ?? "").ToLowerInvariant();
            if (lower.Contains("101"))
                DialogueUI.Instance?.ShowInnerThought("MR. ARTHUR PENDELTON (INSIDE)", "\"Room 101 is closed for grading! Read a book instead of knocking!\"", 3.4f);
            else if (lower.Contains("computer"))
                DialogueUI.Instance?.ShowInnerThought("MR. DAVID OKAFOR (INSIDE)", "\"Servers are rebooting! No Wi-Fi shortcuts before finals, kid!\"", 3.4f);
            else if (lower.Contains("nurse"))
                DialogueUI.Instance?.ShowInnerThought("NURSE CLARA MORALES (INSIDE)", "\"Exam panic is NOT a medical emergency! Drink water and get to the hall!\"", 3.5f);
            else if (lower.Contains("janitor"))
                DialogueUI.Instance?.ShowInnerThought("JANITOR CLOSET", "*Clatter of mops behind the locked door.* Smells like lemon bleach and broken dreams.", 3.0f);
            else if (lower.Contains("entrance") || lower.Contains("exit"))
                DialogueUI.Instance?.ShowInnerThought("MAIN ENTRANCE", "Bolted shut until exams finish! There's no escaping Westwood Academy today!", 3.2f);
            else
                DialogueUI.Instance?.ShowInnerThought(roomName.ToUpperInvariant(), "Locked tight! Nobody's answering.", 2.6f);
        }

        public void SetPrepLocked(bool locked)
        {
            prepLocked = locked;
            if (locked) isOpen = false;
        }

        public void SetFacilityClosed(bool closed, string reason)
        {
            facilityClosed = closed;
            facilityClosedReason = reason ?? "";
            if (closed) isOpen = false;
        }

        public void ForceOpen()  => isOpen = true;
        public void ForceClose() => isOpen = false;

        public void SetOpenState(bool open)
        {
            isOpen = open;
        }
    }
}
