using UnityEngine;

namespace ColorSortMaster.Data
{
    /// <summary>
    /// Single source of truth for the visual language (colors, sizes, motion timings)
    /// and the game economy. Everything the player sees is tuned from here.
    /// </summary>
    public static class GameSettings
    {
        public const string VersionLabel = "1.0.0";

        // ------------------------------------------------------------------
        //  PALETTE  (deep-aurora theme - premium, high contrast, ad friendly)
        // ------------------------------------------------------------------
        public static readonly Color BackgroundTop = Hex("#0A0E26");
        public static readonly Color BackgroundMiddle = Hex("#131235");
        public static readonly Color BackgroundBottom = Hex("#1C1244");
        public static readonly Color BackgroundColor = Hex("#0C1030");

        public static readonly Color SurfaceColor = Hex("#171D3E");
        public static readonly Color SurfaceElevated = Hex("#202855");
        public static readonly Color SurfaceSunken = Hex("#0F1433");

        public static readonly Color GlassFill = new Color(1f, 1f, 1f, 0.075f);
        public static readonly Color GlassFillStrong = new Color(1f, 1f, 1f, 0.12f);
        public static readonly Color GlassStroke = new Color(1f, 1f, 1f, 0.16f);
        public static readonly Color GlassStrokeSoft = new Color(1f, 1f, 1f, 0.09f);

        // Near-opaque modal scrim: the screen behind a dialog may still read as
        // atmosphere, but no HUD text can bleed through and confuse the player.
        public static readonly Color Scrim = new Color(0.02f, 0.03f, 0.08f, 0.96f);

        // Solid control surfaces used by pills, progress strips and switches.
        public static readonly Color ControlTrack = Hex("#2A3464");
        public static readonly Color ControlKnobOff = Hex("#B9C2E3");

        public static readonly Color PrimaryTextColor = Hex("#F5F7FF");
        public static readonly Color SecondaryTextColor = Hex("#A3ADD2");
        public static readonly Color MutedTextColor = Hex("#6E789E");
        public static readonly Color OnAccentTextColor = Hex("#FFFFFF");

        public static readonly Color AccentColor = Hex("#7C5CFF");
        public static readonly Color AccentLightColor = Hex("#A78BFF");
        public static readonly Color AccentDarkColor = Hex("#5A3FE0");
        public static readonly Color CyanColor = Hex("#38E1FF");
        public static readonly Color GoldColor = Hex("#FFC857");
        public static readonly Color GoldDeepColor = Hex("#F59E0B");
        public static readonly Color GoldGlowColor = new Color(1f, 0.78f, 0.34f, 0.55f);
        public static readonly Color SuccessColor = Hex("#3DDC97");
        public static readonly Color DangerColor = Hex("#FF5A6E");
        public static readonly Color WarningColor = Hex("#FFB020");

        // Kept for compatibility with older serialized references.
        public static readonly Color SoftPurpleTint = Hex("#2A2358");
        public static readonly Color SoftPinkTint = Hex("#3A1F3C");
        public static readonly Color TubeOutlineColor = new Color(0.78f, 0.85f, 1f, 0.42f);
        public static readonly Color TubeSelectedOutlineColor = Hex("#7C5CFF");
        public static readonly Color TubeCompletedOutlineColor = Hex("#3DDC97");

        // ------------------------------------------------------------------
        //  LIQUID PALETTE  (8 vibrant, clearly distinguishable hues)
        // ------------------------------------------------------------------
        public static readonly Color[] LiquidColors = new Color[]
        {
            Hex("#FF6FB5"), // 0  bubblegum pink
            Hex("#2FD98C"), // 1  emerald
            Hex("#FFD24A"), // 2  sunshine yellow
            Hex("#FF7A1A"), // 3  tangerine
            Hex("#4D8DFF"), // 4  royal blue
            Hex("#22D3EE"), // 5  aqua
            Hex("#9B6BFF"), // 6  violet
            Hex("#EF3E5B")  // 7  crimson
        };

        // ------------------------------------------------------------------
        //  MOTION  (seconds)
        // ------------------------------------------------------------------
        public const float TapPopDuration = 0.14f;
        public const float SelectDuration = 0.20f;
        public const float PourTiltDuration = 0.24f;
        public const float PourUnitDuration = 0.16f;
        public const float PourReturnDuration = 0.28f;
        public const float TubeEntranceDuration = 0.42f;
        public const float TubeEntranceStagger = 0.055f;
        public const float ModalPopDuration = 0.34f;
        public const float ToastDuration = 0.28f;
        public const float ScreenFadeDuration = 0.32f;

        // ------------------------------------------------------------------
        //  GAME ECONOMY
        // ------------------------------------------------------------------
        public const int TotalGameLevels = 250;
        public const int InitialFreeHints = 3;
        public const int StartingCoins = 100;
        public const int LevelCompleteCoins = 25;
        public const int ThreeStarBonusCoins = 15;
        public const int RewardedAdCoins = 100;
        public const int InterstitialEveryNLevels = 3;

        // ------------------------------------------------------------------
        //  LAYOUT
        // ------------------------------------------------------------------
        public const float ReferenceWidth = 1080f;
        public const float ReferenceHeight = 1920f;
        public const float CornerRadiusLarge = 44f;
        public const float CornerRadiusMedium = 30f;
        public const float CornerRadiusSmall = 18f;
        /// <summary>Screen space reserved for the anchored adaptive banner at the bottom.</summary>
        public const float BannerReservedHeight = 150f;

        public static Color GetLiquidColor(int colorId)
        {
            if (colorId >= 0 && colorId < LiquidColors.Length)
            {
                return LiquidColors[colorId];
            }
            return Color.magenta;
        }

        /// <summary>Lighter tint used for the liquid surface / meniscus.</summary>
        public static Color GetLiquidHighlight(int colorId)
        {
            Color c = GetLiquidColor(colorId);
            return Color.Lerp(c, Color.white, 0.42f);
        }

        /// <summary>Darker tint used for the liquid base shadow.</summary>
        public static Color GetLiquidShadow(int colorId)
        {
            Color c = GetLiquidColor(colorId);
            return Color.Lerp(c, new Color(0.03f, 0.03f, 0.08f, c.a), 0.38f);
        }

        public static Color WithAlpha(this Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
            {
                return color;
            }
            return Color.white;
        }
    }
}
