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
    /// Home screen: compact brand mark, plain progress strip, play CTA, daily reward,
    /// opt-in reward-ad coins and settings. Banners live here only, with reserved space.
    /// </summary>
    public class HomeUI : MonoBehaviour
    {
        [Header("Top bar")]
        [SerializeField] private Text _coinsLabel;
        [SerializeField] private RectTransform _coinPill;
        [SerializeField] private Button _settingsButton;

        [Header("Hero")]
        [SerializeField] private Text _titleLabel;
        [SerializeField] private Text _subtitleLabel;
        [SerializeField] private Text _levelLabel;

        [Header("Progress")]
        [SerializeField] private Image _progressFill;
        [SerializeField] private Text _progressLabel;
        [SerializeField] private Text _starsLabel;

        [Header("Actions")]
        [SerializeField] private Button _playButton;
        [SerializeField] private Text _playLabel;
        [SerializeField] private Button _levelsButton;
        [SerializeField] private Button _dailyButton;
        [SerializeField] private Text _dailyLabel;
        [SerializeField] private GameObject _dailyBadge;
        [SerializeField] private Button _freeCoinsButton;
        [SerializeField] private Text _freeCoinsLabel;

        [Header("Panels")]
        [SerializeField] private SettingsUI _settings;
        [SerializeField] private ToastUI _toast;

        private float _lastBackPress = -10f;
        private float _rewardedRefreshTimer;
        private int _lastCoins = -1;

        private void Awake()
        {
            Resolve();
            Wire();

            if (_settings != null)
            {
                _settings.Closed += HandleSettingsClosed;
            }
        }

        private void OnEnable()
        {
            CoinManager.OnCoinsChanged += HandleCoinsChanged;
            BackButtonHandler.OnBack += HandleBack;

            RefreshAll();
            ShowBannerIfAllowed();
        }

        private void OnDisable()
        {
            CoinManager.OnCoinsChanged -= HandleCoinsChanged;
            BackButtonHandler.OnBack -= HandleBack;

            AdManager.Instance?.HideBanner();
        }

        private void OnDestroy()
        {
            if (_settings != null) _settings.Closed -= HandleSettingsClosed;
        }

        private void Start()
        {
            GameManager.Instance?.SetState(GameState.Home);
            RefreshAll();
        }

        private void Update()
        {
            _rewardedRefreshTimer += Time.unscaledDeltaTime;
            if (_rewardedRefreshTimer < 0.35f) return;
            _rewardedRefreshTimer = 0f;
            RefreshRewardedCard();
        }

        // ==================================================================
        //  SETUP
        // ==================================================================
        private void Resolve()
        {
            Transform root = transform;
            if (_coinsLabel == null) _coinsLabel = UIBuilder.FindDeep<Text>(root, "CoinsLabel");
            if (_coinPill == null)
            {
                Text label = _coinsLabel;
                _coinPill = label != null ? label.transform.parent as RectTransform : null;
            }
            if (_settingsButton == null) _settingsButton = UIBuilder.FindDeep<Button>(root, "SettingsButton");
            if (_titleLabel == null) _titleLabel = UIBuilder.FindDeep<Text>(root, "TitleLabel");
            if (_subtitleLabel == null) _subtitleLabel = UIBuilder.FindDeep<Text>(root, "SubtitleLabel");
            if (_levelLabel == null) _levelLabel = UIBuilder.FindDeep<Text>(root, "LevelLabel");

            if (_progressFill == null)
            {
                Image img = UIBuilder.FindDeep<Image>(root, "ProgressFill");
                _progressFill = img;
            }
            if (_progressLabel == null) _progressLabel = UIBuilder.FindDeep<Text>(root, "ProgressLabel");
            if (_starsLabel == null) _starsLabel = UIBuilder.FindDeep<Text>(root, "StarsLabel");

            if (_playButton == null) _playButton = UIBuilder.FindDeep<Button>(root, "PlayButton");
            if (_playLabel == null) _playLabel = UIBuilder.FindDeep<Text>(root, "PlayLabel");
            if (_levelsButton == null) _levelsButton = UIBuilder.FindDeep<Button>(root, "LevelsButton");
            if (_dailyButton == null) _dailyButton = UIBuilder.FindDeep<Button>(root, "DailyButton");
            if (_dailyLabel == null) _dailyLabel = UIBuilder.FindDeep<Text>(root, "DailyLabel");
            if (_dailyBadge == null)
            {
                Transform badge = UIBuilder.FindDeep(root, "DailyBadge");
                if (badge != null) _dailyBadge = badge.gameObject;
            }
            if (_freeCoinsButton == null) _freeCoinsButton = UIBuilder.FindDeep<Button>(root, "FreeCoinsButton");
            if (_freeCoinsLabel == null) _freeCoinsLabel = UIBuilder.FindDeep<Text>(root, "FreeCoinsLabel");

            if (_settings == null) _settings = UIBuilder.FindDeep<SettingsUI>(root, "SettingsPanel");
            if (_toast == null) _toast = UIBuilder.FindDeep<ToastUI>(root, "Toast");
        }

        private void Wire()
        {
            if (_playButton != null)
            {
                _playButton.onClick.RemoveAllListeners();
                _playButton.onClick.AddListener(OnPlayClicked);
            }
            if (_levelsButton != null)
            {
                _levelsButton.onClick.RemoveAllListeners();
                _levelsButton.onClick.AddListener(OnLevelsClicked);
            }
            if (_dailyButton != null)
            {
                _dailyButton.onClick.RemoveAllListeners();
                _dailyButton.onClick.AddListener(OnDailyClicked);
            }
            if (_settingsButton != null)
            {
                _settingsButton.onClick.RemoveAllListeners();
                _settingsButton.onClick.AddListener(OnSettingsClicked);
            }
            if (_freeCoinsButton != null)
            {
                _freeCoinsButton.onClick.RemoveAllListeners();
                _freeCoinsButton.onClick.AddListener(OnFreeCoinsClicked);
            }
        }

        // ==================================================================
        //  REFRESH
        // ==================================================================
        private void RefreshAll()
        {
            RefreshCoins(CoinManager.Coins);

            int currentLevel = SaveManager.GetHighestUnlockedLevel();
            int completed = SaveManager.GetCompletedLevelCount();
            int total = GameManager.Instance != null && GameManager.Instance.LevelDatabase != null
                ? Mathf.Max(1, GameManager.Instance.LevelDatabase.TotalLevels)
                : GameSettings.TotalGameLevels;

            if (_levelLabel != null) _levelLabel.text = $"LEVEL {currentLevel}";
            if (_playLabel != null) _playLabel.text = "PLAY";
            if (_subtitleLabel != null)
            {
                _subtitleLabel.text = completed == 0 ? "START YOUR FIRST PUZZLE" : "CONTINUE YOUR STREAK";
            }

            if (_progressFill != null)
            {
                _progressFill.fillAmount = Mathf.Clamp01(completed / (float)total);
            }
            if (_progressLabel != null)
            {
                _progressLabel.text = $"{completed} / {total} LEVELS";
            }
            if (_starsLabel != null)
            {
                _starsLabel.text = $"STARS {SaveManager.GetTotalStars()}";
            }

            RefreshDaily();
            RefreshRewardedCard();
        }

        private void RefreshDaily()
        {
            bool canClaim = DailyRewardManager.CanClaimToday();

            if (_dailyLabel != null)
            {
                _dailyLabel.text = canClaim
                    ? $"DAILY  +{DailyRewardManager.GetNextRewardCoins()}"
                    : "COME BACK\nTOMORROW";
            }
            if (_dailyBadge != null) _dailyBadge.SetActive(canClaim);
        }

        private void RefreshRewardedCard()
        {
            if (_freeCoinsButton == null) return;

            AdManager ads = AdManager.Instance;
            bool available = ads != null && ads.IsRewardedAvailable;

            if (_freeCoinsButton.gameObject.activeSelf != available)
            {
                _freeCoinsButton.gameObject.SetActive(available);
            }

            if (available && _freeCoinsLabel != null)
            {
                _freeCoinsLabel.text = $"FREE COINS  +{GameSettings.RewardedAdCoins}";
            }
        }

        private void HandleCoinsChanged(int coins)
        {
            RefreshCoins(coins);
        }

        private void RefreshCoins(int coins)
        {
            if (_coinsLabel == null)
            {
                _lastCoins = coins;
                return;
            }

            if (_lastCoins >= 0 && coins > _lastCoins && gameObject.activeInHierarchy)
            {
                StartCoroutine(UITween.Punch(_coinsLabel.transform, 0.14f, 0.26f));
            }

            _coinsLabel.text = coins.ToString("N0");
            _lastCoins = coins;
        }

        // ==================================================================
        //  BUTTONS
        // ==================================================================
        private void OnPlayClicked()
        {
            GameManager.Instance?.PlayCurrentUnlockedLevel();
        }

        private void OnLevelsClicked()
        {
            GameManager.Instance?.SetState(GameState.LevelSelection);
            SceneLoader.LoadLevelSelection();
        }

        private void OnDailyClicked()
        {
            if (!DailyRewardManager.CanClaimToday())
            {
                _toast?.Show("Your next reward arrives tomorrow!");
                return;
            }

            int reward = DailyRewardManager.ClaimDailyReward();
            if (reward <= 0) return;

            _toast?.Show($"+{reward} coins claimed!");
            AudioManager.Instance?.PlayCoin();
            HapticsManager.VibrateSuccess();

            if (_dailyButton != null && _coinPill != null)
            {
                CoinFlyFX.Play(_dailyButton.transform, _coinPill, 6, reward, null);
            }

            RefreshAll();
        }

        private void OnSettingsClicked()
        {
            if (_settings == null) return;

            AdManager.Instance?.HideBanner();
            _settings.Show();
        }

        private void OnFreeCoinsClicked()
        {
            AdManager ads = AdManager.Instance;
            if (ads == null || !ads.IsRewardedAvailable)
            {
                _toast?.Show("Free coins are unavailable right now.");
                return;
            }

            ads.ShowRewardedAd(
                "home_free_coins",
                onRewarded: () =>
                {
                    CoinManager.AddCoins(GameSettings.RewardedAdCoins);
                    AudioManager.Instance?.PlayCoin();
                    HapticsManager.VibrateSuccess();

                    if (_coinPill != null && _freeCoinsButton != null)
                    {
                        CoinFlyFX.Play(_freeCoinsButton.transform, _coinPill, 6, GameSettings.RewardedAdCoins, null);
                    }

                    _toast?.Show($"+{GameSettings.RewardedAdCoins} coins!");
                    RefreshRewardedCard();
                },
                onNotRewarded: () =>
                {
                    _toast?.Show("Watch the full ad to receive your coins.");
                });
        }

        // ==================================================================
        //  MODALS / BACK
        // ==================================================================
        private void HandleSettingsClosed()
        {
            ShowBannerIfAllowed();
            RefreshAll();
        }

        private void ShowBannerIfAllowed()
        {
            AdManager ads = AdManager.Instance;
            if (ads == null) return;

            bool allowed = ads.Settings == null || ads.Settings.bannerOnHome;
            if (allowed) ads.ShowBanner();
            else ads.HideBanner();
        }

        private bool HandleBack()
        {
            if (_settings != null && _settings.IsVisible)
            {
                _settings.Hide();
                return true;
            }

            float now = Time.unscaledTime;
            if (now - _lastBackPress <= 1.8f)
            {
                GameManager.Instance?.QuitGame();
                return true;
            }

            _lastBackPress = now;
            _toast?.Show("Press back again to exit");
            return true;
        }
    }
}
