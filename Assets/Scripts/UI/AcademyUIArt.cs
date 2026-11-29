using System.Collections.Generic;
using UnityEngine;

namespace ExamPanic.UI
{
    /// <summary>
    /// Procedural high-DPI 2D graphic factory matching the Academy Scrapbook + Chamfered Navy & Brass-Gold UI kit:
    /// - Chamfered 9-slice dark navy panels with brass borders (Clock, Objectives, Action Pill, Status Bar)
    /// - Torn notebook paper & sticky-tape patches (Start Title, CTA Ribbon, Dialogue Box)
    /// - Brass paperclip, hand-drawn alarm clock, academy crest ribbon, double brass minimap ring
    /// - Yellow diamond [!] objective billboard icon with comic ticks
    /// - Navy & gold engraved 3D corridor room plaques
    /// All generated textures are cached once for zero per-frame WebGL GC.
    /// </summary>
    public static class AcademyUIArt
    {
        public static readonly Color Navy         = new Color(0.102f, 0.173f, 0.263f, 1f); // #1A2C43
        public static readonly Color NavyDeep     = new Color(0.075f, 0.125f, 0.196f, 1f); // #132032
        public static readonly Color PaperCream   = new Color(0.961f, 0.933f, 0.859f, 1f); // #F5EEDB
        public static readonly Color PostItYellow = new Color(0.961f, 0.812f, 0.345f, 1f); // #F5CF58
        public static readonly Color BrassGold    = new Color(0.831f, 0.686f, 0.353f, 1f); // #D4AF5A
        public static readonly Color InkDark      = new Color(0.082f, 0.141f, 0.220f, 1f); // #152438
        public static readonly Color TealMap      = new Color(0.145f, 0.275f, 0.325f, 1f); // #254653
        public static readonly Color AlertRed     = new Color(0.886f, 0.341f, 0.290f, 1f); // #E2574A

        private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        private static Texture2D cachedDiamondTex;

