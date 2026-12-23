using System.Collections;
using System.Collections.Generic;
using ColorSortMaster.Data;
using ColorSortMaster.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.Gameplay
{
    /// <summary>
    /// Renders and animates the layered liquid inside a tube.
    /// Fills layer-by-layer, drains layer-by-layer, and splashes on impact.
    /// </summary>
    public class LiquidController : MonoBehaviour
    {
        [SerializeField] private Image[] _segments = new Image[0];
        [SerializeField] private RectTransform _container;

        private int _capacity = 4;
        private readonly List<Image> _droplets = new List<Image>();

        public int VisibleCount { get; private set; }
        public int Capacity => _capacity;
        public RectTransform Container => _container != null ? _container : (RectTransform)transform;

        public void SetSegmentImages(Image[] segments, RectTransform container)
        {
            _segments = segments ?? new Image[0];
            _container = container;
            _capacity = Mathf.Max(1, _segments.Length);
        }

        public void RefreshImmediate(IReadOnlyList<int> units)
        {
            if (_segments == null) return;

            VisibleCount = units != null ? units.Count : 0;

            for (int i = 0; i < _segments.Length; i++)
            {
                Image seg = _segments[i];
                if (seg == null) continue;

                bool filled = units != null && i < units.Count;
                seg.gameObject.SetActive(filled);
                seg.rectTransform.localScale = Vector3.one;
                if (filled)
                {
                    ApplySegmentColor(seg, units[i], i);
                }
            }

            KillDroplets();
        }

        /// <summary>Animate the top layers of the target tube filling up, one layer at a time.</summary>
        public IEnumerator AnimateAddTop(int oldCount, int addedCount, int colorId, float totalDuration)
        {
            if (_segments == null || addedCount <= 0) yield break;

            float perLayer = Mathf.Max(0.05f, totalDuration / addedCount);
            int end = Mathf.Min(oldCount + addedCount, _segments.Length);

            for (int i = oldCount; i < end; i++)
            {
                Image seg = _segments[i];
                if (seg == null) continue;

                seg.gameObject.SetActive(true);
                ApplySegmentColor(seg, colorId, i);
                seg.rectTransform.localScale = new Vector3(1f, 0f, 1f);

                PlaySplashPuff(colorId, i);

                for (float t = 0f; t < perLayer; t += Time.deltaTime)
                {
                    float k = Mathf.Clamp01(t / perLayer);
                    float h = Mathf.Sin(k * Mathf.PI * 0.5f); // fast start, settle at top
                    seg.rectTransform.localScale = new Vector3(1f, h, 1f);
                    yield return null;
                }

                seg.rectTransform.localScale = Vector3.one;
            }

            VisibleCount = Mathf.Min(oldCount + addedCount, _segments.Length);
        }

        /// <summary>Animate the top layers draining away.</summary>
        public IEnumerator AnimateRemoveTop(int newCount, int removedCount, float totalDuration)
        {
            if (_segments == null || removedCount <= 0) yield break;

            float perLayer = Mathf.Max(0.05f, totalDuration / removedCount);
            int start = Mathf.Min(newCount + removedCount - 1, _segments.Length - 1);

            for (int i = start; i >= newCount; i--)
            {
                Image seg = _segments[i];
                if (seg == null) continue;

                for (float t = 0f; t < perLayer; t += Time.deltaTime)
                {
                    float k = Mathf.Clamp01(t / perLayer);
                    float h = 1f - k * k;
                    seg.rectTransform.localScale = new Vector3(1f, h, 1f);
                    yield return null;
                }

                seg.gameObject.SetActive(false);
                seg.rectTransform.localScale = Vector3.one;
            }

            VisibleCount = Mathf.Clamp(newCount, 0, _segments.Length);
        }

        /// <summary>Small droplets on the liquid surface when a layer lands.</summary>
        public void PlaySplashPuff(int colorId, int layerIndex)
        {
            if (_container == null || _segments.Length == 0) return;

            float height = _container.rect.height;
            float y = Mathf.Clamp01((layerIndex + 1f) / _segments.Length) * height;
            Color color = GameSettings.GetLiquidColor(colorId);

            for (int i = 0; i < 4; i++)
            {
                Image drop = UIBuilder.Image($"Drop_{i}", _container, "bubble", Color.white, Image.Type.Simple, false);
                Color c = Color.Lerp(color, Color.white, 0.35f);
                c.a = 0.85f;
                drop.color = c;

                RectTransform rt = drop.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                float size = Random.Range(6f, 12f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(Random.Range(-14f, 14f), y);

                _droplets.Add(drop);
                StartCoroutine(AnimateDroplet(rt, new Vector2(Random.Range(-42f, 42f), Random.Range(26f, 60f))));
            }
        }

        private IEnumerator AnimateDroplet(RectTransform rt, Vector2 velocity)
        {
            if (rt == null) yield break;
            Image img = rt.GetComponent<Image>();
            Vector2 start = rt.anchoredPosition;
            const float duration = 0.38f;

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                rt.anchoredPosition = start + velocity * k + new Vector2(0f, -90f * k * k);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, k);
                if (img != null)
                {
                    Color c = img.color;
                    c.a = Mathf.Lerp(0.85f, 0f, k);
                    img.color = c;
                }
                yield return null;
            }

            if (img != null) _droplets.Remove(img);
            if (rt != null) Destroy(rt.gameObject);
        }

        private void ApplySegmentColor(Image seg, int colorId, int layerIndex)
        {
            // Top layer a touch lighter so the liquid reads like real volume.
            Color baseColor = GameSettings.GetLiquidColor(colorId);
            Color color = layerIndex % 2 == 0 ? baseColor : Color.Lerp(baseColor, Color.white, 0.06f);
            seg.color = new Color(color.r, color.g, color.b, 1f);
        }

        private void KillDroplets()
        {
            for (int i = 0; i < _droplets.Count; i++)
            {
                if (_droplets[i] != null) Destroy(_droplets[i].gameObject);
            }
            _droplets.Clear();
        }

        private void OnDisable()
        {
            KillDroplets();
        }
    }
}
