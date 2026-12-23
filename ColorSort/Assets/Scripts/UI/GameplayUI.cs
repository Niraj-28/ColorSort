using System;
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
    /// In-game HUD: compact status line (difficulty, par, moves), hint/undo/restart/pause,
    /// toasts and the rewarded-hint flow. Banners are explicitly hidden while this screen is active.
    /// Legacy intro/move-label fields are kept so older scenes still deserialize safely.
    /// </summary>
    public class GameplayUI : MonoBehaviour
    {
        [Header("Scene references")]
        [SerializeField] private LevelManager _levelManager;
        [SerializeField] private VictoryUI _victoryUI;
        [SerializeField] private PauseUI _pauseUI;

        [Header("HUD")]
        [SerializeField] private Text _levelLabel;
        [SerializeField] private Text _difficultyLabel;
        [SerializeField] private Text _movesLabel;
        [SerializeField] private Text _coinsLabel;
        [SerializeField] private Text _hintLabel;
        [SerializeField] private Button _undoButton;
        [SerializeField] private Button _hintButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _pauseButton;

        [Header("Toast")]
        [SerializeField] private CanvasGroup _toastGroup;
        [SerializeField] private Text _toastLabel;

        [Header("Level intro")]
        [SerializeField] private CanvasGroup _introGroup;
        [SerializeField] private Text _introTitle;
        [SerializeField] private Text _introSubtitle;

        [Header("Confirm dialog")]
        [SerializeField] private CanvasGroup _confirmGroup;
        [SerializeField] private Text _confirmMessage;
        [SerializeField] private Button _confirmYesButton;
        [SerializeField] private Button _confirmNoButton;

        private Coroutine _toastRoutine;
        private Coroutine _introRoutine;
        private Coroutine _confirmRoutine;
        private Vector2 _toastHome;
        private bool _toastHomeCached;
        private Action _confirmAction;
        private bool _levelLoadedHandled;

        private void Awake()
        {
            ResolveReferences();
            CachePositions();
            WireButtons();

            if (_toastGroup != null)
            {
                _toastGroup.alpha = 0f;
                _toastGroup.blocksRaycasts = false;
                _toastGroup.interactable = false;
            }
            if (_introGroup != null)
            {
                _introGroup.alpha = 0f;
                _introGroup.blocksRaycasts = false;
                _introGroup.interactable = false;
            }
            if (_confirmGroup != null)
            {
                _confirmGroup.alpha = 0f;
                _confirmGroup.blocksRaycasts = false;
                _confirmGroup.interactable = false;
                _confirmGroup.gameObject.SetActive(false);
            }

            if (_victoryUI != null && _coinsLabel != null)
            {
                RectTransform wallet = UIBuilder.FindDeep<RectTransform>(transform, "CoinPill");
                if (wallet == null) wallet = _coinsLabel.transform.parent as RectTransform;
                _victoryUI.SetWalletTarget(wallet);
            }
        }

        private void OnEnable()
        {
            if (_levelManager != null)
            {
                _levelManager.OnLevelLoaded += HandleLevelLoaded;
                _levelManager.OnLevelStateChanged += HandleLevelStateChanged;
                _levelManager.OnStatusMessage += ShowToast;
                _levelManager.OnInputLockChanged += HandleInputLock;
                _levelManager.OnLevelCompleted += HandleLevelCompleted;
            }

            CoinManager.OnCoinsChanged += HandleCoinsChanged;
            BackButtonHandler.OnBack += HandleBack;

            AdManager.Instance?.HideBanner();
            AudioManager.Instance?.RefreshMusicPreference();

            HandleCoinsChanged(CoinManager.Coins);
            RefreshHintLabel();
        }

        private void OnDisable()
        {
            if (_levelManager != null)
            {
                _levelManager.OnLevelLoaded -= HandleLevelLoaded;
                _levelManager.OnLevelStateChanged -= HandleLevelStateChanged;
                _levelManager.OnStatusMessage -= ShowToast;
                _levelManager.OnInputLockChanged -= HandleInputLock;
                _levelManager.OnLevelCompleted -= HandleLevelCompleted;
            }

            CoinManager.OnCoinsChanged -= HandleCoinsChanged;
            BackButtonHandler.OnBack -= HandleBack;
        }

        private void Start()
        {
            GameManager.Instance?.SetState(GameState.Playing);
            AdManager.Instance?.HideBanner();

            RefreshHintLabel();
            HandleCoinsChanged(CoinManager.Coins);
        }

        // ==================================================================
        //  WIRING
        // ==================================================================
        private void ResolveReferences()
        {
            if (_levelManager == null) _levelManager = FindFirstObjectByType<LevelManager>();
            if (_victoryUI == null) _victoryUI = FindFirstObjectByType<VictoryUI>(FindObjectsInactive.Include);
            if (_pauseUI == null) _pauseUI = FindFirstObjectByType<PauseUI>(FindObjectsInactive.Include);

            Transform root = transform;
            Canvas canvas = GetComponentInParent<Canvas>();
            Transform overlayRoot = canvas != null ? canvas.transform : transform.root;
            if (_levelLabel == null) _levelLabel = UIBuilder.FindDeep<Text>(root, "LevelLabel");
            if (_difficultyLabel == null) _difficultyLabel = UIBuilder.FindDeep<Text>(root, "DifficultyLabel");
            if (_movesLabel == null) _movesLabel = UIBuilder.FindDeep<Text>(root, "MovesLabel");
            if (_coinsLabel == null) _coinsLabel = UIBuilder.FindDeep<Text>(root, "CoinsLabel");
            if (_hintLabel == null) _hintLabel = UIBuilder.FindDeep<Text>(root, "HintLabel");

            if (_undoButton == null) _undoButton = UIBuilder.FindDeep<Button>(root, "UndoButton");
            if (_hintButton == null) _hintButton = UIBuilder.FindDeep<Button>(root, "HintButton");
            if (_restartButton == null) _restartButton = UIBuilder.FindDeep<Button>(root, "RestartButton");
            if (_pauseButton == null) _pauseButton = UIBuilder.FindDeep<Button>(root, "PauseButton");

            if (_toastGroup == null) _toastGroup = UIBuilder.FindDeep<CanvasGroup>(overlayRoot, "Toast");
            if (_toastGroup != null && _toastLabel == null) _toastLabel = _toastGroup.GetComponentInChildren<Text>(true);

            if (_introGroup == null) _introGroup = UIBuilder.FindDeep<CanvasGroup>(root, "LevelIntro");
            if (_introGroup != null)
            {
                if (_introTitle == null) _introTitle = UIBuilder.FindDeep<Text>(_introGroup.transform, "IntroTitle");
                if (_introSubtitle == null) _introSubtitle = UIBuilder.FindDeep<Text>(_introGroup.transform, "IntroSubtitle");
            }

            if (_confirmGroup == null) _confirmGroup = UIBuilder.FindDeep<CanvasGroup>(overlayRoot, "ConfirmDialog");
            if (_confirmGroup != null)
            {
                if (_confirmMessage == null) _confirmMessage = UIBuilder.FindDeep<Text>(_confirmGroup.transform, "ConfirmMessage");
                if (_confirmYesButton == null) _confirmYesButton = UIBuilder.FindDeep<Button>(_confirmGroup.transform, "ConfirmYes");
                if (_confirmNoButton == null) _confirmNoButton = UIBuilder.FindDeep<Button>(_confirmGroup.transform, "ConfirmNo");
            }
        }

        private void CachePositions()
        {
            if (_toastGroup != null)
            {
                _toastHome = ((RectTransform)_toastGroup.transform).anchoredPosition;
                _toastHomeCached = true;
            }
        }

        private void WireButtons()
        {
            if (_undoButton != null)
            {
                _undoButton.onClick.RemoveAllListeners();
                _undoButton.onClick.AddListener(OnUndoClicked);
            }
            if (_hintButton != null)
            {
                _hintButton.onClick.RemoveAllListeners();
                _hintButton.onClick.AddListener(OnHintClicked);
            }
            if (_restartButton != null)
            {
                _restartButton.onClick.RemoveAllListeners();
                _restartButton.onClick.AddListener(OnRestartClicked);
            }
            if (_pauseButton != null)
            {
                _pauseButton.onClick.RemoveAllListeners();
                _pauseButton.onClick.AddListener(OnPauseClicked);
            }
            if (_confirmYesButton != null)
            {
                _confirmYesButton.onClick.RemoveAllListeners();
                _confirmYesButton.onClick.AddListener(OnConfirmYes);
            }
            if (_confirmNoButton != null)
            {
                _confirmNoButton.onClick.RemoveAllListeners();
                _confirmNoButton.onClick.AddListener(OnConfirmNo);
            }
        }

        // ==================================================================
        //  EVENTS
        // ==================================================================
        private void HandleLevelLoaded(LevelDefinition level)
        {
            if (level == null) return;
            if (_levelLoadedHandled && _levelManager != null && _levelManager.CurrentLevel == level &&
                _levelLabel != null && _levelLabel.text == $"LEVEL {level.levelNumber}")
            {
                return;
            }
            _levelLoadedHandled = true;

            if (_levelLabel != null) _levelLabel.text = $"LEVEL {level.levelNumber}";
            UpdateStatusLabel(0);

            HandleLevelStateChanged(level.levelNumber, 0);
            RefreshHintLabel();
            PlayIntro(level);
        }

        private void HandleLevelStateChanged(int levelNumber, int moves)
        {
            if (_movesLabel != null)
            {
                _movesLabel.text = $"{moves} MOVES";
            }

            UpdateStatusLabel(moves);

            if (_undoButton != null)
            {
                _undoButton.interactable = _levelManager != null && _levelManager.CanUndo;
                Image bg = _undoButton.GetComponent<Image>();
                if (bg != null) bg.color = _undoButton.interactable ? Color.white : new Color(0.55f, 0.60f, 0.76f, 1f);
            }

            RefreshHintLabel();
        }

        private void HandleInputLock(bool locked)
        {
            if (_undoButton != null) _undoButton.interactable = !locked && _levelManager != null && _levelManager.CanUndo;
            if (_hintButton != null) _hintButton.interactable = !locked;
            if (_restartButton != null) _restartButton.interactable = !locked;
        }

        private void UpdateStatusLabel(int moves)
        {
            if (_difficultyLabel == null) return;

            LevelDefinition level = _levelManager != null ? _levelManager.CurrentLevel : null;
            if (level == null)
            {
                _difficultyLabel.text = $"{moves} MOVES";
                return;
            }

            _difficultyLabel.text = $"{FormatDifficulty(level.difficulty)}  ·  PAR {level.parMoves}  ·  {moves} MOVES";
        }

        private void HandleLevelCompleted(LevelResult result)
        {
            if (_victoryUI == null) return;

            // Only the victory card may be on screen when a level completes.
            HideConfirmImmediate();
            HideToastImmediate();
            if (_pauseUI != null && _pauseUI.IsVisible) _pauseUI.HideImmediate();
            _victoryUI.Show(result);
        }

        private void HandleCoinsChanged(int coins)
        {
            if (_coinsLabel != null) _coinsLabel.text = coins.ToString("N0");
        }

        // ==================================================================
        //  BUTTON ACTIONS
        // ==================================================================
        private void OnUndoClicked()
        {
            if (_levelManager == null) return;
            if (!_levelManager.Undo())
            {
                HapticsManager.VibrateLight();
            }
        }

        private void OnHintClicked()
        {
            if (_levelManager == null || !_levelManager.CanInteract)
            {
                ShowToast("Wait for the pour to finish.");
                return;
            }

            int freeHints = SaveManager.GetFreeHintsRemaining();

            if (freeHints > 0)
            {
                if (!_levelManager.ShowHint()) return;
                SaveManager.TryConsumeFreeHint();
                RefreshHintLabel();
                HapticsManager.VibrateLight();
                return;
            }

            AdManager ads = AdManager.Instance;
            if (ads == null || !ads.IsRewardedAvailable)
            {
                ShowToast("No free hints left right now.");
                return;
            }

            ads.ShowRewardedAd(
                "gameplay_hint",
                onRewarded: () =>
                {
                    if (_levelManager == null) return;
                    if (_levelManager.ShowHint())
                    {
                        HapticsManager.VibrateLight();
                    }
                },
                onNotRewarded: () =>
                {
                    ShowToast("Watch the full ad to earn a hint.");
                });
        }

        private void OnRestartClicked()
        {
            if (_levelManager == null || !_levelManager.CanInteract) return;
            if (_victoryUI != null && _victoryUI.IsVisible) return;
            if (_pauseUI != null && _pauseUI.IsVisible) return;
            if (_confirmGroup != null && _confirmGroup.gameObject.activeSelf) return;

            ShowConfirm("Restart this level?\nYour current moves will be lost.", () =>
            {
                _levelManager.RestartLevel();
            });
        }

        private void OnPauseClicked()
        {
            if (_victoryUI != null && _victoryUI.IsVisible) return;
            if (_confirmGroup != null && _confirmGroup.gameObject.activeSelf) return;
            if (_levelManager != null && !_levelManager.CanInteract) return;

            if (_pauseUI == null)
            {
                _pauseUI = FindFirstObjectByType<PauseUI>(FindObjectsInactive.Include);
            }
            if (_pauseUI == null || _pauseUI.IsVisible) return;
            _pauseUI.Show();
        }

        // ==================================================================
        //  CONFIRM DIALOG
        // ==================================================================
        private void ShowConfirm(string message, Action onYes)
        {
            if ((_victoryUI != null && _victoryUI.IsVisible) || (_pauseUI != null && _pauseUI.IsVisible)) return;

            // A status pill must never stay bright on top of the confirmation scrim.
            HideToastImmediate();

            _confirmAction = onYes;
            if (_confirmGroup == null)
            {
                onYes?.Invoke();
                return;
            }

            if (_confirmMessage != null) _confirmMessage.text = message;
            if (_confirmRoutine != null)
            {
                StopCoroutine(_confirmRoutine);
                _confirmRoutine = null;
            }

            _confirmGroup.gameObject.SetActive(true);
            _confirmGroup.blocksRaycasts = true;
            _confirmGroup.interactable = true;
            _confirmRoutine = StartCoroutine(ShowConfirmRoutine());
        }

        private IEnumerator ShowConfirmRoutine()
        {
            yield return UITween.PopIn((RectTransform)_confirmGroup.transform, _confirmGroup, 0.24f, 0.88f);
            _confirmRoutine = null;
        }

        private void HideConfirm()
        {
            _confirmAction = null;
            if (_confirmGroup == null) return;

            _confirmGroup.blocksRaycasts = false;
            _confirmGroup.interactable = false;
            if (_confirmRoutine != null)
            {
                StopCoroutine(_confirmRoutine);
                _confirmRoutine = null;
            }
            if (_confirmGroup.gameObject.activeInHierarchy)
            {
                _confirmRoutine = StartCoroutine(HideConfirmRoutine());
            }
        }

        private IEnumerator HideConfirmRoutine()
        {
            yield return UITween.Fade(_confirmGroup, 0f, 0.15f);
            _confirmGroup.gameObject.SetActive(false);
            _confirmRoutine = null;
        }

        /// <summary>Closes the confirmation dialog immediately and cancels pending callbacks.</summary>
        public void HideConfirmImmediate()
        {
            _confirmAction = null;
            if (_confirmRoutine != null)
            {
                StopCoroutine(_confirmRoutine);
                _confirmRoutine = null;
            }
            if (_confirmGroup == null) return;

            _confirmGroup.alpha = 0f;
            _confirmGroup.blocksRaycasts = false;
            _confirmGroup.interactable = false;
            if (_confirmGroup.gameObject.activeSelf) _confirmGroup.gameObject.SetActive(false);
        }

        private void OnConfirmYes()
        {
            Action action = _confirmAction;
            HideConfirm();
            action?.Invoke();
        }

        private void OnConfirmNo()
        {
            HideConfirm();
        }

        // ==================================================================
        //  HINT LABEL
        // ==================================================================
        private void RefreshHintLabel()
        {
            if (_hintLabel == null) return;

            int free = SaveManager.GetFreeHintsRemaining();
            if (free > 0)
            {
                _hintLabel.text = $"HINT  {free}";
            }
            else
            {
                bool rewardedReady = AdManager.Instance != null && AdManager.Instance.IsRewardedAvailable;
                _hintLabel.text = rewardedReady ? "HINT  AD" : "HINT";
            }
        }

        // ==================================================================
        //  TOASTS
        // ==================================================================
        public void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (_toastGroup == null || _toastLabel == null) return;
            if (!_toastGroup.gameObject.activeSelf) _toastGroup.gameObject.SetActive(true);

            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        /// <summary>Cancels any visible status pill (used when a modal takes over).</summary>
        public void HideToastImmediate()
        {
            if (_toastRoutine != null)
            {
                StopCoroutine(_toastRoutine);
                _toastRoutine = null;
            }
            if (_toastGroup != null) _toastGroup.alpha = 0f;
        }

        private IEnumerator ToastRoutine(string message)
        {
            _toastLabel.text = message;

            RectTransform rt = (RectTransform)_toastGroup.transform;
            Vector2 home = _toastHomeCached ? _toastHome : rt.anchoredPosition;

            _toastGroup.alpha = 0f;
            rt.anchoredPosition = home + new Vector2(0f, -26f);

            float inDuration = 0.22f;
            for (float t = 0f; t < inDuration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / inDuration);
                _toastGroup.alpha = k;
                rt.anchoredPosition = Vector2.LerpUnclamped(home + new Vector2(0f, -26f), home, UITween.OutCubic(k));
                yield return null;
            }

            _toastGroup.alpha = 1f;
            rt.anchoredPosition = home;

            yield return new WaitForSecondsRealtime(2.1f);

            float outDuration = 0.25f;
            for (float t = 0f; t < outDuration; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Clamp01(t / outDuration);
                _toastGroup.alpha = k;
                yield return null;
            }

            _toastGroup.alpha = 0f;
            _toastRoutine = null;
        }

        // ==================================================================
        //  LEVEL INTRO
        // ==================================================================
        private void PlayIntro(LevelDefinition level)
        {
            if (_introGroup == null || level == null) return;

            if (_introRoutine != null) StopCoroutine(_introRoutine);
            _introRoutine = StartCoroutine(IntroRoutine(level));
        }

        private IEnumerator IntroRoutine(LevelDefinition level)
        {
            if (_introTitle != null) _introTitle.text = $"LEVEL {level.levelNumber}";
            if (_introSubtitle != null)
            {
                _introSubtitle.text = $"{FormatDifficulty(level.difficulty)}  •  PAR {level.parMoves} MOVES";
            }

            RectTransform rt = (RectTransform)_introGroup.transform;
            _introGroup.alpha = 0f;
            rt.localScale = Vector3.one * 0.82f;

            yield return UITween.PopIn(rt, _introGroup, 0.34f, 0.82f);

            float hold = 0.85f;
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime)
            {
                yield return null;
            }

            float fade = 0.3f;
            for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
            {
                _introGroup.alpha = 1f - Mathf.Clamp01(t / fade);
                yield return null;
            }

            _introGroup.alpha = 0f;
            rt.localScale = Vector3.one;
            _introRoutine = null;
        }

        // ==================================================================
        //  BACK
        // ==================================================================
        private bool HandleBack()
        {
            if (_confirmGroup != null && _confirmGroup.blocksRaycasts)
            {
                OnConfirmNo();
                return true;
            }

            if (_victoryUI != null && _victoryUI.IsVisible)
            {
                return true;
            }

            if (_pauseUI == null)
            {
                _pauseUI = FindFirstObjectByType<PauseUI>(FindObjectsInactive.Include);
            }

            if (_pauseUI != null)
            {
                if (_pauseUI.IsVisible)
                {
                    _pauseUI.Hide();
                    return true;
                }

                _pauseUI.Show();
                return true;
            }

            return false;
        }

        private static string FormatDifficulty(string difficulty)
        {
            if (string.IsNullOrEmpty(difficulty)) return "NORMAL";

            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            for (int i = 0; i < difficulty.Length; i++)
            {
                char c = difficulty[i];
                if (i > 0 && char.IsUpper(c)) builder.Append(' ');
                builder.Append(char.ToUpperInvariant(c));
            }
            return builder.ToString();
        }
    }
}
