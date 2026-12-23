using System;
using ColorSortMaster.Core;
using ColorSortMaster.Systems;
using UnityEngine;
#if GOOGLE_MOBILE_ADS
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace ColorSortMaster.Ads
{
    /// <summary>
    /// Central ad coordinator. Owns consent (UMP), SDK initialization, all ad formats,
    /// frequency caps and the audio/UX transitions around full-screen ads.
    ///
    /// Policy-safe by design:
    ///  - No ads are requested until UMP consent allows it.
    ///  - Banners only on menu screens, hidden instantly on gameplay / pause / victory.
    ///  - Interstitials only between levels, with level + time + session caps.
    ///  - Rewarded ads are always player-initiated and only reward a completed view.
    ///  - Never shows an interstitial right after a rewarded ad or on app launch.
    ///  - Optional app-open ads only show when returning from background on menu screens.
    /// </summary>
    public class AdManager : MonoBehaviour
    {
        public static AdManager Instance { get; private set; }

        private AdSettings _settings;
        private BannerAdManager _banner;
        private InterstitialAdManager _interstitial;
        private RewardedAdManager _rewarded;
        private AppOpenAdManager _appOpen;

        private bool _initialized;
        private bool _initializeRequested;
        private bool _bannerRequested;
        private bool _bannerVisible;
        private float _lastBannerHeight;
        private bool _fullScreenActive;
        private bool _usingMock;
        private float _lastFullScreenAdTime = -999f;
        private float _lastRewardedAdTime = -999f;
        private float _lastInterstitialTime = -999f;
        private int _sessionInterstitials;
        private float _mockBannerHeight;

        public AdSettings Settings => _settings;
        public bool IsInitialized => _initialized;
        public bool AdsAvailable => _initialized;
        public bool IsUsingMock => _usingMock;
        public bool IsBannerVisible => _bannerVisible;
        public bool IsFullScreenAdShowing => _fullScreenActive;
        public bool CanRequestAdsNow => _initialized;

        /// <summary>Actual banner height in device pixels (0 when hidden / not loaded).</summary>
        public float BannerHeightPixels => _bannerVisible ? _banner != null ? _banner.CurrentHeightPixels : _mockBannerHeight : 0f;

        public event Action<bool> BannerVisibilityChanged;
        public event Action<bool> FullScreenAdVisibilityChanged;
        public event Action PrivacyOptionsRequirementChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _settings = AdSettings.Instance;
            _banner = GetComponent<BannerAdManager>() ?? gameObject.AddComponent<BannerAdManager>();
            _interstitial = GetComponent<InterstitialAdManager>() ?? gameObject.AddComponent<InterstitialAdManager>();
            _rewarded = GetComponent<RewardedAdManager>() ?? gameObject.AddComponent<RewardedAdManager>();
            _appOpen = GetComponent<AppOpenAdManager>() ?? gameObject.AddComponent<AppOpenAdManager>();

            _banner.BannerVisibilityChanged += OnBannerVisibilityChanged;
        }

        private void Start()
        {
            if (!_settings.enableAds)
            {
                Log("Ads disabled in AdSettings.");
                return;
            }

            RequestConsentAndInitialize();
        }

        // ==================================================================
        //  CONSENT + INITIALIZATION
        // ==================================================================
        private void RequestConsentAndInitialize()
        {
            if (_initializeRequested) return;
            _initializeRequested = true;

#if GOOGLE_MOBILE_ADS
            ApplyRequestConfiguration();

            ConsentRequestParameters request = new ConsentRequestParameters
            {
                TagForUnderAgeOfConsent = _settings.underAgeOfConsent,
                ConsentDebugSettings = BuildConsentDebugSettings()
            };

            ConsentInformation.Update(request, error =>
            {
                if (error != null)
                {
                    LogWarning($"UMP update failed: {error.Message}. Falling back to cached consent.");
                }

                // Only load forms when they are actually required.
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null)
                    {
                        LogWarning($"UMP form failed: {formError.Message}");
                    }

                    NotifyPrivacyOptionsChanged();

                    if (ConsentInformation.CanRequestAds())
                    {
                        InitializeMobileAds();
                    }
                    else
                    {
                        LogWarning("Consent does not allow ad requests yet. Ads will stay off.");
                    }
                });
            });
#else
            if (Application.isEditor || Debug.isDebugBuild)
            {
                _usingMock = true;
                _initialized = true;
                Log("AdMob SDK not installed (define GOOGLE_MOBILE_ADS missing) - running in editor MOCK mode.");
                InitializeSubManagers();
            }
            else
            {
                LogWarning("AdMob SDK is not installed in this release build. All ad placements will be hidden.");
            }
#endif
        }

