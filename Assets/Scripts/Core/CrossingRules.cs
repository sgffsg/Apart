using System;
using System.Collections.Generic;
using Scripts.Data.Level;

namespace Scripts.Core
{
    public static class CrossingRules
    {
        public const int InBoat = -1;
        public const int UnknownLocation = -2;

        public static bool AreAdjacent(LevelData level, int origin, int destination)
        {
            return level?.GetLocation(origin) != null
                && level.GetLocation(destination) != null
                && Math.Abs(destination - origin) == 1;
        }

        public static bool TryFindConflict(LevelData level, IReadOnlyList<int> positions,
            int location, out int firstActor, out int secondActor)
        {
            firstActor = secondActor = -1;
            if (location < 0 || level?.Conflicts == null || positions == null)
                return false;

            for (int first = 0; first < positions.Count; first++)
            {
                if (positions[first] != location)
                    continue;
                for (int second = first + 1; second < positions.Count; second++)
                {
                    if (positions[second] != location || !level.Conflicts.IsIncompatible(first, second))
                        continue;
                    firstActor = first;
                    secondActor = second;
                    return true;
                }
            }
            return false;
        }

        public static bool HasUnsupervisedConflict(LevelData level, IReadOnlyList<int> positions,
            int boatLocation, out int conflictLocation)
        {
            conflictLocation = -1;
            if (level?.Locations == null)
                return false;
            for (int location = 0; location < level.Locations.Count; location++)
            {
                if (location == boatLocation)
                    continue;
                if (!TryFindConflict(level, positions, location, out _, out _))
                    continue;
                conflictLocation = location;
                return true;
            }
            return false;
        }

        public static bool IsWin(LevelData level, IReadOnlyList<int> positions, int boatLocation)
        {
            if (level?.Actors == null || positions == null || level.Actors.Count == 0 || positions.Count != level.Actors.Count)
                return false;
            for (int actor = 0; actor < positions.Count; actor++)
            {
                int target = level.GetLocationIndex(level.Actors[actor]?.TargetLocationId);
                int location = positions[actor] == InBoat ? boatLocation : positions[actor];
                if (target < 0 || location != target)
                    return false;
            }
            return true;
        }
    }
}
