using System.Collections.Generic;
using UnityEngine;

namespace ColorSortMaster.Data
{
    public class LevelDatabase
    {
        private const string LevelsResourcePath = "Levels/levels";

        private readonly List<LevelDefinition> _levels = new List<LevelDefinition>();

        public int TotalLevels => _levels.Count;

        public void Load()
        {
            _levels.Clear();
            TextAsset jsonAsset = Resources.Load<TextAsset>(LevelsResourcePath);
            if (jsonAsset == null)
            {
                Debug.LogError($"[LevelDatabase] Could not find Resources/{LevelsResourcePath}.json");
                return;
            }

            LevelDatabaseJson parsed = JsonUtility.FromJson<LevelDatabaseJson>(jsonAsset.text);
            if (parsed != null && parsed.levels != null)
            {
                _levels.AddRange(parsed.levels);
            }
            else
            {
                Debug.LogError("[LevelDatabase] Failed to parse levels.json");
            }
        }

        public LevelDefinition GetLevel(int levelNumber)
        {
            if (_levels.Count == 0)
            {
                Load();
            }

            if (_levels.Count == 0)
            {
                return null;
            }

            int clampedIndex = Mathf.Clamp(levelNumber - 1, 0, _levels.Count - 1);
            return _levels[clampedIndex];
        }
    }
}
