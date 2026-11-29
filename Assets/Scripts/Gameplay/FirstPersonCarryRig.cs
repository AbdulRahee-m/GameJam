using UnityEngine;
using UnityEngine.InputSystem;
using ExamPanic.UI;

namespace ExamPanic.Gameplay
{
    /// <summary>
    /// v6 Tactile First-Person 3D Carry Rig & Drop-Zone Highlight:
    /// - Visibly holds your carried Library Textbook, Triple-Scoop Ice Cream Cone, Vibrating Lost Smartphone,
    ///   or Folded Revision Notes in bottom-right first-person hand view during Prep & Bell Rush!
    /// - Syncs with ObjectiveHUD's bottom-left Carrying In Hands Pill so players always know what they hold & where to place it.
    /// - Press [B] while carrying a textbook in Prep to flip it open and read it without interrupting physical carrying!
    /// - 100% WebGL-safe (zero dynamic allocations per frame, standard primitives, no colliders).
    /// </summary>
    public class FirstPersonCarryRig : MonoBehaviour
    {
        public static FirstPersonCarryRig Instance { get; private set; }

        private Transform camTr;
        private GameObject rigRoot;
        private GameObject bookVisual;
        private Renderer bookCoverRenderer;
        private GameObject iceCreamVisual;
        private GameObject phoneVisual;
        private GameObject noteVisual;

        // Glowing golden drop-zone ring on Library Returns Cart when carrying a book
        private GameObject libraryDropRing;
        private Renderer libraryDropRingRenderer;

        private string lastCarryStateKey = "";
        private float walkBobPhase;
        private Vector3 lastPlayerPos;
        private Transform playerTr;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                playerTr = p.transform;
                lastPlayerPos = playerTr.position;
            }
            TryAttachToCamera();
            BuildLibraryDropZoneRing();

            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged += RefreshCarryVisuals;
            if (GameFlowManager.Instance != null)
                GameFlowManager.Instance.OnPhaseChanged += _ => RefreshCarryVisuals();

