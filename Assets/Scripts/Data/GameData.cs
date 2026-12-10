using System;
using System.Collections.Generic;
using System.Linq;

namespace Scripts.Data
{
    [Serializable]
    public sealed class LevelResultData
    {
        public int levelIndex;
        public int bestCrossings;
        public int bestStars;
    }

    [Serializable]
    public sealed class GameData
    {
        private const int DefaultStars = 0;
        
        public int currentLevel = 1;
        public string dateLastPlayed = string.Empty;
        public List<LevelResultData> levelResults = new();

        public void EnsureDefaults()
        {
            if (currentLevel < 1)
            {
                currentLevel = 1;
            }

            levelResults ??= new List<LevelResultData>();
            levelResults.RemoveAll(r => r == null);
        }
        
        public LevelResultData GetResult(int levelIndex)
        {
            if (levelResults == null)
            {
                return new LevelResultData();
            }
            
            for (var i = 0; i < levelResults.Count; i++)
            {
                var levelResult = levelResults[i];
                if (levelResult != null && levelResults[i].levelIndex == levelIndex)
                {
                    return levelResult;
                }
            }

            return null;
        }

        public int GetBestStars(int levelIndex)
        {
            return GetResult(levelIndex)?.bestStars ?? DefaultStars;
        }

        public int GetTotalStars()
        {
            if (levelResults == null)
                return 0;

            int total = 0;
            for (int i = 0; i < levelResults.Count; i++)
            {
                if (levelResults[i] != null)
                    total += levelResults[i].bestStars;
            }

            return total;
        }

        public LevelResultData RecordResult(int levelIndex, int crossings, int stars)
        {
            EnsureDefaults();
            
            LevelResultData result = GetResult(levelIndex);
            if (result == null)
            {
                result = new LevelResultData { levelIndex = levelIndex };
                levelResults.Add(result);
            }

            if (result.bestCrossings <= 0 || crossings < result.bestCrossings)
            {
                result.bestCrossings = crossings;
            }

            if (stars > result.bestStars)
            {
                result.bestStars = stars;
            }

            return result;
        }
    }
}
