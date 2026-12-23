using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ColorSortMaster.Ads;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ColorSortMaster.EditorTools
{
    /// <summary>
    /// Play/AdMob readiness checks plus automatic GOOGLE_MOBILE_ADS define management.
    /// The validator never touches the network and never changes ad settings; it only reports.
    /// </summary>
    [InitializeOnLoad]
    public static class AdMobValidator
    {
        private const string Define = "GOOGLE_MOBILE_ADS";
        private const string AdSettingsPath = "Assets/Resources/AdSettings.asset";
        private const string SdkFolder = "Assets/GoogleMobileAds";
        private const string SdkPackageFolder = "Packages/com.google.ads.mobile";
        private const string GmaSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        private const string PrivacyTextPath = "Assets/Resources/PrivacyPolicy.txt";
        private const string HomeScenePath = "Assets/Scenes/HomeScene.unity";
        private const string GoogleTestPublisherId = "3940256099942544";

        private static readonly Regex AppIdPattern = new Regex(@"^ca-app-pub-\d{16}~\d{10}$", RegexOptions.Compiled);
        private static readonly Regex UnitIdPattern = new Regex(@"^ca-app-pub-\d{16}/\d{10}$", RegexOptions.Compiled);

        static AdMobValidator()
        {
            EditorApplication.delayCall += SyncScriptingDefine;
        }

        // ==================================================================
        //  SCRIPTING DEFINE SYNC
        // ==================================================================
        [MenuItem("Tools/Color Sort Master/Ads/Sync GOOGLE_MOBILE_ADS Define")]
        public static void SyncScriptingDefine()
        {
            bool sdkPresent = IsSdkInstalled();
            NamedBuildTarget[] targets =
            {
                NamedBuildTarget.Android,
                NamedBuildTarget.iOS,
                NamedBuildTarget.Standalone
            };

            bool changed = false;
            foreach (NamedBuildTarget target in targets)
            {
                changed |= SetDefine(target, Define, sdkPresent);
            }

            if (changed)
            {
                Debug.Log(sdkPresent
                    ? "[AdMob] SDK detected - added the GOOGLE_MOBILE_ADS scripting define."
                    : "[AdMob] SDK not installed - removed the stale GOOGLE_MOBILE_ADS define.");
            }
        }

        private static bool SetDefine(NamedBuildTarget target, string define, bool enabled)
        {
            string current = PlayerSettings.GetScriptingDefineSymbols(target) ?? string.Empty;
            List<string> symbols = current
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(symbol => symbol.Trim())
                .Where(symbol => symbol.Length > 0)
                .ToList();

            bool present = symbols.Contains(define);
            if (present == enabled) return false;

            if (enabled) symbols.Add(define);
            else symbols.RemoveAll(symbol => symbol == define);

            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", symbols));
            return true;
        }

        // ==================================================================
        //  VALIDATION
        // ==================================================================
        [MenuItem("Tools/Color Sort Master/Ads/Validate AdMob + Play Setup", priority = 10)]
        public static void ValidateMenu()
        {
            string report = ValidateAndFormat();
            Debug.Log(report);
            EditorUtility.DisplayDialog("AdMob / Play Validation", report, "OK");
        }

        /// <summary>Returns a newline-separated report, suitable for the command queue.</summary>
        public static string ValidateAndFormat()
        {
            var log = new StringBuilder();
            int errors = 0;
            int warnings = 0;
            int info = 0;

            void Error(string message)
            {
                errors++;
                log.AppendLine("[ERROR] " + message);
            }

            void Warn(string message)
            {
                warnings++;
                log.AppendLine("[WARN ] " + message);
            }

            void Note(string message)
            {
                info++;
                log.AppendLine("[INFO ] " + message);
            }

            log.AppendLine("AdMob / Play readiness - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            log.AppendLine("Active build target: " + EditorUserBuildSettings.activeBuildTarget);
            log.AppendLine();

            // ---- SDK presence ------------------------------------------------
            bool sdkPresent = IsSdkInstalled();
            bool definePresent = HasDefine(NamedBuildTarget.Android, Define);
            if (!sdkPresent)
            {
                Note("Google Mobile Ads SDK is not installed. Ads run in Editor MOCK mode and the ad placements are hidden in release builds.");
                Note("Install the plugin, then this validator re-checks app IDs and ad units.");
            }
            else
            {
                if (definePresent) Note("Google Mobile Ads SDK found and GOOGLE_MOBILE_ADS is defined for Android.");
                else Error("SDK folder exists but GOOGLE_MOBILE_ADS is missing from Android defines. Run Tools > Color Sort Master > Ads > Sync GOOGLE_MOBILE_ADS Define.");

                CheckAppId(Error, Warn, Note);
            }

            // ---- AdSettings / unit IDs --------------------------------------
            AdSettings settings = AssetDatabase.LoadAssetAtPath<AdSettings>(AdSettingsPath);
            if (settings == null)
            {
                Error("Missing " + AdSettingsPath + ". Run the rebuild wizard to create it.");
            }
            else
            {
                if (!settings.enableAds) Warn("Ads are disabled in AdSettings. The release will not earn ad revenue.");
                if (settings.childDirectedTreatment && settings.underAgeOfConsent)
                {
                    Note("The app is tagged as child-directed and under the age of consent (Families policy).");
                }

                if (settings.useTestAdUnits)
                {
                    Note("Google TEST ad units are active. Correct for development; set useTestAdUnits = false for the release build.");
                    if (settings.testDeviceIds == null || settings.testDeviceIds.Length == 0)
                    {
                        Note("No test device IDs registered. Test units do not need them.");
                    }
                }
                else
                {
                    ValidateProductionUnits(settings, Error, Warn, Note);
                }

                if (settings.interstitialLevelInterval < 2)
                {
                    Warn("Interstitials every level can hurt retention and looks aggressive to Play reviewers. 3+ is recommended.");
                }
            }

            // ---- Package / bundle identifier --------------------------------
            string androidPackage = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (string.IsNullOrEmpty(androidPackage) ||
                androidPackage.Contains("DefaultCompany", StringComparison.OrdinalIgnoreCase) ||
                androidPackage.Contains("CompanyName", StringComparison.OrdinalIgnoreCase))
            {
                Error("Android package name is a default placeholder: '" + androidPackage + "'. Set a unique bundle ID before publishing.");
            }
            else if (androidPackage == "com.colorsortmaster.game")
            {
                Note("Android package: " + androidPackage + " (change it if this ID is already taken on Play).");
            }
            else
            {
                Note("Android package: " + androidPackage);
            }

            // ---- Privacy policy ---------------------------------------------
            if (!File.Exists(PrivacyTextPath))
            {
                Error("Missing " + PrivacyTextPath + ". Run the rebuild wizard to regenerate the in-game privacy policy.");
            }
            else if (new FileInfo(PrivacyTextPath).Length < 500)
            {
                Warn("The in-game privacy policy looks too short.");
            }
            else
            {
                Note("In-game privacy policy found (" + new FileInfo(PrivacyTextPath).Length + " bytes).");
            }

            if (File.Exists(HomeScenePath))
            {
                string sceneText = File.ReadAllText(HomeScenePath);
                Match urlLine = Regex.Match(sceneText, @"_privacyPolicyUrl:[ \t]*([^\r\n]*)");
                string url = urlLine.Success ? urlLine.Groups[1].Value.Trim().Trim('\'', '"') : string.Empty;
                if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    Warn("SettingsUI._privacyPolicyUrl is empty. AdMob and Play both require a publicly reachable privacy policy URL.");
                }
                else
                {
                    Note("Online privacy policy URL: " + url);
                }
            }

            log.AppendLine();
            log.AppendLine($"Summary: {errors} error(s), {warnings} warning(s), {info} note(s).");
            if (errors == 0) log.AppendLine("Status: no blocking problems found.");
            return log.ToString();
        }

        private static void CheckAppId(Action<string> error, Action<string> warn, Action<string> note)
        {
            var gmaSettings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(GmaSettingsPath);
            if (gmaSettings == null)
            {
                error("GoogleMobileAdsSettings.asset is missing. Open Assets > Google Mobile Ads > Settings... and enter your AdMob app IDs.");
                return;
            }

            var serialized = new SerializedObject(gmaSettings);
            string androidAppId = serialized.FindProperty("adMobAndroidAppId")?.stringValue ?? string.Empty;

            if (string.IsNullOrWhiteSpace(androidAppId))
            {
                error("AdMob Android App ID is empty. Paste the ca-app-pub-...~... ID from the AdMob console.");
            }
            else if (!AppIdPattern.IsMatch(androidAppId))
            {
                error("AdMob Android App ID has an unexpected format: " + androidAppId);
            }
            else if (androidAppId.Contains(GoogleTestPublisherId))
            {
                warn("The Google TEST app ID is configured. Replace it with your own AdMob app ID before release.");
            }
            else
            {
                note("AdMob Android App ID: " + androidAppId);
            }
        }

        private static void ValidateProductionUnits(AdSettings settings, Action<string> error, Action<string> warn, Action<string> note)
        {
            ValidateUnit("Android banner", settings.androidBannerUnitId, error, warn);
            ValidateUnit("Android interstitial", settings.androidInterstitialUnitId, error, warn);
            ValidateUnit("Android rewarded", settings.androidRewardedUnitId, error, warn);
            if (settings.enableAppOpenAds)
            {
                ValidateUnit("Android app-open", settings.androidAppOpenUnitId, error, warn);
            }

            if (string.IsNullOrWhiteSpace(settings.iosBannerUnitId) || settings.iosBannerUnitId.Contains("0000000000000000"))
            {
                warn("iOS ad units are still placeholders. Fine for an Android-only release.");
            }

            if (settings.testDeviceIds == null || settings.testDeviceIds.Length == 0)
            {
                warn("Production units with no registered test device IDs. Register your device before installing a release build, or you risk invalid traffic.");
            }

            note("Production ad units are configured. Double-check every unit belongs to the same AdMob account/app.");
        }

        private static void ValidateUnit(string label, string unitId, Action<string> error, Action<string> warn)
        {
            if (string.IsNullOrWhiteSpace(unitId) || unitId.Contains("0000000000000000"))
            {
                error(label + " ad unit is still the placeholder ca-app-pub-0000000000000000/0000000000.");
            }
            else if (!UnitIdPattern.IsMatch(unitId))
            {
                error(label + " ad unit has an unexpected format: " + unitId);
            }
            else if (unitId.Contains(GoogleTestPublisherId))
            {
                warn(label + " uses a Google TEST unit. Test units never earn revenue.");
            }
        }

        private static bool IsSdkInstalled()
        {
            // The official plugin ships as a .unitypackage (Assets/GoogleMobileAds) but the
            // GitHub package can also be consumed as a UPM package.
            return AssetDatabase.IsValidFolder(SdkFolder) ||
                   AssetDatabase.IsValidFolder(SdkPackageFolder);
        }

        private static bool HasDefine(NamedBuildTarget target, string define)
        {
            string symbols = PlayerSettings.GetScriptingDefineSymbols(target) ?? string.Empty;
            return symbols
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Any(symbol => symbol.Trim() == define);
        }
    }
}
