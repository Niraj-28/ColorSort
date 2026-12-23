using UnityEngine;

namespace ColorSortMaster.UI
{
    /// <summary>A specular highlight that sweeps across a button every few seconds.</summary>
    public class ShineSweep : MonoBehaviour
    {
        public float sweepDuration = 1.1f;
        public float idleDuration = 3.2f;

        private RectTransform _rt;
        private RectTransform _parent;
        private float _timer;
        private float _width;

        private void Awake()
        {
            _rt = transform as RectTransform;
            _parent = transform.parent as RectTransform;
        }

        private void OnEnable()
        {
            RefreshParent();
            _timer = 0f;
        }

        private void Update()
        {
            RefreshParent();
            if (_rt == null || _parent == null || _width <= 1f) return;

            _timer += Time.unscaledDeltaTime;
            float cycle = sweepDuration + idleDuration;
            float t = _timer % cycle;

            if (t > sweepDuration)
            {
                _rt.anchoredPosition = new Vector2(-_width * 1.4f, _rt.anchoredPosition.y);
                return;
            }

            float k = t / sweepDuration;
            float x = Mathf.Lerp(-_width * 1.4f, _width * 1.4f, k * k * (3f - 2f * k));
            _rt.anchoredPosition = new Vector2(x, _rt.anchoredPosition.y);
        }

        private void RefreshParent()
        {
            if (_parent == null) _parent = transform.parent as RectTransform;
            if (_parent != null) _width = _parent.rect.width;
        }
    }
}
