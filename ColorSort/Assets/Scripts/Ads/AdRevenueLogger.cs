using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
#endif

namespace ColorSortMaster.Ads
{
    /// <summary>Structured logging for ad revenue (works with AdMob's OnAdPaid event).</summary>
    public static class AdRevenueLogger
    {
#if GOOGLE_MOBILE_ADS
        /// <summary>Called by every ad format. Also the hook for Firebase/Adjust ILAR later.</summary>
        public static void Report(AdValue adValue)
        {
            if (adValue == null) return;

            double micros = adValue.Value;
            string currency = adValue.CurrencyCode;
            string precision = adValue.Precision.ToString();

            // Useful while optimising eCPM; remove or route to your analytics in production.
            AdManager.Instance?.Log(
                $"Ad revenue: {micros / 1_000_000d:0.000000} {currency} (precision {precision})");

#if UNITY_ANDROID && !UNITY_EDITOR
            // Persist a lightweight lifetime estimate for the debug overlay / QA.
            float lifetime = PlayerPrefs.GetFloat("CSM_AdRevenueDebug", 0f);
            lifetime += (float)(micros / 1_000_000d);
            PlayerPrefs.SetFloat("CSM_AdRevenueDebug", lifetime);
#endif
        }
#endif
    }
}
