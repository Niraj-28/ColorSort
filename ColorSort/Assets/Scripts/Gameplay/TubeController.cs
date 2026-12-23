using System.Collections;
using ColorSortMaster.Data;
using ColorSortMaster.Systems;
using ColorSortMaster.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.Gameplay
{
    /// <summary>
    /// One tube: presentation, juice and the pour choreography.
    /// Visual root handles lift/tilt/scale; the root itself is laid out by LevelManager.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class TubeController : MonoBehaviour
    {
        [SerializeField] private RectTransform _visualRoot;
        [SerializeField] private RectTransform _liquidRoot;
        [SerializeField] private RectTransform _mouth;
        [SerializeField] private Image _outlineImage;
        [SerializeField] private Image _glowRing;
        [SerializeField] private CanvasGroup _visualGroup;
        [SerializeField] private GameObject _completedBadge;
        [SerializeField] private LiquidController _liquidController;
        [SerializeField] private Button _button;

        private const float SelectLift = 36f;
        private const float PourTiltAngle = 58f;
        private const float SelectedScale = 1.08f;

        private Coroutine _activeMotion;
        private Coroutine _hintRoutine;
        private Coroutine _flashRoutine;
        private System.Action<int> _onClicked;
        private bool _isCompleted;
        private bool _isSelected;
        private bool _isHinted;
        private bool _inputLocked;
        private Vector2 _rootPosition;

        public int TubeIndex { get; private set; }
        public LiquidController Liquid => _liquidController;
        public bool IsCompleted => _isCompleted;

        private void Awake()
        {
            if (_button == null) _button = GetComponent<Button>();
            if (_liquidController == null) _liquidController = GetComponentInChildren<LiquidController>();
            if (_visualRoot == null) _visualRoot = transform as RectTransform;
            if (_visualGroup == null) _visualGroup = GetComponentInChildren<CanvasGroup>();
        }

        public void ConfigureReferences(
            RectTransform visualRoot,
            RectTransform liquidRoot,
            RectTransform mouth,
            Image outlineImage,
            Image glowRing,
            CanvasGroup visualGroup,
            GameObject completedBadge,
            LiquidController liquidController)
        {
            _visualRoot = visualRoot;
            _liquidRoot = liquidRoot;
            _mouth = mouth;
            _outlineImage = outlineImage;
            _glowRing = glowRing;
            _visualGroup = visualGroup;
            _completedBadge = completedBadge;
            _liquidController = liquidController;
        }

        public void Setup(int index, System.Action<int> onClicked)
        {
            TubeIndex = index;
            _onClicked = onClicked;
            _rootPosition = ((RectTransform)transform).anchoredPosition;

            if (_button != null)
            {
                _button.onClick.RemoveAllListeners();
                _button.onClick.AddListener(HandleClick);
            }

            ResetVisualState();
        }

        private void HandleClick()
        {
            if (_inputLocked) return;
            _onClicked?.Invoke(TubeIndex);
        }

        public void SetInputLocked(bool locked)
        {
            _inputLocked = locked;
            if (_button != null) _button.interactable = !locked;
        }

        public void SyncData(TubeData data)
        {
            if (data == null) return;
            _liquidController?.RefreshImmediate(data.Units);
            UpdateCompletionVisual(data.IsCompletedUniform);
        }

        // ==================================================================
        //  STATES
        // ==================================================================
        public void UpdateCompletionVisual(bool completed)
        {
            bool newlyCompleted = !_isCompleted && completed;
            _isCompleted = completed;

            if (_completedBadge != null)
            {
                bool showing = _completedBadge.activeSelf;
                if (completed && !showing)
                {
                    _completedBadge.SetActive(true);
                    _completedBadge.transform.localScale = Vector3.zero;
                    StartCoroutine(UITween.ScaleTo(_completedBadge.transform, Vector3.one, 0.32f));
                }
                else if (!completed && showing)
                {
                    _completedBadge.SetActive(false);
                }
            }

            RefreshOutlineColor();

            if (newlyCompleted && gameObject.activeInHierarchy)
            {
                StartCoroutine(CelebrateRoutine());
            }
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            if (selected) SetHintHighlight(false);

            RefreshOutlineColor();
            UpdateGlow();

            Vector2 targetPos = selected ? new Vector2(0f, SelectLift) : Vector2.zero;
            float targetRot = selected ? -3.5f : 0f;
            float targetScale = selected ? SelectedScale : 1f;

            StartVisualMotion(MoveToRoutine(targetPos, targetRot, targetScale, GameSettings.SelectDuration, true));
        }

        public void SetHintHighlight(bool highlighted)
        {
            _isHinted = highlighted;
            if (_hintRoutine != null)
            {
                StopCoroutine(_hintRoutine);
                _hintRoutine = null;
            }
            if (_glowRing != null) _glowRing.gameObject.SetActive(highlighted || _isSelected);

            RefreshOutlineColor();

            if (highlighted)
            {
                _hintRoutine = StartCoroutine(HintPulseRoutine());
            }
        }

        public void PlayInvalidBump()
        {
            StartCoroutine(ShakeRoutine());
            FlashOutline(GameSettings.DangerColor, 0.35f);
        }

        public void PlayEntrance(float delay)
        {
            StartCoroutine(EntranceRoutine(delay));
        }

        // ==================================================================
        //  POUR CHOREOGRAPHY
        // ==================================================================
        public void PlayPourTo(
            TubeController target,
            int amount,
            int colorId,
            int srcNewCount,
            int dstOldCount,
            bool dstCompletedAfter,
            bool srcCompletedAfter,
            PourFX fx,
            System.Action onFinished)
        {
            _isSelected = false;
            _isHinted = false;
            UpdateGlow();
            RefreshOutlineColor();

            transform.SetAsLastSibling();
            StartVisualMotion(PourSequenceRoutine(
                target, amount, colorId, srcNewCount, dstOldCount, dstCompletedAfter, srcCompletedAfter, fx, onFinished));
        }

        private IEnumerator PourSequenceRoutine(
            TubeController target,
            int amount,
            int colorId,
            int srcNewCount,
            int dstOldCount,
            bool dstCompletedAfter,
            bool srcCompletedAfter,
            PourFX fx,
            System.Action onFinished)
        {
            if (_visualRoot == null || target == null)
            {
                onFinished?.Invoke();
                yield break;
            }

            RectTransform board = transform.parent as RectTransform;
            RectTransform selfRt = (RectTransform)transform;
            float width = selfRt.rect.width > 1f ? selfRt.rect.width : 110f;
            float height = selfRt.rect.height > 1f ? selfRt.rect.height : 300f;

            Vector2 selfBoard = board != null
                ? (Vector2)board.InverseTransformPoint(selfRt.position)
                : selfRt.anchoredPosition;
            Vector2 targetBoard = board != null
                ? (Vector2)board.InverseTransformPoint(target.transform.position)
                : (Vector2)target.transform.position;

            float dir = targetBoard.x >= selfBoard.x ? 1f : -1f;
            float angle = -dir * PourTiltAngle;

            // Put the source mouth slightly above and inside the target opening.
            Vector2 desiredMouth = targetBoard + new Vector2(dir * width * 0.22f, height * 0.78f);
            float mouthOffsetY = height * 0.44f;
            Vector2 rotatedMouth = Quaternion.Euler(0f, 0f, angle) * new Vector3(0f, mouthOffsetY);
            Vector2 pourVisualPos = desiredMouth - selfBoard - rotatedMouth;

            // 1. Tilt over the target.
            yield return MoveToRoutine(pourVisualPos, angle, 1.04f, GameSettings.PourTiltDuration, true);
            yield return CounterTiltLiquid(angle, 0.14f);

            // 2. Pour.
            float pourDuration = Mathf.Clamp(0.12f + amount * GameSettings.PourUnitDuration, 0.18f, 0.7f);

            if (fx != null)
            {
                fx.Play(GetMouthBoardPosition(), target.GetSurfaceBoardPosition(), colorId);
            }

            bool removeDone = false;
            bool addDone = false;

            if (_liquidController != null)
            {
                StartCoroutine(RunThen(_liquidController.AnimateRemoveTop(srcNewCount, amount, pourDuration), () => removeDone = true));
            }
            else removeDone = true;

            if (target.Liquid != null)
            {
                StartCoroutine(RunThen(target.Liquid.AnimateAddTop(dstOldCount, amount, colorId, pourDuration), () => addDone = true));
            }
            else addDone = true;

            while (!removeDone || !addDone)
            {
                yield return null;
            }

            if (fx != null) fx.Stop();

            target.UpdateCompletionVisual(dstCompletedAfter);
            UpdateCompletionVisual(srcCompletedAfter);

            // 3. Return to the slot with a soft spring.
            StartCoroutine(CounterTiltLiquid(0f, GameSettings.PourReturnDuration));
            yield return MoveToRoutine(Vector2.zero, 0f, 1f, GameSettings.PourReturnDuration, false);

            _activeMotion = null;
            onFinished?.Invoke();
        }

        /// <summary>Keeps liquid level while the glass tilts (very satisfying detail).</summary>
        private IEnumerator CounterTiltLiquid(float targetAngle, float duration)
        {
            if (_liquidRoot == null) yield break;

            float from = _liquidRoot.localEulerAngles.z;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                _liquidRoot.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpAngle(from, targetAngle, k * k * (3f - 2f * k)));
                yield return null;
            }
            _liquidRoot.localEulerAngles = new Vector3(0f, 0f, targetAngle);
        }

        private IEnumerator RunThen(IEnumerator routine, System.Action onDone)
        {
            yield return StartCoroutine(routine);
            onDone?.Invoke();
        }

        // ==================================================================
        //  POSITIONS (board space, used by PourFX)
        // ==================================================================
        public Vector2 GetMouthBoardPosition()
        {
            RectTransform board = transform.parent as RectTransform;
            Transform source = _mouth != null ? (Transform)_mouth : transform;
            return board != null
                ? (Vector2)board.InverseTransformPoint(source.position)
                : (Vector2)source.position;
        }

        public Vector2 GetSurfaceBoardPosition()
        {
            RectTransform board = transform.parent as RectTransform;
            if (_liquidRoot == null)
            {
                return GetMouthBoardPosition();
            }

            int capacity = 4;
            float ratio = 0f;
            if (_liquidController != null)
            {
                capacity = Mathf.Max(1, _liquidController.Capacity);
                ratio = Mathf.Clamp01(_liquidController.VisibleCount / (float)capacity);
            }

            Rect rect = _liquidRoot.rect;
            Vector3 local = new Vector3(rect.center.x, rect.yMin + rect.height * ratio, 0f);
            Vector3 world = _liquidRoot.TransformPoint(local);
            return board != null ? (Vector2)board.InverseTransformPoint(world) : (Vector2)world;
        }

        // ==================================================================
        //  MOTION
        // ==================================================================
        private void StartVisualMotion(IEnumerator routine)
        {
            if (_activeMotion != null) StopCoroutine(_activeMotion);
            _activeMotion = StartCoroutine(routine);
        }

        private IEnumerator MoveToRoutine(Vector2 targetPos, float targetZRot, float targetScale, float duration, bool easeBack)
        {
            if (_visualRoot == null) yield break;

            Vector2 startPos = _visualRoot.anchoredPosition;
            float startRot = NormalizeAngle(_visualRoot.localEulerAngles.z);
            Vector3 startScale = _visualRoot.localScale;
            Vector3 endScale = Vector3.one * targetScale;

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                float eased = easeBack ? UITween.OutBack(k) : UITween.OutCubic(k);
                _visualRoot.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, eased);
                _visualRoot.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpAngle(startRot, targetZRot, Mathf.Clamp01(eased)));
                _visualRoot.localScale = Vector3.LerpUnclamped(startScale, endScale, eased);
                yield return null;
            }

            _visualRoot.anchoredPosition = targetPos;
            _visualRoot.localEulerAngles = new Vector3(0f, 0f, targetZRot);
            _visualRoot.localScale = endScale;
        }

        private IEnumerator EntranceRoutine(float delay)
        {
            RectTransform root = (RectTransform)transform;
            Vector3 finalScale = Vector3.one;
            Vector2 finalPos = _rootPosition;

            root.localScale = finalScale * 0.72f;
            root.anchoredPosition = finalPos + new Vector2(0f, -90f);
            if (_visualGroup != null) _visualGroup.alpha = 0f;

            if (delay > 0f)
            {
                yield return UITween.Delay(delay, false);
            }

            const float duration = GameSettings.TubeEntranceDuration;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                root.localScale = finalScale * Mathf.LerpUnclamped(0.72f, 1f, UITween.OutBack(k));
                root.anchoredPosition = Vector2.LerpUnclamped(finalPos + new Vector2(0f, -90f), finalPos, UITween.OutCubic(k));
                if (_visualGroup != null) _visualGroup.alpha = Mathf.Clamp01(k * 2.2f);
                yield return null;
            }

            root.localScale = finalScale;
            root.anchoredPosition = finalPos;
            if (_visualGroup != null) _visualGroup.alpha = 1f;
        }

        private IEnumerator CelebrateRoutine()
        {
            if (_visualRoot == null) yield break;

            AudioManager.Instance?.PlayComplete();
            HapticsManager.VibrateLight();

            RectTransform confettiParent = transform.parent as RectTransform;
            if (confettiParent != null)
            {
                ConfettiBurst.PlayBurst(confettiParent, _visualRoot.anchoredPosition, 14);
            }

            const float duration = 0.55f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                float bounce = Mathf.Sin(k * Mathf.PI * 2.6f) * (1f - k) * 0.16f;
                _visualRoot.localScale = Vector3.one * (1f + bounce);
                yield return null;
            }
            _visualRoot.localScale = Vector3.one;
        }

        private IEnumerator ShakeRoutine()
        {
            if (_visualRoot == null) yield break;

            Vector2 origin = _isSelected ? new Vector2(0f, SelectLift) : Vector2.zero;
            const float duration = 0.3f;

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float falloff = 1f - Mathf.Clamp01(t / duration);
                float offsetX = Mathf.Sin(t * 58f) * 16f * falloff;
                _visualRoot.anchoredPosition = origin + new Vector2(offsetX, 0f);
                yield return null;
            }

            _visualRoot.anchoredPosition = origin;
        }

        private IEnumerator HintPulseRoutine()
        {
            float time = 0f;
            while (_isHinted)
            {
                time += Time.unscaledDeltaTime;
                float pulse = (Mathf.Sin(time * 5f) + 1f) * 0.5f;
                if (_outlineImage != null)
                {
                    Color c = Color.Lerp(GameSettings.GoldColor, Color.white, pulse * 0.35f);
                    c.a = Mathf.Lerp(0.6f, 1f, pulse);
                    _outlineImage.color = c;
                }
                if (_glowRing != null)
                {
                    Color g = GameSettings.GoldColor;
                    g.a = Mathf.Lerp(0.12f, 0.4f, pulse);
                    _glowRing.color = g;
                }
                yield return null;
            }

            RefreshOutlineColor();
            UpdateGlow();
        }

        private void FlashOutline(Color color, float duration)
        {
            if (_outlineImage == null) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine(color, duration));
        }

        private IEnumerator FlashRoutine(Color color, float duration)
        {
            if (_outlineImage == null) yield break;
            Color original = _outlineImage.color;
            _outlineImage.color = color;

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                _outlineImage.color = Color.Lerp(color, GameSettings.TubeOutlineColor, k);
                yield return null;
            }

            _outlineImage.color = original;
            RefreshOutlineColor();
        }

        private void ResetVisualState()
        {
            _isSelected = false;
            _isHinted = false;
            _isCompleted = false;
            _inputLocked = false;

            if (_visualRoot != null)
            {
                _visualRoot.anchoredPosition = Vector2.zero;
                _visualRoot.localEulerAngles = Vector3.zero;
                _visualRoot.localScale = Vector3.one;
            }
            if (_liquidRoot != null) _liquidRoot.localEulerAngles = Vector3.zero;
            if (_completedBadge != null) _completedBadge.SetActive(false);
            if (_visualGroup != null) _visualGroup.alpha = 1f;

            UpdateGlow();
            RefreshOutlineColor();
        }

        private void UpdateGlow()
        {
            if (_glowRing == null) return;

            bool show = _isSelected || _isHinted;
            _glowRing.gameObject.SetActive(show);
            if (!show) return;

            Color color = _isHinted ? GameSettings.GoldColor : GameSettings.AccentLightColor;
            color.a = _isSelected ? 0.28f : 0.2f;
            _glowRing.color = color;
        }

        private void RefreshOutlineColor()
        {
            if (_outlineImage == null) return;

            if (_isHinted)
            {
                _outlineImage.color = GameSettings.GoldColor;
            }
            else if (_isSelected)
            {
                _outlineImage.color = GameSettings.AccentLightColor;
            }
            else if (_isCompleted)
            {
                _outlineImage.color = GameSettings.TubeCompletedOutlineColor;
            }
            else
            {
                _outlineImage.color = GameSettings.TubeOutlineColor;
            }
        }

        private static float NormalizeAngle(float angle)
        {
            while (angle > 180f) angle -= 360f;
            while (angle < -180f) angle += 360f;
            return angle;
        }
    }
}
