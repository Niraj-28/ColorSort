using System;
using System.Collections;
using UnityEngine;
#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
#endif

namespace ColorSortMaster.Ads
{
    /// <summary>
    /// Opt-in rewarded ads. The reward is granted only when the SDK reports a
    /// completed view and the full-screen ad has been dismissed, so closing early
    /// never pays out (required by AdMob rewarded policy).
    /// </summary>
    public class RewardedAdManager : MonoBehaviour
    {
        private AdSettings _settings;
        private bool _initialized;
        private bool _loading;
        private bool _showing;

#if GOOGLE_MOBILE_ADS
        private int _retryAttempt;
        private Coroutine _retryRoutine;
        private RewardedAd _rewardedAd;
#endif

        public bool IsReady
        {
            get
            {
#if GOOGLE_MOBILE_ADS
                return _rewardedAd != null && _rewardedAd.CanShowAd();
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
            if (_settings != null && (!_settings.enableAds || !_settings.enableRewardedAds)) return;
            if (IsReady) return;

#if GOOGLE_MOBILE_ADS
            DestroyCurrent();
            _loading = true;

            RewardedAd.Load(_settings.RewardedUnitId, new AdRequest(), (ad, error) =>
            {
                _loading = false;

                if (error != null || ad == null)
                {
                    AdManager.Instance?.LogWarning($"Rewarded failed to load: {error}. Retrying later.");
                    ScheduleRetry();
                    return;
                }

                _retryAttempt = 0;
                _rewardedAd = ad;
                _rewardedAd.OnAdPaid += AdRevenueLogger.Report;
                _rewardedAd.OnAdImpressionRecorded += () => AdManager.Instance?.Log("Rewarded impression recorded.");
                AdManager.Instance?.Log("Rewarded ad loaded.");
            });
#endif
        }

        /// <summary>
        /// Shows a rewarded ad. Exactly one of the callbacks is invoked, after the
        /// full-screen view has closed.
        /// </summary>
        public void Show(string placement, Action onCompleted, Action onSkipped)
        {
            if (!_initialized || _showing)
            {
                onSkipped?.Invoke();
                return;
            }

#if GOOGLE_MOBILE_ADS
            if (_rewardedAd == null || !_rewardedAd.CanShowAd())
            {
                Preload();
                onSkipped?.Invoke();
                return;
            }

            RewardedAd ad = _rewardedAd;
            _rewardedAd = null;
            _showing = true;

            bool rewardEarned = false;
            bool finished = false;

            void Finish()
            {
                if (finished) return;
                finished = true;
                _showing = false;

                ad.Destroy();
                Preload();

                if (rewardEarned)
                {
                    onCompleted?.Invoke();
                }
                else
                {
                    onSkipped?.Invoke();
                }
            }

            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += error =>
            {
                AdManager.Instance?.LogWarning($"Rewarded failed to show: {error}");
                Finish();
            };

            // Server-side verification metadata (optional but recommended).
            if (!string.IsNullOrEmpty(placement))
            {
                ad.SetServerSideVerificationOptions(new ServerSideVerificationOptions
                {
                    CustomData = placement
                });
            }

            try
            {
                ad.Show(reward => { rewardEarned = true; });
            }
            catch (Exception e)
            {
                AdManager.Instance?.LogWarning($"Rewarded show threw: {e.Message}");
                Finish();
            }
#else
            if (!(Application.isEditor || Debug.isDebugBuild))
            {
                onSkipped?.Invoke();
                return;
            }

            StartCoroutine(MockShow(placement, onCompleted));
#endif
        }

        private void DestroyCurrent()
        {
#if GOOGLE_MOBILE_ADS
            if (_rewardedAd != null)
            {
                _rewardedAd.Destroy();
                _rewardedAd = null;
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
        private IEnumerator MockShow(string placement, Action onCompleted)
        {
            _showing = true;
            Debug.Log($"[Ads][Mock] Rewarded ad '{placement}' played in editor. Granting reward.");
            yield return new WaitForSecondsRealtime(0.9f);
            _showing = false;
            onCompleted?.Invoke();
        }
#endif

        private void OnDestroy()
        {
            DestroyCurrent();
        }
    }
}
