using UnityEngine;

namespace BetterCheatboxV2.UI
{
    /// <summary>
    /// Shared Crimson Red & Black IMGUI theme for both BetterCheatBox and the F9 Tuning Monitor.
    /// Caches all Texture2D and GUIStyle instances once to prevent per-frame GC allocations.
    /// </summary>
    public static class CheatUITheme
    {
        private static bool initialized;

        // Core Palette: Obsidian Black + Crimson Red
        public static readonly Color BlackBg = new Color(0.055f, 0.055f, 0.075f, 0.96f);
        public static readonly Color PanelBg = new Color(0.090f, 0.090f, 0.115f, 0.95f);
        public static readonly Color SubPanelBg = new Color(0.125f, 0.105f, 0.125f, 0.95f);
        public static readonly Color CrimsonPrimary = new Color(0.863f, 0.078f, 0.235f, 1.0f);   // #DC143C
        public static readonly Color CrimsonDark = new Color(0.450f, 0.045f, 0.120f, 0.96f);
        public static readonly Color CrimsonHover = new Color(0.680f, 0.070f, 0.190f, 0.98f);
        public static readonly Color CrimsonMuted = new Color(0.260f, 0.050f, 0.090f, 0.95f);
        public static readonly Color BorderCrimson = new Color(0.750f, 0.100f, 0.220f, 0.90f);

        public static readonly Color TextPrimary = new Color(0.95f, 0.95f, 0.97f, 1.0f);
        public static readonly Color TextMuted = new Color(0.66f, 0.66f, 0.72f, 1.0f);
        public static readonly Color TextGood = new Color(0.30f, 0.88f, 0.48f, 1.0f);
        public static readonly Color TextWarn = new Color(1.00f, 0.32f, 0.38f, 1.0f);

        // Textures
        private static Texture2D texWindowBg;
        private static Texture2D texPanelBg;
        private static Texture2D texButtonNormal;
        private static Texture2D texButtonHover;
        private static Texture2D texButtonActive;
        private static Texture2D texButtonAccent;
        private static Texture2D texTextFieldBg;
        private static Texture2D texDivider;

        // Styles required by TuningWindow
        public static GUIStyle HudWindowStyle { get; private set; }
        public static GUIStyle PanelStyle { get; private set; }
        public static GUIStyle HeaderStyle { get; private set; }
        public static GUIStyle SubHeaderStyle { get; private set; }
        public static GUIStyle LabelStyle { get; private set; }
        public static GUIStyle MutedLabelStyle { get; private set; }
        public static GUIStyle ValueStyle { get; private set; }
        public static GUIStyle ValueGoodStyle { get; private set; }
        public static GUIStyle ValueWarnStyle { get; private set; }

        // Styles used by MainCheatWindow
        public static GUIStyle MainWindowStyle { get; private set; }
        public static GUIStyle MainHeaderTitleStyle { get; private set; }
        public static GUIStyle SectionTitleStyle { get; private set; }
        public static GUIStyle ButtonStyle { get; private set; }
        public static GUIStyle ActiveButtonStyle { get; private set; }
        public static GUIStyle DisabledButtonStyle { get; private set; }
        public static GUIStyle TextFieldStyle { get; private set; }
        public static GUIStyle DividerStyle { get; private set; }

