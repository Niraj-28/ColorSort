using ColorSortMaster.Ads;
using ColorSortMaster.Data;
using ColorSortMaster.Systems;
using UnityEngine;

namespace ColorSortMaster.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.Splash;
        public int CurrentLevelNumber { get; private set; } = 1;
        public LevelDatabase LevelDatabase { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureBootstrapped()
        {
            if (Instance == null)
            {
                GameObject go = new GameObject("GameManager");
                go.AddComponent<GameManager>();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Smooth, consistent frame pacing for UI animations.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            ScreenTransition.Ensure();
            BackButtonHandler.Ensure();

            InitializeSystems();
        }

        private void InitializeSystems()
        {
            LevelDatabase = new LevelDatabase();
            LevelDatabase.Load();

            SaveManager.Initialize();
            CoinManager.Initialize();

            CurrentLevelNumber = SaveManager.GetHighestUnlockedLevel();

            if (GetComponent<AudioManager>() == null)
            {
                gameObject.AddComponent<AudioManager>();
            }

            if (GetComponent<AdManager>() == null)
            {
                gameObject.AddComponent<AdManager>();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveManager.Save();
            }
        }

        public void SetState(GameState newState)
        {
            CurrentState = newState;
        }

        public void StartLevel(int levelNumber)
        {
            int maxLevel = LevelDatabase != null && LevelDatabase.TotalLevels > 0
                ? LevelDatabase.TotalLevels
                : GameSettings.TotalGameLevels;

            CurrentLevelNumber = Mathf.Clamp(levelNumber, 1, maxLevel);
            SetState(GameState.Playing);
            SceneLoader.LoadGameplay();
        }

        public void PlayCurrentUnlockedLevel()
        {
            StartLevel(SaveManager.GetHighestUnlockedLevel());
        }

        public void AdvanceToNextLevel()
        {
            int maxLevel = LevelDatabase != null && LevelDatabase.TotalLevels > 0
                ? LevelDatabase.TotalLevels
                : GameSettings.TotalGameLevels;

            if (CurrentLevelNumber < maxLevel)
            {
                StartLevel(CurrentLevelNumber + 1);
            }
            else
            {
                SetState(GameState.LevelSelection);
                SceneLoader.LoadLevelSelection();
            }
        }

        public void QuitGame()
        {
            SaveManager.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
