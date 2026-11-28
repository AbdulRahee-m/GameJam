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
        SplashWashroomWater
    }

    /// <summary>
    /// World [E] interactable for all Prep Phase cheating schemes.
    /// Automatically spawns a glowing bobbing diamond beacon above uncollected clues
    /// and supports tap-[E] or hold-[E] actions with dialogue feedback.
    /// </summary>
    public class PrepInteractable : MonoBehaviour
    {
        public PrepInteractionKind kind;
        public string promptLabel = "Inspect";
        public float holdDuration = 1.8f;
        public Vector3 beaconOffset = new Vector3(0f, 0.55f, 0f);

        public static float PrincipalDistractedTimer;

        private GameObject beaconObj;
        private Vector3 beaconBaseLocalPos;
        private bool completed;

        private void Start()
        {
            BuildFloatingBeacon();
            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged += RefreshBeaconState;
            RefreshBeaconState();
        }

        private void OnDestroy()
        {
            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged -= RefreshBeaconState;
        }

        private void Update()
        {
            // Tick shared Principal distraction timer once (only on DistractPrincipal instance)
            if (kind == PrepInteractionKind.DistractPrincipal && PrincipalDistractedTimer > 0f)
                PrincipalDistractedTimer = Mathf.Max(0f, PrincipalDistractedTimer - Time.deltaTime);

            if (beaconObj != null && beaconObj.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 3.2f) * 0.08f;
                beaconObj.transform.localPosition = beaconBaseLocalPos + new Vector3(0f, bob, 0f);
                beaconObj.transform.Rotate(Vector3.up, 75f * Time.deltaTime, Space.World);
            }
        }

        public bool IsAvailable()
        {
            if (GameFlowManager.Instance != null)
            {
                GamePhase p = GameFlowManager.Instance.CurrentPhase;
                if (p != GamePhase.PrepPhase && p != GamePhase.BellRush) return false;
            }

            if (kind == PrepInteractionKind.DistractPrincipal)
            {
                // Available as long as Principal's exam hasn't been peeked yet!
                return CheatInventory.Instance == null || !CheatInventory.Instance.Has(CheatTool.PrincipalExamPeek);
            }

            return !IsCompleted();
        }

        public bool IsCompleted()
        {
            if (completed) return true;
            if (CheatInventory.Instance == null) return false;

            return kind switch
            {
                PrepInteractionKind.OpenSeatingChart      => CheatInventory.Instance.Has(CheatTool.SeatingChartSwapped),
                PrepInteractionKind.PeekPrincipalExam     => CheatInventory.Instance.Has(CheatTool.PrincipalExamPeek),
                PrepInteractionKind.RipLibraryPage        => CheatInventory.Instance.Has(CheatTool.LibraryRippedPage),
                PrepInteractionKind.CraftScienceUVInk     => CheatInventory.Instance.Has(CheatTool.ScienceLabUVInk),
                PrepInteractionKind.GrabLoungePrankRemote => CheatInventory.Instance.Has(CheatTool.LoungePrankRemote),
                PrepInteractionKind.CopyClass102Bottle    => CheatInventory.Instance.Has(CheatTool.Class102WaterBottle),
                PrepInteractionKind.SplashWashroomWater   => CheatInventory.Instance.Has(CheatTool.WashroomCalmNerves),
                _ => false
            };
        }

        public string GetPrompt()
        {
            if (IsCompleted()) return $"{promptLabel} — Done!";

            if (kind == PrepInteractionKind.PeekPrincipalExam && PrincipalDistractedTimer <= 0f)
                return "[E] Exam Folder (Knock on Coffee Table/Credenza to distract Principal first!)";

            if (kind == PrepInteractionKind.DistractPrincipal && PrincipalDistractedTimer > 0f)
                return $"Principal Distracted ({PrincipalDistractedTimer:F0}s left — Grab Exam Folder NOW!)";

            return holdDuration > 0.1f
                ? $"Hold [E] — {promptLabel}"
                : $"[E] {promptLabel}";
        }

        public bool CanStartHold()
        {
            if (kind == PrepInteractionKind.PeekPrincipalExam && PrincipalDistractedTimer <= 0f)
            {
                AudioManager.Instance?.PlayTeacherAlert();
                DialogueUI.Instance?.ShowInnerThought(
                    "PRINCIPAL",
                    "Ahem! Step away from my desk, student! (Hint: Knock on the side coffee table to distract him!)",
                    3.6f
                );
                return false;
            }
            return IsAvailable();
        }

        public void CompleteInteraction()
        {
            if (!IsAvailable()) return;

            switch (kind)
            {
                case PrepInteractionKind.OpenSeatingChart:
                    SeatingChartUI.Instance?.Open();
                    break;

                case PrepInteractionKind.DistractPrincipal:
                    PrincipalDistractedTimer = 9.0f;
                    AudioManager.Instance?.PlayDeskSlam();
                    TriggerPrincipalLookAway(9.0f);
                    DialogueUI.Instance?.ShowInnerThought(
                        "PRINCIPAL",
                        "Huh? Who knocked over there?! Let me check... (9s window — grab the Exam Folder on his desk!)",
                        4.0f
                    );
                    break;

                case PrepInteractionKind.PeekPrincipalExam:
                    completed = true;
                    CheatInventory.Instance?.Unlock(CheatTool.PrincipalExamPeek);
                    AudioManager.Instance?.PlayPickupSuccess();
                    DialogueUI.Instance?.ShowInnerThought(
                        "YOU",
                        "JACKPOT!! Memorized the first 3 essay questions! Instant +25% Head-Start when the Exam begins!",
                        4.2f
                    );
                    break;

                case PrepInteractionKind.RipLibraryPage:
                    completed = true;
                    CheatInventory.Instance?.Unlock(CheatTool.LibraryRippedPage);
                    AudioManager.Instance?.PlayPageRip();
                    DialogueUI.Instance?.ShowInnerThought(
                        "YOU",
                        "RIIIP! Stuffed the Calculus & Physics formula page straight into my pocket! Press [1] during the Exam!",
                        4.2f
                    );
                    break;

                case PrepInteractionKind.CraftScienceUVInk:
                    completed = true;
                    CheatInventory.Instance?.Unlock(CheatTool.ScienceLabUVInk);
                    AudioManager.Instance?.PlayPickupSuccess();
                    DialogueUI.Instance?.ShowInnerThought(
                        "YOU",
                        "Genius! Scribbled invisible UV formulas onto my wrist + pocketed the mini UV light! Press [2] in the Exam!",
                        4.2f
                    );
                    break;

                case PrepInteractionKind.GrabLoungePrankRemote:
                    completed = true;
                    CheatInventory.Instance?.Unlock(CheatTool.LoungePrankRemote);
                    AudioManager.Instance?.PlayPrankAlarm();
                    DialogueUI.Instance?.ShowInnerThought(
                        "YOU",
                        "Paired the Bluetooth prank remote to the Exam Hall back cabinet! Press [3] during the Exam to distract the teacher!",
                        4.4f
                    );
                    break;

                case PrepInteractionKind.CopyClass102Bottle:
                    completed = true;
                    CheatInventory.Instance?.Unlock(CheatTool.Class102WaterBottle);
                    AudioManager.Instance?.PlayPickupSuccess();
                    DialogueUI.Instance?.ShowInnerThought(
                        "YOU",
                        "Tucked the tiny formula strip inside my clear water bottle label! Press [4] during the Exam to squint at it safely!",
                        4.2f
                    );
                    break;

                case PrepInteractionKind.SplashWashroomWater:
                    completed = true;
                    CheatInventory.Instance?.Unlock(CheatTool.WashroomCalmNerves);
                    AudioManager.Instance?.PlayPickupSuccess();
                    DialogueUI.Instance?.ShowInnerThought(
                        "YOU",
                        "Whew... cold water worked wonders! Ice-Cold Nerves active: Teacher Suspicion builds 25% slower!",
                        4.0f
                    );
                    break;
            }

            RefreshBeaconState();
        }

        private void TriggerPrincipalLookAway(float secs)
        {
            GameObject pObj = GameObject.Find("NPC_Principal_Desk");
            if (pObj != null)
            {
                AmbientNPCAnimator npc = pObj.GetComponent<AmbientNPCAnimator>();
                if (npc != null) npc.SetLookAwayOverride(secs, -75f);
            }
        }

        private void RefreshBeaconState()
        {
            if (beaconObj == null) return;
            beaconObj.SetActive(IsAvailable());
        }

        private void BuildFloatingBeacon()
        {
            beaconObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beaconObj.name = "ObjectiveBeacon";
            beaconObj.transform.SetParent(transform, false);

            // Compute top of object in local space so beacon hovers neatly above the prop
            Renderer[] rends = GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                Vector3 worldTop = new Vector3(b.center.x, b.max.y + 0.35f, b.center.z);
                beaconObj.transform.position = worldTop;
            }
            else
            {
                beaconObj.transform.localPosition = beaconOffset;
            }

            // Undo parent scale distortion so diamond is always crisp 16cm size
            Vector3 lossy = transform.lossyScale;
            beaconObj.transform.localScale = new Vector3(
                0.15f / Mathf.Max(0.01f, Mathf.Abs(lossy.x)),
                0.15f / Mathf.Max(0.01f, Mathf.Abs(lossy.y)),
                0.15f / Mathf.Max(0.01f, Mathf.Abs(lossy.z))
            );
            beaconObj.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            beaconBaseLocalPos = beaconObj.transform.localPosition;

            Destroy(beaconObj.GetComponent<Collider>());

            Renderer r = beaconObj.GetComponent<Renderer>();
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(urp);
            Color col = kind == PrepInteractionKind.DistractPrincipal
                ? new Color(0.25f, 0.85f, 1.0f)
                : new Color(1.0f, 0.82f, 0.20f);
            m.SetColor("_BaseColor", col);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", col * 1.6f);
            r.sharedMaterial = m;
        }
    }
}
