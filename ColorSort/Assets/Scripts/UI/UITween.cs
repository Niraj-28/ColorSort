using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    /// <summary>Easing helpers + reusable UI motion coroutines.</summary>
    public static class UITween
    {
        // ------------------------------------------------------------------
        //  EASING
        // ------------------------------------------------------------------
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - Mathf.Pow(1f - t, 3f);
        }

        public static float OutQuint(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - Mathf.Pow(1f - t, 5f);
        }

        public static float InOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static float Springy(float t)
        {
            t = Mathf.Clamp01(t);
            return Mathf.Sin(t * Mathf.PI * 2.2f) * (1f - t) * 0.25f + t;
        }

        // ------------------------------------------------------------------
        //  FADE
        // ------------------------------------------------------------------
        public static IEnumerator Fade(CanvasGroup group, float to, float duration, bool unscaled = true)
        {
            if (group == null) yield break;
            float from = group.alpha;
            if (duration <= 0f)
            {
                group.alpha = to;
                yield break;
            }

            for (float t = 0f; t < duration; t += Delta(unscaled))
            {
                group.alpha = Mathf.Lerp(from, to, OutCubic(t / duration));
                yield return null;
            }
            group.alpha = to;
        }

        public static IEnumerator FadeGraphic(Graphic graphic, float to, float duration, bool unscaled = true)
        {
            if (graphic == null) yield break;
            Color start = graphic.color;
            Color end = start;
            end.a = to;
            for (float t = 0f; t < duration; t += Delta(unscaled))
            {
                graphic.color = Color.Lerp(start, end, OutCubic(t / duration));
                yield return null;
            }
            graphic.color = end;
        }

        // ------------------------------------------------------------------
        //  TRANSFORM
        // ------------------------------------------------------------------
        public static IEnumerator MoveAnchored(RectTransform rt, Vector2 to, float duration, bool unscaled = true)
        {
            if (rt == null) yield break;
            Vector2 from = rt.anchoredPosition;
            for (float t = 0f; t < duration; t += Delta(unscaled))
            {
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, OutCubic(t / duration));
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        public static IEnumerator ScaleTo(Transform tr, Vector3 to, float duration, bool unscaled = true)
        {
            if (tr == null) yield break;
            Vector3 from = tr.localScale;
            for (float t = 0f; t < duration; t += Delta(unscaled))
            {
                tr.localScale = Vector3.LerpUnclamped(from, to, OutBack(t / duration));
                yield return null;
            }
            tr.localScale = to;
        }

        public static IEnumerator RotateZ(Transform tr, float to, float duration, bool unscaled = true)
        {
            if (tr == null) yield break;
            float from = tr.localEulerAngles.z;
            for (float t = 0f; t < duration; t += Delta(unscaled))
            {
                float z = Mathf.LerpAngle(from, to, OutCubic(t / duration));
                tr.localEulerAngles = new Vector3(0f, 0f, z);
                yield return null;
            }
            tr.localEulerAngles = new Vector3(0f, 0f, to);
        }

        /// <summary>Springy entrance: scales up from <paramref name="fromScale"/> and fades in.</summary>
        public static IEnumerator PopIn(RectTransform rt, CanvasGroup group, float duration = 0.34f, float fromScale = 0.84f, float startAlpha = 0f)
        {
            if (rt == null) yield break;
            rt.localScale = Vector3.one * fromScale;
            if (group != null)
            {
                group.alpha = startAlpha;
                group.interactable = false;
                group.blocksRaycasts = true;
            }

            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, 1f, OutBack(k));
                if (group != null) group.alpha = Mathf.Lerp(startAlpha, 1f, Mathf.Clamp01(k * 2.2f));
                yield return null;
            }

            rt.localScale = Vector3.one;
            if (group != null)
            {
                group.alpha = 1f;
                group.interactable = true;
                group.blocksRaycasts = true;
            }
        }

        public static IEnumerator Punch(Transform target, float amount = 0.08f, float duration = 0.22f)
        {
            if (target == null) yield break;
            Vector3 baseScale = target.localScale;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
                target.localScale = baseScale * (1f + amount * k);
                yield return null;
            }
            target.localScale = baseScale;
        }

        public static IEnumerator Shake(RectTransform target, float strength = 16f, float duration = 0.32f)
        {
            if (target == null) yield break;
            Vector2 origin = target.anchoredPosition;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float falloff = 1f - Mathf.Clamp01(t / duration);
                float x = Mathf.Sin(t * 58f) * strength * falloff;
                target.anchoredPosition = origin + new Vector2(x, 0f);
                yield return null;
            }
            target.anchoredPosition = origin;
        }

        // ------------------------------------------------------------------
        //  TEXT COUNT UP
        // ------------------------------------------------------------------
        public static IEnumerator CountUp(Text label, int from, int to, float duration, string prefix = "", string suffix = "")
        {
            if (label == null) yield break;
            if (duration <= 0f)
            {
                label.text = $"{prefix}{to:N0}{suffix}";
                yield break;
            }

            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = OutCubic(t / duration);
                int value = Mathf.RoundToInt(Mathf.Lerp(from, to, k));
                label.text = $"{prefix}{value:N0}{suffix}";
                yield return null;
            }
            label.text = $"{prefix}{to:N0}{suffix}";
        }

        public static IEnumerator Delay(float seconds, bool unscaled = true)
        {
            for (float t = 0f; t < seconds; t += Delta(unscaled))
            {
                yield return null;
            }
        }

        /// <summary>Stagger-pop direct children of a layout container.</summary>
        public static IEnumerator StaggerChildren(Transform parent, MonoBehaviour runner, float startDelay = 0f, float stagger = 0.05f,
            float duration = 0.32f, int maxAnimated = 24)
        {
            if (parent == null || runner == null) yield break;
            yield return Delay(startDelay);

            int count = parent.childCount;
            for (int i = 0; i < count; i++)
            {
                Transform child = parent.GetChild(i);
                if (child == null) continue;
                child.gameObject.SetActive(true);
            }

            for (int i = 0; i < Mathf.Min(count, maxAnimated); i++)
            {
                Transform child = parent.GetChild(i);
                if (child == null) continue;
                CanvasGroup group = child.GetComponent<CanvasGroup>();
                if (group == null) group = child.gameObject.AddComponent<CanvasGroup>();
                RectTransform rt = child as RectTransform;
                if (rt == null) continue;
                Vector3 endScale = rt.localScale;
                rt.localScale = endScale * 0.82f;
                group.alpha = 0f;
                runner.StartCoroutine(PopInDelayed(rt, group, endScale, duration));
                if (stagger > 0f) yield return Delay(stagger);
            }
        }

        private static IEnumerator PopInDelayed(RectTransform rt, CanvasGroup group, Vector3 endScale, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                rt.localScale = endScale * Mathf.LerpUnclamped(0.82f, 1f, OutBack(k));
                group.alpha = Mathf.Clamp01(k * 2.4f);
                yield return null;
            }
            rt.localScale = endScale;
            group.alpha = 1f;
        }

        private static float Delta(bool unscaled) => unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
    }
}
