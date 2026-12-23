using System;
using System.Collections.Generic;
using System.IO;
using ColorSortMaster.Data;
using UnityEngine;

namespace ColorSortMaster.Systems
{
    [Serializable]
    public class LevelStarEntry
    {
        public int levelNumber;
        public int stars;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int highestUnlockedLevel = 1;
        public int coins = GameSettings.StartingCoins;
        public int freeHintsRemaining = GameSettings.InitialFreeHints;
        public bool freeHintsInitialized = true;
        public string lastDailyRewardDate = "";
        public int dailyStreak = 0;
        public int completedLevelsSinceAd = 0;
        public List<LevelStarEntry> levelStars = new List<LevelStarEntry>();
    }

    public static class SaveManager
    {
        private const string SoundPrefKey = "CSM_SoundEnabled";
        private const string MusicPrefKey = "CSM_MusicEnabled";
        private const string VibrationPrefKey = "CSM_VibrationEnabled";
        private const string LanguagePrefKey = "CSM_Language";

        private static PlayerSaveData _data;
        private static string SaveFilePath => Path.Combine(Application.persistentDataPath, "color_sort_save.json");

        public static void Initialize()
        {
            if (_data != null) return;
            Load();
        }

        public static void Load()
        {
            if (File.Exists(SaveFilePath))
            {
                try
                {
                    string json = File.ReadAllText(SaveFilePath);
                    _data = JsonUtility.FromJson<PlayerSaveData>(json);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[SaveManager] Failed to load save file, creating fresh data: {e.Message}");
                    _data = null;
                }
            }

            if (_data == null)
            {
                _data = new PlayerSaveData();
                Save();
            }
            else if (!_data.freeHintsInitialized)
            {
                _data.freeHintsRemaining = GameSettings.InitialFreeHints;
                _data.freeHintsInitialized = true;
                Save();
            }
        }

        public static void Save()
        {
            if (_data == null) _data = new PlayerSaveData();
            try
            {
                string json = JsonUtility.ToJson(_data, true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Failed to save progress: {e.Message}");
            }
        }

        public static int GetHighestUnlockedLevel()
        {
            Initialize();
            return Mathf.Max(1, _data.highestUnlockedLevel);
        }

        public static int GetCoins()
        {
            Initialize();
            return Mathf.Max(0, _data.coins);
        }

        public static void SetCoins(int coins)
        {
            Initialize();
            _data.coins = Mathf.Max(0, coins);
            Save();
        }

        public static int GetFreeHintsRemaining()
        {
            Initialize();
            return Mathf.Max(0, _data.freeHintsRemaining);
        }

        public static bool TryConsumeFreeHint()
        {
            Initialize();
            if (_data.freeHintsRemaining <= 0) return false;
            _data.freeHintsRemaining--;
            Save();
            return true;
        }

        public static int GetStarsForLevel(int levelNumber)
        {
            Initialize();
            for (int i = 0; i < _data.levelStars.Count; i++)
            {
                if (_data.levelStars[i].levelNumber == levelNumber)
                {
                    return _data.levelStars[i].stars;
                }
            }
            return 0;
        }

        public static void MarkLevelCompleted(int levelNumber, int stars, int totalLevels = GameSettings.TotalGameLevels)
        {
            Initialize();
            stars = Mathf.Clamp(stars, 1, 3);

            bool updated = false;
            for (int i = 0; i < _data.levelStars.Count; i++)
            {
                if (_data.levelStars[i].levelNumber == levelNumber)
                {
                    if (stars > _data.levelStars[i].stars)
                    {
                        _data.levelStars[i].stars = stars;
                    }
                    updated = true;
                    break;
                }
            }

            if (!updated)
            {
                _data.levelStars.Add(new LevelStarEntry { levelNumber = levelNumber, stars = stars });
            }

            if (levelNumber >= _data.highestUnlockedLevel && levelNumber < totalLevels)
            {
                _data.highestUnlockedLevel = levelNumber + 1;
            }

            _data.completedLevelsSinceAd++;
            Save();
        }

        public static int GetCompletedLevelsSinceAd()
        {
            Initialize();
            return _data.completedLevelsSinceAd;
        }

        public static void ResetCompletedLevelsSinceAd()
        {
            Initialize();
            _data.completedLevelsSinceAd = 0;
            Save();
        }

        public static string GetLastDailyRewardDate()
        {
            Initialize();
            return _data.lastDailyRewardDate ?? "";
        }

        public static int GetDailyStreak()
        {
            Initialize();
            return _data.dailyStreak;
        }

        public static void SetDailyRewardClaimed(string dateString, int newStreak)
        {
            Initialize();
            _data.lastDailyRewardDate = dateString;
            _data.dailyStreak = newStreak;
            Save();
        }

        public static bool IsSoundEnabled
        {
            get => PlayerPrefs.GetInt(SoundPrefKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(SoundPrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool IsVibrationEnabled
        {
            get => PlayerPrefs.GetInt(VibrationPrefKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(VibrationPrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool IsMusicEnabled
        {
            get => PlayerPrefs.GetInt(MusicPrefKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(MusicPrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Total number of levels completed (used by progress bars).</summary>
        public static int GetCompletedLevelCount()
        {
            Initialize();
            return _data.levelStars != null ? _data.levelStars.Count : 0;
        }

        /// <summary>Total stars earned across every level.</summary>
        public static int GetTotalStars()
        {
            Initialize();
            int total = 0;
            if (_data.levelStars == null) return 0;
            for (int i = 0; i < _data.levelStars.Count; i++)
            {
                total += _data.levelStars[i].stars;
            }
            return total;
        }

        public static string Language
        {
            get => PlayerPrefs.GetString(LanguagePrefKey, "English");
            set
            {
                PlayerPrefs.SetString(LanguagePrefKey, value);
                PlayerPrefs.Save();
            }
        }

        public static void ResetAllProgress()
        {
            _data = new PlayerSaveData();
            Save();
        }
    }
}
