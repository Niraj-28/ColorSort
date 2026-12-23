using System.Collections;
using ColorSortMaster.Data;
using ColorSortMaster.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ColorSortMaster.Core
{
    /// <summary>
    /// Persistent full-screen fade used between scenes. Prevents accidental
    /// double taps during loads and hides the empty frame while a scene spins up.
    /// </summary>
    public class ScreenTransition : MonoBehaviour
    {
        public static ScreenTransition Instance { get; private set; }

        private CanvasGroup _group;
        private RectTransform _dotsRoot;
        private bool _loading;
        private float _dotTimer;

        public static ScreenTransition Ensure()
        {
            if (Instance != null) return Instance;

            GameObject go = new GameObject("ScreenTransition", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);

            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(GameSettings.ReferenceWidth, GameSettings.ReferenceHeight);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject bg = UIBuilder.Node("Curtain", go.transform);
            Image image = bg.AddComponent<Image>();
            image.color = GameSettings.BackgroundTop;
            image.raycastTarget = true;

            CanvasGroup group = go.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = true;

            GameObject dots = UIBuilder.Node("LoadingDots", go.transform);
            RectTransform dotsRt = (RectTransform)dots.transform;
            dotsRt.anchorMin = dotsRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotsRt.sizeDelta = new Vector2(260f, 60f);

            for (int i = 0; i < 3; i++)
            {
                Image dot = UIBuilder.Image($"Dot_{i}", dots.transform, "circle", Color.white, Image.Type.Simple, false);
                float alpha = 0.35f + i * 0.2f;
                dot.color = new Color(1f, 1f, 1f, alpha);
                RectTransform rt = dot.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(18f, 18f);
                rt.anchoredPosition = new Vector2((i - 1) * 46f, 0f);
            }

            ScreenTransition transition = go.AddComponent<ScreenTransition>();
            transition._group = group;
            transition._dotsRoot = dotsRt;
            Instance = transition;
            return transition;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        private void Update()
        {
            if (_dotsRoot == null) return;

            _dotTimer += Time.unscaledDeltaTime;
            for (int i = 0; i < _dotsRoot.childCount; i++)
            {
                Transform dot = _dotsRoot.GetChild(i);
                float wave = Mathf.Sin(_dotTimer * 4.5f - i * 0.7f) * 0.5f + 0.5f;
                float scale = Mathf.Lerp(0.7f, 1.15f, wave);
                dot.localScale = new Vector3(scale, scale, 1f);
                Image img = dot.GetComponent<Image>();
                if (img != null)
                {
                    Color c = img.color;
                    c.a = Mathf.Lerp(0.25f, 0.95f, wave);
                    img.color = c;
                }
            }
        }

        public static void Load(string sceneName)
        {
            if (Instance != null)
            {
                Instance.StartCoroutine(Instance.LoadRoutine(sceneName));
            }
            else
            {
                SceneManager.LoadScene(sceneName);
            }
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            if (_loading) yield break;
            _loading = true;

            if (_group != null)
            {
                _group.blocksRaycasts = true;
                yield return UITween.Fade(_group, 1f, GameSettings.ScreenFadeDuration);
            }

            SceneManager.LoadScene(sceneName);
            _loading = false;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_group == null) return;
            _group.alpha = 1f;
            StartCoroutine(FadeInRoutine());
        }

        private IEnumerator FadeInRoutine()
        {
            // Give the new scene one frame to build its UI before revealing it.
            yield return null;
            yield return null;
            _group.blocksRaycasts = true;
            yield return UITween.Fade(_group, 0f, GameSettings.ScreenFadeDuration + 0.08f);
            _group.blocksRaycasts = false;
        }
    }
}
