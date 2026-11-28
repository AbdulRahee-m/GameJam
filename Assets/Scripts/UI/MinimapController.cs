using UnityEngine;
using UnityEngine.UI;
using ExamPanic.Gameplay;

namespace ExamPanic.UI
{
    /// <summary>
    /// High-Performance Bottom-Left Circular Minimap (WebGL-Optimized):
    /// - Static School Floor-Plan Texture2D generated ONCE & cached forever (ZERO gameplay texture allocations!)
    /// - Equal meters-per-pixel X/Z scale verified against SchoolGame.unity coordinates (rooms, door gaps, desk silhouettes!)
    /// - Independent live UI marker transforms inside circular mask (Player arrow, Kai/Library favors, Exam door,
    ///   Washroom Mirror 2/3, Assigned Chair A1/B2, and live Invigilator Teacher marker + short heading tick!)
    /// - Switches cleanly between Panning School Crop (walking) and Zoomed Classroom Crop (seated exam!)
    /// - Skips all LateUpdate work while hidden; symmetric named event handlers.
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        [Header("Target & Scale")]
        public Transform playerTarget;
        public float walkingPixelsPerMeter = 11.5f;
        public float classroomPixelsPerMeter = 15.0f;
        public float pixelsPerMeter { get => walkingPixelsPerMeter; set => walkingPixelsPerMeter = value; }

        // Square world bounds (64m x 64m -> strictly equal meters-per-pixel on X and Z!)
        private const float WorldMinX = -32f;
        private const float WorldMaxX =  32f;
        private const float WorldMinZ = -12f;
        private const float WorldMaxZ =  52f;
        private const int TexSize = 512; // Sharp 8 px/m static texture, lightweight in WebGL!

        private GameObject canvasRoot;
        private RectTransform mapImageRect;
        private RectTransform playerArrowRect;
        private RectTransform teacherMarkerRect;
        private Image teacherDotImg;
        private Image teacherTickImg;

        private RectTransform markerKaiBottle;
        private RectTransform markerLibraryCart;
        private RectTransform markerExamDoor;
        private RectTransform markerMirror;
        private RectTransform markerChair;
        private Text roomNameText;

        private Texture2D staticFloorplanTex;
        private bool isVisible;
        private bool seatedClassroomMode;

        // Verified world coordinates from SchoolGame.unity
        private static readonly Vector2 PosKaiBottle  = new Vector2( 6.40f, 12.14f);
        private static readonly Vector2 PosLibrary    = new Vector2(-6.20f, 10.90f);
        private static readonly Vector2 PosExamDoor   = new Vector2( 0.00f, 36.00f);
        private static readonly Vector2 PosMirror2    = new Vector2(-4.90f, 28.22f);
        private static readonly Vector2 PosMirror3    = new Vector2(-3.65f, 28.22f);
        private static readonly Vector2 PosChairB2    = new Vector2(-1.40f, 39.74f);
        private static readonly Vector2 PosChairA1    = new Vector2(-4.20f, 42.14f);
        private static readonly Vector2 ExamHallCenter = new Vector2(0.00f, 41.40f);

        private void Start()
        {
            if (playerTarget == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) playerTarget = p.transform;
            }

