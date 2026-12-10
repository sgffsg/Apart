using System.Collections.Generic;
using Scripts.Data.Level;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Scripts.Data
{
    [CreateAssetMenu(fileName = "LevelsDataBase", menuName = "Apart/Levels Database")]
    public sealed class LevelsDB : ScriptableObject
    {
        public List<LevelData> levels = new();

        public int GetLastLevelNumber()
        {
            return levels?.Count ?? 0;
        }

        public bool HasLevel(int number)
        {
            return number >= 1 && number <= GetLastLevelNumber();
        }

        public LevelData GetLevel(int number)
        {
            if (!HasLevel(number) || levels[number - 1] == null)
            {
                return null;
            }

            LevelData level = levels[number - 1].Clone();
            level.EnsureIntegrity();
            return level;
        }
        
        private int FindLevelIndex(int number)
        {
            if (levels == null)
            {
                return -1;
            }

            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] != null && levels[i].LevelNumber == number)
                {
                    return i;
                }
            }

            return -1;
        }

#if UNITY_EDITOR
        [ContextMenu("Add Level")]
        public void AddLevel()
        {
            EnsureList();

            int number = GetLastLevelNumber() + 1;
            LevelData level = CreateDefaultLevel(number);

            levels.Add(level);
            MarkDirty();
        }

        public void EditLevel(int number, LevelData levelData)
        {
            if (levelData == null)
            {
                return;
            }

            int index = FindLevelIndex(number);
            if (index < 0)
            {
                return;
            }

            LevelData copy = levelData.Clone();
            copy.LevelNumber = number;
            copy.EnsureIntegrity();

            levels[index] = copy;
            MarkDirty();
        }

        public void RemoveLevel(int number)
        {
            int index = FindLevelIndex(number);
            if (index < 0)
            {
                return;
            }

            levels.RemoveAt(index);
            RenumberLevels();
            MarkDirty();
        }

        public void AddLevelFromTemplate(LevelData template)
        {
            if (template == null)
                return;

            EnsureList();

            int number = GetLastLevelNumber() + 1;
            LevelData copy = template.Clone();
            copy.LevelNumber = number;
            copy.EnsureIntegrity();

            levels.Add(copy);
            MarkDirty();
        }

        private void EnsureList()
        {
            levels ??= new List<LevelData>();
        }
        
        private static LevelData CreateDefaultLevel(int number)
        {
            LevelData level = new()
            {
                LevelName = "Level " + number,
                LevelNumber = number,
                BoatCapacity = 1,
                AllowEmptyBoat = true,
                ThreeStarCrossings = 7,
                TwoStarCrossings = 10
            };

            level.EnsureIntegrity();
            return level;
        }

        private void RenumberLevels()
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] != null)
                {
                    levels[i].LevelNumber = i + 1;
                }
            }
        }

        private void MarkDirty()
        {
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }
#endif
    }
}
