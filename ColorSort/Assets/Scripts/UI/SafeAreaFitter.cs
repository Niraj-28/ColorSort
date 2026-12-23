using UnityEngine;

namespace ColorSortMaster.UI
{
    /// <summary>
    /// Insets a RectTransform to the device safe area (notches, punch-holes, gesture bars).
    /// Re-applies automatically on rotation / resolution changes.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [ExecuteAlways]
    public class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private bool _applyTop = true;
        [SerializeField] private bool _applyBottom = true;
        [SerializeField] private bool _applyLeft = true;
        [SerializeField] private bool _applyRight = true;

        private RectTransform _rt;
        private Rect _lastSafeArea;
        private Vector2Int _lastResolution;

        private void Awake()
        {
            _rt = (RectTransform)transform;
            Apply();
        }

        private void OnEnable()
        {
            if (_rt == null) _rt = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            if (_rt == null) return;
            Vector2Int resolution = new Vector2Int(Screen.width, Screen.height);
            if (Screen.safeArea != _lastSafeArea || resolution != _lastResolution)
            {
                Apply();
            }
        }

        private void Apply()
        {
            Rect safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f) return;

            _lastSafeArea = safe;
            _lastResolution = new Vector2Int(Screen.width, Screen.height);

            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            if (!_applyLeft) min.x = 0f;
            if (!_applyRight) max.x = 1f;
            if (!_applyBottom) min.y = 0f;
            if (!_applyTop) max.y = 1f;

            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