        public static void EnsureInitialized()
        {
            if (initialized && texWindowBg != null)
                return;

            texWindowBg = MakeBorderedTex(BlackBg, BorderCrimson);
            texPanelBg = MakeBorderedTex(PanelBg, new Color(0.45f, 0.07f, 0.14f, 0.75f));
            texButtonNormal = MakeBorderedTex(SubPanelBg, new Color(0.50f, 0.08f, 0.16f, 0.80f));
            texButtonHover = MakeBorderedTex(CrimsonHover, CrimsonPrimary);
            texButtonActive = MakeBorderedTex(CrimsonPrimary, TextPrimary);
            texButtonAccent = MakeBorderedTex(CrimsonDark, CrimsonPrimary);
            texTextFieldBg = MakeBorderedTex(new Color(0.04f, 0.04f, 0.06f, 1.0f), BorderCrimson);
            texDivider = MakeSolidTex(CrimsonPrimary);

            // F9 HUD Window Style
            HudWindowStyle = new GUIStyle(GUI.skin.window);
            HudWindowStyle.normal.background = texWindowBg;
            HudWindowStyle.onNormal.background = texWindowBg;
            HudWindowStyle.focused.background = texWindowBg;
            HudWindowStyle.onFocused.background = texWindowBg;
            HudWindowStyle.normal.textColor = CrimsonPrimary;
            HudWindowStyle.onNormal.textColor = CrimsonPrimary;
            HudWindowStyle.fontStyle = FontStyle.Bold;
            HudWindowStyle.fontSize = 13;
            HudWindowStyle.padding = new RectOffset(10, 10, 24, 10);

            // Main Window Container
            MainWindowStyle = new GUIStyle(GUI.skin.box);
            MainWindowStyle.normal.background = texWindowBg;
            MainWindowStyle.padding = new RectOffset(12, 12, 10, 10);

            // Panel Style
            PanelStyle = new GUIStyle(GUI.skin.box);
            PanelStyle.normal.background = texPanelBg;
            PanelStyle.padding = new RectOffset(8, 8, 6, 6);
            PanelStyle.margin = new RectOffset(2, 2, 4, 4);

            // Headers & Labels
            HeaderStyle = new GUIStyle(GUI.skin.label);
            HeaderStyle.normal.textColor = CrimsonPrimary;
            HeaderStyle.fontStyle = FontStyle.Bold;
            HeaderStyle.fontSize = 13;
            HeaderStyle.margin = new RectOffset(2, 2, 2, 4);

            SubHeaderStyle = new GUIStyle(GUI.skin.label);
            SubHeaderStyle.normal.textColor = new Color(0.95f, 0.45f, 0.52f, 1.0f);
            SubHeaderStyle.fontStyle = FontStyle.Bold;
            SubHeaderStyle.fontSize = 11;

            LabelStyle = new GUIStyle(GUI.skin.label);
            LabelStyle.normal.textColor = TextPrimary;
            LabelStyle.fontSize = 12;

            MutedLabelStyle = new GUIStyle(GUI.skin.label);
            MutedLabelStyle.normal.textColor = TextMuted;
            MutedLabelStyle.fontSize = 11;

            ValueStyle = new GUIStyle(GUI.skin.label);
            ValueStyle.normal.textColor = TextPrimary;
            ValueStyle.alignment = TextAnchor.MiddleRight;
            ValueStyle.fontStyle = FontStyle.Bold;
            ValueStyle.fontSize = 12;

            ValueGoodStyle = new GUIStyle(ValueStyle);
            ValueGoodStyle.normal.textColor = TextGood;

            ValueWarnStyle = new GUIStyle(ValueStyle);
            ValueWarnStyle.normal.textColor = TextWarn;

            // Main Cheat Menu Styles
            MainHeaderTitleStyle = new GUIStyle(GUI.skin.label);
            MainHeaderTitleStyle.normal.textColor = TextPrimary;
            MainHeaderTitleStyle.fontStyle = FontStyle.Bold;
            MainHeaderTitleStyle.alignment = TextAnchor.MiddleCenter;
            MainHeaderTitleStyle.richText = true;

            SectionTitleStyle = new GUIStyle(GUI.skin.label);
            SectionTitleStyle.normal.textColor = CrimsonPrimary;
            SectionTitleStyle.fontStyle = FontStyle.Bold;
            SectionTitleStyle.richText = true;
            SectionTitleStyle.margin = new RectOffset(0, 0, 4, 2);

            ButtonStyle = new GUIStyle(GUI.skin.button);
            ButtonStyle.normal.background = texButtonNormal;
            ButtonStyle.hover.background = texButtonHover;
            ButtonStyle.active.background = texButtonActive;
            ButtonStyle.normal.textColor = TextPrimary;
            ButtonStyle.hover.textColor = Color.white;
            ButtonStyle.active.textColor = Color.white;
            ButtonStyle.fontStyle = FontStyle.Bold;
            ButtonStyle.richText = true;
            ButtonStyle.alignment = TextAnchor.MiddleCenter;
            ButtonStyle.padding = new RectOffset(6, 6, 5, 5);
            ButtonStyle.margin = new RectOffset(2, 2, 2, 2);

            ActiveButtonStyle = new GUIStyle(ButtonStyle);
            ActiveButtonStyle.normal.background = texButtonAccent;
            ActiveButtonStyle.normal.textColor = Color.white;

            DisabledButtonStyle = new GUIStyle(ButtonStyle);
            DisabledButtonStyle.normal.background = MakeBorderedTex(new Color(0.08f, 0.08f, 0.10f, 0.85f), new Color(0.25f, 0.25f, 0.30f, 0.6f));
            DisabledButtonStyle.hover.background = DisabledButtonStyle.normal.background;
            DisabledButtonStyle.active.background = DisabledButtonStyle.normal.background;
            DisabledButtonStyle.normal.textColor = TextMuted;
            DisabledButtonStyle.hover.textColor = TextMuted;
            DisabledButtonStyle.fontStyle = FontStyle.Normal;

            TextFieldStyle = new GUIStyle(GUI.skin.textField);
            TextFieldStyle.normal.background = texTextFieldBg;
            TextFieldStyle.focused.background = texTextFieldBg;
            TextFieldStyle.normal.textColor = TextPrimary;
            TextFieldStyle.focused.textColor = Color.white;
            TextFieldStyle.alignment = TextAnchor.MiddleLeft;
            TextFieldStyle.padding = new RectOffset(6, 6, 4, 4);

            DividerStyle = new GUIStyle(GUI.skin.box);
            DividerStyle.normal.background = texDivider;
            DividerStyle.fixedHeight = 2f;
            DividerStyle.margin = new RectOffset(4, 4, 4, 6);

            initialized = true;
        }

        public static void DrawReadoutRow(string label, string value)
        {
            DrawReadoutRow(label, value, ValueStyle);
        }

        public static void DrawReadoutRow(string label, string value, GUIStyle valueStyle)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, LabelStyle, GUILayout.ExpandWidth(true));
            GUILayout.Label(value, valueStyle ?? ValueStyle);
            GUILayout.EndHorizontal();
        }

        private static Texture2D MakeSolidTex(Color color)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        private static Texture2D MakeBorderedTex(Color fill, Color border)
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    pixels[y * size + x] = isBorder ? border : fill;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
    }
}