#if GOOGLE_MOBILE_ADS
        private void ApplyRequestConfiguration()
        {
            RequestConfiguration configuration = new RequestConfiguration
            {
                TestDeviceIds = new List<string>(_settings.testDeviceIds ?? Array.Empty<string>())
            };

            // Deprecated in the newest SDK but kept for compatibility with plugin 9.x+.
#pragma warning disable 618
            configuration.TagForChildDirectedTreatment = _settings.childDirectedTreatment
                ? TagForChildDirectedTreatment.True
                : TagForChildDirectedTreatment.False;
            configuration.TagForUnderAgeOfConsent = _settings.underAgeOfConsent
                ? TagForUnderAgeOfConsent.True
                : TagForUnderAgeOfConsent.False;
#pragma warning restore 618
            configuration.MaxAdContentRating = ToApiRating(_settings.maxAdContentRating);

            MobileAds.SetRequestConfiguration(configuration);
        }

        private ConsentDebugSettings BuildConsentDebugSettings()
        {
            ConsentDebugSettings debug = new ConsentDebugSettings();

#if UNITY_EDITOR
            debug.DebugGeography = DebugGeography.EEA;
#endif
            if (_settings.testDeviceIds != null && _settings.testDeviceIds.Length > 0)
            {
                debug.TestDeviceHashedIds = new List<string>(_settings.testDeviceIds);
            }
            return debug;
        }

        private static MaxAdContentRating ToApiRating(AdContentRatingOption option)
        {
            switch (option)
            {
                case AdContentRatingOption.G: return MaxAdContentRating.G;
                case AdContentRatingOption.PG: return MaxAdContentRating.PG;
                case AdContentRatingOption.T: return MaxAdContentRating.T;
                case AdContentRatingOption.MA: return MaxAdContentRating.MA;
                default: return MaxAdContentRating.Unspecified;
            }
        }

        private void InitializeMobileAds()
        {
            if (_initialized) return;

            if (_settings.UsingProductionUnits && (Application.isEditor || Debug.isDebugBuild))
            {
                LogWarning("Production ad units detected in a development build. Test devices must be registered to avoid invalid traffic.");
            }

            MobileAds.Initialize(status =>
            {
                _initialized = true;
                Log($"Google Mobile Ads initialized (test units: {_settings.ShouldUseTestUnits}).");
                InitializeSubManagers();
            });
        }
#else
        private void InitializeMobileAds() { }
