using System;
using System.Collections;
using UnityEngine;
#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
#endif

namespace ColorSortMaster.Ads
{
    /// <summary>
    /// Anchored adaptive banner, bottom of the screen, menu screens only.
    /// The UI reserves space for it so it never covers content or buttons.
    /// </summary>
    public class BannerAdManager : MonoBehaviour
    {
        public event Action<bool> BannerVisibilityChanged;

        private AdSettings _settings;
        private bool _initialized;
        private bool _visible;
        private float _heightPixels;
        private float _expectedHeightPixels = 132f;

        public float CurrentHeightPixels => _heightPixels;

#if GOOGLE_MOBILE_ADS
        private bool _loading;
        private int _retryAttempt;
        private Coroutine _retryRoutine;
        private BannerView _bannerView;
#endif

        public void Initialize()
        {
            if (_initialized) return;
            _settings = AdSettings.Instance;
            _initialized = true;
        }

        public void ShowBanner()
        {
            if (!_initialized || _visible) return;
            if (_settings != null && !_settings.enableAds) return;

            _visible = true;
            _heightPixels = _expectedHeightPixels;
            BannerVisibilityChanged?.Invoke(true);

#if GOOGLE_MOBILE_ADS
            CreateOrShowBannerView();
#else
            if (Application.isEditor || Debug.isDebugBuild)
            {
                Debug.Log("[Ads][Mock] Banner visible on menu screen (SDK not installed).");
            }
#endif
        }

        public void HideBanner()
        {
            if (!_visible) return;
            _visible = false;
            _heightPixels = 0f;

#if GOOGLE_MOBILE_ADS
            if (_bannerView != null)
            {
                _bannerView.Hide();
                // Destroy so it stops refreshing while the player is in gameplay.
                _bannerView.Destroy();
                _bannerView = null;
            }
            // A load that was still in flight was just destroyed; allow the next Show
            // (for example after closing Settings) to create a fresh banner.
            _loading = false;

            if (_retryRoutine != null)
            {
                StopCoroutine(_retryRoutine);
                _retryRoutine = null;
            }
#endif

            BannerVisibilityChanged?.Invoke(false);
            AdManager.Instance?.Log("Banner hidden.");
        }

#if GOOGLE_MOBILE_ADS
        private void CreateOrShowBannerView()
        {
            if (_bannerView != null)
            {
                _bannerView.Show();
                return;
            }

            if (_loading) return;

            float dpi = Screen.dpi > 1f ? Screen.dpi : 320f;
            int widthDp = Mathf.RoundToInt(Screen.width / (dpi / 160f));
            widthDp = Mathf.Clamp(widthDp, 320, 1200);

            AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(widthDp);
            _expectedHeightPixels = Mathf.Max(50f, adaptiveSize.Height) * (dpi / 160f);

            _loading = true;
            _bannerView = new BannerView(_settings.BannerUnitId, adaptiveSize, AdPosition.Bottom);

            _bannerView.OnBannerAdLoaded += () =>
            {
                _loading = false;
                _retryAttempt = 0;
                _heightPixels = _expectedHeightPixels;
                AdManager.Instance?.Log("Banner loaded.");
                if (_visible) BannerVisibilityChanged?.Invoke(true);
            };

            _bannerView.OnBannerAdLoadFailed += error =>
            {
                _loading = false;
                _heightPixels = 0f;
                AdManager.Instance?.LogWarning($"Banner load failed: {error}. Retrying with backoff.");
                if (_visible)
                {
                    // Release the reserved space until a banner actually loads.
                    BannerVisibilityChanged?.Invoke(true);
                    ScheduleRetry();
                }
            };

            _bannerView.OnAdPaid += AdRevenueLogger.Report;
            _bannerView.OnAdImpressionRecorded += () => AdManager.Instance?.Log("Banner impression recorded.");

            _bannerView.LoadAd(new AdRequest());
        }

        private void ScheduleRetry()
        {
            if (_retryRoutine != null) StopCoroutine(_retryRoutine);
            _retryAttempt = Mathf.Min(_retryAttempt + 1, 5);
            float delay = Mathf.Min(60f, Mathf.Pow(2f, _retryAttempt));
            _retryRoutine = StartCoroutine(RetryAfter(delay));
        }

        private IEnumerator RetryAfter(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            _retryRoutine = null;
            if (!_visible) yield break;

            if (_bannerView != null)
            {
                _bannerView.Destroy();
                _bannerView = null;
            }
            CreateOrShowBannerView();
        }
#endif

        private void OnDestroy()
        {
#if GOOGLE_MOBILE_ADS
            if (_bannerView != null)
            {
                _bannerView.Destroy();
                _bannerView = null;
            }
            _loading = false;
#endif
        }
    }
}
