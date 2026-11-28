using UnityEngine;
using ExamPanic.NPC;

namespace ExamPanic.Gameplay
{
    public enum PrepInteractionKind
    {
        OpenSeatingChart,
        PeekPrincipalExam,
        DistractPrincipal,
        RipLibraryPage,
        CraftScienceUVInk,
        GrabLoungePrankRemote,
        CopyClass102Bottle,
        SplashWashroomWater,
        // Exam-time Washroom Pass Excursion interactables!
        WashroomMirror2Slip,
        WashroomMirror3BonusSlip,
        ReturnToAssignedChair
    }

    /// <summary>
    /// World [E] interactable covering:
    /// - School Run Featured Favors (Kai's Bottle in Class 102 + Library Returns Cart)
    /// - Exam-Time 30-Second Washroom Pass (Mirror 2 standard slip, Mirror 3 bonus slip, Assigned Chair reseat!)
    /// </summary>
    public class PrepInteractable : MonoBehaviour
    {
        public PrepInteractionKind kind;
        public string promptLabel = "Inspect";
        public float holdDuration = 0f;
        public Vector3 beaconOffset = new Vector3(0f, 0.55f, 0f);

        public static float PrincipalDistractedTimer;

        private GameObject beaconObj;
        private Vector3 beaconBaseLocalPos;
        private Transform playerTr;
        private float voiceProximityCooldown;

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTr = p.transform;
            BuildFloatingBeacon();
            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged += RefreshBeaconState;
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.OnPhaseChanged += _ => RefreshBeaconState();
                GameFlowManager.Instance.OnExamSubstateChanged += _ => RefreshBeaconState();
            }
            RefreshBeaconState();
        }

        private void OnDestroy()
        {
            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged -= RefreshBeaconState;
        }

        private void Update()
        {
            if (voiceProximityCooldown > 0f) voiceProximityCooldown -= Time.deltaTime;

            if (beaconObj != null && beaconObj.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 3.2f) * 0.08f;
                beaconObj.transform.localPosition = beaconBaseLocalPos + new Vector3(0f, bob, 0f);
                beaconObj.transform.Rotate(Vector3.up, 75f * Time.deltaTime, Space.World);
            }

            // Speak automatically when player walks near Kai (Class 102) or Library Aide during Prep!
            if (voiceProximityCooldown <= 0f && playerTr != null && IsAvailable() &&
                GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase &&
                (PrepPuzzleUI.Instance == null || !PrepPuzzleUI.Instance.IsOpen))
            {
                if (kind == PrepInteractionKind.CopyClass102Bottle && Vector3.Distance(playerTr.position, transform.position) <= 3.6f)
                {
                    voiceProximityCooldown = 20f;
                    AudioManager.Instance?.PlayVoiceKaiBottleAsk();
                }
                else if (kind == PrepInteractionKind.RipLibraryPage &&
                         (CheatInventory.Instance == null || !CheatInventory.Instance.Has(CheatTool.LibraryRippedPage)) &&
                         Vector3.Distance(playerTr.position, transform.position) <= 3.6f)
                {
                    voiceProximityCooldown = 20f;
                    AudioManager.Instance?.PlayVoiceLibraryAsk();
                }
            }
        }

        public bool IsMirrorSlip => kind == PrepInteractionKind.WashroomMirror2Slip || kind == PrepInteractionKind.WashroomMirror3BonusSlip;

        public bool IsAvailable()
        {
            if (GameFlowManager.Instance == null) return false;
            GamePhase phase = GameFlowManager.Instance.CurrentPhase;

            // --- EXAM WASHROOM PASS EXCURSION INTERACTABLES ---
            if (kind == PrepInteractionKind.WashroomMirror2Slip)
            {
                return phase == GamePhase.ExamPhase &&
                       GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom &&
                       ExamPhaseController.Instance != null &&
                       ExamPhaseController.Instance.CanReadMirror2;
            }
            if (kind == PrepInteractionKind.WashroomMirror3BonusSlip)
            {
                return phase == GamePhase.ExamPhase &&
                       GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom &&
                       CheatInventory.Instance != null && CheatInventory.Instance.HasMirror3Clue &&
                       ExamPhaseController.Instance != null &&
                       ExamPhaseController.Instance.CanReadMirror3;
            }
            if (kind == PrepInteractionKind.ReturnToAssignedChair)
            {
                return phase == GamePhase.ExamPhase &&
                       (GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom ||
                        GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.ReturningToSeat);
            }

            // --- PREP PHASE FAVORS (Disabled during Rush & Exam!) ---
            if (phase != GamePhase.PrepPhase) return false;

            // Solo build features ONLY the two complete School Run favors so unbuilt stations never dispense free outclassing tools!
            if (kind == PrepInteractionKind.CopyClass102Bottle)
                return CheatInventory.Instance == null || !CheatInventory.Instance.Has(CheatTool.Class102WaterBottle);

            if (kind == PrepInteractionKind.RipLibraryPage)
            {
                if (CheatInventory.Instance == null || !CheatInventory.Instance.Has(CheatTool.LibraryRippedPage))
                    return true;
                // Keep clickable if bonus 2nd trace is still open before 25s chime!
                return !GameFlowManager.Instance.EarlyChimePassed && CheatInventory.Instance.LibraryBlockIndex2 < 0;
            }

            return false;
        }

        public string GetPrompt()
        {
            if (kind == PrepInteractionKind.CopyClass102Bottle)
                return "[E] Talk to Kai — Open Shaken Revision Bottle ([4] Reward)";
            if (kind == PrepInteractionKind.RipLibraryPage)
                return CheatInventory.Instance != null && CheatInventory.Instance.Has(CheatTool.LibraryRippedPage)
                    ? "[E] Library Returns Cart — Trace Bonus 2nd Block (4s)"
                    : "[E] Library Returns Cart — Order 3 Books ([1] Crib Reward)";
            if (kind == PrepInteractionKind.WashroomMirror2Slip)
                return ExamPhaseController.Instance != null ? ExamPhaseController.Instance.GetMirror2Prompt() : "Hold [E] Read Folded Slip Behind Mirror 2";
            if (kind == PrepInteractionKind.WashroomMirror3BonusSlip)
                return ExamPhaseController.Instance != null ? ExamPhaseController.Instance.GetMirror3Prompt() : "Hold [E] Read Kai's Bonus Slip Behind Mirror 3";
            if (kind == PrepInteractionKind.ReturnToAssignedChair)
                return "[E] Sit Back Down at Your Exam Desk (End Washroom Pass)";

            return $"[E] {promptLabel}";
        }

        public bool CanStartHold() => IsAvailable();

        public void CompleteInteraction()
        {
            if (!IsAvailable()) return;

            switch (kind)
            {
                case PrepInteractionKind.CopyClass102Bottle:
                    PrepPuzzleUI.Instance?.OpenKaiBottle();
                    break;
                case PrepInteractionKind.RipLibraryPage:
                    PrepPuzzleUI.Instance?.OpenLibraryCart();
                    break;
                case PrepInteractionKind.ReturnToAssignedChair:
                    ExamPhaseController.Instance?.ReseatFromWashroomPass();
                    break;
            }

            RefreshBeaconState();
        }

        public void RefreshBeaconState()
        {
            if (beaconObj == null) return;
            beaconObj.SetActive(IsAvailable());
        }

        private void BuildFloatingBeacon()
        {
            beaconObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beaconObj.name = "ObjectiveBeacon";
            beaconObj.transform.SetParent(transform, false);

            Renderer[] rends = GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                beaconObj.transform.position = new Vector3(b.center.x, b.max.y + 0.30f, b.center.z);
            }
            else
            {
                beaconObj.transform.localPosition = beaconOffset;
            }

            Vector3 lossy = transform.lossyScale;
            beaconObj.transform.localScale = new Vector3(
                0.14f / Mathf.Max(0.01f, Mathf.Abs(lossy.x)),
                0.14f / Mathf.Max(0.01f, Mathf.Abs(lossy.y)),
                0.14f / Mathf.Max(0.01f, Mathf.Abs(lossy.z))
            );
            beaconObj.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            beaconBaseLocalPos = beaconObj.transform.localPosition;

            Destroy(beaconObj.GetComponent<Collider>());

            Renderer r = beaconObj.GetComponent<Renderer>();
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(urp);
            Color col = kind == PrepInteractionKind.ReturnToAssignedChair ? new Color(0.28f, 0.96f, 0.54f) :
                        IsMirrorSlip ? new Color(0.32f, 0.86f, 1.0f) :
                                       new Color(1.0f, 0.82f, 0.20f);
            m.SetColor("_BaseColor", col);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", col * 1.55f);
            r.sharedMaterial = m;
        }
    }
}
