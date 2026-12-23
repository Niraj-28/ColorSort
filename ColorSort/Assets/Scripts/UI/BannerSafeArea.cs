using ColorSortMaster.Ads;
using UnityEngine;

namespace ColorSortMaster.UI
{
    /// <summary>
    /// Reserves space at the bottom of the screen while an anchored banner is visible,
    /// so the ad never overlaps content or buttons (an AdMob placement requirement).
    /// Attach to a stretched root that sits inside the safe area.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class BannerSafeArea : MonoBehaviour
    {
        [SerializeField] private float _extraPadding = 10f;

        private RectTransform _rt;
        private float _baseBottomOffset;
        private bool _subscribed;

        private void Awake()
        {
            _rt = (RectTransform)transform;
            _baseBottomOffset = _rt.offsetMin.y;
        }

        private void OnEnable()
        {
            Subscribe();
            Apply(AdManager.Instance != null && AdManager.Instance.IsBannerVisible);
        }

        private void OnDisable()
        {
            if (_subscribed && AdManager.Instance != null)
            {
                AdManager.Instance.BannerVisibilityChanged -= HandleBannerVisibility;
                _subscribed = false;
            }
        }

        private void Subscribe()
        {
            if (_subscribed || AdManager.Instance == null) return;
            AdManager.Instance.BannerVisibilityChanged += HandleBannerVisibility;
            _subscribed = true;
        }

        private void HandleBannerVisibility(bool visible)
        {
            Apply(visible);
        }

        private void Apply(bool visible)
        {
            if (_rt == null) return;

            float pixels = 0f;
            if (visible && AdManager.Instance != null)
            {
                pixels = AdManager.Instance.BannerHeightPixels;
            }

            Canvas canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null && canvas.scaleFactor > 0.0001f ? canvas.scaleFactor : 1f;
            float units = pixels / scale;
            if (units > 0f) units += _extraPadding;

            Vector2 min = _rt.offsetMin;
            min.y = _baseBottomOffset + units;
            _rt.offsetMin = min;
        }
    }
}
