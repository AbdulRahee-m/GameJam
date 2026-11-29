using System.Collections.Generic;
using UnityEngine;

namespace ExamPanic.UI
{
    /// <summary>
    /// Westwood Atelier UI Art Factory (v9):
    /// Clean, tactile stationery & frosted ink glass components:
    /// - Anti-aliased SDF rounded cards with crisp 1px hairline borders (ZERO jagged torn-paper noise or chunky 45° gold chamfers!)
    /// - Strict 60/30/10 palette: Alabaster (#FAF7F0), Ink Slate (#18202E), Warm Amber (#E5A93B), Sage (#2D8A61), Crimson (#D94B43)
    /// - Tactile matte keycap badges ([E], [Space], [P], [R]), subtle top-accent dialogue cards, and sleek circular minimap ring
    /// - Cached once for zero per-frame WebGL GC.
    /// </summary>
    public static class AcademyUIArt
    {
        public static readonly Color Navy           = new Color(0.094f, 0.125f, 0.180f, 1f); // #18202E Refined Ink Slate
        public static readonly Color NavyDeep       = new Color(0.063f, 0.086f, 0.133f, 1f); // #101622 Deep Atelier Slate
        public static readonly Color FrostedSlate   = new Color(0.086f, 0.114f, 0.165f, 0.88f); // Translucent Frosted HUD
        public static readonly Color PaperCream     = new Color(0.980f, 0.969f, 0.941f, 1f); // #FAF7F0 Warm Alabaster
        public static readonly Color PaperMuted     = new Color(0.945f, 0.925f, 0.886f, 1f); // #F1ECE2 Soft Stationery
        public static readonly Color Hairline       = new Color(0.867f, 0.835f, 0.780f, 1f); // #DDD5C7 Crisp 1px Paper Hairline
        public static readonly Color HairlineDark   = new Color(1.000f, 1.000f, 1.000f, 0.14f); // Subtle HUD Glass Edge
        public static readonly Color PostItYellow   = new Color(0.898f, 0.663f, 0.231f, 1f); // #E5A93B Refined Warm Amber
        public static readonly Color BrassGold      = new Color(0.847f, 0.808f, 0.745f, 1f); // #D8CEBE Subtle Warm Neutral Border
        public static readonly Color InkDark        = new Color(0.094f, 0.125f, 0.173f, 1f); // #18202C Primary Editorial Ink
        public static readonly Color MutedSlate     = new Color(0.388f, 0.427f, 0.494f, 1f); // #636D7E Secondary Copy
        public static readonly Color TealMap        = new Color(0.129f, 0.212f, 0.290f, 1f); // #21364A Refined Map Floor
        public static readonly Color SageGreen      = new Color(0.176f, 0.541f, 0.380f, 1f); // #2D8A61 Completion / Confirmed
        public static readonly Color AlertRed       = new Color(0.851f, 0.294f, 0.263f, 1f); // #D94B43 Crimson Warning / Seal
        public static readonly Color EvilDarkBg     = new Color(0.082f, 0.047f, 0.071f, 0.97f); // Pitch-Dark Crimson Blackout Card

        private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        private static Texture2D cachedDiamondTex;

        /// <summary>
        /// Silky anti-aliased SDF rounded card with crisp hairline border (9-slice ready).
        /// </summary>
        public static Sprite GetRoundedCard(Color fill, Color border, int radius = 14, int borderPx = 2)
        {
            radius = Mathf.Clamp(radius, 4, 24);
            borderPx = Mathf.Clamp(borderPx, 0, 4);
            string key = $"rcard_{ColorUtility.ToHtmlStringRGBA(fill)}_{ColorUtility.ToHtmlStringRGBA(border)}_{radius}_{borderPx}";
            if (spriteCache.TryGetValue(key, out Sprite s) && s != null) return s;

            const int sz = 96;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float half = sz * 0.5f;
            float r = Mathf.Min(radius, half - 4f);
            float innerHalf = half - r - 1f;

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - half) - innerHalf;
                    float py = Mathf.Abs((y + 0.5f) - half) - innerHalf;
                    float qx = Mathf.Max(px, 0f);
                    float qy = Mathf.Max(py, 0f);
                    float sd = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(px, py), 0f) - r;

