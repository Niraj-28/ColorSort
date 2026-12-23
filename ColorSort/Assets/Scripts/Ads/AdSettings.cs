using System;
using UnityEngine;

namespace ColorSortMaster.Ads
{
    public enum AdContentRatingOption
    {
        Unspecified = 0,
        G = 1,
        PG = 2,
        T = 3,
        MA = 4
    }

    /// <summary>
    /// All ad configuration in one inspector asset (Resources/AdSettings.asset).
    ///
    /// Google policy notes baked into the defaults:
    ///  * Google TEST ad units are used until you switch them off -> clicking your own
    ///    live ads during development is the #1 cause of AdMob account suspensions.
    ///  * Banners live only on menu screens and never cover gameplay or buttons.
    ///  * Interstitials are only ever shown between levels, with a time + level cap.
    ///  * Rewarded ads are always opt-in and only paid out after a completed view.
    /// </summary>
    [CreateAssetMenu(fileName = "AdSettings", menuName = "Color Sort Master/Ad Settings")]
    public class AdSettings : ScriptableObject
    {
        private const string ResourceName = "AdSettings";

        [Header("Master switches")]
        [Tooltip("Turn off to ship a completely ad-free build.")]
        public bool enableAds = true;
        [Tooltip("Use Google's official test ad units. Editor and development builds always use test units regardless of this flag.")]
        public bool useTestAdUnits = true;

        [Header("Android ad unit IDs (production)")]
        public string androidBannerUnitId = "ca-app-pub-0000000000000000/0000000000";
        public string androidInterstitialUnitId = "ca-app-pub-0000000000000000/0000000000";
        public string androidRewardedUnitId = "ca-app-pub-0000000000000000/0000000000";
        public string androidAppOpenUnitId = "ca-app-pub-0000000000000000/0000000000";

        [Header("iOS ad unit IDs (production)")]
        public string iosBannerUnitId = "ca-app-pub-0000000000000000/0000000000";
        public string iosInterstitialUnitId = "ca-app-pub-0000000000000000/0000000000";
        public string iosRewardedUnitId = "ca-app-pub-0000000000000000/0000000000";
        public string iosAppOpenUnitId = "ca-app-pub-0000000000000000/0000000000";

        [Header("Placement policy")]
        [Tooltip("Show a banner on Home. Banners never appear during gameplay.")]
        public bool bannerOnHome = true;
        [Tooltip("Show a banner on the level select screen.")]
        public bool bannerOnLevelSelect = true;
        public bool enableInterstitialAds = true;
        public bool enableRewardedAds = true;
        [Tooltip("Optional. App-open ads are only shown when returning to the app, never on first launch or mid-level.")]
        public bool enableAppOpenAds = false;

        [Header("Frequency caps (protect retention + policy safety)")]
        [Tooltip("Minimum number of completed levels between interstitials.")]
        public int interstitialLevelInterval = 3;
        [Tooltip("Minimum seconds between two interstitials.")]
        public float interstitialCooldownSeconds = 75f;
        [Tooltip("Hard cap of interstitials per app session.")]
        public int maxInterstitialsPerSession = 5;
        [Tooltip("Minimum gap between ANY two full-screen ads (interstitial or rewarded).")]
        public float fullScreenCooldownSeconds = 18f;
        [Tooltip("Minimum seconds between app-open ads.")]
        public float appOpenCooldownSeconds = 240f;

        [Header("Consent & audience")]
        [Tooltip("Set true only if your app is child-directed (COPPA / Play Families policy).")]
        public bool childDirectedTreatment = false;
        [Tooltip("Set true if the app is aimed at users under the EEA age of consent.")]
        public bool underAgeOfConsent = false;
        public AdContentRatingOption maxAdContentRating = AdContentRatingOption.PG;
        [Tooltip("Hashed device IDs (AdMob console / logcat) that always receive test ads.")]
        public string[] testDeviceIds = Array.Empty<string>();

        [Header("Diagnostics (development only)")]
        public bool verboseLogging = true;
        public bool enableAdInspectorInDebug = true;

        private static AdSettings _instance;

        public static AdSettings Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = Resources.Load<AdSettings>(ResourceName);
                if (_instance == null)
                {
                    _instance = CreateInstance<AdSettings>();
                    _instance.name = "AdSettings (fallback)";
                }
                return _instance;
            }
        }

        public bool ShouldUseTestUnits => useTestAdUnits || Application.isEditor || Debug.isDebugBuild;

        public string BannerUnitId => ShouldUseTestUnits
            ? "ca-app-pub-3940256099942544/9214589741" // Google adaptive banner test unit
            : PlatformUnit(androidBannerUnitId, iosBannerUnitId);

        public string InterstitialUnitId => ShouldUseTestUnits
            ? "ca-app-pub-3940256099942544/1033173712"
            : PlatformUnit(androidInterstitialUnitId, iosInterstitialUnitId);

        public string RewardedUnitId => ShouldUseTestUnits
            ? "ca-app-pub-3940256099942544/5224354917"
            : PlatformUnit(androidRewardedUnitId, iosRewardedUnitId);

        public string AppOpenUnitId => ShouldUseTestUnits
            ? "ca-app-pub-3940256099942544/9257395921"
            : PlatformUnit(androidAppOpenUnitId, iosAppOpenUnitId);

        private static string PlatformUnit(string android, string ios)
        {
#if UNITY_IOS && !UNITY_EDITOR
            return ios;
#else
            return android;
#endif
        }

        /// <summary>True when real production units are in use (release builds only).</summary>
        public bool UsingProductionUnits => !ShouldUseTestUnits;

        private void OnValidate()
        {
            interstitialLevelInterval = Mathf.Max(1, interstitialLevelInterval);
            maxInterstitialsPerSession = Mathf.Max(0, maxInterstitialsPerSession);
            interstitialCooldownSeconds = Mathf.Max(30f, interstitialCooldownSeconds);
            fullScreenCooldownSeconds = Mathf.Max(5f, fullScreenCooldownSeconds);
        }
    }
}
