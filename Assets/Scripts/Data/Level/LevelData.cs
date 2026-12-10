using System;
using System.Collections.Generic;
using System.Linq;
using Scripts.Data.Actor;
using Scripts.Data.Conflict;
using Scripts.Data.Location;
using UnityEngine;

namespace Scripts.Data.Level
{
    [Serializable]
    public sealed class LevelData
    {
        #region Data
        public string LevelName = "Level";
        public int LevelNumber = 1;
        public int BoatCapacity = 1;
        public float BoatMoveDuration = 0.45f;
        public bool AllowEmptyBoat = true;
        public int ThreeStarCrossings = 7;
        public int TwoStarCrossings = 10;
        public List<LocationData> Locations = new();
        public List<ActorData> Actors = new();
        public ConflictMatrix Conflicts = new();
        #endregion

        #region Get
        public int FinishLocationIndex
        {
            get
            {
                if (Locations == null || Locations.Count == 0)
                {
                    return -1;
                }

                for (int i = 0; i < Locations.Count; i++)
                {
                    if (Locations[i] != null && Locations[i].Type == LocationType.FinishBank)
                    {
                        return i;
                    }
                }

                return Locations.Count - 1;
            }
        }

        public int BoatStartLocationIndex
        {
            get
            {
                if (Locations == null || Locations.Count == 0)
                {
                    return -1;
                }

                for (int i = 0; i < Locations.Count; i++)
                {
                    if (Locations[i] != null && Locations[i].Type == LocationType.StartBank)
                    {
                        return i;
                    }
                }

                int finish = FinishLocationIndex;
                for (int i = 0; i < Locations.Count; i++)
                {
                    if (i != finish)
                    {
                        return i;
                    }
                }

                return 0;
            }
        }
        
        public bool IsValid => ValidateDefinition().Count == 0;
        #endregion

        #region Location

