using System.Collections;
using ColorSortMaster.Data;
using ColorSortMaster.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.Gameplay
{
    /// <summary>
    /// The liquid stream + splash effects used while one tube pours into another.
    /// Lives on the board so it can draw above every tube.
    /// </summary>
    public class PourFX : MonoBehaviour
    {
        private RectTransform _streamRoot;
        private Image _streamOuter;
        private Image _streamInner;
        private Image _endGlow;

        private Coroutine _dropletLoop;
        private Coroutine _fadeRoutine;
        private bool _active;
        private float _time;
        private int _colorId;
        private Vector2 _from;
        private Vector2 _to;
        private float _length;
        private float _baseAngle;

        public static PourFX Create(RectTransform board)
        {
            if (board == null) return null;

            GameObject go = new GameObject("PourFX", typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(board, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();

            PourFX fx = go.AddComponent<PourFX>();
            fx.Build();
            return fx;
        }

        private void Build()
        {
            GameObject root = new GameObject("StreamRoot", typeof(RectTransform));
            _streamRoot = (RectTransform)root.transform;
            _streamRoot.SetParent(transform, false);
            _streamRoot.anchorMin = _streamRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _streamRoot.pivot = new Vector2(0.5f, 0.5f);
            _streamRoot.sizeDelta = Vector2.zero;

            _streamOuter = UIBuilder.Image("StreamOuter", _streamRoot, "rounded", Color.white, Image.Type.Sliced, false);
            _streamOuter.rectTransform.anchorMin = _streamOuter.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _streamOuter.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _streamOuter.rectTransform.sizeDelta = new Vector2(24f, 10f);

            _streamInner = UIBuilder.Image("StreamInner", _streamRoot, "rounded", Color.white, Image.Type.Sliced, false);
            _streamInner.rectTransform.anchorMin = _streamInner.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _streamInner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _streamInner.rectTransform.sizeDelta = new Vector2(9f, 10f);

            _endGlow = UIBuilder.Image("EndGlow", transform, "glow", Color.white, Image.Type.Simple, false);
            _endGlow.rectTransform.anchorMin = _endGlow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _endGlow.rectTransform.sizeDelta = new Vector2(120f, 120f);

            SetVisible(false);
        }

        public void Play(Vector2 fromBoardLocal, Vector2 toBoardLocal, int colorId)
        {
            _colorId = colorId;
            _from = ToLocal(fromBoardLocal);
            _to = ToLocal(toBoardLocal);
            _active = true;
            _time = 0f;

            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
                _fadeRoutine = null;
            }

            LayoutStream();
            SetVisible(true);

            Color liquid = GameSettings.GetLiquidColor(colorId);
            _streamOuter.color = new Color(liquid.r, liquid.g, liquid.b, 0.92f);
            _streamInner.color = new Color(
                GameSettings.GetLiquidHighlight(colorId).r,
                GameSettings.GetLiquidHighlight(colorId).g,
                GameSettings.GetLiquidHighlight(colorId).b,
                0.85f);
            _endGlow.color = new Color(liquid.r, liquid.g, liquid.b, 0.3f);

            SpawnRing();

            if (_dropletLoop != null) StopCoroutine(_dropletLoop);
            _dropletLoop = StartCoroutine(DropletLoop());
        }

        public void Stop()
        {
            if (!_active) return;
            _active = false;

            if (_dropletLoop != null)
            {
                StopCoroutine(_dropletLoop);
                _dropletLoop = null;
            }

            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeOutRoutine());
        }

        private void Update()
        {
            if (!_active || _streamRoot == null) return;

            _time += Time.deltaTime;

            // Subtle flowing width + a gentle wobble makes the stream feel like liquid.
            float wobble = 1f + Mathf.Sin(_time * 26f) * 0.1f;
            _streamOuter.rectTransform.sizeDelta = new Vector2(24f * wobble, Mathf.Max(1f, _length));
            _streamInner.rectTransform.sizeDelta = new Vector2(9f * wobble, Mathf.Max(1f, _length));
            _streamRoot.localEulerAngles = new Vector3(0f, 0f, _baseAngle + Mathf.Sin(_time * 18f) * 0.6f);

            if (_endGlow != null)
            {
                Color c = _endGlow.color;
                c.a = 0.22f + (Mathf.Sin(_time * 12f) + 1f) * 0.09f;
                _endGlow.color = c;
                float scale = 1f + Mathf.Sin(_time * 10f) * 0.08f;
                _endGlow.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void LayoutStream()
        {
            if (_streamRoot == null) return;

            Vector2 delta = _to - _from;
            _length = delta.magnitude;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 90f;
            _baseAngle = angle;

            _streamRoot.anchoredPosition = (_from + _to) * 0.5f;
            _streamRoot.localEulerAngles = new Vector3(0f, 0f, angle);

            _streamOuter.rectTransform.sizeDelta = new Vector2(24f, Mathf.Max(1f, _length + 18f));
            _streamInner.rectTransform.sizeDelta = new Vector2(9f, Mathf.Max(1f, _length + 18f));

            if (_endGlow != null)
            {
                _endGlow.rectTransform.anchoredPosition = _to;
            }
        }

        private IEnumerator FadeOutRoutine()
        {
            float duration = 0.12f;
            Color outer = _streamOuter.color;
            Color inner = _streamInner.color;
            Color glow = _endGlow != null ? _endGlow.color : Color.clear;

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Clamp01(t / duration);
                _streamOuter.color = new Color(outer.r, outer.g, outer.b, outer.a * k);
                _streamInner.color = new Color(inner.r, inner.g, inner.b, inner.a * k);
                if (_endGlow != null) _endGlow.color = new Color(glow.r, glow.g, glow.b, glow.a * k);
                yield return null;
            }

            SetVisible(false);
            _fadeRoutine = null;
        }

        private void SetVisible(bool visible)
        {
            if (_streamRoot != null) _streamRoot.gameObject.SetActive(visible);
            if (_endGlow != null) _endGlow.gameObject.SetActive(visible);
        }

        private void SpawnRing()
        {
            Image ring = UIBuilder.Image("SplashRing", transform, "ring", Color.white, Image.Type.Simple, false);
            Color liquid = GameSettings.GetLiquidHighlight(_colorId);
            ring.color = new Color(liquid.r, liquid.g, liquid.b, 0.5f);
            RectTransform rt = ring.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = _to;
            rt.sizeDelta = new Vector2(30f, 14f);
            StartCoroutine(AnimateRing(rt, ring));
        }

        private IEnumerator AnimateRing(RectTransform rt, Image img)
        {
            const float duration = 0.42f;
            Color baseColor = img.color;

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                float scale = Mathf.Lerp(0.6f, 3.2f, k);
                rt.localScale = new Vector3(scale, scale * 0.6f, 1f);
                img.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - k));
                yield return null;
            }

            Destroy(rt.gameObject);
        }

        private IEnumerator DropletLoop()
        {
            while (true)
            {
                SpawnDroplet();
                yield return new WaitForSeconds(Random.Range(0.06f, 0.13f));
            }
        }

        private void SpawnDroplet()
        {
            Image drop = UIBuilder.Image("Droplet", transform, "bubble", Color.white, Image.Type.Simple, false);
            Color liquid = GameSettings.GetLiquidHighlight(_colorId);
            drop.color = new Color(liquid.r, liquid.g, liquid.b, 0.9f);

            RectTransform rt = drop.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(Random.Range(5f, 11f), Random.Range(5f, 11f));
            rt.anchoredPosition = _to + new Vector2(Random.Range(-6f, 6f), 0f);

            StartCoroutine(AnimateDroplet(rt, drop, new Vector2(Random.Range(-70f, 70f), Random.Range(40f, 110f))));
        }

        private IEnumerator AnimateDroplet(RectTransform rt, Image img, Vector2 velocity)
        {
            Vector2 origin = rt.anchoredPosition;
            const float duration = 0.36f;

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                rt.anchoredPosition = origin + velocity * k + new Vector2(0f, -150f * k * k);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, k);
                img.color = new Color(img.color.r, img.color.g, img.color.b, Mathf.Lerp(0.9f, 0f, k));
                yield return null;
            }

            Destroy(rt.gameObject);
        }

        /// <summary>Board-local point -> local point of this full-screen FX layer.</summary>
        private Vector2 ToLocal(Vector2 boardLocal)
        {
            RectTransform board = transform.parent as RectTransform;
            if (board == null) return boardLocal;
            Vector3 world = board.TransformPoint(boardLocal);
            return (Vector2)transform.InverseTransformPoint(world);
        }
    }
}
