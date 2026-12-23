using System.Collections;
using UnityEngine;
#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
#endif

namespace ColorSortMaster.Ads
{
    /// <summary>
    /// Preloaded interstitial used only at level transitions, never during play.
    /// Retries use backoff (never an immediate retry inside the load callback).
    /// </summary>
    public class InterstitialAdManager : MonoBehaviour
    {
        private AdSettings _settings;
        private bool _initialized;
        private bool _loading;

#if GOOGLE_MOBILE_ADS
        private int _retryAttempt;
        private Coroutine _retryRoutine;
        private InterstitialAd _interstitialAd;
#endif

        public bool IsReady
        {
            get
            {
#if GOOGLE_MOBILE_ADS
                return _interstitialAd != null && _interstitialAd.CanShowAd();
#else
                return _initialized;
#endif
            }
        }

        public void Initialize()
        {
            if (_initialized) return;
            _settings = AdSettings.Instance;
            _initialized = true;
            Preload();
        }

        public void Preload()
        {
            if (!_initialized || _loading) return;
            if (_settings != null && (!_settings.enableAds || !_settings.enableInterstitialAds)) return;

            if (IsReady) return;

#if GOOGLE_MOBILE_ADS
            DestroyCurrent();
            _loading = true;

            InterstitialAd.Load(_settings.InterstitialUnitId, new AdRequest(), (ad, error) =>
            {
                _loading = false;

                if (error != null || ad == null)
                {
                    AdManager.Instance?.LogWarning($"Interstitial failed to load: {error}. Retrying later.");
                    ScheduleRetry();
                    return;
                }

                _retryAttempt = 0;
                _interstitialAd = ad;
                _interstitialAd.OnAdPaid += AdRevenueLogger.Report;
                _interstitialAd.OnAdImpressionRecorded += () => AdManager.Instance?.Log("Interstitial impression recorded.");
                AdManager.Instance?.Log("Interstitial loaded.");
            });
#endif
        }

        /// <summary>Shows the ad. Returns false when nothing was shown (caller must resume).</summary>
        public bool Show(System.Action onClosed)
        {
            if (!_initialized) return false;

#if GOOGLE_MOBILE_ADS
            if (_interstitialAd == null || !_interstitialAd.CanShowAd())
            {
                Preload();
                return false;
            }

            InterstitialAd ad = _interstitialAd;
            _interstitialAd = null;

            bool closed = false;
            void Finish()
            {
                if (closed) return;
                closed = true;
                ad.Destroy();
                Preload();
                onClosed?.Invoke();
            }

            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += error =>
            {
                AdManager.Instance?.LogWarning($"Interstitial failed to show: {error}");
                Finish();
            };
            ad.OnAdImpressionRecorded += () => AdManager.Instance?.Log("Interstitial impression recorded.");

            try
            {
                ad.Show();
            }
            catch (System.Exception e)
            {
                AdManager.Instance?.LogWarning($"Interstitial show threw: {e.Message}");
                Finish();
                return false;
            }

            return true;
#else
            if (!(Application.isEditor || Debug.isDebugBuild))
            {
                onClosed?.Invoke();
                return false;
            }

            StartCoroutine(MockShow(onClosed));
            return true;
#endif
        }

        private void DestroyCurrent()
        {
#if GOOGLE_MOBILE_ADS
            if (_interstitialAd != null)
            {
                _interstitialAd.Destroy();
                _interstitialAd = null;
            }
#endif
        }

        private void ScheduleRetry()
        {
#if GOOGLE_MOBILE_ADS
            if (!isActiveAndEnabled) return;
            if (_retryRoutine != null) StopCoroutine(_retryRoutine);
            _retryAttempt = Mathf.Min(_retryAttempt + 1, 5);
            _retryRoutine = StartCoroutine(RetryAfter(Mathf.Min(90f, Mathf.Pow(2f, _retryAttempt) * 2f)));
#endif
        }

#if GOOGLE_MOBILE_ADS
        private IEnumerator RetryAfter(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            _retryRoutine = null;
            Preload();
        }
#endif

#if !GOOGLE_MOBILE_ADS
        private IEnumerator MockShow(System.Action onClosed)
        {
            Debug.Log("[Ads][Mock] Interstitial shown between levels.");
            yield return new WaitForSecondsRealtime(0.45f);
            onClosed?.Invoke();
        }
#endif

        private void OnDestroy()
        {
            DestroyCurrent();
        }
    }
}
