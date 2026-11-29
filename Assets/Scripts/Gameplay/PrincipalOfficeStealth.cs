using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ExamPanic.Interaction;
using ExamPanic.NPC;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// v6 Principal's Office Stealth & Persuasion System (Design Sheet 03):
    /// - Principal Margaret Hale guards her laptop while inside her office.
    /// - Trying to open the laptop while she is present triggers her warning and blocks access.
    /// - Talking to Principal Hale [E] opens a crisp 3-choice Persuasion Dialogue (with her real VRM portrait!).
    /// - Convincing her makes her physically stand up, open her office door, and walk down the corridor for 45 seconds,
    ///   unlocking her laptop and displaying a live countdown pill!
    /// - Supports both Mouse Click and Keyboard [1]/[2]/[3]/[ESC] for 100% WebGL & itch.io accessibility.
    /// </summary>
    public class PrincipalOfficeStealth : MonoBehaviour
    {
        public static PrincipalOfficeStealth Instance { get; private set; }

        public bool IsPersuasionOpen { get; private set; }
        public bool IsPrincipalOutside { get; private set; }
        public bool IsMovingPrincipal => movePhase != MovePhase.AtDesk && movePhase != MovePhase.WaitingOutside;
        public float OutsideTimeRemaining { get; private set; }

        private enum MovePhase
        {
            AtDesk,
            StandingUp,
            WalkingOut,
            WaitingOutside,
            WalkingBack,
            SittingDown
        }

        private MovePhase movePhase = MovePhase.AtDesk;
        private float transitionTimer;
        private Transform principalTr;
        private AmbientNPCAnimator principalAnim;
        private NPCVoiceReactor principalVoice;
        private DoorInteractable officeDoor;
        private Vector3 deskHomePos;
        private Quaternion deskHomeRot;
        private bool homeCaptured;

        // 100% Collision-free North lane routing cleanly around ExecDesk (7.45, 26.0), Guest2 (5.41, 26.98),
        // MidTable (4.35, 26.0), Plant2 (2.97, 28.31), and passing DEAD-CENTER through doorway (Jamb_S 25.39..Jamb_N 26.61 -> center z=26.00)!
        private readonly Vector3[] walkOutRoute =
        {
            new Vector3(8.45f, 0f, 27.65f), // Step north clear of ExecChair & ExecDesk (zero WickerBasket clip!)
            new Vector3(6.40f, 0f, 27.95f), // Wide open North lane clear of Guest2 & Bookcase
            new Vector3(3.75f, 0f, 27.55f), // Clear of MidTable (4.35, 26.0) & Plant2 (2.97, 28.31)
            new Vector3(2.95f, 0f, 26.00f), // Squarely aligned with open doorway center (z = 26.00)
            new Vector3(1.05f, 0f, 26.00f), // Walks cleanly through doorway center into Corridor (ZERO wall clip!)
            new Vector3(0.00f, 0f, 21.20f)  // Inspects down the center of the Main Corridor
        };
        private int wpIndex;

        private readonly HashSet<int> usedExcuses = new HashSet<int>();
        private GameObject principalBeacon;

        // Persuasion UI
        private Canvas canvas;
        private Text promptText;
        private Text statusText;
        private readonly Button[] choiceBtns = new Button[3];
        private readonly Image[] choiceBgs = new Image[3];
        private readonly Text[] choiceTitles = new Text[3];
        private readonly Text[] choiceBodies = new Text[3];

        private static readonly string[] ExcuseTitles =
        {
            "[1]  LAB SAFETY SIGNATURE",
            "[2]  LOBBY TROPHY CASE ALARM",
            "[3]  BARNABY WANDERED OUTSIDE"
        };

        private static readonly string[] ExcuseLines =
        {
            "\"Dr. Sato needs an urgent chemical safety sign-off in the hallway!\"",
            "\"Someone just pried open the main lobby trophy case lock!\"",
            "\"Barnaby slipped into the corridor chasing a student's lunch!\""
        };

        private static readonly string[] PrincipalReplies =
        {
            "\"Honestly, five minutes before finals? Fine—I'll go sign Elena's sheet right now. Do NOT touch anything!\"",
            "\"The 1994 Debate Trophy?! Stay right out of my office while I check the lobby!\"",
            "\"Barnaby?! Oh dear—I told him not to chase croissants! Wait outside while I find him!\""
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeatingChartUI.EnsureEventSystem();
            BuildPersuasionUI();
        }

        private void Start()
        {
            FindSceneRefs();
            BuildPrincipalBeacon();
        }

        private void OnDestroy()
        {
            if (principalBeacon != null) Destroy(principalBeacon);
        }

        private void FindSceneRefs()
        {
            if (principalTr == null)
            {
                GameObject p = GameObject.Find("NPC_Principal_Desk");
                if (p != null)
                {
                    principalTr = p.transform;
                    principalAnim = p.GetComponent<AmbientNPCAnimator>();
                    principalVoice = p.GetComponent<NPCVoiceReactor>();
                    if (!homeCaptured)
                    {
                        deskHomePos = principalTr.position;
                        deskHomeRot = principalTr.rotation;
                        homeCaptured = true;
                    }
                }
            }
            if (officeDoor == null)
            {
                GameObject d = GameObject.Find("Door_PrincipalsOffice");
                if (d != null) officeDoor = d.GetComponentInChildren<DoorInteractable>();
            }
        }

        private void BuildPrincipalBeacon()
        {
            if (principalTr == null || principalBeacon != null) return;
            principalBeacon = GameObject.CreatePrimitive(PrimitiveType.Quad);
            principalBeacon.name = "ObjectiveBeacon_PrincipalStealth";
            Destroy(principalBeacon.GetComponent<Collider>());
            principalBeacon.transform.localScale = new Vector3(0.22f, 0.22f, 1f);

            Renderer r = principalBeacon.GetComponent<Renderer>();
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material m = new Material(sh);
            Texture2D tex = AcademyUIArt.GetObjectiveDiamondTexture();
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            principalBeacon.SetActive(false);
        }

        public void ResetForNewRun()
        {
            ClosePersuasion();
            FindSceneRefs();
            usedExcuses.Clear();
            IsPrincipalOutside = false;
            OutsideTimeRemaining = 0f;
            movePhase = MovePhase.AtDesk;
            wpIndex = 0;

            if (principalTr != null && homeCaptured)
            {
                principalTr.position = deskHomePos;
                principalTr.rotation = deskHomeRot;
                principalAnim?.SetSeatedAndActivity(true, NPCActivity.PrincipalReview);
            }
            ObjectiveHUD.Instance?.SetPrincipalOutsideTimer(false, 0f);
            RefreshAllPrepBeacons();
        }

        public bool CanAccessLaptopNow() => IsPrincipalOutside;

        public void NotifyBlockedLaptopAttempt()
        {
            FindSceneRefs();
            AudioManager.Instance?.PlayTeacherAlert();
            if (principalVoice != null)
            {
                principalVoice.TriggerExternalReaction(
                    "principal_talk",
                    "Excuse me! Hands off my laptop! (Talk to Principal Hale [E] first to convince her to step outside.)",
                    angry: true);
            }
            else
            {
                DialogueUI.Instance?.ShowInnerThought(
                    "PRINCIPAL MARGARET HALE",
                    "Excuse me! Step away from my laptop! Talk to Principal Hale [E] first to get her out of the office.",
                    4.0f);
            }
        }

        public void OpenPersuasionDialogue()
        {
            FindSceneRefs();
            if (IsPrincipalOutside)
            {
                DialogueUI.Instance?.ShowInnerThought(
                    "YOU",
                    $"Principal Hale is already outside ({Mathf.CeilToInt(OutsideTimeRemaining)}s left) — hurry back to her laptop!",
                    3.0f);
                return;
            }

            IsPersuasionOpen = true;
            statusText.text = "Pick a convincing reason to get Principal Hale to step out into the hallway (45s window):";
            for (int i = 0; i < 3; i++)
            {
                bool alreadyUsed = usedExcuses.Contains(i);
                choiceBtns[i].interactable = !alreadyUsed;
                choiceBgs[i].color = alreadyUsed
                    ? new Color(0.26f, 0.30f, 0.36f, 0.65f)
                    : AcademyUIArt.Navy;
                choiceTitles[i].text = alreadyUsed ? ExcuseTitles[i] + "  (ALREADY USED)" : ExcuseTitles[i];
                choiceTitles[i].color = alreadyUsed ? new Color(0.70f, 0.74f, 0.78f) : AcademyUIArt.PostItYellow;
                choiceBodies[i].text = ExcuseLines[i];
            }

            if (usedExcuses.Count >= 3)
            {
                // Always allow recycling if player somehow ran through all 3 during one 5-min Prep!
                usedExcuses.Clear();
                for (int i = 0; i < 3; i++)
                {
                    choiceBtns[i].interactable = true;
                    choiceBgs[i].color = AcademyUIArt.Navy;
                    choiceTitles[i].text = ExcuseTitles[i];
                    choiceTitles[i].color = AcademyUIArt.PostItYellow;
                }
            }

            canvas.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AudioManager.Instance?.PlayDialogueBlip();
        }

        public void ClosePersuasion()
        {
            if (!IsPersuasionOpen) return;
            IsPersuasionOpen = false;
            if (canvas != null) canvas.gameObject.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void ChooseExcuse(int idx)
        {
            if (!IsPersuasionOpen || idx < 0 || idx >= 3 || usedExcuses.Contains(idx)) return;
            usedExcuses.Add(idx);
            ClosePersuasion();

            FindSceneRefs();
            IsPrincipalOutside = true;
            OutsideTimeRemaining = 45.0f;
            movePhase = MovePhase.StandingUp;
            transitionTimer = 0.68f;
            wpIndex = 0;

            // Smoothly rise from executive chair BEFORE walking!
            principalAnim?.SetSeatedAndActivity(false, NPCActivity.StandingIdle);

            officeDoor?.ForceOpen();
            AudioManager.Instance?.PlayPickupSuccess();
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayNamedVoiceAt("principal_warn", principalTr, VoicePriority.NpcInteract);

            DialogueUI.Instance?.ShowInnerThought("PRINCIPAL MARGARET HALE", PrincipalReplies[idx], 4.2f, "Victoria_Rubin");
            ObjectiveHUD.Instance?.ShowToast("Principal Hale stepped outside — 45s to use her laptop!", 3.6f);
            ObjectiveHUD.Instance?.SetPrincipalOutsideTimer(true, OutsideTimeRemaining);
            RefreshAllPrepBeacons();
        }

        private void Update()
        {
            if (GameFlowManager.Instance != null && GameFlowManager.Instance.IsClockPaused) return;

            if (IsPersuasionOpen)
            {
                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.escapeKey.wasPressedThisFrame) { ClosePersuasion(); return; }
                    if (kb.digit1Key.wasPressedThisFrame) ChooseExcuse(0);
                    else if (kb.digit2Key.wasPressedThisFrame) ChooseExcuse(1);
                    else if (kb.digit3Key.wasPressedThisFrame) ChooseExcuse(2);
                }
                return;
            }

            if (GameFlowManager.Instance == null || GameFlowManager.Instance.CurrentPhase != GamePhase.PrepPhase)
            {
                if (principalBeacon != null && principalBeacon.activeSelf) principalBeacon.SetActive(false);
                if (IsPrincipalOutside)
                {
                    ObjectiveHUD.Instance?.SetPrincipalOutsideTimer(false, 0f);
                }
                return;
            }

            UpdatePrincipalMovement(Time.deltaTime);
            UpdatePrincipalBeaconVisual();
        }

        private void UpdatePrincipalMovement(float dt)
        {
            if (principalTr == null) FindSceneRefs();
            if (principalTr == null) return;

            if (IsPrincipalOutside)
            {
                OutsideTimeRemaining = Mathf.Max(0f, OutsideTimeRemaining - dt);
                ObjectiveHUD.Instance?.SetPrincipalOutsideTimer(true, OutsideTimeRemaining);

                if (OutsideTimeRemaining <= 0f && movePhase != MovePhase.WalkingBack)
                {
                    movePhase = MovePhase.WalkingBack;
                    wpIndex = walkOutRoute.Length - 1;
                    ObjectiveHUD.Instance?.ShowToast("Principal Hale is heading back to her office!", 3.0f);
                }
            }

            switch (movePhase)
            {
                case MovePhase.StandingUp:
                {
                    // Smoothly stand up from chair and turn slightly toward the desk exit lane
                    principalAnim?.SetSeatedAndActivity(false, NPCActivity.StandingIdle);
                    transitionTimer -= dt;
                    Vector3 firstDir = (walkOutRoute[0] - principalTr.position);
                    firstDir.y = 0f;
                    if (firstDir.sqrMagnitude > 0.001f)
                        principalTr.rotation = Quaternion.Slerp(principalTr.rotation, Quaternion.LookRotation(firstDir.normalized, Vector3.up), dt * 4.5f);
                    if (transitionTimer <= 0f)
                    {
                        movePhase = MovePhase.WalkingOut;
                        principalAnim?.SetSeatedAndActivity(false, NPCActivity.NaturalWalk);
                    }
                    break;
                }

                case MovePhase.WalkingOut:
                {
                    principalAnim?.SetSeatedAndActivity(false, NPCActivity.NaturalWalk);
                    if (wpIndex >= 2) officeDoor?.ForceOpen();
                    if (MovePrincipalToward(walkOutRoute[wpIndex], 2.25f, dt))
                    {
                        wpIndex++;
                        if (wpIndex >= walkOutRoute.Length)
                        {
                            movePhase = MovePhase.WaitingOutside;
                            principalAnim?.SetSeatedAndActivity(false, NPCActivity.StandingIdle);
                        }
                    }
                    break;
                }

                case MovePhase.WaitingOutside:
                {
                    principalAnim?.SetSeatedAndActivity(false, NPCActivity.StandingIdle);
                    // Look around curiously down the hallway
                    float look = 180f + Mathf.Sin(Time.time * 1.1f) * 35f;
                    principalTr.rotation = Quaternion.Slerp(principalTr.rotation, Quaternion.Euler(0f, look, 0f), dt * 3f);
                    break;
                }

                case MovePhase.WalkingBack:
                {
                    principalAnim?.SetSeatedAndActivity(false, NPCActivity.NaturalWalk);
                    Vector3 target = wpIndex >= 0 ? walkOutRoute[wpIndex] : deskHomePos;
                    if (wpIndex <= 4) officeDoor?.ForceOpen();

                    // As soon as she re-enters her office doorway (X > 3.1), lock the laptop again!
                    if (IsPrincipalOutside && principalTr.position.x > 3.15f)
                    {
                        IsPrincipalOutside = false;
                        ObjectiveHUD.Instance?.SetPrincipalOutsideTimer(false, 0f);
                        RefreshAllPrepBeacons();
                        if (SeatingChartUI.Instance != null && SeatingChartUI.Instance.IsOpen)
                        {
                            SeatingChartUI.Instance.Close();
                            NotifyBlockedLaptopAttempt();
                        }
                    }

                    if (MovePrincipalToward(target, 2.35f, dt))
                    {
                        wpIndex--;
                        if (wpIndex < -1)
                        {
                            principalTr.position = deskHomePos;
                            movePhase = MovePhase.SittingDown;
                            transitionTimer = 0.68f;
                            principalAnim?.SetSeatedAndActivity(true, NPCActivity.PrincipalReview);
                        }
                    }
                    break;
                }

                case MovePhase.SittingDown:
                {
                    principalTr.position = Vector3.Lerp(principalTr.position, deskHomePos, dt * 6f);
                    principalTr.rotation = Quaternion.Slerp(principalTr.rotation, deskHomeRot, dt * 6f);
                    transitionTimer -= dt;
                    if (transitionTimer <= 0f)
                    {
                        principalTr.position = deskHomePos;
                        principalTr.rotation = deskHomeRot;
                        movePhase = MovePhase.AtDesk;
                        IsPrincipalOutside = false;
                        principalAnim?.SetSeatedAndActivity(true, NPCActivity.PrincipalReview);
                        ObjectiveHUD.Instance?.SetPrincipalOutsideTimer(false, 0f);
                        RefreshAllPrepBeacons();
                    }
                    break;
                }
            }
        }

        private bool MovePrincipalToward(Vector3 target, float speed, float dt)
        {
            Vector3 cur = principalTr.position;
            Vector3 flat = new Vector3(target.x - cur.x, 0f, target.z - cur.z);
            float dist = flat.magnitude;
            if (dist <= 0.14f) return true;

            Vector3 dir = flat / dist;
            principalTr.position = cur + dir * Mathf.Min(dist, speed * dt);
            Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);
            principalTr.rotation = Quaternion.Slerp(principalTr.rotation, lookRot, dt * 8f);
            return false;
        }

        private void UpdatePrincipalBeaconVisual()
        {
            if (principalBeacon == null || principalTr == null) return;
            // Show beacon over Principal Hale while she is inside guarding the laptop (and player hasn't lured her out yet!)
            bool show = !IsPrincipalOutside && movePhase == MovePhase.AtDesk &&
                        (GameFlowManager.Instance == null || GameFlowManager.Instance.TodayConfig == null ||
                         !GameFlowManager.Instance.TodayConfig.IsClosed(FacilityClosureKind.PrincipalInOffice));
            if (principalBeacon.activeSelf != show) principalBeacon.SetActive(show);
            if (!show) return;

            float bob = Mathf.Sin(Time.time * 2.3f) * 0.022f;
            principalBeacon.transform.position = principalTr.position + new Vector3(0f, 1.92f + bob, 0f);
            if (Camera.main != null)
            {
                Vector3 toCam = Camera.main.transform.position - principalBeacon.transform.position;
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.001f)
                    principalBeacon.transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }
        }

        private static void RefreshAllPrepBeacons()
        {
            PrepInteractable[] all = FindObjectsByType<PrepInteractable>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                all[i]?.RefreshBeaconState();
        }

        private void BuildPersuasionUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;

            GameObject go = new GameObject("PrincipalPersuasion_Canvas");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 84;
            go.AddComponent<GraphicRaycaster>();

            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Dim scrim
            GameObject scrim = new GameObject("Scrim");
            scrim.transform.SetParent(go.transform, false);
            RectTransform scRt = scrim.AddComponent<RectTransform>();
            scRt.anchorMin = Vector2.zero; scRt.anchorMax = Vector2.one;
            scRt.offsetMin = Vector2.zero; scRt.offsetMax = Vector2.zero;
            scrim.AddComponent<Image>().color = new Color(0.04f, 0.08f, 0.14f, 0.72f);

            // Main Cream Scrapbook Card
            GameObject card = new GameObject("PersuasionCard");
            card.transform.SetParent(go.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(920f, 520f);
            Image cBg = card.AddComponent<Image>();
            cBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 16, 4);
            cBg.type = Image.Type.Sliced;

            // Header bar
            GameObject hdr = new GameObject("Header");
            hdr.transform.SetParent(card.transform, false);
            RectTransform hRt = hdr.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.03f, 0.85f); hRt.anchorMax = new Vector2(0.97f, 0.96f);
            hRt.offsetMin = Vector2.zero; hRt.offsetMax = Vector2.zero;
            Image hBg = hdr.AddComponent<Image>();
            hBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 8, 2);
            hBg.type = Image.Type.Sliced;
            MakeTxt(hdr.transform, "HdrTitle", th.displayFont, 26, FontStyle.Bold, AcademyUIArt.PostItYellow,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0f), new Vector2(0.75f, 1f)).text = "PRINCIPAL'S OFFICE  —  LURE PRINCIPAL HALE OUTSIDE";

            // Close button
            GameObject closeGO = new GameObject("CloseBtn");
            closeGO.transform.SetParent(hdr.transform, false);
            RectTransform clRt = closeGO.AddComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.84f, 0.12f); clRt.anchorMax = new Vector2(0.98f, 0.88f);
            clRt.offsetMin = Vector2.zero; clRt.offsetMax = Vector2.zero;
            Image clImg = closeGO.AddComponent<Image>();
            clImg.color = AcademyUIArt.AlertRed;
            Button clBtn = closeGO.AddComponent<Button>();
            clBtn.targetGraphic = clImg;
            clBtn.onClick.AddListener(ClosePersuasion);
            MakeTxt(closeGO.transform, "Lbl", th.uiFont, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one).text = "ESC";

            // Principal Portrait + Speech Prompt Box
            GameObject speakBox = new GameObject("PrincipalPromptBox");
            speakBox.transform.SetParent(card.transform, false);
            RectTransform sbRt = speakBox.AddComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.04f, 0.57f); sbRt.anchorMax = new Vector2(0.96f, 0.82f);
            sbRt.offsetMin = Vector2.zero; sbRt.offsetMax = Vector2.zero;
            Image sbBg = speakBox.AddComponent<Image>();
            sbBg.sprite = AcademyUIArt.GetChamferedPanel(Color.white, AcademyUIArt.BrassGold, 10, 2);
            sbBg.type = Image.Type.Sliced;

            GameObject pFrame = new GameObject("PrincipalPortrait");
            pFrame.transform.SetParent(speakBox.transform, false);
            RectTransform pfRt = pFrame.AddComponent<RectTransform>();
            pfRt.anchorMin = new Vector2(0.02f, 0.10f); pfRt.anchorMax = new Vector2(0.16f, 0.90f);
            pfRt.offsetMin = Vector2.zero; pfRt.offsetMax = Vector2.zero;
            Image pfBg = pFrame.AddComponent<Image>();
            pfBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 6, 3);
            pfBg.type = Image.Type.Sliced;

            GameObject pFace = new GameObject("Face");
            pFace.transform.SetParent(pFrame.transform, false);
            RectTransform pfcRt = pFace.AddComponent<RectTransform>();
            pfcRt.anchorMin = new Vector2(0.06f, 0.06f); pfcRt.anchorMax = new Vector2(0.94f, 0.94f);
            pfcRt.offsetMin = Vector2.zero; pfcRt.offsetMax = Vector2.zero;
            Image pfcImg = pFace.AddComponent<Image>();
            pfcImg.sprite = AcademyUIArt.GetSpeakerPortraitSprite("PRINCIPAL");
            pfcImg.preserveAspect = true;

            MakeTxt(speakBox.transform, "Name", th.uiFont, 16, FontStyle.Bold, new Color(0.68f, 0.48f, 0.12f),
                TextAnchor.MiddleLeft, new Vector2(0.18f, 0.64f), new Vector2(0.96f, 0.92f)).text = "PRINCIPAL MARGARET HALE";
            promptText = MakeTxt(speakBox.transform, "Prompt", th.uiFont, 21, FontStyle.Bold, AcademyUIArt.InkDark,
                TextAnchor.MiddleLeft, new Vector2(0.18f, 0.10f), new Vector2(0.96f, 0.66f));
            promptText.text = "\"Well? Why are you standing in my office five minutes before finals? Speak quickly.\"";

            statusText = MakeTxt(card.transform, "Status", th.uiFont, 16, FontStyle.Bold, new Color(0.28f, 0.34f, 0.42f),
                TextAnchor.MiddleLeft, new Vector2(0.04f, 0.49f), new Vector2(0.96f, 0.56f));

            // 3 Clear Spacious Excuse Buttons
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float yTop = 0.47f - i * 0.145f;
                float yBot = yTop - 0.125f;

                GameObject bGO = new GameObject($"ExcuseBtn_{i}");
                bGO.transform.SetParent(card.transform, false);
                RectTransform bRt = bGO.AddComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.04f, yBot); bRt.anchorMax = new Vector2(0.96f, yTop);
                bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;

                choiceBgs[i] = bGO.AddComponent<Image>();
                choiceBgs[i].sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 10, 2);
                choiceBgs[i].type = Image.Type.Sliced;

                choiceBtns[i] = bGO.AddComponent<Button>();
                choiceBtns[i].targetGraphic = choiceBgs[i];
                choiceBtns[i].onClick.AddListener(() => ChooseExcuse(idx));

                choiceTitles[i] = MakeTxt(bGO.transform, "Title", th.displayFont, 19, FontStyle.Bold, AcademyUIArt.PostItYellow,
                    TextAnchor.MiddleLeft, new Vector2(0.03f, 0.52f), new Vector2(0.97f, 0.94f));
                choiceBodies[i] = MakeTxt(bGO.transform, "Body", th.uiFont, 17, FontStyle.Normal, AcademyUIArt.PaperCream,
                    TextAnchor.MiddleLeft, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.54f));
            }

            go.SetActive(false);
        }

        private static Text MakeTxt(Transform parent, string name, Font font, int size, FontStyle style,
            Color col, TextAnchor align, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Text t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = style;
            t.color = col; t.alignment = align;
            t.raycastTarget = false;
            return t;
        }
    }
}