        public int GetLocationIndex(string id)
        {
            if (Locations == null || string.IsNullOrEmpty(id))
            {
                return -1;
            }

            for (int i = 0; i < Locations.Count; i++)
            {
                if (Locations[i] != null && Locations[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        public LocationData GetLocation(int index)
        {
            if (Locations == null || index < 0 || index >= Locations.Count)
            {
                return null;
            }

            return Locations[index];
        }

        #endregion

        #region Actor

        public ActorData GetActor(int index)
        {
            if (Actors == null || index < 0 || index >= Actors.Count)
            {
                return null;
            }

            return Actors[index];
        }

        #endregion

        public void GetAdjacentLocationIndices(int locationIndex, List<int> result)
        {
            result.Clear();

            if (Locations == null || locationIndex < 0 || locationIndex >= Locations.Count)
            {
                return;
            }

            if (locationIndex > 0)
            {
                result.Add(locationIndex - 1);
            }

            if (locationIndex < Locations.Count - 1)
            {
                result.Add(locationIndex + 1);
            }
        }

        #region Conflicts

        public bool AreIncompatible(int actorA, int actorB)
        {
            return Conflicts != null && Conflicts.IsIncompatible(actorA, actorB);
        }

        public bool AreIncompatible(ActorData a, ActorData b)
        {
            if (a == null || b == null || Actors == null)
                return false;

            int indexA = Actors.IndexOf(a);
            int indexB = Actors.IndexOf(b);

            if (indexA < 0 || indexB < 0)
                return false;

            return AreIncompatible(indexA, indexB);
        }

        public void SetIncompatible(int actorA, int actorB, bool incompatible)
        {
            Conflicts?.SetIncompatible(actorA, actorB, incompatible);
        }

        #endregion
        
        public int CalculateStars(int crossings)
        {
            if (crossings <= Mathf.Max(1, ThreeStarCrossings))
            {
                return 3;
            }

            if (crossings <= Mathf.Max(ThreeStarCrossings, TwoStarCrossings))
            {
                return 2;
            }

            return 1;
        }
        
        public void EnsureIntegrity()
        {
            EnsureCollections(); 
            EnsureLocations();
            EnsureLocationIds();
            EnsureBanks();
            EnsureActors();
            EnsureParameters();
        }
        
        private void EnsureCollections()
        {
            Locations ??= new List<LocationData>();
            Actors ??= new List<ActorData>();
            Conflicts ??= new ConflictMatrix();

            RemoveNulls(Locations);
            RemoveNulls(Actors);
        }

        private void EnsureLocations()
        {
            if (Locations.Count == 0)
            {
                Locations.Add(CreateLocation("start", "Start", LocationType.StartBank));
            }

            if (Locations.Count == 1)
            {
                LocationData first = Locations[0];

                if (first.Type == LocationType.FinishBank)
                {
                    Locations.Insert(0, CreateLocation(
                        MakeUniqueId("start", Locations.Select(l => l?.Id)),
                        "Start",
                        LocationType.StartBank
                    ));
                }
                else
                {
                    Locations.Add(CreateLocation(
                        MakeUniqueId("finish", Locations.Select(l => l?.Id)),
                        "Finish",
                        LocationType.FinishBank
                    ));
                }
            }
        }

        private void EnsureLocationIds()
        {
            for (int i = 0; i < Locations.Count; i++)
            {
                LocationData location = Locations[i];

                if (string.IsNullOrEmpty(location.Id))
                    location.Id = MakeUniqueId("location_" + i, Locations.Select(l => l?.Id));

                if (string.IsNullOrEmpty(location.DisplayName))
                    location.DisplayName = location.Id;
            }
        }

        private void EnsureBanks()
        {
            int startIndex = BoatStartLocationIndex;
            int finishIndex = FinishLocationIndex;

            if (startIndex < 0)
            {
                startIndex = finishIndex == 0 ? (Locations.Count > 1 ? 1 : 0) : 0;
                Locations[startIndex].Type = LocationType.StartBank;
            }

            if (finishIndex < 0)
            {
                finishIndex = startIndex == 0 ? 1 : 0;
                Locations[finishIndex].Type = LocationType.FinishBank;
            }
        }

        private void EnsureActors()
        {
            int startIndex = BoatStartLocationIndex;
            int finishIndex = FinishLocationIndex;

            // После EnsureBanks оба индекса гарантированно >= 0.
            string defaultStartId = Locations[startIndex].Id;
            string defaultTargetId = Locations[finishIndex].Id;

            Dictionary<string, int> locationIndex = BuildLocationIndex();

            for (int i = 0; i < Actors.Count; i++)
            {
                ActorData actor = Actors[i];

                if (string.IsNullOrEmpty(actor.Id))
                    actor.Id = MakeUniqueId("actor_" + i, Actors.Select(a => a?.Id));

                if (string.IsNullOrEmpty(actor.DisplayName))
                    actor.DisplayName = actor.Id;

                if (!IsValidLocationReference(actor.StartLocationId, locationIndex))
                    actor.StartLocationId = defaultStartId;

                if (!IsValidLocationReference(actor.TargetLocationId, locationIndex))
                    actor.TargetLocationId = defaultTargetId;
            }
        }

        private void EnsureParameters()
        {
            Conflicts.EnsureSize(Actors.Count);
            BoatCapacity = Mathf.Max(1, BoatCapacity);
            BoatMoveDuration = Mathf.Max(0.05f, BoatMoveDuration);
            ThreeStarCrossings = Mathf.Max(1, ThreeStarCrossings);
            TwoStarCrossings = Mathf.Max(ThreeStarCrossings, TwoStarCrossings);
        }

        #region Validation

        public List<string> ValidateDefinition()
        {
            var errors = new List<string>();

            if (Locations == null || Locations.Count < 2)
                errors.Add("Нужно минимум две локации.");

            if (Actors == null || Actors.Count == 0)
                errors.Add("Нужен хотя бы один актор.");

            if (BoatCapacity < 1)
                errors.Add("Вместимость лодки должна быть не меньше 1.");

            if (Locations != null)
                ValidateLocations(errors);

            if (Actors != null)
                ValidateActors(errors);

            return errors;
        }

        private void ValidateLocations(List<string> errors)
        {
            var locationIds = new HashSet<string>();
            int starts = 0;
            int finishes = 0;

            for (int i = 0; i < Locations.Count; i++)
            {
                LocationData location = Locations[i];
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

        private void ValidateActors(List<string> errors)
        {
            var actorIds = new HashSet<string>();
            Dictionary<string, int> locationIndex = BuildLocationIndex();

            for (int i = 0; i < Actors.Count; i++)
            {
                ActorData actor = Actors[i];

                if (actor == null)
                {
                    errors.Add("Актор " + i + " пустой.");
                    continue;
                }

                if (string.IsNullOrEmpty(actor.Id))
                    errors.Add("У актора " + i + " пустой id.");
                else if (!actorIds.Add(actor.Id))
                    errors.Add("Дублирующийся id актора: " + actor.Id);

                if (!IsValidLocationReference(actor.StartLocationId, locationIndex))
                    errors.Add("У актора '" + actor.Id + "' неверная стартовая локация.");

                if (!IsValidLocationReference(actor.TargetLocationId, locationIndex))
                    errors.Add("У актора '" + actor.Id + "' неверная финишная локация.");
            }

            if (Conflicts == null)
                errors.Add("Матрица конфликтов не создана.");
            else if (Conflicts.Size != Actors.Count)
                errors.Add("Размер матрицы конфликтов не совпадает с числом акторов.");
        }

        #endregion

        public LevelData Clone()
        {
            LevelData clone = new LevelData
            {
                LevelName = LevelName,
                LevelNumber = LevelNumber,
                BoatCapacity = BoatCapacity,
                BoatMoveDuration = BoatMoveDuration,
                AllowEmptyBoat = AllowEmptyBoat,
                ThreeStarCrossings = ThreeStarCrossings,
                TwoStarCrossings = TwoStarCrossings,
                Locations = new List<LocationData>(),
                Actors = new List<ActorData>(),
                Conflicts = Conflicts == null ? new ConflictMatrix() : Conflicts.Clone()
            };

            if (Locations != null)
            {
                for (int i = 0; i < Locations.Count; i++)
                {
                    clone.Locations.Add(Locations[i] == null ? null : Locations[i].Clone());
                }
            }

            if (Actors != null)
            {
                for (int i = 0; i < Actors.Count; i++)
                {
                    clone.Actors.Add(Actors[i] == null ? null : Actors[i].Clone());
                }
            }

            return clone;
        }

        private Dictionary<string, int> BuildLocationIndex()
        {
            var map = new Dictionary<string, int>(Locations.Count);

            for (int i = 0; i < Locations.Count; i++)
            {
                LocationData location = Locations[i];
                if (location != null && !string.IsNullOrEmpty(location.Id))
                {
                    map[location.Id] = i;
                }
            }

            return map;
        }

        private static bool IsValidLocationReference(string id, Dictionary<string, int> index)
        {
            return !string.IsNullOrEmpty(id) && index.ContainsKey(id);
        }

        private static LocationData CreateLocation(string id, string displayName, LocationType type)
        {
            return new LocationData
            {
                Id = id,
                DisplayName = displayName,
                Type = type,
            };
        }

        private static void RemoveNulls<T>(List<T> list) where T : class
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] == null)
                {
                    list.RemoveAt(i);
                }
            }
        }

        private static string MakeUniqueId(string preferred, IEnumerable<string> existing)
        {
            var set = new HashSet<string>(existing.Where(id => !string.IsNullOrEmpty(id)));
            if (!set.Contains(preferred))
            {
                return preferred;
            }

            int suffix = 2;
            while (set.Contains(preferred + "_" + suffix))
            {
                suffix++;
            }

            return preferred + "_" + suffix;
        }
    }
}
