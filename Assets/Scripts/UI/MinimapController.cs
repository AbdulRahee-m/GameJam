using UnityEngine;
using UnityEngine.UI;
using ExamPanic.Gameplay;

namespace ExamPanic.UI
{
    /// <summary>
    /// Sleek Circular Tactical Schematic Minimap matching the reference radar aesthetic:
    /// Dark circular mask, crisp thin white ring, top N ▲ compass, clean flat grey/white vector floorplan,
    /// live rotating cyan chevron arrow, color-coded POI markers, and rounded room-name pill underneath.
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        [Header("Target & Scale")]
        public Transform playerTarget;
        public float pixelsPerMeter = 12f; // zoom level of the schematic inside the circle

        // World bounds covered by the 1024x1024 schematic texture
        private const float WorldMinX = -16f;
        private const float WorldMaxX =  16f;
        private const float WorldMinZ = -10f;
        private const float WorldMaxZ =  50f;
        private const int TexSize = 1024;

        private RectTransform mapImageRect;
        private RectTransform playerArrowRect;
        private Text roomNameText;
        private Texture2D schematicTex;

        private void Start()
        {
            if (playerTarget == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) playerTarget = p.transform;
            }

            schematicTex = BuildArchitecturalSchematicTexture();
            BuildCircularRadarUI();

            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged += RebuildSchematicMarkers;
            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.OnPhaseChanged += HandlePhaseChanged;
                GameFlowManager.Instance.OnExamSubstateChanged += _ => HandlePhaseChanged(GameFlowManager.Instance.CurrentPhase);
                HandlePhaseChanged(GameFlowManager.Instance.CurrentPhase);
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            bool awayInWashroom = phase == GamePhase.ExamPhase &&
                (GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.AwayInWashroom ||
                 GameFlowManager.Instance.CurrentExamSubstate == ExamSubstate.ReturningToSeat);
            bool show = phase == GamePhase.PrepPhase || phase == GamePhase.BellRush || awayInWashroom;
            if (transform.childCount > 0)
                transform.GetChild(0).gameObject.SetActive(show);
            if (show) RebuildSchematicMarkers();
        }

        private void RebuildSchematicMarkers()
        {
            if (schematicTex != null) Destroy(schematicTex);
            schematicTex = BuildArchitecturalSchematicTexture();
            if (mapImageRect != null)
            {
                RawImage raw = mapImageRect.GetComponent<RawImage>();
                if (raw != null) raw.texture = schematicTex;
            }
        }

        private void LateUpdate()
        {
            if (playerTarget == null) return;

            Vector3 pos = playerTarget.position;

            // Pan schematic smoothly so the player's exact world position sits dead-center inside the circle!
            if (mapImageRect != null)
            {
                float worldW = WorldMaxX - WorldMinX;
                float worldH = WorldMaxZ - WorldMinZ;
                float normX = (pos.x - WorldMinX) / worldW; // 0..1
                float normZ = (pos.z - WorldMinZ) / worldH; // 0..1

                float mapUiW = worldW * pixelsPerMeter;
                float mapUiH = worldH * pixelsPerMeter;
                mapImageRect.sizeDelta = new Vector2(mapUiW, mapUiH);
                mapImageRect.anchoredPosition = new Vector2(
                    (0.5f - normX) * mapUiW,
                    (0.5f - normZ) * mapUiH
                );
            }

            if (playerArrowRect != null)
            {
                float yaw = playerTarget.eulerAngles.y;
                playerArrowRect.localRotation = Quaternion.Euler(0f, 0f, -yaw);
            }

            if (roomNameText != null)
                roomNameText.text = ResolveRoomName(pos);
        }

        private void OnDestroy()
        {
            if (CheatInventory.Instance != null)
                CheatInventory.Instance.OnInventoryChanged -= RebuildSchematicMarkers;
            if (GameFlowManager.Instance != null)
                GameFlowManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
            if (schematicTex != null) Destroy(schematicTex);
        }

        // ---------------- UI CONSTRUCTION (1:1 REFERENCE MATCH) ----------------

        private void BuildCircularRadarUI()
        {
            Font font = Resources.Load<Font>("Fonts/UI_InterSemiBold");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject canvasGO = new GameObject("Minimap_Canvas");
            canvasGO.transform.SetParent(transform, false);
            Canvas c = canvasGO.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 10;

            CanvasScaler cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;

            // Root container anchored cleanly at Bottom-Right
            GameObject root = new GameObject("CircularMinimap_Root");
            root.transform.SetParent(canvasGO.transform, false);
            RectTransform rRt = root.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(1f, 0f);
            rRt.anchorMax = new Vector2(1f, 0f);
            rRt.pivot = new Vector2(1f, 0f);
            rRt.anchoredPosition = new Vector2(-34f, 26f);
            rRt.sizeDelta = new Vector2(246f, 296f);

            // Circular Radar Disc Container (230 x 230)
            GameObject disc = new GameObject("RadarDisc_Mask");
            disc.transform.SetParent(root.transform, false);
            RectTransform dRt = disc.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 1f);
            dRt.anchorMax = new Vector2(0.5f, 1f);
            dRt.pivot = new Vector2(0.5f, 1f);
            dRt.anchoredPosition = new Vector2(0f, -22f);
            dRt.sizeDelta = new Vector2(228f, 228f);

            Image maskImg = disc.AddComponent<Image>();
            maskImg.sprite = CreateCircleSprite(256, new Color(0.055f, 0.072f, 0.095f, 0.96f), false);
            Mask mask = disc.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            // Scrolling Vector Schematic inside Circular Mask
            GameObject mapGO = new GameObject("SchematicMap");
            mapGO.transform.SetParent(disc.transform, false);
            mapImageRect = mapGO.AddComponent<RectTransform>();
            mapImageRect.anchorMin = new Vector2(0.5f, 0.5f);
            mapImageRect.anchorMax = new Vector2(0.5f, 0.5f);
            RawImage mapRaw = mapGO.AddComponent<RawImage>();
            mapRaw.texture = schematicTex;
            mapRaw.raycastTarget = false;

            // Crisp Thin White Circular Outer Ring Border (on top of masked schematic!)
            GameObject ringGO = new GameObject("WhiteRingBorder");
            ringGO.transform.SetParent(root.transform, false);
            RectTransform ringRt = ringGO.AddComponent<RectTransform>();
            ringRt.anchorMin = new Vector2(0.5f, 1f);
            ringRt.anchorMax = new Vector2(0.5f, 1f);
            ringRt.pivot = new Vector2(0.5f, 1f);
            ringRt.anchoredPosition = new Vector2(0f, -20f);
            ringRt.sizeDelta = new Vector2(232f, 232f);
            Image ringImg = ringGO.AddComponent<Image>();
            ringImg.sprite = CreateCircleSprite(256, Color.white, true);
            ringImg.raycastTarget = false;

            // North 'N' + Upward Triangle perched cleanly at 12 o'clock on the white ring!
            GameObject triGO = new GameObject("NorthTriangle");
            triGO.transform.SetParent(root.transform, false);
            RectTransform triRt = triGO.AddComponent<RectTransform>();
            triRt.anchorMin = new Vector2(0.5f, 1f);
            triRt.anchorMax = new Vector2(0.5f, 1f);
            triRt.anchoredPosition = new Vector2(0f, -22f);
            triRt.sizeDelta = new Vector2(18f, 14f);
            RawImage triImg = triGO.AddComponent<RawImage>();
            triImg.texture = CreateNorthTriangleTexture();
            triImg.raycastTarget = false;

            GameObject nTxtGO = new GameObject("NorthLabel");
            nTxtGO.transform.SetParent(root.transform, false);
            RectTransform ntRt = nTxtGO.AddComponent<RectTransform>();
            ntRt.anchorMin = new Vector2(0.5f, 1f);
            ntRt.anchorMax = new Vector2(0.5f, 1f);
            ntRt.anchoredPosition = new Vector2(0f, -6f);
            ntRt.sizeDelta = new Vector2(30f, 22f);
            Text nTxt = nTxtGO.AddComponent<Text>();
            nTxt.font = font;
            nTxt.text = "N";
            nTxt.fontSize = 18;
            nTxt.fontStyle = FontStyle.Bold;
            nTxt.color = Color.white;
            nTxt.alignment = TextAnchor.MiddleCenter;
            nTxt.raycastTarget = false;

            // Center Cyan-Blue Directional Player Chevron with Crisp White Outline!
            GameObject arrowGO = new GameObject("PlayerChevron");
            arrowGO.transform.SetParent(root.transform, false);
            playerArrowRect = arrowGO.AddComponent<RectTransform>();
            playerArrowRect.anchorMin = new Vector2(0.5f, 1f);
            playerArrowRect.anchorMax = new Vector2(0.5f, 1f);
            playerArrowRect.anchoredPosition = new Vector2(0f, -136f);
            playerArrowRect.sizeDelta = new Vector2(24f, 24f);
            RawImage arrowImg = arrowGO.AddComponent<RawImage>();
            arrowImg.texture = CreateChevronTexture();
            arrowImg.raycastTarget = false;

            // Sleek Dark Rounded-Border Pill Underneath for Live Room Name!
            GameObject pillGO = new GameObject("RoomNamePill");
            pillGO.transform.SetParent(root.transform, false);
            RectTransform pRt = pillGO.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0f);
            pRt.anchorMax = new Vector2(0.5f, 0f);
            pRt.pivot = new Vector2(0.5f, 0f);
            pRt.anchoredPosition = new Vector2(0f, 0f);
            pRt.sizeDelta = new Vector2(204f, 34f);
            Image pillImg = pillGO.AddComponent<Image>();
            pillImg.sprite = CreateRoundedPillSprite(256, 48, new Color(0.08f, 0.10f, 0.13f, 0.92f), new Color(0.42f, 0.46f, 0.52f, 0.85f));
            pillImg.raycastTarget = false;

            GameObject rTxtGO = new GameObject("RoomLabel");
            rTxtGO.transform.SetParent(pillGO.transform, false);
            RectTransform rtTxt = rTxtGO.AddComponent<RectTransform>();
            rtTxt.anchorMin = Vector2.zero; rtTxt.anchorMax = Vector2.one;
            rtTxt.offsetMin = Vector2.zero; rtTxt.offsetMax = Vector2.zero;
            roomNameText = rTxtGO.AddComponent<Text>();
            roomNameText.font = font;
            roomNameText.text = "MAIN CORRIDOR";
            roomNameText.fontSize = 15;
            roomNameText.fontStyle = FontStyle.Bold;
            roomNameText.color = new Color(0.95f, 0.96f, 0.98f);
            roomNameText.alignment = TextAnchor.MiddleCenter;
            roomNameText.raycastTarget = false;
        }

        // ---------------- VECTOR ARCHITECTURAL SCHEMATIC GENERATOR ----------------

        private Texture2D BuildArchitecturalSchematicTexture()
        {
            Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color bg    = new Color(0.055f, 0.072f, 0.095f, 1f);
            Color room  = new Color(0.28f,  0.31f,  0.35f,  1f);
            Color wall  = new Color(0.97f,  0.98f,  1.00f,  1f);
            Color doorG = new Color(0.24f,  0.27f,  0.31f,  1f);

            Color[] pixels = new Color[TexSize * TexSize];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            void FillRectWorld(float x0, float x1, float z0, float z1, Color c)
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
                // White outer border + slate-grey room interior!
                FillRectWorld(x0 - 0.18f, x1 + 0.18f, z0 - 0.18f, z1 + 0.18f, wall);
                FillRectWorld(x0 + 0.12f, x1 - 0.12f, z0 + 0.12f, z1 - 0.12f, room);
            }

            // Draw all 10 school wing rooms cleanly!
            DrawRoom(-5.8f,  5.8f, -7.0f,  0.0f);  // Main Lobby
            DrawRoom(-2.2f,  2.2f,  0.0f, 36.0f);  // Main Corridor
            DrawRoom( 2.2f, 10.2f,  0.0f,  8.0f);  // Student Lounge
            DrawRoom(-10.2f,-2.2f,  6.0f, 14.0f);  // Library
            DrawRoom(-10.2f,-2.2f, 14.0f, 20.0f);  // Science Lab
            DrawRoom(-10.2f,-2.2f, 20.0f, 28.0f);  // Teacher's Room
            DrawRoom(-8.7f, -2.2f, 28.0f, 36.0f);  // Washroom
            DrawRoom( 2.2f, 10.2f,  8.0f, 16.0f);  // Classroom 102
            DrawRoom( 2.2f, 10.2f, 22.0f, 30.0f);  // Principal's Office
            DrawRoom(-6.7f,  6.7f, 36.0f, 47.0f);  // Exam Hall

            // Cut crisp doorway openings & wide archways through the white walls!
            FillRectWorld(-2.0f,  2.0f, -0.30f,  0.30f, room);   // Lobby -> Corridor open arch
            FillRectWorld( 1.9f,  2.5f,  2.5f,   5.5f,  room);   // Corridor -> Student Lounge open arch
            FillRectWorld(-2.5f, -1.9f,  9.3f,  10.7f,  doorG);  // Library Door
            FillRectWorld(-2.5f, -1.9f, 16.3f,  17.7f,  doorG);  // Science Lab Door
            FillRectWorld(-2.5f, -1.9f, 23.3f,  24.7f,  doorG);  // Teacher's Room Door
            FillRectWorld(-2.5f, -1.9f, 31.3f,  32.7f,  doorG);  // Washroom Door
            FillRectWorld( 1.9f,  2.5f, 11.3f,  12.7f,  doorG);  // Classroom 102 Door
            FillRectWorld( 1.9f,  2.5f, 25.3f,  26.7f,  doorG);  // Principal's Office Door
            FillRectWorld(-1.3f,  1.3f, 35.7f,  36.3f,  doorG);  // Exam Hall Double Doors

            // Show ONLY enabled School Run favors (Class 102 Kai Bottle + Library Cart) OR Washroom Mirror beacon during 30s Pass!
            CheatInventory inv = CheatInventory.Instance;
            Color gold = new Color(0.98f, 0.82f, 0.16f, 1f);
            Color done = new Color(0.32f, 0.88f, 0.45f, 1f);
            GamePhase curPhase = GameFlowManager.Instance != null ? GameFlowManager.Instance.CurrentPhase : GamePhase.PrepPhase;
            bool bellRang = curPhase == GamePhase.BellRush;
            bool awayPass = curPhase == GamePhase.ExamPhase;

            if (awayPass)
            {
                // Highlight Washroom Mirror 2 in bright cyan & Assigned Chair in emerald!
                DrawDiamond(pixels, -4.9f, 28.6f, 13, new Color(0.28f, 0.88f, 1f, 1f));
                DrawCircleDot(pixels, -1.4f, 40.4f, 12, done);
            }
            else
            {
                DrawDiamond(pixels,  6.4f, 12.1f, 11, (inv != null && inv.Has(CheatTool.Class102WaterBottle)) ? done : gold); // Class 102 Kai
                DrawDiamond(pixels, -6.2f, 10.9f, 11, (inv != null && inv.Has(CheatTool.LibraryRippedPage))   ? done : gold); // Library Cart
                DrawCircleDot(pixels, 0.0f, 41.5f, bellRang ? 15 : 9, bellRang ? new Color(0.20f, 1f, 0.42f, 1f) : new Color(0.92f, 0.34f, 0.32f, 1f));
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private void DrawCircleDot(Color[] pixels, float wx, float wz, int r, Color col)
        {
            int cx = WorldToPxX(wx);
            int cz = WorldToPxZ(wz);
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy <= r * r)
                        SetPxSafe(pixels, cx + dx, cz + dy, col);
        }

        private void DrawDiamond(Color[] pixels, float wx, float wz, int r, Color col)
        {
            int cx = WorldToPxX(wx);
            int cz = WorldToPxZ(wz);
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) <= r)
                        SetPxSafe(pixels, cx + dx, cz + dy, col);
        }

        private void SetPxSafe(Color[] pixels, int x, int y, Color c)
        {
            if (x >= 0 && x < TexSize && y >= 0 && y < TexSize)
                pixels[y * TexSize + x] = c;
        }

        private int WorldToPxX(float x) => Mathf.RoundToInt(((x - WorldMinX) / (WorldMaxX - WorldMinX)) * (TexSize - 1));
        private int WorldToPxZ(float z) => Mathf.RoundToInt(((z - WorldMinZ) / (WorldMaxZ - WorldMinZ)) * (TexSize - 1));

        // ---------------- CRISP PROCEDURAL RADAR SPRITES ----------------

        private Sprite CreateCircleSprite(int s, Color col, bool ringOnly)
        {
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float half = s * 0.5f;
            float outerR = half - 1.5f;
            float innerR = outerR - 3.2f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    float a;
                    if (ringOnly)
                        a = Mathf.Clamp01(outerR - d + 0.8f) * Mathf.Clamp01(d - innerR + 0.8f);
                    else
                        a = Mathf.Clamp01(outerR - d + 0.8f);
                    tex.SetPixel(x, y, new Color(col.r, col.g, col.b, col.a * a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        private Sprite CreateRoundedPillSprite(int w, int h, Color fill, Color border)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float r = h * 0.48f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, w - r);
                    float cy = h * 0.5f;
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    if (d > r) tex.SetPixel(x, y, Color.clear);
                    else if (d > r - 2.2f) tex.SetPixel(x, y, border);
                    else tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        private Texture2D CreateNorthTriangleTexture()
        {
            int w = 32, h = 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1); // 0 bottom, 1 tip
                float halfW = (1f - ny) * (w * 0.45f);
                for (int x = 0; x < w; x++)
                {
                    bool inside = Mathf.Abs(x - w * 0.5f) <= halfW;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private Texture2D CreateChevronTexture()
        {
            int s = 48;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color fill   = new Color(0.14f, 0.68f, 1.0f, 1f);
            Color border = Color.white;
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

        private string ResolveRoomName(Vector3 p)
        {
            if (p.z < 0f) return "MAIN LOBBY";
            if (p.z >= 36f) return "EXAM HALL";
            if (p.x < -2.2f)
            {
                if (p.z >= 6f && p.z < 14f) return "LIBRARY";
                if (p.z >= 14f && p.z < 20f) return "SCIENCE LAB";
                if (p.z >= 20f && p.z < 28f) return "TEACHER'S ROOM";
                if (p.z >= 28f && p.z <= 36f) return "WASHROOM";
            }
            else if (p.x > 2.2f)
            {
                if (p.z >= 0f && p.z < 8f) return "STUDENT LOUNGE";
                if (p.z >= 8f && p.z < 16f) return "CLASSROOM 102";
                if (p.z >= 22f && p.z < 30f) return "PRINCIPAL'S OFFICE";
            }
            return "MAIN CORRIDOR";
        }
    }
}
