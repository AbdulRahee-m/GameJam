using UnityEngine;

namespace ExamPanic.UI
{
    /// <summary>
    /// Shared Inspector-editable UI & Minimap Theme Asset sourced from the 3D school palette.
    /// Lives at Assets/Resources/ExamPanicUITheme.asset so menu, HUD, minimap, puzzles & report card stay 100% consistent.
    /// </summary>
    [CreateAssetMenu(fileName = "ExamPanicUITheme", menuName = "Exam Panic/UI Theme")]
    public class ExamPanicUITheme : ScriptableObject
    {
        private static ExamPanicUITheme cachedInstance;

        public static ExamPanicUITheme Current
        {
            get
            {
                if (cachedInstance == null)
                {
                    cachedInstance = Resources.Load<ExamPanicUITheme>("ExamPanicUITheme");
                    if (cachedInstance == null)
                    {
                        cachedInstance = CreateInstance<ExamPanicUITheme>();
                        cachedInstance.LoadDefaultFonts();
                    }
                }
                if (cachedInstance.displayFont == null || cachedInstance.uiFont == null)
                    cachedInstance.LoadDefaultFonts();
                return cachedInstance;
            }
        }

        [Header("School Palette (Hex-Calibrated)")]
        public Color ink       = new Color(0.086f, 0.184f, 0.224f, 1f); // #162F39
        public Color ivory     = new Color(0.961f, 0.922f, 0.843f, 1f); // #F5EBD7
        public Color teal      = new Color(0.204f, 0.420f, 0.420f, 1f); // #346B6B
        public Color lightTeal = new Color(0.471f, 0.663f, 0.631f, 1f); // #78A9A1
        public Color sage      = new Color(0.776f, 0.820f, 0.729f, 1f); // #C6D1BA
        public Color ochre     = new Color(0.718f, 0.529f, 0.243f, 1f); // #B7873E
        public Color brickRed  = new Color(0.620f, 0.243f, 0.208f, 1f); // #9E3E35
        public Color lightRed  = new Color(0.878f, 0.502f, 0.447f, 1f); // #E08072

        [Header("Typography (Local WebGL-Safe Fonts)")]
        public Font displayFont; // Archivo Narrow Bold (titles, large clock, grade stamp)
        public Font uiFont;      // Inter SemiBold (controls, HUD labels, sentences)

        [Header("Shared Reference Layout Constants (1920x1080)")]
        public float edgeInset = 36f;
        public float minimapDiameter = 236f;

        private static Sprite cachedWhiteSprite;
        public static Sprite WhiteSprite
        {
            get
            {
                if (cachedWhiteSprite == null)
                {
                    Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
                    t.Apply();
                    cachedWhiteSprite = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
                }
                return cachedWhiteSprite;
            }
        }

        public Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        public void LoadDefaultFonts()
        {
            if (uiFont == null)
                uiFont = Resources.Load<Font>("Fonts/UI_InterSemiBold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (displayFont == null)
                displayFont = Resources.Load<Font>("Fonts/UI_ArchivoNarrowBold") ?? uiFont;
        }
    }
}
