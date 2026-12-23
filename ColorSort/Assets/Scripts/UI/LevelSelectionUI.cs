using System.Collections;
using ColorSortMaster.Ads;
using ColorSortMaster.Core;
using ColorSortMaster.Data;
using ColorSortMaster.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    /// <summary>
    /// Level map: 250 calm cards in a smooth scroll with stars only on completed
    /// levels and a gentle staggered entrance. The banner sits below reserved space.
    /// </summary>
    public class LevelSelectionUI : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private RectTransform _grid;
        [SerializeField] private Button _backButton;
        [SerializeField] private Text _coinsLabel;
        [SerializeField] private Text _progressLabel;
        [SerializeField] private Text _starsLabel;
        [SerializeField] private Image _progressFill;
        [SerializeField] private ToastUI _toast;

        private int _totalLevels = GameSettings.TotalGameLevels;
        private int _unlocked = 1;
        private bool _built;

        private void Awake()
        {
            Resolve();
            if (_backButton != null)
            {
                _backButton.onClick.RemoveAllListeners();
                _backButton.onClick.AddListener(OnBackClicked);
            }
        }

        private void OnEnable()
        {
            CoinManager.OnCoinsChanged += HandleCoinsChanged;
            BackButtonHandler.OnBack += HandleBack;

            ShowBannerIfAllowed();
        }

        private void OnDisable()
        {
            CoinManager.OnCoinsChanged -= HandleCoinsChanged;
            BackButtonHandler.OnBack -= HandleBack;

            AdManager.Instance?.HideBanner();
        }

        private void Start()
        {
            GameManager.Instance?.SetState(GameState.LevelSelection);

            _totalLevels = GameManager.Instance != null && GameManager.Instance.LevelDatabase != null
                ? Mathf.Max(1, GameManager.Instance.LevelDatabase.TotalLevels)
                : GameSettings.TotalGameLevels;

            _unlocked = SaveManager.GetHighestUnlockedLevel();

            BuildGrid();
            RefreshHeader();
            HandleCoinsChanged(CoinManager.Coins);

            StartCoroutine(ScrollToCurrent());
            StartCoroutine(UITween.StaggerChildren(_grid, this, 0.05f, 0.018f, 0.26f, 16));
        }

        private void Resolve()
        {
            Transform root = transform;
            if (_scrollRect == null) _scrollRect = UIBuilder.FindDeep<ScrollRect>(root, "LevelScroll");
            if (_grid == null)
            {
                if (_scrollRect != null && _scrollRect.content != null) _grid = _scrollRect.content;
                else _grid = UIBuilder.FindDeep<RectTransform>(root, "LevelGrid");
            }
            if (_backButton == null) _backButton = UIBuilder.FindDeep<Button>(root, "BackButton");
            if (_coinsLabel == null) _coinsLabel = UIBuilder.FindDeep<Text>(root, "CoinsLabel");
            if (_progressLabel == null) _progressLabel = UIBuilder.FindDeep<Text>(root, "ProgressLabel");
            if (_starsLabel == null) _starsLabel = UIBuilder.FindDeep<Text>(root, "StarsLabel");
            if (_progressFill == null) _progressFill = UIBuilder.FindDeep<Image>(root, "ProgressFill");
            if (_toast == null) _toast = UIBuilder.FindDeep<ToastUI>(root, "Toast");
        }

        // ==================================================================
        //  GRID
        // ==================================================================
        private void BuildGrid()
        {
            if (_built || _grid == null) return;
            _built = true;

            for (int i = _grid.childCount - 1; i >= 0; i--)
            {
                Destroy(_grid.GetChild(i).gameObject);
            }

            GridLayoutGroup layout = _grid.GetComponent<GridLayoutGroup>();
            if (layout == null) layout = _grid.gameObject.AddComponent<GridLayoutGroup>();

            float viewportWidth = 980f;
            if (_scrollRect != null)
            {
                RectTransform viewport = _scrollRect.viewport != null
                    ? _scrollRect.viewport
                    : (RectTransform)_scrollRect.transform;
                if (viewport.rect.width > 10f) viewportWidth = viewport.rect.width;
            }
            else if (_grid.rect.width > 10f)
            {
                viewportWidth = _grid.rect.width;
            }

            const int columns = 4;
            const float spacing = 14f;
            const int sidePadding = 20;

            float cell = (viewportWidth - sidePadding * 2f - spacing * (columns - 1)) / columns;
            cell = Mathf.Clamp(cell, 140f, 230f);

            layout.cellSize = new Vector2(cell, cell);
            layout.spacing = new Vector2(spacing, spacing);
            layout.padding = new RectOffset(sidePadding, sidePadding, 12, 28);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = columns;
            layout.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter fitter = _grid.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = _grid.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            for (int level = 1; level <= _totalLevels; level++)
            {
                CreateCard(level, cell);
            }
        }

        private void CreateCard(int level, float cell)
        {
            bool unlocked = level <= _unlocked;
            int stars = SaveManager.GetStarsForLevel(level);
            bool completed = stars > 0;
            bool isCurrent = unlocked && !completed && level == _unlocked;

            GameObject card = UIBuilder.Node($"LevelCard_{level}", _grid);
            RectTransform rt = (RectTransform)card.transform;
            rt.sizeDelta = new Vector2(cell, cell);

            Image bg = card.AddComponent<Image>();
            bg.sprite = UIBuilder.Sprite("level_card");
            bg.type = bg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            // Opaque cards: level grid text never shows through a neighbouring card.
            bg.color = !unlocked
                ? GameSettings.SurfaceSunken
                : (isCurrent ? GameSettings.AccentColor : GameSettings.SurfaceElevated);
            bg.raycastTarget = true;

            Button button = card.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = bg;
            card.AddComponent<ButtonFX>();

            bool showStars = unlocked && completed;
            Text number = UIBuilder.Text("Number", card.transform, level.ToString(), Mathf.RoundToInt(cell * 0.32f),
                unlocked ? GameSettings.PrimaryTextColor : GameSettings.MutedTextColor);
            UIBuilder.Stretch(number.rectTransform);
            if (showStars)
            {
                number.rectTransform.offsetMin = new Vector2(0f, cell * 0.17f);
                number.rectTransform.offsetMax = new Vector2(0f, -cell * 0.06f);
            }

            if (showStars)
            {
                float starSize = cell * 0.16f;
                for (int s = 0; s < 3; s++)
                {
                    Image star = UIBuilder.Icon($"Star_{s}", card.transform, "star",
                        s < stars ? GameSettings.GoldColor : new Color(0.24f, 0.28f, 0.46f, 1f));
                    RectTransform starRt = star.rectTransform;
                    starRt.anchorMin = starRt.anchorMax = new Vector2(0.28f + s * 0.22f, 0.17f);
                    starRt.anchoredPosition = Vector2.zero;
                    starRt.sizeDelta = new Vector2(starSize, starSize);
                }
            }

            if (!unlocked)
            {
                Image lockIcon = UIBuilder.Icon("Lock", card.transform, "lock", new Color(0.62f, 0.67f, 0.82f, 1f));
                RectTransform lockRt = lockIcon.rectTransform;
                lockRt.anchorMin = lockRt.anchorMax = new Vector2(0.84f, 0.82f);
                lockRt.anchoredPosition = Vector2.zero;
                lockRt.sizeDelta = new Vector2(cell * 0.20f, cell * 0.20f);
            }

            int capturedLevel = level;
            button.onClick.AddListener(() => OnLevelClicked(capturedLevel, card.transform));
        }

        private void OnLevelClicked(int level, Transform card)
        {
            if (level > _unlocked)
            {
                _toast?.Show($"Finish level {_unlocked} first!");
                AudioManager.Instance?.PlayInvalidMove();
                HapticsManager.VibrateLight();
                StartCoroutine(UITween.Shake(card as RectTransform, 18f, 0.3f));
                return;
            }

            GameManager.Instance?.StartLevel(level);
        }

        // ==================================================================
        //  HEADER / NAVIGATION
        // ==================================================================
        private void RefreshHeader()
        {
            int completed = SaveManager.GetCompletedLevelCount();
            int totalStars = SaveManager.GetTotalStars();

            if (_progressFill != null)
            {
                _progressFill.fillAmount = Mathf.Clamp01(completed / (float)_totalLevels);
            }
            if (_progressLabel != null)
            {
                _progressLabel.text = $"{completed} / {_totalLevels} COMPLETE";
            }
            if (_starsLabel != null)
            {
                _starsLabel.text = $"STARS {totalStars}";
            }
        }

        private void HandleCoinsChanged(int coins)
        {
            if (_coinsLabel != null) _coinsLabel.text = coins.ToString("N0");
        }

        private IEnumerator ScrollToCurrent()
        {
            yield return null;
            if (_scrollRect == null || _grid == null) yield break;

            Canvas.ForceUpdateCanvases();

            RectTransform viewport = _scrollRect.viewport != null
                ? _scrollRect.viewport
                : (RectTransform)_scrollRect.transform;
            GridLayoutGroup layout = _grid.GetComponent<GridLayoutGroup>();
            float cell = layout != null ? layout.cellSize.y : 230f;
            float spacing = layout != null ? layout.spacing.y : 14f;
            float topPadding = layout != null ? layout.padding.top : 12f;
            float bottomPadding = layout != null ? layout.padding.bottom : 28f;

            int rows = Mathf.Max(1, Mathf.CeilToInt(_totalLevels / 4f));
            int row = Mathf.Clamp((_unlocked - 1) / 4, 0, rows - 1);
            float viewportHeight = viewport.rect.height;
            float contentHeight = Mathf.Max(_grid.rect.height,
                topPadding + rows * cell + (rows - 1) * spacing + bottomPadding);

            // Center the current row, but never scroll past the top of the grid:
            // the first row must stay fully visible under the header.
            float rowTop = topPadding + row * (cell + spacing);
            float desiredOffset = rowTop + cell * 0.5f - viewportHeight * 0.5f;
            float maxOffset = Mathf.Max(0f, contentHeight - viewportHeight);
            desiredOffset = Mathf.Clamp(desiredOffset, 0f, maxOffset);
            float target = maxOffset <= 0.01f ? 1f : Mathf.Clamp01(1f - desiredOffset / maxOffset);

            float from = _scrollRect.verticalNormalizedPosition;
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / 0.35f);
                _scrollRect.verticalNormalizedPosition = Mathf.Lerp(from, target, UITween.OutCubic(k));
                yield return null;
            }
            _scrollRect.verticalNormalizedPosition = target;
        }

        private void ShowBannerIfAllowed()
        {
            AdManager ads = AdManager.Instance;
            if (ads == null) return;

            bool allowed = ads.Settings == null || ads.Settings.bannerOnLevelSelect;
            if (allowed) ads.ShowBanner();
            else ads.HideBanner();
        }

        private void OnBackClicked()
        {
            SceneLoader.LoadHome();
        }

        private bool HandleBack()
        {
            SceneLoader.LoadHome();
            return true;
        }
    }
}
