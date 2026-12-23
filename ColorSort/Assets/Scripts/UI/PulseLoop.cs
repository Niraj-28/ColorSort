using UnityEngine;

namespace ColorSortMaster.UI
{
    /// <summary>Soft breathing scale, ideal for primary CTAs.</summary>
    public class PulseLoop : MonoBehaviour
    {
        public float amount = 0.025f;
        public float speed = 1.6f;

        private Vector3 _baseScale;
        private float _time;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            _time = 0f;
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime * speed;
            float k = 1f + Mathf.Sin(_time) * amount;
            transform.localScale = new Vector3(_baseScale.x * k, _baseScale.y * k, 1f);
        }
    }
}