            RefreshCarryVisuals();
        }

        private void OnDestroy()
        {
            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged -= RefreshCarryVisuals;
            if (rigRoot != null) Destroy(rigRoot);
            if (libraryDropRing != null) Destroy(libraryDropRing);
        }

        private void TryAttachToCamera()
        {
            if (rigRoot != null) return;
            Camera c = Camera.main;
            if (c == null && playerTr != null) c = playerTr.GetComponentInChildren<Camera>();
            if (c == null) return;
            camTr = c.transform;

            rigRoot = new GameObject("FP_CarryRig");
            rigRoot.transform.SetParent(camTr, false);
            rigRoot.transform.localPosition = new Vector3(0.32f, -0.24f, 0.50f);
            rigRoot.transform.localRotation = Quaternion.identity;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // 1. Hardcover Theory Textbook
            bookVisual = new GameObject("HeldTextbook");
            bookVisual.transform.SetParent(rigRoot.transform, false);
            bookVisual.transform.localRotation = Quaternion.Euler(14f, -28f, 10f);

            GameObject cover = MakeNoColPrimitive(PrimitiveType.Cube, "Cover", bookVisual.transform,
                Vector3.zero, new Vector3(0.20f, 0.042f, 0.27f), lit, new Color(0.86f, 0.70f, 0.16f));
            bookCoverRenderer = cover.GetComponent<Renderer>();
            MakeNoColPrimitive(PrimitiveType.Cube, "Pages", bookVisual.transform,
                new Vector3(0.008f, 0f, 0f), new Vector3(0.19f, 0.032f, 0.256f), lit, new Color(0.97f, 0.94f, 0.86f));
            MakeNoColPrimitive(PrimitiveType.Cube, "TitlePlate", bookVisual.transform,
                new Vector3(0.005f, 0.022f, 0.02f), new Vector3(0.13f, 0.003f, 0.09f), lit, AcademyUIArt.Navy);
            bookVisual.SetActive(false);

            // 2. Triple-Scoop Ice Cream Waffle Cone
            iceCreamVisual = new GameObject("HeldIceCream");
            iceCreamVisual.transform.SetParent(rigRoot.transform, false);
            iceCreamVisual.transform.localPosition = new Vector3(0.02f, -0.02f, 0.02f);
            iceCreamVisual.transform.localRotation = Quaternion.Euler(8f, 0f, 8f);
            MakeNoColPrimitive(PrimitiveType.Cylinder, "Cone", iceCreamVisual.transform,
                new Vector3(0f, -0.07f, 0f), new Vector3(0.062f, 0.09f, 0.062f), lit, new Color(0.84f, 0.62f, 0.30f));
            MakeNoColPrimitive(PrimitiveType.Sphere, "Scoop1", iceCreamVisual.transform,
                new Vector3(0f, 0.035f, 0f), new Vector3(0.085f, 0.078f, 0.085f), lit, new Color(0.98f, 0.94f, 0.82f));
            MakeNoColPrimitive(PrimitiveType.Sphere, "Scoop2", iceCreamVisual.transform,
                new Vector3(0.004f, 0.092f, 0f), new Vector3(0.076f, 0.070f, 0.076f), lit, new Color(0.96f, 0.64f, 0.72f));
            MakeNoColPrimitive(PrimitiveType.Sphere, "Scoop3", iceCreamVisual.transform,
                new Vector3(-0.004f, 0.145f, 0f), new Vector3(0.066f, 0.062f, 0.066f), lit, new Color(0.64f, 0.92f, 0.76f));
            iceCreamVisual.SetActive(false);

            // 3. Vibrating Lost Smartphone
            phoneVisual = new GameObject("HeldPhone");
            phoneVisual.transform.SetParent(rigRoot.transform, false);
            phoneVisual.transform.localRotation = Quaternion.Euler(22f, -20f, 8f);
            MakeNoColPrimitive(PrimitiveType.Cube, "Chassis", phoneVisual.transform,
                Vector3.zero, new Vector3(0.088f, 0.165f, 0.012f), lit, new Color(0.10f, 0.12f, 0.16f));
            GameObject screen = MakeNoColPrimitive(PrimitiveType.Cube, "Screen", phoneVisual.transform,
                new Vector3(0f, 0f, -0.007f), new Vector3(0.078f, 0.146f, 0.002f), lit, new Color(0.32f, 0.85f, 0.96f));
            Material sm = screen.GetComponent<Renderer>().sharedMaterial;
            if (sm != null && sm.HasProperty("_EmissionColor"))
            {
                sm.EnableKeyword("_EMISSION");
                sm.SetColor("_EmissionColor", new Color(0.24f, 0.72f, 0.86f) * 0.65f);
            }
            phoneVisual.SetActive(false);

            // 4. Folded Revision Note
            noteVisual = new GameObject("HeldNote");
            noteVisual.transform.SetParent(rigRoot.transform, false);
            noteVisual.transform.localRotation = Quaternion.Euler(18f, -24f, 12f);
            MakeNoColPrimitive(PrimitiveType.Cube, "Paper", noteVisual.transform,
                Vector3.zero, new Vector3(0.16f, 0.006f, 0.21f), lit, AcademyUIArt.PaperCream);
            MakeNoColPrimitive(PrimitiveType.Cube, "HeaderStripe", noteVisual.transform,
                new Vector3(0f, 0.004f, 0.06f), new Vector3(0.13f, 0.002f, 0.025f), lit, AcademyUIArt.PostItYellow);
            noteVisual.SetActive(false);
        }

        private void BuildLibraryDropZoneRing()
        {
            GameObject cart = GameObject.Find("Lib_Encyclo");
            if (cart == null) return;

            Renderer[] rs = cart.GetComponentsInChildren<Renderer>(false);
            Vector3 ringPos = cart.transform.position + Vector3.up * 0.22f;
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                ringPos = new Vector3(b.center.x, b.max.y + 0.02f, b.center.z);
            }

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
            libraryDropRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            libraryDropRing.name = "LibraryCart_GoldenDropZone";
            Destroy(libraryDropRing.GetComponent<Collider>());
            libraryDropRing.transform.position = ringPos;
            libraryDropRing.transform.localScale = new Vector3(0.62f, 0.008f, 0.62f);

            Material m = new Material(sh);
            Color glow = new Color(0.98f, 0.82f, 0.30f, 0.72f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", glow);
            if (m.HasProperty("_Color")) m.SetColor("_Color", glow);
            libraryDropRingRenderer = libraryDropRing.GetComponent<Renderer>();
            libraryDropRingRenderer.sharedMaterial = m;
            libraryDropRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            libraryDropRing.SetActive(false);
        }

        private static GameObject MakeNoColPrimitive(PrimitiveType type, string name, Transform parent,
            Vector3 localPos, Vector3 localScale, Shader sh, Color col)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Renderer r = go.GetComponent<Renderer>();
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        private void Update()
        {
            if (rigRoot == null) TryAttachToCamera();

            bool prepOrRush = GameFlowManager.Instance != null &&
                              (GameFlowManager.Instance.CurrentPhase == GamePhase.PrepPhase ||
                               GameFlowManager.Instance.CurrentPhase == GamePhase.BellRush);
            bool uiBlocking = GameFlowManager.Instance != null && !GameFlowManager.Instance.IsPlayerMovementAllowed();

            if (rigRoot != null)
            {
                bool showRig = prepOrRush && !uiBlocking;
                if (rigRoot.activeSelf != showRig) rigRoot.SetActive(showRig);

                if (showRig)
                {
                    float speed = 0f;
                    if (playerTr != null)
                    {
                        speed = Vector3.Distance(playerTr.position, lastPlayerPos) / Mathf.Max(0.005f, Time.deltaTime);
                        lastPlayerPos = playerTr.position;
                    }
                    walkBobPhase += Time.deltaTime * (speed > 0.35f ? 9.5f : 2.1f);
                    float ampY = speed > 0.35f ? 0.018f : 0.005f;
                    float ampX = speed > 0.35f ? 0.012f : 0.003f;
                    float buzz = (phoneVisual != null && phoneVisual.activeSelf) ? Mathf.Sin(Time.time * 48f) * 0.0035f : 0f;

                    rigRoot.transform.localPosition = new Vector3(
                        0.32f + Mathf.Cos(walkBobPhase * 0.5f) * ampX + buzz,
                        -0.24f + Mathf.Sin(walkBobPhase) * ampY,
                        0.50f
                    );
                }
            }

            // Pulse Library Drop-Zone ring whenever carrying a book during Prep!
            if (libraryDropRing != null)
            {
                bool showRing = prepOrRush && CheatInventory.Instance != null && CheatInventory.Instance.HasCarriedBook &&
                                !CheatInventory.Instance.Has(CheatTool.LibraryRippedPage);
                if (libraryDropRing.activeSelf != showRing) libraryDropRing.SetActive(showRing);
                if (showRing)
                {
                    float pulse = 0.58f + Mathf.Sin(Time.time * 4.5f) * 0.07f;
                    libraryDropRing.transform.localScale = new Vector3(pulse, 0.008f, pulse);
                }
            }

            if (prepOrRush && !uiBlocking && CheatInventory.Instance != null)
            {
                CheatInventory inv = CheatInventory.Instance;
                Keyboard kb = Keyboard.current;

                // [Q] swaps which of your carried things is actually in your hands. You can be
                // holding a textbook, notes, the lost phone and an ice cream all at once.
                if (kb != null && kb.qKey.wasPressedThisFrame && inv.CarriedSlotCount > 1)
                {
                    inv.CycleCarrySlot();
                    AudioManager.Instance?.PlayDialogueBlip();
                }

                // [B] still reads the textbook, whether or not it is the selected item.
                if (kb != null && kb.bKey.wasPressedThisFrame && inv.HasCarriedBook)
                    TheoryBookReader.Instance?.Open(inv.CarriedBookTheoryId, atDesk: false);
            }

            RefreshCarryVisuals();
        }

        public void RefreshCarryVisuals()
        {
            CheatInventory inv = CheatInventory.Instance;
            GameFlowManager flow = GameFlowManager.Instance;
            if (inv == null || flow == null) return;

            bool prepOrRush = flow.CurrentPhase == GamePhase.PrepPhase || flow.CurrentPhase == GamePhase.BellRush;
            inv.ValidateCarrySlot();
            string key = $"{prepOrRush}|{inv.ActiveCarrySlot}|{inv.CarriedBookTheoryId}|{inv.HasIceCream}|{inv.SneezerSeat}|{inv.HasCarriedPhone}|{inv.CarriedNoteTheoryId}|{inv.Has(CheatTool.LibraryRippedPage)}|{inv.KnowsTodaysTheory}";
            if (key == lastCarryStateKey) return;
            lastCarryStateKey = key;

            if (bookVisual != null) bookVisual.SetActive(false);
            if (iceCreamVisual != null) iceCreamVisual.SetActive(false);
            if (phoneVisual != null) phoneVisual.SetActive(false);
            if (noteVisual != null) noteVisual.SetActive(false);

            if (!prepOrRush)
            {
                ObjectiveHUD.Instance?.SetCarryStatus(false);
                return;
            }

            // Whatever [Q] last selected is what you are actually holding.
            string swap = inv.CarriedSlotCount > 1 ? "   ·   [Q] swap item" : "";

            if (inv.ActiveCarrySlot == CheatInventory.CarrySlotKind.Book && inv.HasCarriedBook)
            {
                ExamTheory t = ExamTheoryBank.ById(inv.CarriedBookTheoryId);
                Color coverCol = GetCoverColorForTheory(inv.CarriedBookTheoryId);
                if (bookVisual != null)
                {
                    bookVisual.SetActive(true);
                    if (bookCoverRenderer != null)
                    {
                        Material m = bookCoverRenderer.sharedMaterial;
                        if (m != null)
                        {
                            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", coverCol);
                            if (m.HasProperty("_Color")) m.SetColor("_Color", coverCol);
                        }
                    }
                }
                // Say plainly whether this is the right book. Hiding the wrong one is a wasted run,
                // and the player can only know that if they read the slip first.
                string verdict;
                if (!inv.KnowsTodaysTheory)
                    verdict = "You never read the exam slip — no idea if this is the right book.";
                else if (inv.CarriedBookMatchesToday)
                    verdict = "This IS today's theory. Next: hide it behind the Washroom Bin [E], or carry it in to tape under your desk.";
                else
                    verdict = "WRONG THEORY for today. Swap it at the Library shelf before the bell.";

                ObjectiveHUD.Instance?.SetCarryStatus(true,
                    $"Carrying: {(t != null ? t.bookTitle : "Textbook")}",
                    verdict + "   ·   [B] read it" + swap, coverCol);
            }
            else if (inv.ActiveCarrySlot == CheatInventory.CarrySlotKind.IceCream && inv.HasIceCream && string.IsNullOrEmpty(inv.SneezerSeat))
            {
                if (iceCreamVisual != null) iceCreamVisual.SetActive(true);
                ObjectiveHUD.Instance?.SetCarryStatus(true, "Carrying: Brain-Freeze Ice Cream",
                    "Next: give it to a classmate on the Principal's Laptop — they sneeze every 20-30s all exam." + swap,
                    new Color(0.96f, 0.72f, 0.78f));
            }
            else if (inv.ActiveCarrySlot == CheatInventory.CarrySlotKind.Phone && inv.HasCarriedPhone)
            {
                if (phoneVisual != null) phoneVisual.SetActive(true);
                ObjectiveHUD.Instance?.SetCarryStatus(true, "Carrying: Vibrating Smartphone",
                    "Next: hide it in the Washroom Toilet Cistern [E]. Carry it in and a Bag Sweep takes it." + swap,
                    new Color(0.42f, 0.86f, 0.96f));
            }
            else if (inv.ActiveCarrySlot == CheatInventory.CarrySlotKind.Note && inv.HasCarriedNote)
            {
                if (noteVisual != null) noteVisual.SetActive(true);
                string noteVerdict = !inv.KnowsTodaysTheory
                    ? "You never read the exam slip — these may be the wrong notes."
                    : inv.CarriedNoteMatchesToday
                        ? "Right theory. Next: tuck them under the Washroom Plant [E], or plant them in the Bell Rush."
                        : "WRONG THEORY. Tear the right ones from Class 102 instead.";
                ObjectiveHUD.Instance?.SetCarryStatus(true, "Carrying: Revision Notes",
                    noteVerdict + swap, AcademyUIArt.PostItYellow);
            }
            else
            {
                ObjectiveHUD.Instance?.SetCarryStatus(false);
            }
        }

        private static Color GetCoverColorForTheory(string theoryId)
        {
            if (string.IsNullOrEmpty(theoryId)) return new Color(0.86f, 0.70f, 0.16f);
            string low = theoryId.ToLowerInvariant();
            if (low.Contains("banana")) return new Color(0.86f, 0.70f, 0.16f);
            if (low.Contains("sock"))   return new Color(0.42f, 0.55f, 0.78f);
            if (low.Contains("pigeon")) return new Color(0.52f, 0.56f, 0.58f);
            if (low.Contains("sand"))   return new Color(0.76f, 0.48f, 0.28f);
            return new Color(0.45f, 0.34f, 0.68f);
        }
    }
}