                    float outerAlpha = Mathf.Clamp01(0.5f - sd);
                    if (outerAlpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    if (borderPx > 0)
                    {
                        float innerAlpha = Mathf.Clamp01(0.5f - (sd + borderPx));
                        Color col = Color.Lerp(border, fill, innerAlpha);
                        col.a = Mathf.Lerp(border.a, fill.a, innerAlpha) * outerAlpha;
                        tex.SetPixel(x, y, col);
                    }
                    else
                    {
                        tex.SetPixel(x, y, new Color(fill.r, fill.g, fill.b, fill.a * outerAlpha));
                    }
                }
            }
            tex.Apply();
            int pad = Mathf.CeilToInt(r) + borderPx + 2;
            s = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
            spriteCache[key] = s;
            return s;
        }

        /// <summary>
        /// Tactile matte Alabaster keycap badge sprite with subtle 2px bottom bevel shadow!
        /// </summary>
        public static Sprite GetKeycapSprite()
        {
            const string key = "atelier_keycap";
            if (spriteCache.TryGetValue(key, out Sprite s) && s != null) return s;

            const int sz = 64;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float half = sz * 0.5f;
            float r = 10f;
            float innerHalf = half - r - 1f;
            Color topCol = PaperCream;
            Color bevelCol = new Color(0.76f, 0.73f, 0.66f, 1f);
            Color edgeCol = new Color(0.84f, 0.80f, 0.73f, 1f);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - half) - innerHalf;
                    float py = Mathf.Abs((y + 0.5f) - half) - innerHalf;
                    float sd = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f)) + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                    float a = Mathf.Clamp01(0.5f - sd);
                    if (a <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }

                    Color c = (y < 6) ? bevelCol : (sd > -1.6f ? edgeCol : topCol);
                    c.a = a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14));
            spriteCache[key] = s;
            return s;
        }

        /// <summary>
        /// Backwards-compatible wrapper — routes all legacy chamfered panel calls to silky Westwood Atelier rounded cards!
        /// Automatically softens overly thick gold borders into crisp hairline edges.
        /// </summary>
        public static Sprite GetChamferedPanel(Color fill, Color border, int cut = 14, int borderPx = 2)
        {
            int cleanBorder = Mathf.Clamp(borderPx > 2 ? 2 : borderPx, 1, 2);
            int cleanRadius = Mathf.Clamp(cut, 8, 16);
            return GetRoundedCard(fill, border, cleanRadius, cleanBorder);
        }

        public static Sprite GetRoundedPill(Color fill, Color border, int radius = 22, int borderPx = 1)
        {
            return GetRoundedCard(fill, border, Mathf.Clamp(radius, 8, 22), Mathf.Clamp(borderPx, 0, 2));
        }

        /// <summary>
        /// Clean matte stationery card (retires the old jagged sine-wave torn-paper noise!).
        /// </summary>
        public static Sprite GetTornPaper(Color fill, Color edgeShade, int seed = 11)
        {
            return GetRoundedCard(fill, Hairline, 14, 2);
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
            const string key = "minimap_atelier_ring";
            if (spriteCache.TryGetValue(key, out Sprite sp) && sp != null) return sp;

            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = s * 0.5f;
            float rOuter = half - 2.5f;
            float ringW = 4.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    float aOuter = Mathf.Clamp01(rOuter - d + 0.8f);
                    float aInner = Mathf.Clamp01(d - (rOuter - ringW) + 0.8f);
                    float alpha = aOuter * aInner;
                    if (alpha > 0.01f)
                        tex.SetPixel(x, y, new Color(PaperCream.r, PaperCream.g, PaperCream.b, 0.88f * alpha));
                    else
                        tex.SetPixel(x, y, Color.clear);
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
        public static Sprite GetEvilPrincipalPortraitSprite() => LoadResourceSprite("UI/Portraits/Portrait_Principal_Evil") ?? GetVrmModelPortraitSprite("Victoria_Rubin");

        public static bool IsWarningSpeaker(string speaker)
        {
            string up = (speaker ?? "").ToUpperInvariant();
            return up.Contains("WARNING") || up.Contains("INVIGILATOR") || up.Contains("STERLING") ||
                   up.Contains("CHLOE") || up.Contains("PRINCIPAL") || up.Contains("HALE") ||
                   up.Contains("SPOT") || up.Contains("CAUGHT");
        }

        public static Sprite GetPlayerAvatarSprite(ExamPanic.Gameplay.PlayerAvatarGender gender)
        {
            string path = gender == ExamPanic.Gameplay.PlayerAvatarGender.Girl
                ? "UI/Portraits/Portrait_Player_Girl"
                : "UI/Portraits/Portrait_Player_Boy";
            return LoadResourceSprite(path) ?? LoadResourceSprite("UI/Portraits/Portrait_You");
        }

        /// <summary>
        /// Loads the exact 3D-VRM face portrait corresponding to the character's actual VRM prefab key
        /// (AvatarSample_A, AvatarSample_B, AvatarSample_C, Darkness_Shibu, Sakurada_Fumiriya,
        ///  Sendagaya_Shibu, Sendagaya_Shino, Victoria_Rubin, Vita, Vivi).
        /// </summary>
        public static Sprite GetVrmModelPortraitSprite(string vrmModelKey)
        {
            if (string.IsNullOrWhiteSpace(vrmModelKey)) return null;
            string clean = vrmModelKey.Trim();
            if (clean.EndsWith(".vrm", System.StringComparison.OrdinalIgnoreCase))
                clean = clean.Substring(0, clean.Length - 4);
            return LoadResourceSprite("UI/Portraits/Portrait_VRM_" + clean);
        }

        public static Sprite GetSpeakerPortraitSprite(string speaker, string vrmModelKey = "")
        {
            // 1. Exact VRM model key ALWAYS wins when provided (guarantees 100% 3D face match!)
            if (!string.IsNullOrWhiteSpace(vrmModelKey))
            {
                Sprite exact = GetVrmModelPortraitSprite(vrmModelKey);
                if (exact != null) return exact;
            }

            // 2. Player custom Boy/Girl avatar
            if (ExamPanic.Gameplay.PlayerProfileManager.IsPlayerSpeaker(speaker))
                return GetPlayerAvatarSprite(ExamPanic.Gameplay.PlayerProfileManager.AvatarGender);

            // 3. Exact Westwood Academy character-to-VRM mapping across ALL 27 NPCs (zero mismatches!)
            string up = (speaker ?? "").ToUpperInvariant();
            if (up.Contains("MOCHI"))   return LoadResourceSprite("UI/Portraits/Portrait_Mochi");
            if (up.Contains("SHADOW"))  return LoadResourceSprite("UI/Portraits/Portrait_Shadow");
            if (up.Contains("BARNABY")) return LoadResourceSprite("UI/Portraits/Portrait_Barnaby");

            // Exact VRM model lookups per named Westwood student & faculty member:
            if (up.Contains("TESSA") || up.Contains("CLAIRE") || up.Contains("CLASSMATE"))
                return GetVrmModelPortraitSprite("AvatarSample_A") ?? LoadResourceSprite("UI/Portraits/Portrait_Tessa");
            if (up.Contains("YUKI"))
                return GetVrmModelPortraitSprite("AvatarSample_B") ?? LoadResourceSprite("UI/Portraits/Portrait_Yuki");
            if (up.Contains("STERLING") || up.Contains("INVIGILATOR") || up.Contains("PROCTOR") || up.Contains("LEO"))
                return GetVrmModelPortraitSprite("AvatarSample_C") ?? LoadResourceSprite("UI/Portraits/Portrait_Sterling");
            if (up.Contains("NADIA") || up.Contains("MERCER"))
                return GetVrmModelPortraitSprite("Darkness_Shibu") ?? LoadResourceSprite("UI/Portraits/Portrait_Nair");
            if (up.Contains("KAI") || up.Contains("MARCUS"))
                return GetVrmModelPortraitSprite("Sakurada_Fumiriya") ?? LoadResourceSprite("UI/Portraits/Portrait_Kai");
            if (up.Contains("MAYA") || up.Contains("HANA") || up.Contains("NAIR") || up.Contains("PRIYA"))
                return GetVrmModelPortraitSprite("Sendagaya_Shibu") ?? LoadResourceSprite("UI/Portraits/Portrait_Maya");
            if (up.Contains("CHLOE") || up.Contains("MINA"))
                return GetVrmModelPortraitSprite("Sendagaya_Shino") ?? LoadResourceSprite("UI/Portraits/Portrait_Chloe");
            if (up.Contains("PRINCIPAL") || up.Contains("HALE") || up.Contains("SOPHIE"))
                return GetVrmModelPortraitSprite("Victoria_Rubin") ?? LoadResourceSprite("UI/Portraits/Portrait_Principal");
            if (up.Contains("SATO") || up.Contains("RINA"))
                return GetVrmModelPortraitSprite("Vita") ?? LoadResourceSprite("UI/Portraits/Portrait_Sato");
            if (up.Contains("EVA"))
                return GetVrmModelPortraitSprite("Vivi") ?? LoadResourceSprite("UI/Portraits/Portrait_Tessa");

            if (up.Contains("PA ") || up.Contains("INTERCOM") || up.Contains("WESTWOOD PA")) return GetNoticeIconSprite();
            if (up.Contains("WARNING") || up.Contains("SPOT") || up.Contains("ALERT") || up.Contains("HEIST") || up.Contains("ALARM") || up.Contains("BETRAY")) return GetWarningIconSprite();
            if (up.Contains("NOTICE") || up.Contains("SLIP") || up.Contains("LOUNGE") || up.Contains("BOARD") || up.Contains("CHIME") || up.Contains("TROPHY") || up.Contains("CLOCK")) return GetNoticeIconSprite();
            return GetPlayerAvatarSprite(ExamPanic.Gameplay.PlayerProfileManager.AvatarGender) ?? GetWestwoodCrestSprite();
        }
    }
}
