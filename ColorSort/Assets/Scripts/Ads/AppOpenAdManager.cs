using System;
using System.Collections;
using UnityEngine;
#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
#endif

namespace ColorSortMaster.Ads
{
    /// <summary>
    /// Optional app-open ads. Shown only when the player returns to the app from the
    /// background, never on a cold first launch and never while a level is in progress
    /// (see <see cref="AdManager"/> gating). Disabled by default because it is the most
    /// intrusive format; enable it once retention is stable (AdMob best practice).
    /// </summary>
    public class AppOpenAdManager : MonoBehaviour
    {
        private AdSettings _settings;
        private bool _initialized;
        private bool _loading;
        private DateTime _expireTime = DateTime.MinValue;

#if GOOGLE_MOBILE_ADS
        private bool _showing;
        private bool _wasBackgrounded;
        private Func<bool> _canShow;
        private Action _onShown;
        private Action _onHidden;
        private float _appStartTime;
        private AppOpenAd _appOpenAd;
#endif

        public bool IsAdAvailable
        {
            get
            {
#if GOOGLE_MOBILE_ADS
                return _appOpenAd != null && _appOpenAd.CanShowAd() && DateTime.Now < _expireTime;
#else
                return false;
#endif
            }
        }

        public void Initialize(Func<bool> canShow, Action onShown, Action onHidden)
        {
            if (_initialized) return;
            _initialized = true;
            _settings = AdSettings.Instance;

#if GOOGLE_MOBILE_ADS
            _canShow = canShow;
            _onShown = onShown;
            _onHidden = onHidden;
            _appStartTime = Time.realtimeSinceStartup;
            AppStateEventNotifier.AppStateChanged += OnAppStateChanged;
#endif
            Load();
        }

        private void Load()
        {
            if (!_initialized || _loading) return;
            if (_settings == null || !_settings.enableAds || !_settings.enableAppOpenAds) return;
            if (IsAdAvailable) return;

#if GOOGLE_MOBILE_ADS
            DestroyCurrent();
            _loading = true;

            AppOpenAd.Load(_settings.AppOpenUnitId, new AdRequest(), (ad, error) =>
            {
                _loading = false;

                if (error != null || ad == null)
                {
                    AdManager.Instance?.LogWarning($"App open failed to load: {error}");
                    StartCoroutine(RetryLater(90f));
                    return;
                }

                _appOpenAd = ad;
                _expireTime = DateTime.Now.AddHours(4);
                _appOpenAd.OnAdPaid += AdRevenueLogger.Report;
                _appOpenAd.OnAdImpressionRecorded += () => AdManager.Instance?.Log("App open impression recorded.");
                _appOpenAd.OnAdFullScreenContentClosed += HandleClosed;
                _appOpenAd.OnAdFullScreenContentFailed += error2 =>
                {
                    AdManager.Instance?.LogWarning($"App open failed to show: {error2}");
                    HandleClosed();
                };
                AdManager.Instance?.Log("App open ad loaded.");
            });
#endif
        }

        private IEnumerator RetryLater(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Load();
        }

#if GOOGLE_MOBILE_ADS
        private void OnAppStateChanged(AppState state)
        {
            if (state == AppState.Background)
            {
                _wasBackgrounded = true;
                return;
            }

            // Require a real background -> foreground transition. SDKs often replay a
            // foreground event on cold start, which must never trigger an app-open ad.
            if (state != AppState.Foreground || !_wasBackgrounded) return;
            _wasBackgrounded = false;

            if (Time.realtimeSinceStartup - _appStartTime < 8f) return;

            TryShow();
        }

        private void TryShow()
        {
            if (!_initialized || _showing) return;
            if (!IsAdAvailable) return;
            if (_canShow != null && !_canShow()) return;

            _showing = true;
            _onShown?.Invoke();

            _appOpenAd.Show();
        }

        private void HandleClosed()
        {
            if (!_showing) return;
            _showing = false;
            DestroyCurrent();
            _onHidden?.Invoke();
            Load();
        }
#else
        private void TryShow() { }
#endif

        private void DestroyCurrent()
        {
#if GOOGLE_MOBILE_ADS
            if (_appOpenAd != null)
            {
                _appOpenAd.Destroy();
                _appOpenAd = null;
            }
#endif
            _expireTime = DateTime.MinValue;
        }

        private void OnDestroy()
        {
#if GOOGLE_MOBILE_ADS
            AppStateEventNotifier.AppStateChanged -= OnAppStateChanged;
#endif
            DestroyCurrent();
        }
    }
}
