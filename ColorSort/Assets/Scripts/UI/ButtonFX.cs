using System.Collections;
using ColorSortMaster.Systems;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    /// <summary>
    /// Tactile press feedback for every button: quick squash on press,
    /// springy release, optional click SFX + haptic tick.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ButtonFX : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerEnterHandler
    {
        public bool playClickSound = true;
        public bool haptic = false;
        public float pressScale = 0.955f;

        private Button _button;
        private RectTransform _rt;
        private Coroutine _scaleRoutine;
        private bool _pressed;

        private void Awake()
        {
            _rt = (RectTransform)transform;
            _button = GetComponent<Button>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            // Subtle hover lift for mouse / editor playtesting.
            if (eventData.pointerId < 0) return;
            if (!IsInteractable()) return;
            AnimateTo(1.03f, 0.12f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsInteractable()) return;
            _pressed = true;
            AnimateTo(pressScale, 0.07f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            AnimateTo(1f, 0.22f);

            if (IsInteractable())
            {
                if (playClickSound) AudioManager.Instance?.PlayButtonClick();
                if (haptic) HapticsManager.VibrateLight();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _pressed = false;
            AnimateTo(1f, 0.18f);
        }

        private bool IsInteractable()
        {
            return _button == null || _button.IsInteractable();
        }

        private void AnimateTo(float scale, float duration)
        {
            if (_rt == null) return;
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(ScaleRoutine(scale, duration));
        }

        private IEnumerator ScaleRoutine(float scale, float duration)
        {
            Vector3 from = _rt.localScale;
            Vector3 to = Vector3.one * scale;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                _rt.localScale = Vector3.LerpUnclamped(from, to, k * k * (3f - 2f * k));
                yield return null;
            }
            _rt.localScale = to;
            _scaleRoutine = null;
        }
    }
}
