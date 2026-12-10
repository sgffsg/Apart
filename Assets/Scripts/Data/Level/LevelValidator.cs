using System.Collections.Generic;
using Scripts.Data.Actor;
using Scripts.Data.Location;

namespace Scripts.Data.Level
{
    public static class LevelValidator
    {
        public static List<string> Validate(LevelData level)
        {
            var errors = new List<string>();
            if (level == null)
            {
                errors.Add("Уровень не задан.");
                return errors;
            }
            if (float.IsNaN(level.BoatMoveDuration) || float.IsInfinity(level.BoatMoveDuration) || level.BoatMoveDuration <= 0)
                errors.Add("Длительность переправы должна быть положительной.");
            if (level.ThreeStarCrossings < 1 || level.TwoStarCrossings < level.ThreeStarCrossings)
                errors.Add("Неверные пороги звёзд.");

            if (level.Locations == null || level.Locations.Count < 2)
                errors.Add("Нужно минимум две локации.");

            if (level.Actors == null || level.Actors.Count == 0)
                errors.Add("Нужен хотя бы один актор.");

            if (level.BoatCapacity < 1)
                errors.Add("Вместимость лодки должна быть не меньше 1.");

            if (level.Locations != null)
                ValidateLocations(level, errors);

            if (level.Actors != null)
                ValidateActors(level, errors);

            return errors;
        }

        private static void ValidateLocations(LevelData level, List<string> errors)
        {
            var locationIds = new HashSet<string>();
            int starts = 0;
            int finishes = 0;

            for (int i = 0; i < level.Locations.Count; i++)
            {
                LocationData location = level.Locations[i];
                if (location == null)
                {
                    errors.Add("Локация " + i + " пустая.");
                    continue;
                }

                if (string.IsNullOrEmpty(location.Id))
                    errors.Add("У локации " + i + " пустой id.");
                else if (!locationIds.Add(location.Id))
                    errors.Add("Дублирующийся id локации: " + location.Id);

                if (location.Type == LocationType.StartBank)
                {
                    starts++;
                }

                if (location.Type == LocationType.FinishBank)
                {
                    finishes++;
                }
            }

            if (starts == 0)
                errors.Add("Не отмечен стартовый берег.");
            if (starts > 1)
                errors.Add("Стартовых берегов больше одного.");
            if (finishes == 0)
                errors.Add("Не отмечен финишный берег.");
            if (finishes > 1)
                errors.Add("Финишных берегов больше одного.");
        }

        private static void ValidateActors(LevelData level, List<string> errors)
        {
            var actorIds = new HashSet<string>();

            for (int i = 0; i < level.Actors.Count; i++)
            {
                ActorData actor = level.Actors[i];

                if (actor == null)
                {
                    errors.Add("Актор " + i + " пустой.");
                    continue;
                }

                if (string.IsNullOrEmpty(actor.Id))
                    errors.Add("У актора " + i + " пустой id.");
                else if (!actorIds.Add(actor.Id))
                    errors.Add("Дублирующийся id актора: " + actor.Id);

                if (level.GetLocationIndex(actor.StartLocationId) < 0)
                    errors.Add("У актора '" + actor.Id + "' неверная стартовая локация.");

                if (level.GetLocationIndex(actor.TargetLocationId) < 0)
                    errors.Add("У актора '" + actor.Id + "' неверная финишная локация.");
            }

            if (level.Conflicts == null)
                errors.Add("Матрица конфликтов не создана.");
            else if (!level.Conflicts.IsValid || level.Conflicts.Size != level.Actors.Count)
                errors.Add("Размер матрицы конфликтов не совпадает с числом акторов.");
        }

    }
}
