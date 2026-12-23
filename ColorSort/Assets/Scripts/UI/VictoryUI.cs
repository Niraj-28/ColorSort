using System.Collections;
using ColorSortMaster.Ads;
using ColorSortMaster.Core;
using ColorSortMaster.Data;
using ColorSortMaster.Gameplay;
using ColorSortMaster.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    /// <summary>
    /// Victory card: star pop, confetti, coin count-up and the optional opt-in
    /// rewarded "double reward". The interstitial (if any) only runs after the
    /// player taps Next, which keeps it inside a natural break in play.
    /// </summary>
    public class VictoryUI : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject _root;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _card;

        [Header("Copy")]
        [SerializeField] private Text _levelLabel;
        [SerializeField] private Text _movesLabel;
        [SerializeField] private Text _coinsLabel;

        [Header("Stars")]
        [SerializeField] private Image[] _stars = new Image[0];

        [Header("Buttons")]
        [SerializeField] private Button _nextButton;
        [SerializeField] private Button _replayButton;
        [SerializeField] private Button _homeButton;
        [SerializeField] private Button _doubleButton;
        [SerializeField] private Text _doubleLabel;

        [Header("FX")]
        [SerializeField] private RectTransform _coinIcon;

        [Header("Scene")]
        [SerializeField] private LevelManager _levelManager;

        private RectTransform _walletTarget;
        private PauseUI _pauseUI;
        private LevelResult _result;
        private bool _isVisible;
        private bool _busy;
        private bool _doubled;
        private Coroutine _showRoutine;

        public bool IsVisible => _isVisible;

        private void Awake()
        {
            Resolve();
            Wire();

            if (_root != null) _root.SetActive(false);
            if (_group != null)
            {
                _group.alpha = 0f;
                _group.blocksRaycasts = false;
                _group.interactable = false;
            }
        }

        private void Resolve()
        {
            if (_root == null)
            {
                Transform panel = UIBuilder.FindDeep(transform, "VictoryPanel");
                _root = panel != null ? panel.gameObject : gameObject;
            }
            if (_group == null) _group = _root.GetComponent<CanvasGroup>();
            if (_group == null) _group = _root.AddComponent<CanvasGroup>();

            Transform root = _root.transform;
            if (_card == null) _card = UIBuilder.FindDeep<RectTransform>(root, "VictoryCard");
            if (_levelLabel == null) _levelLabel = UIBuilder.FindDeep<Text>(root, "VictoryLevelLabel");
            if (_movesLabel == null) _movesLabel = UIBuilder.FindDeep<Text>(root, "VictoryMovesLabel");
            if (_coinsLabel == null) _coinsLabel = UIBuilder.FindDeep<Text>(root, "VictoryCoinsLabel");
            if (_coinIcon == null) _coinIcon = UIBuilder.FindDeep<RectTransform>(root, "VictoryCoinIcon");

            if (_stars == null || _stars.Length == 0)
            {
                _stars = new Image[3];
                for (int i = 0; i < 3; i++)
                {
                    _stars[i] = UIBuilder.FindDeep<Image>(root, $"Star_{i}");
                }
            }

            if (_nextButton == null) _nextButton = UIBuilder.FindDeep<Button>(root, "NextButton");
            if (_replayButton == null) _replayButton = UIBuilder.FindDeep<Button>(root, "ReplayButton");
            if (_homeButton == null) _homeButton = UIBuilder.FindDeep<Button>(root, "VictoryHomeButton");
            if (_doubleButton == null) _doubleButton = UIBuilder.FindDeep<Button>(root, "DoubleRewardButton");
            if (_doubleLabel == null && _doubleButton != null) _doubleLabel = _doubleButton.GetComponentInChildren<Text>(true);

            if (_levelManager == null) _levelManager = FindFirstObjectByType<LevelManager>();
        }

        private void Wire()
        {
            if (_nextButton != null)
            {
                _nextButton.onClick.RemoveAllListeners();
                _nextButton.onClick.AddListener(OnNextClicked);
            }
            if (_replayButton != null)
            {
                _replayButton.onClick.RemoveAllListeners();
                _replayButton.onClick.AddListener(OnReplayClicked);
            }
            if (_homeButton != null)
            {
                _homeButton.onClick.RemoveAllListeners();
                _homeButton.onClick.AddListener(OnHomeClicked);
            }
            if (_doubleButton != null)
            {
                _doubleButton.onClick.RemoveAllListeners();
                _doubleButton.onClick.AddListener(OnDoubleClicked);
            }
        }

        public void SetWalletTarget(RectTransform target)
        {
            _walletTarget = target;
        }

        public void Show(LevelResult result)
        {
            // The victory card and pause menu are mutually exclusive. Close a
            // lingering pause card and make sure the celebration runs at normal speed.
            GameplayUI gameplay = FindFirstObjectByType<GameplayUI>();
            if (gameplay != null)
            {
                gameplay.HideConfirmImmediate();
                gameplay.HideToastImmediate();
            }
            if (_pauseUI == null) _pauseUI = FindFirstObjectByType<PauseUI>(FindObjectsInactive.Include);
            if (_pauseUI != null && _pauseUI.IsVisible) _pauseUI.HideImmediate();
            Time.timeScale = 1f;

            _result = result;
            _isVisible = true;
            _busy = false;
            _doubled = false;

            if (_root != null) _root.SetActive(true);
            if (_group != null)
            {
                _group.blocksRaycasts = true;
                _group.interactable = true;
            }

            if (_levelLabel != null) _levelLabel.text = $"LEVEL {result.levelNumber}";
            if (_movesLabel != null)
            {
                _movesLabel.text = result.moves <= result.parMoves
                    ? $"{result.moves} MOVES  •  PAR {result.parMoves}"
                    : $"{result.moves} MOVES  •  PAR {result.parMoves}";
            }
            if (_coinsLabel != null) _coinsLabel.text = "0";

            for (int i = 0; i < _stars.Length; i++)
            {
                if (_stars[i] == null) continue;
                _stars[i].transform.localScale = Vector3.zero;
                Color c = _stars[i].color;
                c.a = 0.25f;
                _stars[i].color = c;
            }

            RefreshDoubleButton();

            if (_showRoutine != null) StopCoroutine(_showRoutine);
            _showRoutine = StartCoroutine(ShowRoutine(result));
        }

        private IEnumerator ShowRoutine(LevelResult result)
        {
            RectTransform card = _card != null ? _card : (RectTransform)transform;

            yield return UITween.PopIn(card, _group, GameSettings.ModalPopDuration, 0.86f);

            if (card != null)
            {
                ConfettiBurst.PlayBurst(card, new Vector2(0f, 200f), 34);
            }

            for (int i = 0; i < _stars.Length; i++)
            {
                if (i >= result.stars)
                {
                    break;
                }

                Image star = _stars[i];
                if (star == null) continue;

                Color c = star.color;
                c.a = 1f;
                star.color = c;

                AudioManager.Instance?.PlayStar(i);
                HapticsManager.VibrateLight();
                yield return UITween.ScaleTo(star.transform, Vector3.one, 0.28f);

                if (card != null)
                {
                    ConfettiBurst.PlayBurst(card, star.rectTransform.anchoredPosition, 10);
                }

                yield return new WaitForSecondsRealtime(0.08f);
            }

            if (_coinsLabel != null)
            {
                yield return UITween.CountUp(_coinsLabel, 0, result.coinsEarned, 0.55f, "+");
            }

            if (_walletTarget != null && _coinIcon != null)
            {
                CoinFlyFX.Play(_coinIcon, _walletTarget, 4, result.coinsEarned, null);
            }

            _showRoutine = null;
        }

        private void RefreshDoubleButton()
        {
            if (_doubleButton == null) return;

            bool available = AdManager.Instance != null && AdManager.Instance.IsRewardedAvailable;
            _doubleButton.gameObject.SetActive(available && !_doubled);
            if (_doubleLabel != null)
            {
                _doubleLabel.text = $"DOUBLE  +{_result.coinsEarned}";
            }
        }

        // ==================================================================
        //  BUTTONS
        // ==================================================================
        private void OnNextClicked()
        {
            if (_busy) return;
            _busy = true;

            AdManager ads = AdManager.Instance;
            if (ads != null)
            {
                ads.TryShowInterstitial("victory_next", AdvanceToNextLevel);
            }
            else
            {
                AdvanceToNextLevel();
            }

            // Safety: if nothing resumed us (e.g. ad unavailable), advance anyway.
            StartCoroutine(NextFallback());
        }

        private IEnumerator NextFallback()
        {
            yield return new WaitForSecondsRealtime(0.2f);

            AdManager ads = AdManager.Instance;
            if (_busy && (ads == null || !ads.IsFullScreenAdShowing))
            {
                AdvanceToNextLevel();
            }
        }

        private void AdvanceToNextLevel()
        {
            if (!_busy && !_isVisible) return;
            _busy = false;
            _isVisible = false;

            if (_group != null)
            {
                _group.blocksRaycasts = false;
                _group.interactable = false;
            }

            GameManager.Instance?.AdvanceToNextLevel();
        }

        private void OnReplayClicked()
        {
            if (_busy) return;
            _busy = true;
            _isVisible = false;
            HideImmediate();

            if (_levelManager != null)
            {
                _levelManager.RestartLevel();
            }
            else
            {
                SceneLoader.LoadGameplay();
            }
        }

        private void OnHomeClicked()
        {
            if (_busy) return;
            _busy = true;
            _isVisible = false;
            HideImmediate();

            Time.timeScale = 1f;
            GameManager.Instance?.SetState(GameState.Home);
            SceneLoader.LoadHome();
        }

        private void OnDoubleClicked()
        {
            if (_doubled || _busy) return;

            AdManager ads = AdManager.Instance;
            if (ads == null || !ads.IsRewardedAvailable)
            {
                return;
            }

            ads.ShowRewardedAd(
                "victory_double",
                onRewarded: () =>
                {
                    if (_doubled) return;
                    _doubled = true;

                    CoinManager.AddCoins(_result.coinsEarned);
                    if (_coinsLabel != null)
                    {
                        StartCoroutine(UITween.CountUp(_coinsLabel, _result.coinsEarned, _result.coinsEarned * 2, 0.5f, "+"));
                    }

                    AudioManager.Instance?.PlayCoin();
                    HapticsManager.VibrateSuccess();

                    if (_card != null)
                    {
                        ConfettiBurst.PlayBurst(_card, new Vector2(0f, 60f), 22);
                    }

                    if (_walletTarget != null && _coinIcon != null)
                    {
                        CoinFlyFX.Play(_coinIcon, _walletTarget, 5, _result.coinsEarned, null);
                    }

                    if (_doubleButton != null) _doubleButton.gameObject.SetActive(false);
                },
                onNotRewarded: () =>
                {
                    GameplayUI gameplay = FindFirstObjectByType<GameplayUI>();
                    gameplay?.ShowToast("Watch the full ad to double your reward.");
                });
        }

        private void HideImmediate()
        {
            if (_group != null)
            {
                _group.alpha = 0f;
                _group.blocksRaycasts = false;
                _group.interactable = false;
            }
            if (_root != null) _root.SetActive(false);
        }
    }
}
