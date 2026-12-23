using System;
using System.Collections;
using ColorSortMaster.Ads;
using ColorSortMaster.Data;
using ColorSortMaster.Systems;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    /// <summary>
    /// Settings overlay: music / sound / vibration, in-app privacy policy and the
    /// AdMob "Privacy Options" entry point (shown whenever UMP says it is required).
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _card;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Text _versionLabel;

        [Header("Toggles")]
        [SerializeField] private Button _musicToggle;
        [SerializeField] private Image _musicKnob;
        [SerializeField] private Image _musicTrack;
        [SerializeField] private Button _soundToggle;
        [SerializeField] private Image _soundKnob;
        [SerializeField] private Image _soundTrack;
        [SerializeField] private Button _vibrationToggle;
        [SerializeField] private Image _vibrationKnob;
        [SerializeField] private Image _vibrationTrack;

        [Header("Privacy")]
        [SerializeField] private Button _privacyPolicyButton;
        [SerializeField] private Button _adPrivacyButton;
        [SerializeField] private GameObject _privacyPanel;
        [SerializeField] private Text _privacyText;
        [SerializeField] private Button _privacyCloseButton;
        [SerializeField] private Button _privacyOnlineButton;
        [SerializeField] private string _privacyPolicyUrl = "";

        private bool _isVisible;
        private bool _privacyOpen;
        private Coroutine _animation;

        public bool IsVisible => _isVisible;
        public event Action Closed;

        private void Awake()
        {
            Resolve();
            Wire();

            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();

            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            if (_privacyPanel != null) _privacyPanel.SetActive(false);

            if (_versionLabel != null)
            {
                _versionLabel.text = $"VERSION {GameSettings.VersionLabel}";
            }

            RefreshSwitches(true);
            RefreshPrivacyButton();
        }

        private void OnEnable()
        {
            AdManager manager = AdManager.Instance;
            if (manager != null) manager.PrivacyOptionsRequirementChanged += RefreshPrivacyButton;
        }

        private void OnDisable()
        {
            AdManager manager = AdManager.Instance;
            if (manager != null) manager.PrivacyOptionsRequirementChanged -= RefreshPrivacyButton;
        }

        private void Resolve()
        {
            Transform root = transform;

            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (_card == null) _card = UIBuilder.FindDeep<RectTransform>(root, "SettingsCard");
            if (_closeButton == null) _closeButton = UIBuilder.FindDeep<Button>(root, "SettingsCloseButton");
            if (_versionLabel == null) _versionLabel = UIBuilder.FindDeep<Text>(root, "VersionLabel");

            if (_musicToggle == null) _musicToggle = UIBuilder.FindDeep<Button>(root, "MusicToggle");
            if (_musicKnob == null) _musicKnob = UIBuilder.FindDeep<Image>(root, "MusicKnob");
            if (_musicTrack == null) _musicTrack = UIBuilder.FindDeep<Image>(root, "MusicTrack");

            if (_soundToggle == null) _soundToggle = UIBuilder.FindDeep<Button>(root, "SoundToggle");
            if (_soundKnob == null) _soundKnob = UIBuilder.FindDeep<Image>(root, "SoundKnob");
            if (_soundTrack == null) _soundTrack = UIBuilder.FindDeep<Image>(root, "SoundTrack");

            if (_vibrationToggle == null) _vibrationToggle = UIBuilder.FindDeep<Button>(root, "VibrationToggle");
            if (_vibrationKnob == null) _vibrationKnob = UIBuilder.FindDeep<Image>(root, "VibrationKnob");
            if (_vibrationTrack == null) _vibrationTrack = UIBuilder.FindDeep<Image>(root, "VibrationTrack");

            if (_privacyPolicyButton == null) _privacyPolicyButton = UIBuilder.FindDeep<Button>(root, "PrivacyPolicyButton");
            if (_adPrivacyButton == null) _adPrivacyButton = UIBuilder.FindDeep<Button>(root, "AdPrivacyButton");
            if (_privacyPanel == null)
            {
                Transform panel = UIBuilder.FindDeep(root, "PrivacyPanel");
                if (panel != null) _privacyPanel = panel.gameObject;
            }
            if (_privacyPanel != null)
            {
                if (_privacyText == null) _privacyText = UIBuilder.FindDeep<Text>(_privacyPanel.transform, "PrivacyText");
                if (_privacyCloseButton == null) _privacyCloseButton = UIBuilder.FindDeep<Button>(_privacyPanel.transform, "PrivacyCloseButton");
                if (_privacyOnlineButton == null) _privacyOnlineButton = UIBuilder.FindDeep<Button>(_privacyPanel.transform, "PrivacyOnlineButton");
            }
        }

        private void Wire()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveAllListeners();
                _closeButton.onClick.AddListener(Hide);
            }
            if (_musicToggle != null)
            {
                _musicToggle.onClick.RemoveAllListeners();
                _musicToggle.onClick.AddListener(ToggleMusic);
            }
            if (_soundToggle != null)
            {
                _soundToggle.onClick.RemoveAllListeners();
                _soundToggle.onClick.AddListener(ToggleSound);
            }
            if (_vibrationToggle != null)
            {
                _vibrationToggle.onClick.RemoveAllListeners();
                _vibrationToggle.onClick.AddListener(ToggleVibration);
            }
            if (_privacyPolicyButton != null)
            {
                _privacyPolicyButton.onClick.RemoveAllListeners();
                _privacyPolicyButton.onClick.AddListener(OpenPrivacyPolicy);
            }
            if (_adPrivacyButton != null)
            {
                _adPrivacyButton.onClick.RemoveAllListeners();
                _adPrivacyButton.onClick.AddListener(OpenAdPrivacyOptions);
            }
            if (_privacyCloseButton != null)
            {
                _privacyCloseButton.onClick.RemoveAllListeners();
                _privacyCloseButton.onClick.AddListener(ClosePrivacyPolicy);
            }
            if (_privacyOnlineButton != null)
            {
                _privacyOnlineButton.onClick.RemoveAllListeners();
                _privacyOnlineButton.onClick.AddListener(OpenPrivacyUrl);
            }
        }

        // ==================================================================
        //  SHOW / HIDE
        // ==================================================================
        public void Show()
        {
            if (_isVisible) return;

            // The settings root is saved inactive so Edit Mode never shows it over
            // the Home screen. Activating it here runs Awake on first use.
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            _isVisible = true;

            _group.blocksRaycasts = true;
            _group.interactable = true;

            RefreshSwitches(true);
            RefreshPrivacyButton();

            if (_animation != null) StopCoroutine(_animation);
            _animation = StartCoroutine(ShowRoutine());
        }

        public void Hide()
        {
            if (!_isVisible) return;
            _isVisible = false;

            if (_privacyOpen) ClosePrivacyPolicy();

            _group.blocksRaycasts = false;
            _group.interactable = false;

            if (_animation != null) StopCoroutine(_animation);
            _animation = StartCoroutine(HideRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            RectTransform card = _card != null ? _card : (RectTransform)transform;
            if (card != null) card.localScale = Vector3.one * 0.88f;

            yield return UITween.PopIn(card, _group, GameSettings.ModalPopDuration, 0.88f);
            _animation = null;
        }

        private IEnumerator HideRoutine()
        {
            yield return UITween.Fade(_group, 0f, 0.16f);
            Closed?.Invoke();
            _animation = null;
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        // ==================================================================
        //  TOGGLES
        // ==================================================================
        private void ToggleMusic()
        {
            SaveManager.IsMusicEnabled = !SaveManager.IsMusicEnabled;
            RefreshSwitches(false);
        }

        private void ToggleSound()
        {
            SaveManager.IsSoundEnabled = !SaveManager.IsSoundEnabled;
            RefreshSwitches(false);
        }

        private void ToggleVibration()
        {
            SaveManager.IsVibrationEnabled = !SaveManager.IsVibrationEnabled;
            RefreshSwitches(false);
            if (SaveManager.IsVibrationEnabled) HapticsManager.VibrateLight();
        }

        private void RefreshSwitches(bool instant)
        {
            ApplySwitch(_musicKnob, _musicTrack, SaveManager.IsMusicEnabled, instant);
            ApplySwitch(_soundKnob, _soundTrack, SaveManager.IsSoundEnabled, instant);
            ApplySwitch(_vibrationKnob, _vibrationTrack, SaveManager.IsVibrationEnabled, instant);
        }

        private void ApplySwitch(Image knob, Image track, bool on, bool instant)
        {
            if (knob == null && track == null) return;

            Color offTrack = GameSettings.ControlTrack;
            Color onTrack = GameSettings.AccentColor;
            Color offKnob = GameSettings.ControlKnobOff;
            Color onKnob = Color.white;

            Vector2 target = on ? new Vector2(22f, 0f) : new Vector2(-22f, 0f);

            if (instant)
            {
                if (knob != null)
                {
                    knob.rectTransform.anchoredPosition = target;
                    knob.color = on ? onKnob : offKnob;
                }
                if (track != null) track.color = on ? onTrack : offTrack;
                return;
            }

            if (knob != null) StartCoroutine(AnimateKnob(knob, target, on ? onKnob : offKnob));
            if (track != null) track.color = on ? onTrack : offTrack;
        }

        private IEnumerator AnimateKnob(Image knob, Vector2 target, Color color)
        {
            Vector2 start = knob.rectTransform.anchoredPosition;
            Color startColor = knob.color;
            const float duration = 0.16f;

            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                knob.rectTransform.anchoredPosition = Vector2.LerpUnclamped(start, target, UITween.OutBack(k));
                knob.color = Color.Lerp(startColor, color, k);
                yield return null;
            }

            knob.rectTransform.anchoredPosition = target;
            knob.color = color;
        }

        // ==================================================================
        //  PRIVACY
        // ==================================================================
        private void RefreshPrivacyButton()
        {
            if (_adPrivacyButton == null) return;
            bool required = AdManager.Instance != null && AdManager.Instance.IsPrivacyOptionsRequired;
            _adPrivacyButton.gameObject.SetActive(required);
        }

        private void OpenAdPrivacyOptions()
        {
            AdManager.Instance?.ShowPrivacyOptionsForm();
        }

        private void OpenPrivacyPolicy()
        {
            if (_privacyPanel == null) return;

            _privacyOpen = true;
            _privacyPanel.SetActive(true);

            if (_privacyText != null && string.IsNullOrEmpty(_privacyText.text))
            {
                TextAsset asset = Resources.Load<TextAsset>("PrivacyPolicy");
                _privacyText.text = asset != null ? asset.text : FallbackPrivacyText;
            }

            if (_privacyOnlineButton != null)
            {
                _privacyOnlineButton.gameObject.SetActive(!string.IsNullOrEmpty(_privacyPolicyUrl));
            }

            RectTransform rt = (RectTransform)_privacyPanel.transform;
            StartCoroutine(UITween.PopIn(rt, null, 0.24f, 0.9f));
        }

        private void ClosePrivacyPolicy()
        {
            _privacyOpen = false;
            if (_privacyPanel != null) _privacyPanel.SetActive(false);
        }

        private void OpenPrivacyUrl()
        {
            if (string.IsNullOrEmpty(_privacyPolicyUrl)) return;
            Application.OpenURL(_privacyPolicyUrl);
        }

        private const string FallbackPrivacyText =
            "Color Sort Master Privacy Policy\n\n" +
            "We use Google AdMob to show ads. Google may use device identifiers and " +
            "approximate location to serve and measure ads.\n\n" +
            "Where required, you can change your ad personalization choices from " +
            "Settings > Ad Privacy Options.\n\n" +
            "Progress, coins and preferences are stored only on your device.";
    }
}
