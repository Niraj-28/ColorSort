using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    /// <summary>Reusable animated status pill (slide + fade).</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ToastUI : MonoBehaviour
    {
        [SerializeField] private Text _label;
        [SerializeField] private float _holdSeconds = 2.1f;

        private CanvasGroup _group;
        private RectTransform _rt;
        private Vector2 _home;
        private Coroutine _routine;
        private bool _homeCached;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _rt = (RectTransform)transform;
            if (_label == null) _label = GetComponentInChildren<Text>(true);

            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        private void OnEnable()
        {
            if (!_homeCached && _rt != null)
            {
                _home = _rt.anchoredPosition;
                _homeCached = true;
            }
        }

        public void Show(string message)
        {
            if (string.IsNullOrEmpty(message) || _rt == null) return;

            if (!_homeCached)
            {
                _home = _rt.anchoredPosition;
                _homeCached = true;
            }

            if (_label != null) _label.text = message;

            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(ShowRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            _group.alpha = 0f;
            _rt.anchoredPosition = _home + new Vector2(0f, -24f);

            const float inDuration = 0.22f;
            for (float t = 0f; t < inDuration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / inDuration);
                _group.alpha = k;
                _rt.anchoredPosition = Vector2.LerpUnclamped(_home + new Vector2(0f, -24f), _home, UITween.OutCubic(k));
                yield return null;
            }

            _group.alpha = 1f;
            _rt.anchoredPosition = _home;

            yield return new WaitForSecondsRealtime(_holdSeconds);

            const float outDuration = 0.25f;
            for (float t = 0f; t < outDuration; t += Time.unscaledDeltaTime)
            {
                _group.alpha = 1f - Mathf.Clamp01(t / outDuration);
                yield return null;
            }

            _group.alpha = 0f;
            _routine = null;
        }
    }
}