#endif

        private void InitializeSubManagers()
        {
            _banner.Initialize();
            _interstitial.Initialize();
            _rewarded.Initialize();
            _appOpen.Initialize(CanShowAppOpenAdNow, () => SetFullScreenAdState(true), () => SetFullScreenAdState(false));

            if (_bannerRequested)
            {
                _banner.ShowBanner();
            }

            // Warm the cache so the first interstitial has a chance to be ready.
            _interstitial.Preload();
            _rewarded.Preload();
        }

        private void OnDestroy()
        {
            if (_banner != null) _banner.BannerVisibilityChanged -= OnBannerVisibilityChanged;
        }

        // ==================================================================
        //  BANNERS
        // ==================================================================
        public void ShowBanner()
        {
            _bannerRequested = true;
            if (!_initialized || !_settings.enableAds) return;
            _banner.ShowBanner();
        }

        public void HideBanner()
        {
            _bannerRequested = false;
            if (!_initialized) return;
            _banner.HideBanner();
        }

        private void OnBannerVisibilityChanged(bool visible)
        {
            float height = visible && _banner != null ? _banner.CurrentHeightPixels : 0f;

            // Re-notify when the real adaptive height arrives after the initial show,
            // so BannerSafeArea always reserves enough room for the ad.
            bool changed = _bannerVisible != visible ||
                           (visible && !Mathf.Approximately(_lastBannerHeight, height));

            _bannerVisible = visible;
            _lastBannerHeight = visible ? height : 0f;
            if (visible && _usingMock) _mockBannerHeight = 132f;
            if (changed) BannerVisibilityChanged?.Invoke(visible);
        }

        // ==================================================================
        //  INTERSTITIALS (between levels only)
        // ==================================================================
        public bool CanShowInterstitial()
        {
            if (!_settings.enableAds || !_settings.enableInterstitialAds) return false;
            if (!_initialized || _fullScreenActive) return false;
            if (_sessionInterstitials >= _settings.maxInterstitialsPerSession) return false;
            if (SaveManager.GetCompletedLevelsSinceAd() < _settings.interstitialLevelInterval) return false;
            if (Time.realtimeSinceStartup - _lastInterstitialTime < _settings.interstitialCooldownSeconds) return false;
            if (Time.realtimeSinceStartup - _lastFullScreenAdTime < _settings.fullScreenCooldownSeconds) return false;

            // Never chain ads: keep a generous gap after a rewarded view.
            if (Time.realtimeSinceStartup - _lastRewardedAdTime < 45f) return false;

            return _interstitial.IsReady;
        }

        /// <summary>
        /// Shows an interstitial at a natural transition, or calls <paramref name="onFinished"/>
        /// immediately when it is not appropriate. Always resumes the game exactly once.
        /// </summary>
        public bool TryShowInterstitial(string placement, Action onFinished)
        {
            if (!CanShowInterstitial())
            {
                onFinished?.Invoke();
                return false;
            }

            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                SetFullScreenAdState(false);
                onFinished?.Invoke();
            }

            _sessionInterstitials++;
            _lastFullScreenAdTime = Time.realtimeSinceStartup;
            _lastInterstitialTime = Time.realtimeSinceStartup;
            SaveManager.ResetCompletedLevelsSinceAd();

            SetFullScreenAdState(true);
            bool shown = _interstitial.Show(Finish);
            if (!shown)
            {
                Finish();
                return false;
            }

            Log($"Interstitial shown ({placement}). Session count: {_sessionInterstitials}");
            return true;
        }

        public void NotifyLevelCompleted()
        {
            // Level completion is recorded by SaveManager; preload for the next break.
            if (_initialized) _interstitial.Preload();
        }

        // ==================================================================
        //  REWARDED (always opt-in)
        // ==================================================================
        public bool IsRewardedAvailable =>
            _settings.enableAds && _settings.enableRewardedAds && _initialized && _rewarded.IsReady && !_fullScreenActive;

        public void ShowRewardedAd(string placement, Action onRewarded, Action onNotRewarded = null)
        {
            if (!_settings.enableAds || !_settings.enableRewardedAds || !_initialized)
            {
                onNotRewarded?.Invoke();
                return;
            }

            if (_fullScreenActive)
            {
                onNotRewarded?.Invoke();
                return;
            }

            if (!_rewarded.IsReady)
            {
                _rewarded.Preload();
                onNotRewarded?.Invoke();
                return;
            }

            _lastFullScreenAdTime = Time.realtimeSinceStartup;
            _lastRewardedAdTime = Time.realtimeSinceStartup;
            SetFullScreenAdState(true);

            _rewarded.Show(placement,
                onCompleted: () =>
                {
                    SetFullScreenAdState(false);
                    onRewarded?.Invoke();
                },
                onSkipped: () =>
                {
                    SetFullScreenAdState(false);
                    onNotRewarded?.Invoke();
                });
        }

        // ==================================================================
        //  APP OPEN (optional, background returns only)
        // ==================================================================
        private bool CanShowAppOpenAdNow()
        {
            if (!_settings.enableAds || !_settings.enableAppOpenAds) return false;
            if (!_initialized || _fullScreenActive) return false;
            if (Time.realtimeSinceStartup - _lastFullScreenAdTime < _settings.appOpenCooldownSeconds) return false;

            // Never interrupt an active puzzle or a popup. App-open ads are only
            // allowed on the two calm menu states, never mid-level or on victory.
            GameManager manager = GameManager.Instance;
            if (manager == null) return false;
            if (manager.CurrentState != GameState.Home && manager.CurrentState != GameState.LevelSelection) return false;

            if (SaveManager.GetCompletedLevelCount() < 3) return false;

            return _appOpen.IsAdAvailable;
        }

        // ==================================================================
        //  PRIVACY OPTIONS
        // ==================================================================
        public bool IsPrivacyOptionsRequired
        {
            get
            {
#if GOOGLE_MOBILE_ADS
                return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#else
                return false;
#endif
            }
        }

        public void ShowPrivacyOptionsForm(Action<bool> onFinished = null)
        {
#if GOOGLE_MOBILE_ADS
            if (ConsentInformation.PrivacyOptionsRequirementStatus != PrivacyOptionsRequirementStatus.Required)
            {
                Log("Privacy options are not required in this region.");
                onFinished?.Invoke(false);
                return;
            }

            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null)
                {
                    LogWarning($"Privacy options form error: {error.Message}");
                    onFinished?.Invoke(false);
                    return;
                }

                NotifyPrivacyOptionsChanged();

                if (ConsentInformation.CanRequestAds() && !_initialized)
                {
                    InitializeMobileAds();
                }
                onFinished?.Invoke(true);
            });
#else
            Log("Privacy options requested (mock mode - install the AdMob SDK to show the real form).");
            onFinished?.Invoke(false);
#endif
        }

        public void NotifyPrivacyOptionsChanged()
        {
            PrivacyOptionsRequirementChanged?.Invoke();
        }

        /// <summary>Debug helper: clears stored consent so the EEA flow can be tested again.</summary>
        public void ResetConsentForTesting()
        {
#if GOOGLE_MOBILE_ADS
            ConsentInformation.Reset();
            Log("Consent state reset. Restart the app to see the consent form again.");
#endif
        }

        // ==================================================================
        //  HELPERS
        // ==================================================================
        private void SetFullScreenAdState(bool active)
        {
            if (active) _lastFullScreenAdTime = Time.realtimeSinceStartup;
            _fullScreenActive = active;
            AudioManager.Instance?.SetAdPlaybackActive(active);
            FullScreenAdVisibilityChanged?.Invoke(active);
        }

        internal void Log(string message)
        {
            if (_settings != null && _settings.verboseLogging) Debug.Log($"[Ads] {message}");
        }

        internal void LogWarning(string message)
        {
            Debug.LogWarning($"[Ads] {message}");
        }
    }
}