        public static Sprite GetChamferedPanel(Color fill, Color border, int cut = 14, int borderPx = 3)
        {
            string key = $"chamf_{ColorUtility.ToHtmlStringRGBA(fill)}_{ColorUtility.ToHtmlStringRGBA(border)}_{cut}_{borderPx}";
            if (spriteCache.TryGetValue(key, out Sprite s) && s != null) return s;

            const int sz = 96;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    int dx = Mathf.Min(x, sz - 1 - x);
                    int dy = Mathf.Min(y, sz - 1 - y);
                    int cornerSum = dx + dy;

                    if (cornerSum < cut)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dx < borderPx || dy < borderPx || cornerSum < cut + borderPx + 1)
                    {
                        tex.SetPixel(x, y, border);
                    }
                    else
                    {
                        tex.SetPixel(x, y, fill);
                    }
                }
            }
            tex.Apply();
            int pad = cut + borderPx + 2;
            s = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
            spriteCache[key] = s;
            return s;
        }

        public static Sprite GetRoundedPill(Color fill, Color border, int radius = 22, int borderPx = 2)
        {
            string key = $"pill_{ColorUtility.ToHtmlStringRGBA(fill)}_{ColorUtility.ToHtmlStringRGBA(border)}_{radius}_{borderPx}";
            if (spriteCache.TryGetValue(key, out Sprite s) && s != null) return s;

            const int sz = 64;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            float r = Mathf.Min(radius, sz * 0.45f);
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, sz - r);
                    float cy = Mathf.Clamp(y + 0.5f, r, sz - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    if (d > r + 0.5f) tex.SetPixel(x, y, Color.clear);
                    else if (d > r - borderPx) tex.SetPixel(x, y, border);
                    else tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply();
            int pad = Mathf.CeilToInt(r) + 2;
            s = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
            spriteCache[key] = s;
            return s;
        }

        public static Sprite GetTornPaper(Color fill, Color edgeShade, int seed = 11)
        {
            string key = $"torn_{ColorUtility.ToHtmlStringRGBA(fill)}_{seed}";
            if (spriteCache.TryGetValue(key, out Sprite s) && s != null) return s;

            const int w = 256, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float leftJagged  = 7f + Mathf.Sin(ny * 28f + seed) * 3.5f + Mathf.Cos(ny * 61f) * 1.8f;
                float rightJagged = w - 8f - Mathf.Sin(ny * 32f + seed * 2) * 3.8f - Mathf.Cos(ny * 54f) * 1.6f;

                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float botJagged = 5f + Mathf.Sin(nx * 36f + seed * 3) * 2.4f;
                    float topJagged = h - 6f - Mathf.Cos(nx * 40f + seed) * 2.4f;

                    bool inside = x >= leftJagged && x <= rightJagged && y >= botJagged && y <= topJagged;
                    if (!inside)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        bool nearEdge = x < leftJagged + 2.5f || x > rightJagged - 2.5f || y < botJagged + 2.5f || y > topJagged - 2.5f;
                        // Subtle paper grain
                        float grain = (Mathf.PerlinNoise(x * 0.14f + seed, y * 0.14f) - 0.5f) * 0.03f;
                        Color c = nearEdge ? edgeShade : new Color(fill.r + grain, fill.g + grain, fill.b + grain, fill.a);
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            spriteCache[key] = s;
            return s;
        }

        public static Sprite GetPaperclipSprite()
        {
            const string key = "icon_paperclip";
            if (spriteCache.TryGetValue(key, out Sprite s) && s != null) return s;

            const int w = 64, h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, Color.clear);

            void DrawLoop(float x0, float x1, float y0, float y1, float thick, Color col)
            {
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float cx = (x0 + x1) * 0.5f;
                        float rx = (x1 - x0) * 0.5f;
                        float dx = Mathf.Abs(x - cx);
                        bool onSide = (y >= y0 + rx && y <= y1 - rx) && Mathf.Abs(dx - rx) <= thick;
                        float dTop = Vector2.Distance(new Vector2(x, y), new Vector2(cx, y1 - rx));
                        float dBot = Vector2.Distance(new Vector2(x, y), new Vector2(cx, y0 + rx));
                        bool onArc = (y >= y1 - rx && Mathf.Abs(dTop - rx) <= thick) ||
                                     (y <= y0 + rx && Mathf.Abs(dBot - rx) <= thick);
                        if (onSide || onArc) tex.SetPixel(x, y, col);
                    }
                }
            }

            DrawLoop(14, 50, 10, 86, 3.6f, InkDark);
            DrawLoop(15, 49, 11, 85, 2.2f, BrassGold);
            DrawLoop(23, 41, 22, 74, 2.0f, PostItYellow);

            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            spriteCache[key] = s;
            return s;
        }

        public static Sprite GetDoubleGoldMinimapRing(int s = 256)
        {
            const string key = "minimap_gold_ring";
            if (spriteCache.TryGetValue(key, out Sprite sp) && sp != null) return sp;

            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float half = s * 0.5f;
            float rOuter = half - 2f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    Color c = Color.clear;
                    if (d <= rOuter && d >= rOuter - 5.5f) c = BrassGold;
                    else if (d < rOuter - 5.5f && d >= rOuter - 10.5f) c = NavyDeep;
                    else if (d < rOuter - 10.5f && d >= rOuter - 13.0f) c = PostItYellow;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
            spriteCache[key] = sp;
            return sp;
        }

        /// <summary>
        /// Image 5 Reference: Crisp Yellow Diamond [!] Badge with Dark Navy Border & 4 Radiating Comic Ticks!
        /// </summary>
        public static Texture2D GetObjectiveDiamondTexture()
        {
            if (cachedDiamondTex != null) return cachedDiamondTex;

            const int s = 256;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - half) / half; // -1..1
                    float ny = (y - half) / half; // -1..1
                    float man = Mathf.Abs(nx) + Mathf.Abs(ny);
                    Color c = Color.clear;

                    // Outer rounded yellow diamond border
                    if (man <= 0.66f)
                    {
                        c = PostItYellow;
                        // Dark navy inner outline frame
                        if (man <= 0.58f && man >= 0.49f)
                            c = InkDark;
                        else if (man < 0.49f)
                            c = PostItYellow;
                    }

                    // Bold exclamation mark (!) inside diamond
                    bool bar = Mathf.Abs(nx) <= 0.065f && ny >= -0.05f && ny <= 0.30f;
                    bool dot = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, -0.21f)) <= 0.072f;
                    if (bar || dot) c = InkDark;

                    // 4 crisp comic radiating tick marks outside diamond (left, right, upper-left, upper-right)
                    bool tickL  = nx >= -0.94f && nx <= -0.74f && Mathf.Abs(ny) <= 0.042f;
                    bool tickR  = nx >=  0.74f && nx <=  0.94f && Mathf.Abs(ny) <= 0.042f;
                    float diagUL = Mathf.Abs(ny - (-nx)) * 0.707f;
                    float distUL = Mathf.Sqrt(nx * nx + ny * ny);
                    bool tickUL = nx < -0.35f && ny > 0.35f && diagUL <= 0.042f && distUL >= 0.68f && distUL <= 0.90f;
                    float diagUR = Mathf.Abs(ny - nx) * 0.707f;
                    bool tickUR = nx > 0.35f && ny > 0.35f && diagUR <= 0.042f && distUL >= 0.68f && distUL <= 0.90f;

                    if (tickL || tickR || tickUL || tickUR) c = PostItYellow;

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            cachedDiamondTex = tex;
            return tex;
        }

        /// <summary>
        /// Image 4 Reference: Engraved Navy & Brass-Gold Chamfered Room Plaque with Gold Book Emblem!
        /// </summary>
        public static Texture2D CreateRoomPlaqueTexture(string roomTitle)
        {
            const int w = 512, h = 160;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool rightCut = (w - 1 - x) + (h - 1 - y) < 22;
                    bool outerBorder = x < 9 || x >= w - 9 || y < 9 || y >= h - 9 || ((w - 1 - x) + (h - 1 - y) < 31);
                    bool innerLine   = (x >= 16 && x <= w - 16 && (y == 16 || y == 17 || y == h - 17 || y == h - 18)) ||
                                       (y >= 16 && y <= h - 16 && (x == 16 || x == 17 || x == w - 17 || x == w - 18));
                    bool divider     = x >= 122 && x <= 125 && y >= 32 && y <= h - 32;

                    if (rightCut) tex.SetPixel(x, y, NavyDeep);
                    else if (outerBorder) tex.SetPixel(x, y, BrassGold);
                    else if (innerLine || divider) tex.SetPixel(x, y, new Color(BrassGold.r, BrassGold.g, BrassGold.b, 0.78f));
                    else
                    {
                        float grad = Mathf.Lerp(0.92f, 1.08f, y / (float)h);
                        tex.SetPixel(x, y, new Color(Navy.r * grad, Navy.g * grad, Navy.b * grad, 1f));
                    }
                }
            }

            // Engraved Gold Open-Book + Laurel Crest on left (centered around x=68, y=80)
            for (int y = 42; y <= 118; y++)
            {
                for (int x = 32; x <= 104; x++)
                {
                    float dx = (x - 68f) / 34f;
                    float dy = (y - 80f) / 34f;
                    // Open book pages
                    bool bookL = dx >= -0.48f && dx <= -0.05f && dy >= -0.22f && dy <= 0.34f;
                    bool bookR = dx >=  0.05f && dx <=  0.48f && dy >= -0.22f && dy <= 0.34f;
                    // Laurel wreath arc around book
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    bool wreath = r >= 0.68f && r <= 0.86f && dy <= 0.55f && !(Mathf.Abs(dx) < 0.16f && dy > 0.3f);
                    if (bookL || bookR || wreath)
                        tex.SetPixel(x, y, BrassGold);
                }
            }

            tex.Apply();
            return tex;
        }

        // ==================== v6 WEBGL-SAFE SPRITE & PORTRAIT LOADER ====================

        public static Sprite LoadResourceSprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            string key = "res_" + resourcePath;
            if (spriteCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(resourcePath);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Bilinear;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
            }

            if (sp != null) spriteCache[key] = sp;
            return sp;
        }

        public static Sprite GetOfficialLogoSprite()  => LoadResourceSprite("UI/Brand/Logo_ExamPanic");
        public static Sprite GetWestwoodCrestSprite() => LoadResourceSprite("UI/Brand/Crest_Westwood");
        public static Sprite GetNoticeIconSprite()    => LoadResourceSprite("UI/Brand/Icon_Notice");
        public static Sprite GetWarningIconSprite()   => LoadResourceSprite("UI/Brand/Icon_Warning");
        public static Sprite GetBookIconSprite()      => LoadResourceSprite("UI/Brand/Icon_Book");
        public static Sprite GetMinigameSprite(string spriteName) => LoadResourceSprite("UI/Minigames/" + spriteName);

        public static bool IsWarningSpeaker(string speaker)
        {
            string up = (speaker ?? "").ToUpperInvariant();
            return up.Contains("WARNING") || up.Contains("INVIGILATOR") || up.Contains("STERLING") ||
                   up.Contains("CHLOE") || up.Contains("PRINCIPAL") || up.Contains("HALE") ||
                   up.Contains("SPOT") || up.Contains("CAUGHT");
        }

        public static Sprite GetSpeakerPortraitSprite(string speaker)
        {
            string up = (speaker ?? "").ToUpperInvariant();
            if (up.Contains("TESSA") || up.Contains("CLASSMATE")) return LoadResourceSprite("UI/Portraits/Portrait_Tessa");
            if (up.Contains("PRINCIPAL") || up.Contains("HALE") || up.Contains("SOPHIE")) return LoadResourceSprite("UI/Portraits/Portrait_Principal");
            if (up.Contains("STERLING") || up.Contains("INVIGILATOR") || up.Contains("PROCTOR") || up.Contains("LEO") || up.Contains("SAM")) return LoadResourceSprite("UI/Portraits/Portrait_Sterling");
            if (up.Contains("CHLOE") || up.Contains("MINA") || up.Contains("ZOE")) return LoadResourceSprite("UI/Portraits/Portrait_Chloe");
            if (up.Contains("MAYA") || up.Contains("HANA")) return LoadResourceSprite("UI/Portraits/Portrait_Maya");
            if (up.Contains("KAI") || up.Contains("MARCUS") || up.Contains("LIAM") || up.Contains("NOAH")) return LoadResourceSprite("UI/Portraits/Portrait_Kai");
            if (up.Contains("NAIR") || up.Contains("NADIA")) return LoadResourceSprite("UI/Portraits/Portrait_Nair");
            if (up.Contains("YUKI")) return LoadResourceSprite("UI/Portraits/Portrait_Yuki");
            if (up.Contains("SATO") || up.Contains("RINA") || up.Contains("DEV")) return LoadResourceSprite("UI/Portraits/Portrait_Sato");
            if (up.Contains("MERCER") || up.Contains("EVA") || up.Contains("VANCE")) return LoadResourceSprite("UI/Portraits/Portrait_Mercer");
            if (up.Contains("MOCHI")) return LoadResourceSprite("UI/Portraits/Portrait_Mochi");
            if (up.Contains("SHADOW")) return LoadResourceSprite("UI/Portraits/Portrait_Shadow");
            if (up.Contains("BARNABY")) return LoadResourceSprite("UI/Portraits/Portrait_Barnaby");
            if (up.Contains("WARNING") || up.Contains("SPOT") || up.Contains("ALERT") || up.Contains("HEIST")) return GetWarningIconSprite();
            if (up.Contains("NOTICE") || up.Contains("SLIP") || up.Contains("LOUNGE") || up.Contains("BOARD") || up.Contains("CHIME") || up.Contains("TROPHY") || up.Contains("CLOCK")) return GetNoticeIconSprite();
            if (up.Contains("YOU")) return LoadResourceSprite("UI/Portraits/Portrait_You");
            return LoadResourceSprite("UI/Portraits/Portrait_You") ?? GetWestwoodCrestSprite();
        }
    }
}
