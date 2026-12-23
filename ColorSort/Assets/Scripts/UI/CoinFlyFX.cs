using System.Collections;
using ColorSortMaster.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    /// <summary>Coins that arc from a source (e.g. victory card) to the wallet counter.</summary>
    public class CoinFlyFX : MonoBehaviour
    {
        public static void Play(Component source, RectTransform target, int count = 6, int coinValue = 25, System.Action onArrived = null)
        {
            if (source == null || target == null) return;

            Canvas canvas = target.GetComponentInParent<Canvas>();
            if (canvas == null) return;

            GameObject go = new GameObject("CoinFlyFX", typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(target.parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;

            CoinFlyFX fx = go.AddComponent<CoinFlyFX>();
            fx.StartCoroutine(fx.Run(source.transform as RectTransform, target, count, coinValue, onArrived));
        }

        private IEnumerator Run(RectTransform source, RectTransform target, int count, int coinValue, System.Action onArrived)
        {
            Vector2 startLocal = ToLocal(source);
            Vector2 endLocal = ToLocal(target);

            for (int i = 0; i < count; i++)
            {
                StartCoroutine(FlyOne(startLocal, endLocal, i * 0.055f, coinValue, i == count - 1 ? onArrived : null));
            }

            yield return new WaitForSecondsRealtime(0.55f + count * 0.055f + 0.6f);
            Destroy(gameObject);
        }

        private IEnumerator FlyOne(Vector2 start, Vector2 end, float delay, int coinValue, System.Action onArrived)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

            Image coin = UIBuilder.Icon("Coin", transform, "coin", Color.white);
            RectTransform rt = coin.rectTransform;
            rt.sizeDelta = new Vector2(46f, 46f);
            rt.anchoredPosition = start;

            Vector2 control = (start + end) * 0.5f + new Vector2(Random.Range(-160f, 160f), Random.Range(160f, 340f));
            const float duration = 0.62f;

            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                float eased = UITween.InOutCubic(k);
                Vector2 a = Vector2.Lerp(start, control, eased);
                Vector2 b = Vector2.Lerp(control, end, eased);
                rt.anchoredPosition = Vector2.Lerp(a, b, eased);
                rt.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.55f, eased);
                yield return null;
            }

            AudioManager.Instance?.PlayCoin();
            onArrived?.Invoke();
            Destroy(coin.gameObject);
        }

        private Vector2 ToLocal(RectTransform source)
        {
            RectTransform parent = (RectTransform)transform;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, source.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out Vector2 local);
            return local;
        }
    }
}
