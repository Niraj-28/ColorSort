using UnityEngine;

namespace ColorSortMaster.UI
{
    /// <summary>Continuous bobbing + rocking. Used by the logo tubes on Home.</summary>
    public class FloatLoop : MonoBehaviour
    {
        public float amplitudeY = 12f;
        public float amplitudeX = 0f;
        public float rotateAmplitude = 3f;
        public float speed = 1f;
        public float phase = 0f;

        private RectTransform _rt;
        private Vector2 _basePosition;
        private float _baseRotation;
        private float _time;

        private void Awake()
        {
            _rt = transform as RectTransform;
            if (_rt != null) _basePosition = _rt.anchoredPosition;
            _baseRotation = transform.localEulerAngles.z;
            _time = phase;
        }

        private void OnEnable()
        {
            if (_rt != null) _basePosition = _rt.anchoredPosition;
        }

        private void Update()
        {
            if (_rt == null) return;
            _time += Time.unscaledDeltaTime * speed;

            float s = Mathf.Sin(_time);
            _rt.anchoredPosition = _basePosition + new Vector2(amplitudeX * s, amplitudeY * s);

            if (Mathf.Abs(rotateAmplitude) > 0.01f)
            {
                _rt.localEulerAngles = new Vector3(0f, 0f, _baseRotation + rotateAmplitude * Mathf.Sin(_time * 0.8f + 0.9f));
            }
        }
    }
}
