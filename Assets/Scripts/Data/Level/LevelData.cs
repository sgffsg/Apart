using System;
using System.Collections.Generic;
using Scripts.Data.Actor;
using Scripts.Data.Conflict;
using Scripts.Data.Location;

namespace Scripts.Data.Level
{
    [Serializable]
    public sealed class LevelData
    {
        public string LevelName = "Level";
        public int LevelNumber = 1;
        public int BoatCapacity = 1;
        public float BoatMoveDuration = 0.45f;
        public bool AllowEmptyBoat = true;
        public int ThreeStarCrossings = 7;
        public int TwoStarCrossings = 10;
        public List<LocationData> Locations = new List<LocationData>();
        public List<ActorData> Actors = new List<ActorData>();
        public ConflictMatrix Conflicts = new ConflictMatrix();

        public int BoatStartLocationIndex => FindLocation(LocationType.StartBank);
        public int FinishLocationIndex => FindLocation(LocationType.FinishBank);
        public bool IsValid => ValidateDefinition().Count == 0;

        public List<string> ValidateDefinition() => LevelValidator.Validate(this);

        public int GetLocationIndex(string id)
        {
            if (Locations == null || string.IsNullOrEmpty(id))
                return -1;
            return Locations.FindIndex(location => location != null && location.Id == id);
        }

        private int FindLocation(LocationType type)
        {
            return Locations == null ? -1 : Locations.FindIndex(location => location != null && location.Type == type);
        }

        public LocationData GetLocation(int index)
        {
            return Locations != null && index >= 0 && index < Locations.Count ? Locations[index] : null;
        }

        public ActorData GetActor(int index)
        {
            return Actors != null && index >= 0 && index < Actors.Count ? Actors[index] : null;
        }

        public void GetAdjacentLocationIndices(int locationIndex, List<int> result)
        {
            result.Clear();
            if (GetLocation(locationIndex) == null)
                return;
            if (locationIndex > 0)
                result.Add(locationIndex - 1);
            if (locationIndex + 1 < Locations.Count)
                result.Add(locationIndex + 1);
        }

        public int CalculateStars(int crossings)
        {
            if (crossings <= ThreeStarCrossings)
                return 3;
            return crossings <= TwoStarCrossings ? 2 : 1;
        }

        public LevelData Clone()
        {
            var clone = (LevelData)MemberwiseClone();
            clone.Locations = Locations?.ConvertAll(location => location?.Clone());
            clone.Actors = Actors?.ConvertAll(actor => actor?.Clone());
            clone.Conflicts = Conflicts?.Clone();
            return clone;
        }
    }
}
