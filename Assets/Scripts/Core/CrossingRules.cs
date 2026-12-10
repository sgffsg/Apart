using System.Collections.Generic;
using Scripts.Data.Actor;
using Scripts.Data.Level;

namespace Scripts.Core
{
    public static class CrossingRules
    {
        public const int InBoat = -1;

        public static bool TryFindConflict(
            LevelData level,
            IReadOnlyList<int> actorLocations,
            int locationIndex,
            out int firstActorIndex,
            out int secondActorIndex)
        {
            firstActorIndex = -1;
            secondActorIndex = -1;

            if (level == null || level.Actors == null || level.Conflicts == null || actorLocations == null || locationIndex < 0)
                return false;

            int actorCount = level.Actors.Count;
            for (int first = 0; first < actorCount; first++)
            {
                if (first >= actorLocations.Count || actorLocations[first] != locationIndex)
                    continue;

                for (int second = first + 1; second < actorCount; second++)
                {
                    if (second >= actorLocations.Count || actorLocations[second] != locationIndex)
                        continue;

                    if (level.Conflicts.IsIncompatible(first, second))
                    {
                        firstActorIndex = first;
                        secondActorIndex = second;
                        return true;
                    }
                }
            }

            return false;
        }

        public static bool IsWin(LevelData level, IReadOnlyList<int> actorLocations, int boatLocationIndex)
        {
            if (level == null || level.Actors == null || actorLocations == null)
                return false;

            for (int actorIndex = 0; actorIndex < level.Actors.Count; actorIndex++)
            {
                ActorData actor = level.Actors[actorIndex];
                if (actor == null)
                    return false;

                int targetIndex = level.GetLocationIndex(actor.TargetLocationId);
                if (targetIndex < 0)
                    return false;

                int location = actorIndex < actorLocations.Count ? actorLocations[actorIndex] : int.MinValue;
                bool atTarget = location == targetIndex;
                bool inBoatAtTarget = location == InBoat && boatLocationIndex == targetIndex;
                if (!atTarget && !inBoatAtTarget)
                    return false;
            }

            return true;
        }

        public static bool HasUnsupervisedConflict(
            LevelData level,
            IReadOnlyList<int> actorLocations,
            int boatLocationIndex,
            out int locationIndex)
        {
            locationIndex = -1;

            if (level == null || level.Locations == null)
                return false;

            for (int location = 0; location < level.Locations.Count; location++)
            {
                if (location == boatLocationIndex)
                    continue;

                if (TryFindConflict(level, actorLocations, location, out _, out _))
                {
                    locationIndex = location;
                    return true;
                }
            }

            return false;
        }
    }
}