            staticFloorplanTex = BuildStaticFloorplanTextureOnce();
            BuildBottomLeftMinimapUI();

            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged += OnStateOrInventoryChanged;
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.OnPhaseChanged += OnPhaseChanged;
                GameFlowManager.Instance.OnExamSubstateChanged += OnExamSubstateChanged;
                OnPhaseChanged(GameFlowManager.Instance.CurrentPhase);
            }
            else
            {
                SetVisible(true);
            }
        }

        private void OnDestroy()
        {
            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged -= OnStateOrInventoryChanged;
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.OnPhaseChanged -= OnPhaseChanged;
                GameFlowManager.Instance.OnExamSubstateChanged -= OnExamSubstateChanged;
            }
            if (staticFloorplanTex != null) Destroy(staticFloorplanTex);
        }

        private void OnPhaseChanged(GamePhase phase) => RefreshVisibilityAndMarkers();
        private void OnExamSubstateChanged(ExamSubstate sub) => RefreshVisibilityAndMarkers();
        private void OnStateOrInventoryChanged() => RefreshVisibilityAndMarkers();

        private void SetVisible(bool show)
        {
            isVisible = show;
            if (canvasRoot != null) canvasRoot.SetActive(show);
        }

        private void RefreshVisibilityAndMarkers()
        {
            if (GameFlowManager.Instance == null) { SetVisible(true); return; }

            GamePhase phase = GameFlowManager.Instance.CurrentPhase;
            bool modalOpen = (PrepPuzzleUI.Instance != null && PrepPuzzleUI.Instance.IsOpen) ||
                             (SeatingChartUI.Instance != null && SeatingChartUI.Instance.IsOpen);

            bool shouldShow = !modalOpen &&
                (phase == GamePhase.PrepPhase || phase == GamePhase.BellRush || phase == GamePhase.ExamPhase);
            SetVisible(shouldShow);
            if (!shouldShow) return;

            ExamSubstate sub = GameFlowManager.Instance.CurrentExamSubstate;
            seatedClassroomMode = phase == GamePhase.ExamPhase &&
                                  (sub == ExamSubstate.Seated || sub == ExamSubstate.RequestingPass);

            CheatInventory inv = CheatInventory.Instance;
            ExamPhaseController ex = ExamPhaseController.Instance;

            // State-specific marker visibility (ZERO texture rebuilds!)
            bool isPrep = phase == GamePhase.PrepPhase;
            bool isRush = phase == GamePhase.BellRush;
            bool isAway = phase == GamePhase.ExamPhase && (sub == ExamSubstate.AwayInWashroom || sub == ExamSubstate.ReturningToSeat);

            markerKaiBottle.gameObject.SetActive(isPrep && (inv == null || !inv.Has(CheatTool.Class102WaterBottle)));
            markerLibraryCart.gameObject.SetActive(isPrep && (inv == null || !inv.Has(CheatTool.LibraryRippedPage)));
            markerExamDoor.gameObject.SetActive(isRush);

            if (isAway && ex != null)
            {
                bool shouldPrioritizeChair = sub == ExamSubstate.ReturningToSeat || ex.PassOverdueTriggered ||
                                             (!ex.CanReadMirror2 && !ex.CanReadMirror3);
                markerMirror.gameObject.SetActive(!shouldPrioritizeChair);
                markerChair.gameObject.SetActive(shouldPrioritizeChair);

                // Point to Mirror 3 if Mirror 2 already read and Kai's clue unlocked!
                Vector2 mPos = (!ex.CanReadMirror2 && ex.CanReadMirror3) ? PosMirror3 : PosMirror2;
                PositionMapChild(markerMirror, mPos, walkingPixelsPerMeter);
                Vector2 cPos = (inv != null && inv.AssignedSeatCode == "A1") ? PosChairA1 : PosChairB2;
                PositionMapChild(markerChair, cPos, walkingPixelsPerMeter);
            }
            else
            {
                markerMirror.gameObject.SetActive(false);
                markerChair.gameObject.SetActive(false);
            }

            // Teacher marker shown in Seated Exam Classroom Crop AND when approaching during Overdue Search!
            bool showTeacher = seatedClassroomMode ||
                               (isAway && InvigilatorAI.Instance != null && InvigilatorAI.Instance.IsInCorridorSearch);
            teacherMarkerRect.gameObject.SetActive(showTeacher);

            // Re-place static world-space markers at active scale
            float ppm = seatedClassroomMode ? classroomPixelsPerMeter : walkingPixelsPerMeter;
            PositionMapChild(markerKaiBottle, PosKaiBottle, ppm);
            PositionMapChild(markerLibraryCart, PosLibrary, ppm);
            PositionMapChild(markerExamDoor, PosExamDoor, ppm);
        }

        private void LateUpdate()
        {
            if (!isVisible || playerTarget == null) return;

            // Hide dynamically if a modal puzzle opens mid-prep
            if ((PrepPuzzleUI.Instance != null && PrepPuzzleUI.Instance.IsOpen) ||
                (SeatingChartUI.Instance != null && SeatingChartUI.Instance.IsOpen))
            {
                if (canvasRoot.activeSelf) canvasRoot.SetActive(false);
                return;
            }
            if (!canvasRoot.activeSelf) canvasRoot.SetActive(true);

            float ppm = seatedClassroomMode ? classroomPixelsPerMeter : walkingPixelsPerMeter;
            float worldSpan = WorldMaxX - WorldMinX; // 64m both axes!
            float mapUiSpan = worldSpan * ppm;
            mapImageRect.sizeDelta = new Vector2(mapUiSpan, mapUiSpan);

            Vector3 pPos = playerTarget.position;
            Vector2 focusWorld = seatedClassroomMode ? ExamHallCenter : new Vector2(pPos.x, pPos.z);

            float normX = (focusWorld.x - WorldMinX) / worldSpan;
            float normZ = (focusWorld.y - WorldMinZ) / worldSpan;
            mapImageRect.anchoredPosition = new Vector2((0.5f - normX) * mapUiSpan, (0.5f - normZ) * mapUiSpan);

            // Player arrow position (dead center when panning; actual A1/B2 seat when in Classroom Crop!)
            if (seatedClassroomMode)
            {
                Vector2 seatOff = new Vector2(pPos.x - focusWorld.x, pPos.z - focusWorld.y) * ppm;
                playerArrowRect.anchoredPosition = seatOff;
            }
            else
            {
                playerArrowRect.anchoredPosition = Vector2.zero;
            }
            playerArrowRect.localRotation = Quaternion.Euler(0f, 0f, -playerTarget.eulerAngles.y);

            // Live Invigilator Teacher Marker + Short Heading Tick!
            InvigilatorAI ai = InvigilatorAI.Instance;
            if (ai != null)
            {
                bool showTeacher = seatedClassroomMode ||
                                   (GameFlowManager.Instance != null &&
                                    GameFlowManager.Instance.CurrentPhase == GamePhase.ExamPhase &&
                                    ai.IsInCorridorSearch);
                if (teacherMarkerRect.gameObject.activeSelf != showTeacher)
                    teacherMarkerRect.gameObject.SetActive(showTeacher);

                if (showTeacher)
                {
                    PositionMapChild(teacherMarkerRect, new Vector2(ai.transform.position.x, ai.transform.position.z), ppm);
                    teacherMarkerRect.localRotation = Quaternion.Euler(0f, 0f, -ai.transform.eulerAngles.y);

                    ExamPanicUITheme th = ExamPanicUITheme.Current;
                    bool danger = ai.IsWatchingPlayer ||
                                  ai.State == InvigilatorState.SuspiciousStare ||
                                  ai.State == InvigilatorState.WarningMarch ||
                                  ai.State == InvigilatorState.WarningSlam ||
                                  ai.State == InvigilatorState.OverdueCorridorMarch ||
                                  ai.State == InvigilatorState.OverdueWashroomInspect ||
                                  ai.State == InvigilatorState.CaughtFreeze;
                    Color tc = danger ? th.lightRed : th.sage;
                    teacherDotImg.color = tc;
                    teacherTickImg.color = tc;
                }
            }

            // Short room name below the ivory ring
            if (roomNameText != null)
            {
                if (GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase == GamePhase.BellRush)
                    roomNameText.text = "To the exam hall";
                else
                    roomNameText.text = ResolveRoomName(pPos);
            }
        }

        private static void PositionMapChild(RectTransform rt, Vector2 worldXZ, float ppm)
        {
            if (rt == null) return;
            float span = WorldMaxX - WorldMinX;
            float uiSpan = span * ppm;
            float nx = (worldXZ.x - WorldMinX) / span;
            float nz = (worldXZ.y - WorldMinZ) / span;
            rt.anchoredPosition = new Vector2((nx - 0.5f) * uiSpan, (nz - 0.5f) * uiSpan);
        }

        // ==================== UI CONSTRUCTION (BOTTOM-LEFT ANCHOR) ====================

        private void BuildBottomLeftMinimapUI()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            float inset = th.edgeInset;
            float diam = th.minimapDiameter;

            canvasRoot = new GameObject("Minimap_Canvas");
            canvasRoot.transform.SetParent(transform, false);
            Canvas c = canvasRoot.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 22;

            CanvasScaler cs = canvasRoot.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Bottom-Left Root Container
            GameObject root = new GameObject("CircularMinimap_BottomLeft");
            root.transform.SetParent(canvasRoot.transform, false);
            RectTransform rRt = root.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 0f);
            rRt.anchorMax = new Vector2(0f, 0f);
            rRt.pivot = new Vector2(0f, 0f);
            rRt.anchoredPosition = new Vector2(inset, inset);
            rRt.sizeDelta = new Vector2(diam, diam + 34f);

            // Circular Mask Disc (Ink #162F39 field)
            GameObject disc = new GameObject("RadarDisc_Mask");
            disc.transform.SetParent(root.transform, false);
            RectTransform dRt = disc.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 1f);
            dRt.anchorMax = new Vector2(0.5f, 1f);
            dRt.pivot = new Vector2(0.5f, 1f);
            dRt.anchoredPosition = Vector2.zero;
            dRt.sizeDelta = new Vector2(diam, diam);

            Image maskImg = disc.AddComponent<Image>();
            maskImg.sprite = CreateCircleSprite(256, th.WithAlpha(th.ink, 0.96f), false);
            maskImg.raycastTarget = false;
            Mask mask = disc.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            // Layer 1: Static Cached Floor-Plan Image
            GameObject mapGO = new GameObject("StaticFloorplan");
            mapGO.transform.SetParent(disc.transform, false);
            mapImageRect = mapGO.AddComponent<RectTransform>();
            mapImageRect.anchorMin = new Vector2(0.5f, 0.5f);
            mapImageRect.anchorMax = new Vector2(0.5f, 0.5f);
            RawImage mapRaw = mapGO.AddComponent<RawImage>();
            mapRaw.texture = staticFloorplanTex;
            mapRaw.raycastTarget = false;

            // Layer 2: Independent Live UI Marker Overlays (children of StaticFloorplan so they pan/zoom automatically!)
            markerKaiBottle   = CreateDiamondMarker(mapImageRect, "Marker_KaiBottle",   th.ochre, 15f);
            markerLibraryCart = CreateDiamondMarker(mapImageRect, "Marker_LibraryCart", th.ochre, 15f);
            markerExamDoor    = CreateDiamondMarker(mapImageRect, "Marker_ExamDoor",    th.ochre, 18f);
            markerMirror      = CreateDiamondMarker(mapImageRect, "Marker_Mirror",      th.ochre, 16f);
            markerChair       = CreateDiamondMarker(mapImageRect, "Marker_Chair",       th.lightTeal, 16f);
            teacherMarkerRect = CreateTeacherHeadingMarker(mapImageRect, th, out teacherDotImg, out teacherTickImg);

            // Layer 3: Player Heading Arrow (inside mask, crisp Ivory triangle!)
            GameObject arrowGO = new GameObject("PlayerArrow");
            arrowGO.transform.SetParent(disc.transform, false);
            playerArrowRect = arrowGO.AddComponent<RectTransform>();
            playerArrowRect.anchorMin = new Vector2(0.5f, 0.5f);
            playerArrowRect.anchorMax = new Vector2(0.5f, 0.5f);
            playerArrowRect.sizeDelta = new Vector2(20f, 20f);
            RawImage arrowImg = arrowGO.AddComponent<RawImage>();
            arrowImg.texture = CreateIvoryTriangleArrow(th.ivory, th.ink);
            arrowImg.raycastTarget = false;

            // Double Brass-Gold Circular Bezel Ring (Reference Image #3!)
            GameObject ringGO = new GameObject("BrassGoldDoubleRing");
            ringGO.transform.SetParent(root.transform, false);
            RectTransform ringRt = ringGO.AddComponent<RectTransform>();
            ringRt.anchorMin = new Vector2(0.5f, 1f);
            ringRt.anchorMax = new Vector2(0.5f, 1f);
            ringRt.pivot = new Vector2(0.5f, 1f);
            ringRt.anchoredPosition = Vector2.zero;
            ringRt.sizeDelta = new Vector2(diam + 12f, diam + 12f);
            Image ringImg = ringGO.AddComponent<Image>();
            ringImg.sprite = AcademyUIArt.GetDoubleGoldMinimapRing(256);
            ringImg.raycastTarget = false;

            // North Compass Badge ("N") at 12 o'clock on the Brass Ring!
            GameObject northBadge = new GameObject("NorthCompassBadge");
            northBadge.transform.SetParent(ringGO.transform, false);
            RectTransform nRt = northBadge.AddComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.5f, 1f); nRt.anchorMax = new Vector2(0.5f, 1f);
            nRt.pivot = new Vector2(0.5f, 0.5f);
            nRt.anchoredPosition = new Vector2(0f, 4f);
            nRt.sizeDelta = new Vector2(36f, 28f);
            Image nBg = northBadge.AddComponent<Image>();
            nBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.Navy, AcademyUIArt.BrassGold, 6, 2);
            nBg.type = Image.Type.Sliced;
            nBg.raycastTarget = false;
            GameObject nTxtGO = new GameObject("NTxt");
            nTxtGO.transform.SetParent(northBadge.transform, false);
            RectTransform ntRt = nTxtGO.AddComponent<RectTransform>();
            ntRt.anchorMin = Vector2.zero; ntRt.anchorMax = Vector2.one;
            ntRt.offsetMin = Vector2.zero; ntRt.offsetMax = Vector2.zero;
            Text nTxt = nTxtGO.AddComponent<Text>();
            nTxt.font = th.displayFont; nTxt.text = "N"; nTxt.fontSize = 16; nTxt.fontStyle = FontStyle.Bold;
            nTxt.color = AcademyUIArt.PostItYellow; nTxt.alignment = TextAnchor.MiddleCenter;
            nTxt.raycastTarget = false;

            // Warm Cream Ribbon Room Label overlapping bottom of Brass Ring!
            GameObject pillGO = new GameObject("RoomNameRibbon");
            pillGO.transform.SetParent(root.transform, false);
            RectTransform pRt = pillGO.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0f);
            pRt.anchorMax = new Vector2(0.5f, 0f);
            pRt.pivot = new Vector2(0.5f, 0f);
            pRt.anchoredPosition = new Vector2(0f, 6f);
            pRt.sizeDelta = new Vector2(diam - 36f, 32f);
            Image pillBg = pillGO.AddComponent<Image>();
            pillBg.sprite = AcademyUIArt.GetChamferedPanel(AcademyUIArt.PaperCream, AcademyUIArt.BrassGold, 6, 2);
            pillBg.type = Image.Type.Sliced;
            pillBg.raycastTarget = false;

            GameObject lblGO = new GameObject("RoomName");
            lblGO.transform.SetParent(pillGO.transform, false);
            RectTransform lRt = lblGO.AddComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero; lRt.anchorMax = Vector2.one;
            lRt.offsetMin = Vector2.zero; lRt.offsetMax = Vector2.zero;
            roomNameText = lblGO.AddComponent<Text>();
            roomNameText.font = th.uiFont;
            roomNameText.text = "Corridor";
            roomNameText.fontSize = 16;
            roomNameText.fontStyle = FontStyle.Bold;
            roomNameText.color = AcademyUIArt.InkDark;
            roomNameText.alignment = TextAnchor.MiddleCenter;
            roomNameText.raycastTarget = false;
        }

        private static RectTransform CreateDiamondMarker(Transform parent, string name, Color col, float size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            go.SetActive(false);
            return rt;
        }

        private static RectTransform CreateTeacherHeadingMarker(Transform parent, ExamPanicUITheme th, out Image dotImg, out Image tickImg)
        {
            GameObject root = new GameObject("Marker_Teacher");
            root.transform.SetParent(parent, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(14f, 14f);

            // Compact circular teacher dot
            dotImg = root.AddComponent<Image>();
            dotImg.sprite = CreateCircleSprite(32, Color.white, false);
            dotImg.color = th.sage;
            dotImg.raycastTarget = false;

            // Short crisp heading tick pointing forward (+Y on map = +Z world!)
            GameObject tick = new GameObject("HeadingTick");
            tick.transform.SetParent(root.transform, false);
            RectTransform tRt = tick.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 0.5f);
            tRt.anchorMax = new Vector2(0.5f, 0.5f);
            tRt.anchoredPosition = new Vector2(0f, 11f);
            tRt.sizeDelta = new Vector2(4f, 11f);
            tickImg = tick.AddComponent<Image>();
            tickImg.color = th.sage;
            tickImg.raycastTarget = false;

            root.SetActive(false);
            return rt;
        }

        // ==================== STATIC FLOOR-PLAN TEXTURE (BUILT ONCE!) ====================

        private Texture2D BuildStaticFloorplanTextureOnce()
        {
            ExamPanicUITheme th = ExamPanicUITheme.Current;
            Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color bg   = th.ink;
            Color room = th.WithAlpha(th.teal, 1f);
            Color wall = th.sage;
            Color desk = th.WithAlpha(th.sage, 0.65f);

            Color[] pixels = new Color[TexSize * TexSize];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            void FillWorld(float x0, float x1, float z0, float z1, Color c)
            {
                int px0 = Mathf.Clamp(WorldToPxX(x0), 0, TexSize - 1);
                int px1 = Mathf.Clamp(WorldToPxX(x1), 0, TexSize - 1);
                int pz0 = Mathf.Clamp(WorldToPxZ(z0), 0, TexSize - 1);
                int pz1 = Mathf.Clamp(WorldToPxZ(z1), 0, TexSize - 1);
                for (int y = pz0; y <= pz1; y++)
                    for (int x = px0; x <= px1; x++)
                        pixels[y * TexSize + x] = c;
            }

            void DrawRoom(float x0, float x1, float z0, float z1)
            {
                FillWorld(x0 - 0.20f, x1 + 0.20f, z0 - 0.20f, z1 + 0.20f, wall);
                FillWorld(x0 + 0.14f, x1 - 0.14f, z0 + 0.14f, z1 - 0.14f, room);
            }

            // Verified exact room bounds from SchoolGame.unity!
            DrawRoom(-5.8f,  5.8f, -7.0f,  0.0f);  // Main Lobby
            DrawRoom(-2.2f,  2.2f,  0.0f, 36.0f);  // Main Corridor
            DrawRoom( 2.2f, 10.2f,  0.0f,  8.0f);  // Student Lounge
            DrawRoom(-10.2f,-2.2f,  6.0f, 14.0f);  // Library
            DrawRoom(-10.2f,-2.2f, 14.0f, 20.0f);  // Science Lab
            DrawRoom(-10.2f,-2.2f, 20.0f, 28.0f);  // Teacher's Room
            DrawRoom(-8.7f, -2.2f, 28.0f, 36.0f);  // Washroom
            DrawRoom( 2.2f, 10.2f,  8.0f, 16.0f);  // Class 102
            DrawRoom( 2.2f, 10.2f, 22.0f, 30.0f);  // Principal's Office
            DrawRoom(-6.7f,  6.7f, 36.0f, 47.0f);  // Exam Hall

            // Real doorway gaps at verified door centers!
            FillWorld(-2.0f,  2.0f, -0.35f,  0.35f, room); // Lobby <-> Corridor arch
            FillWorld( 1.9f,  2.5f,  2.5f,   5.5f,  room); // Corridor <-> Student Lounge arch
            FillWorld(-2.5f, -1.9f,  9.3f,  10.7f,  room); // Library door
            FillWorld(-2.5f, -1.9f, 16.3f,  17.7f,  room); // Science Lab door
            FillWorld(-2.5f, -1.9f, 23.3f,  24.7f,  room); // Teacher's Room door
            FillWorld(-2.5f, -1.9f, 31.3f,  32.7f,  room); // Washroom door
            FillWorld( 1.9f,  2.5f, 11.3f,  12.7f,  room); // Class 102 door
            FillWorld( 1.9f,  2.5f, 25.3f,  26.7f,  room); // Principal's Office door
            FillWorld(-1.3f,  1.3f, 35.6f,  36.4f,  room); // Exam Hall double doors

            // Verified 4x3 Exam Hall desk silhouettes + Podium!
            float[] xs = { -4.2f, -1.4f, 1.4f, 4.2f };
            float[] zs = { 42.8f, 40.4f, 38.2f };
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    FillWorld(xs[c] - 0.55f, xs[c] + 0.55f, zs[r] - 0.32f, zs[r] + 0.32f, desk);
            FillWorld(-0.95f, 0.95f, 44.70f, 45.45f, desk); // Invigilator podium

            // Washroom vanity silhouette (South wall)
            FillWorld(-7.0f, -2.8f, 28.20f, 28.90f, desk);

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static int WorldToPxX(float x) => Mathf.RoundToInt(((x - WorldMinX) / (WorldMaxX - WorldMinX)) * (TexSize - 1));
        private static int WorldToPxZ(float z) => Mathf.RoundToInt(((z - WorldMinZ) / (WorldMaxZ - WorldMinZ)) * (TexSize - 1));

        private static Sprite CreateCircleSprite(int s, Color col, bool ringOnly)
        {
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float half = s * 0.5f;
            float outerR = half - 1.5f;
            float innerR = outerR - 2.4f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    float a = ringOnly
                        ? Mathf.Clamp01(outerR - d + 0.8f) * Mathf.Clamp01(d - innerR + 0.8f)
                        : Mathf.Clamp01(outerR - d + 0.8f);
                    tex.SetPixel(x, y, new Color(col.r, col.g, col.b, col.a * a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        private static Texture2D CreateIvoryTriangleArrow(Color fill, Color border)
        {
            int s = 48;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - s * 0.5f) / (s * 0.44f);
                    float ny = (y - s * 0.5f) / (s * 0.44f);
                    bool inside = ny >= -0.72f && ny <= 0.88f &&
                                  Mathf.Abs(nx) <= (0.88f - ny) * 0.50f &&
                                  !(ny < -0.22f && Mathf.Abs(nx) < (-0.22f - ny) * 0.95f);
                    bool edge   = ny >= -0.84f && ny <= 0.98f &&
                                  Mathf.Abs(nx) <= (0.98f - ny) * 0.58f &&
                                  !(ny < -0.34f && Mathf.Abs(nx) < (-0.34f - ny) * 0.95f);
                    tex.SetPixel(x, y, inside ? fill : (edge ? border : Color.clear));
                }
            }
            tex.Apply();
            return tex;
        }

        private static string ResolveRoomName(Vector3 p)
        {
            if (p.z < 0f) return "Lobby";
            if (p.z >= 36f) return "Exam hall";
            if (p.x < -2.2f)
            {
                if (p.z >= 6f && p.z < 14f) return "Library";
                if (p.z >= 14f && p.z < 20f) return "Science lab";
                if (p.z >= 20f && p.z < 28f) return "Teacher's room";
                if (p.z >= 28f && p.z <= 36f) return "Washroom";
            }
            else if (p.x > 2.2f)
            {
                if (p.z >= 0f && p.z < 8f) return "Lounge";
                if (p.z >= 8f && p.z < 16f) return "Class 102";
                if (p.z >= 22f && p.z < 30f) return "Principal";
            }
            return "Corridor";
        }
    }
}
