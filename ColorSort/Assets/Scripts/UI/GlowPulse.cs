using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    /// <summary>Slow alpha pulse for glows and hint highlights.</summary>
    public class GlowPulse : MonoBehaviour
    {
        public float minAlpha = 0.12f;
        public float maxAlpha = 0.4f;
        public float speed = 1.2f;

        private Graphic _graphic;
        private float _time;

        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
        }

        private void Update()
        {
            if (_graphic == null) return;
            _time += Time.unscaledDeltaTime * speed;
            Color c = _graphic.color;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, (Mathf.Sin(_time) + 1f) * 0.5f);
            _graphic.color = c;
        }
    }
}
