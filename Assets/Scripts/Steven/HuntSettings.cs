using System;
using UnityEngine;

namespace Venatio
{
    /// <summary>
    /// Every player setting in one place, saved with PlayerPrefs. The pause menu writes here;
    /// the dash, the outlines, the audio mixer and the rig read from here.
    /// Accessibility options are off by default.
    /// </summary>
    public static class HuntSettings
    {
        public static event Action Changed;

        // Comfort
        public static float HeightOffset = 0f;        // metres, -0.5..0.5
        public static float VignetteAperture = 0.7f;  // 1 = no vignette
        public static float VignetteSoftness = 0.45f; // width of the fade at the vignette edge (XRI default 0.2 looks like a hard black ring)
        // Tolerances
        public static float DashWindow = 0.35f;       // seconds between the two flicks
        public static float SnapRadius = 0.06f;       // metres, charger seating zones
        public static float LeverAngle = 90f;         // degrees the lever must travel
        // Audio, 0..1
        public static float Music = 0.8f, Weapons = 1f, Monsters = 1f, Voice = 1f, Ambience = 0.8f;
        // Outlines
        public static bool OutlinesOn = false;
        public static bool ColorblindSafe = false;
        public static float MonsterHue = 0.0f, LootHue = 0.55f, ShrineHue = 0.13f;

        static bool loaded;

        // Okabe & Ito's palette, readable with deuteranopia and protanopia.
        public static readonly Color[] SafePalette =
        {
            new Color(0.902f, 0.624f, 0.000f), // orange
            new Color(0.337f, 0.706f, 0.914f), // sky blue
            new Color(0.000f, 0.620f, 0.451f), // bluish green
            new Color(0.941f, 0.894f, 0.259f), // yellow
            new Color(0.000f, 0.447f, 0.698f), // blue
            new Color(0.835f, 0.369f, 0.000f), // vermillion
            new Color(0.800f, 0.475f, 0.655f), // reddish purple
        };

        public static Color ColorFor(OutlineCategory c)
        {
            float h = c == OutlineCategory.Monster ? MonsterHue : c == OutlineCategory.Loot ? LootHue : ShrineHue;
            if (ColorblindSafe)
            {
                int i = Mathf.Clamp(Mathf.RoundToInt(h * (SafePalette.Length - 1)), 0, SafePalette.Length - 1);
                return SafePalette[i];
            }
            return Color.HSVToRGB(Mathf.Repeat(h, 1f), 0.85f, 1f);
        }

        /// <summary>Colorblind-safe defaults: monsters vermillion, loot sky blue, shrines yellow.</summary>
        public static void UseSafeDefaults()
        {
            MonsterHue = 5f / 6f;
            LootHue = 1f / 6f;
            ShrineHue = 3f / 6f;
        }

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            HeightOffset = PlayerPrefs.GetFloat("hunt.height", HeightOffset);
            VignetteAperture = PlayerPrefs.GetFloat("hunt.vignette", VignetteAperture);
            DashWindow = PlayerPrefs.GetFloat("hunt.dash", DashWindow);
            SnapRadius = PlayerPrefs.GetFloat("hunt.snap", SnapRadius);
            LeverAngle = PlayerPrefs.GetFloat("hunt.lever", LeverAngle);
            Music = PlayerPrefs.GetFloat("hunt.music", Music);
            Weapons = PlayerPrefs.GetFloat("hunt.weapons", Weapons);
            Monsters = PlayerPrefs.GetFloat("hunt.monsters", Monsters);
            Voice = PlayerPrefs.GetFloat("hunt.voice", Voice);
            Ambience = PlayerPrefs.GetFloat("hunt.ambience", Ambience);
            OutlinesOn = PlayerPrefs.GetInt("hunt.outlines", 0) == 1;
            ColorblindSafe = PlayerPrefs.GetInt("hunt.cbsafe", 0) == 1;
            MonsterHue = PlayerPrefs.GetFloat("hunt.hue.monster", MonsterHue);
            LootHue = PlayerPrefs.GetFloat("hunt.hue.loot", LootHue);
            ShrineHue = PlayerPrefs.GetFloat("hunt.hue.shrine", ShrineHue);
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("hunt.height", HeightOffset);
            PlayerPrefs.SetFloat("hunt.vignette", VignetteAperture);
            PlayerPrefs.SetFloat("hunt.dash", DashWindow);
            PlayerPrefs.SetFloat("hunt.snap", SnapRadius);
            PlayerPrefs.SetFloat("hunt.lever", LeverAngle);
            PlayerPrefs.SetFloat("hunt.music", Music);
            PlayerPrefs.SetFloat("hunt.weapons", Weapons);
            PlayerPrefs.SetFloat("hunt.monsters", Monsters);
            PlayerPrefs.SetFloat("hunt.voice", Voice);
            PlayerPrefs.SetFloat("hunt.ambience", Ambience);
            PlayerPrefs.SetInt("hunt.outlines", OutlinesOn ? 1 : 0);
            PlayerPrefs.SetInt("hunt.cbsafe", ColorblindSafe ? 1 : 0);
            PlayerPrefs.SetFloat("hunt.hue.monster", MonsterHue);
            PlayerPrefs.SetFloat("hunt.hue.loot", LootHue);
            PlayerPrefs.SetFloat("hunt.hue.shrine", ShrineHue);
            PlayerPrefs.Save();
        }

        public static void Notify()
        {
            Changed?.Invoke();
        }
    }
}
