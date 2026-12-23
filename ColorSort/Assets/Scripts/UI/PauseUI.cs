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
    /// <summary>Pause menu. Also exposes the privacy options form (AdMob requirement).</summary>
    public class PauseUI : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _card;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _homeButton;
        [SerializeField] private Button _privacyButton;
        [SerializeField] private Text _privacyLabel;
        [SerializeField] private LevelManager _levelManager;

        private bool _isVisible;
        private Coroutine _animation;
        private VictoryUI _victoryUI;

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

            if (_privacyLabel != null)
            {
                _privacyLabel.text = "Privacy Options";
            }
        }

        private void OnEnable()
        {
            AdManager manager = AdManager.Instance;
            if (manager != null) manager.PrivacyOptionsRequirementChanged += RefreshPrivacyButton;
            RefreshPrivacyButton();
        }

        private void OnDisable()
        {
            AdManager manager = AdManager.Instance;
            if (manager != null) manager.PrivacyOptionsRequirementChanged -= RefreshPrivacyButton;
        }

        private void Resolve()
        {
            if (_root == null)
            {
                Transform panel = UIBuilder.FindDeep(transform, "PausePanel");
                _root = panel != null ? panel.gameObject : gameObject;
            }
            if (_group == null) _group = _root.GetComponent<CanvasGroup>();
            if (_group == null) _group = _root.AddComponent<CanvasGroup>();

            Transform root = _root.transform;
            if (_card == null) _card = UIBuilder.FindDeep<RectTransform>(root, "PauseCard");
            if (_resumeButton == null) _resumeButton = UIBuilder.FindDeep<Button>(root, "ResumeButton");
            if (_restartButton == null) _restartButton = UIBuilder.FindDeep<Button>(root, "RestartButton");
            if (_homeButton == null) _homeButton = UIBuilder.FindDeep<Button>(root, "HomeButton");
            if (_privacyButton == null) _privacyButton = UIBuilder.FindDeep<Button>(root, "PrivacyButton");
            if (_privacyLabel == null && _privacyButton != null) _privacyLabel = _privacyButton.GetComponentInChildren<Text>(true);
            if (_levelManager == null) _levelManager = FindFirstObjectByType<LevelManager>();
        }

        private void Wire()
        {
            if (_resumeButton != null)
            {
                _resumeButton.onClick.RemoveAllListeners();
                _resumeButton.onClick.AddListener(Hide);
            }
            if (_restartButton != null)
            {
                _restartButton.onClick.RemoveAllListeners();
                _restartButton.onClick.AddListener(OnRestartClicked);
            }
            if (_homeButton != null)
            {
                _homeButton.onClick.RemoveAllListeners();
                _homeButton.onClick.AddListener(OnHomeClicked);
            }
            if (_privacyButton != null)
            {
                _privacyButton.onClick.RemoveAllListeners();
                _privacyButton.onClick.AddListener(OnPrivacyClicked);
            }
        }

        public void Show()
        {
            if (_isVisible) return;

            if (_levelManager == null) _levelManager = FindFirstObjectByType<LevelManager>();
            if (_levelManager != null && !_levelManager.CanInteract) return;

            if (_victoryUI == null) _victoryUI = FindFirstObjectByType<VictoryUI>(FindObjectsInactive.Include);
            if (_victoryUI != null && _victoryUI.IsVisible) return;

            _isVisible = true;

            GameManager.Instance?.SetState(GameState.Paused);
            Time.timeScale = 0f;

            // Do not leave an old HUD status pill or confirm card floating over the Pause card.
            GameplayUI gameplay = FindFirstObjectByType<GameplayUI>();
            if (gameplay != null)
            {
                gameplay.HideConfirmImmediate();
                gameplay.HideToastImmediate();
            }

            if (_root != null) _root.SetActive(true);
            if (_group != null)
            {
                _group.blocksRaycasts = true;
                _group.interactable = true;
            }

            if (_animation != null) StopCoroutine(_animation);
            _animation = StartCoroutine(ShowRoutine());
        }

        public void Hide()
        {
            if (!_isVisible) return;
            _isVisible = false;

            Time.timeScale = 1f;
            GameManager.Instance?.SetState(GameState.Playing);

            if (_group != null)
            {
                _group.blocksRaycasts = false;
                _group.interactable = false;
            }

            if (_animation != null) StopCoroutine(_animation);
            _animation = StartCoroutine(HideRoutine());
        }

        /// <summary>
        /// Closes the pause card immediately without touching game state or timeScale.
        /// Used by VictoryUI as a defensive guarantee that two modals never coexist.
        /// </summary>
        public void HideImmediate()
        {
            _isVisible = false;
            if (_animation != null)
            {
                StopCoroutine(_animation);
                _animation = null;
            }
            if (_group != null)
            {
                _group.alpha = 0f;
                _group.blocksRaycasts = false;
                _group.interactable = false;
            }
            if (_root != null && _root.activeSelf) _root.SetActive(false);
        }

        private IEnumerator ShowRoutine()
        {
            if (_group != null)
            {
                _group.alpha = 0f;
            }

            RectTransform card = _card != null ? _card : (RectTransform)transform;
            if (card != null)
            {
                card.localScale = Vector3.one * 0.86f;
            }

            yield return UITween.PopIn(card, _group, GameSettings.ModalPopDuration, 0.86f);
            _animation = null;
        }

        private IEnumerator HideRoutine()
        {
            if (_group != null)
            {
                yield return UITween.Fade(_group, 0f, 0.16f);
            }
            if (_root != null) _root.SetActive(false);
            _animation = null;
        }

        private void OnRestartClicked()
        {
            Hide();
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
            Time.timeScale = 1f;
            GameManager.Instance?.SetState(GameState.Home);
            SceneLoader.LoadHome();
        }

        private void OnPrivacyClicked()
        {
            if (AdManager.Instance == null) return;

            if (!AdManager.Instance.IsPrivacyOptionsRequired)
            {
                ShowInfoToast("No privacy choices are required in your region.");
                return;
            }

            AdManager.Instance.ShowPrivacyOptionsForm();
        }

        private const float CompactCardHeight = 640f;
        private const float PrivacyCardHeight = 760f;

        private void RefreshPrivacyButton()
        {
            bool required = AdManager.Instance != null && AdManager.Instance.IsPrivacyOptionsRequired;
            if (_privacyButton != null)
            {
                _privacyButton.gameObject.SetActive(required);
            }
            if (_card != null)
            {
                _card.sizeDelta = new Vector2(_card.sizeDelta.x,
                    required ? PrivacyCardHeight : CompactCardHeight);
            }
        }

        private void ShowInfoToast(string message)
        {
            GameplayUI gameplay = FindFirstObjectByType<GameplayUI>();
            gameplay?.ShowToast(message);
        }
    }
}
