using System.Collections.Generic;
using Scripts.Data.Level;
using Scripts.Data.Location;
using UnityEngine;

namespace Scripts.Data
{
    [CreateAssetMenu(fileName = "LevelsDataBase", menuName = "Apart/Levels Database")]
    public sealed class LevelsDB : ScriptableObject
    {
        public List<LevelData> levels = new List<LevelData>();

        public int GetLastLevelNumber() => levels?.Count ?? 0;
        public bool HasLevel(int number) => number >= 1 && number <= GetLastLevelNumber();

        public LevelData GetLevel(int number)
        {
            if (!HasLevel(number))
                return null;
            var copy = levels[number - 1]?.Clone();
            if (copy != null)
                copy.LevelNumber = number;
            return copy;
        }

        public void AddLevel()
        {
            var level = new LevelData { LevelName = "Level " + (GetLastLevelNumber() + 1) };
            level.Locations.Add(new LocationData { Id = "start", DisplayName = "Старт", Type = LocationType.StartBank });
            level.Locations.Add(new LocationData { Id = "finish", DisplayName = "Финиш", Type = LocationType.FinishBank });
            AddLevelFromTemplate(level);
        }

        public void AddLevelFromTemplate(LevelData template)
        {
            if (template == null)
                return;
            if (levels == null)
                levels = new List<LevelData>();
            var copy = template.Clone();
            copy.LevelNumber = levels.Count + 1;
            levels.Add(copy);
        }

        public void EditLevel(int number, LevelData level)
        {
            if (!HasLevel(number) || level == null)
                return;
            var copy = level.Clone();
            copy.LevelNumber = number;
            levels[number - 1] = copy;
        }

        public void RemoveLevel(int number)
        {
            if (!HasLevel(number))
                return;
            levels.RemoveAt(number - 1);
            for (int i = 0; i < levels.Count; i++)
                if (levels[i] != null)
                    levels[i].LevelNumber = i + 1;
        }
    }
}
