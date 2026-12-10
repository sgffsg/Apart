using System.Collections.Generic;
using System.Text;
using Scripts.Data.Actor;
using Scripts.Data.Level;

namespace Scripts.Core
{
    public sealed class CrossingSolverResult
    {
        public bool IsSolvable;
        public int MinimumCrossings = -1;
        public int ExpandedStates;
        public string Message = string.Empty;
        public List<int[]> Path = new List<int[]>();
    }

    public static class CrossingSolver
    {
        public static bool IsSolvable(LevelData level)
        {
            return Solve(level).IsSolvable;
        }

        public static CrossingSolverResult Solve(LevelData level, int maxExpandedStates = 200000)
        {
            CrossingSolverResult result = new CrossingSolverResult();
            if (level == null)
            {
                result.Message = "Level is null.";
                return result;
            }

            List<string> errors = level.ValidateDefinition();
            if (errors.Count > 0)
            {
                result.Message = string.Join(" ", errors);
                return result;
            }

            int boatStart = level.BoatStartLocationIndex;
            if (boatStart < 0)
            {
                result.Message = "The boat has no start location.";
                return result;
            }

            int actorCount = level.Actors.Count;
            int[] start = new int[actorCount + 1];
            start[0] = boatStart;

            for (int actorIndex = 0; actorIndex < actorCount; actorIndex++)
            {
                ActorData actor = level.Actors[actorIndex];
                int startIndex = level.GetLocationIndex(actor.StartLocationId);
                if (startIndex < 0)
                {
                    result.Message = "Actor '" + actor.Id + "' has an invalid start location.";
                    return result;
                }

                start[actorIndex + 1] = startIndex;
            }

            if (CrossingRules.HasUnsupervisedConflict(level, ActorsOf(start), boatStart, out _))
            {
                result.Message = "The initial state already contains an unsupervised conflict.";
                return result;
            }

            if (CrossingRules.IsWin(level, ActorsOf(start), boatStart))
            {
                result.IsSolvable = true;
                result.MinimumCrossings = 0;
                result.Path.Add(start);
                result.Message = "Level is already solved.";
                return result;
            }

            bool explicitRoutes = HasExplicitRoutes(level);

            List<List<int[]>> paths = new List<List<int[]>>();
            List<int[]> initialPath = new List<int[]> { start };
            paths.Add(initialPath);

            HashSet<string> visited = new HashSet<string>();
            visited.Add(StateKey(start));

            int expanded = 0;
            while (paths.Count > 0)
            {
                List<List<int[]>> nextPaths = new List<List<int[]>>();

                for (int pathIndex = 0; pathIndex < paths.Count; pathIndex++)
                {
                    List<int[]> path = paths[pathIndex];
                    int[] last = path[path.Count - 1];

                    foreach (int[] next in Steps(level, last, explicitRoutes))
                    {
                        string key = StateKey(next);
                        if (!visited.Add(key))
                            continue;

                        if (ContainsState(path, next))
                            continue;

                        expanded++;
                        if (expanded > maxExpandedStates)
                        {
                            result.Message = "Search limit reached.";
                            result.ExpandedStates = expanded;
                            return result;
                        }

                        List<int[]> nextPath = new List<int[]>(path);
                        nextPath.Add(next);

                        if (CrossingRules.IsWin(level, ActorsOf(next), next[0]))
                        {
                            result.IsSolvable = true;
                            result.MinimumCrossings = nextPath.Count - 1;
                            result.ExpandedStates = expanded;
                            result.Path = nextPath;
                            result.Message = "Solved in " + result.MinimumCrossings + " crossings.";
                            return result;
                        }

                        nextPaths.Add(nextPath);
                    }
                }

                paths = nextPaths;
            }

            result.Message = "No solution exists.";
            result.ExpandedStates = expanded;
            return result;
        }

        private static IEnumerable<int[]> Steps(LevelData level, int[] state, bool explicitRoutes)
        {
            int boat = state[0];
            int actorCount = state.Length - 1;

            List<int> neighbours = new List<int>();
            GetNeighbours(level, boat, explicitRoutes, neighbours);
            if (neighbours.Count == 0)
                yield break;

            List<int> available = new List<int>();
            for (int actorIndex = 0; actorIndex < actorCount; actorIndex++)
            {
                int location = state[actorIndex + 1];
                if (location == boat || location == CrossingRules.InBoat)
                    available.Add(actorIndex);
            }

            List<List<int>> passengerSets = new List<List<int>>();
            BuildPassengerSets(available, level.BoatCapacity, level.AllowEmptyBoat, passengerSets);

            for (int destinationIndex = 0; destinationIndex < neighbours.Count; destinationIndex++)
            {
                int destination = neighbours[destinationIndex];
                for (int setIndex = 0; setIndex < passengerSets.Count; setIndex++)
                {
                    List<int> passengers = passengerSets[setIndex];
                    int[] next = (int[])state.Clone();
                    next[0] = destination;

                    for (int availableIndex = 0; availableIndex < available.Count; availableIndex++)
                    {
                        int actorIndex = available[availableIndex];
                        next[actorIndex + 1] = passengers.Contains(actorIndex)
                            ? CrossingRules.InBoat
                            : boat;
                    }

                    if (CrossingRules.HasUnsupervisedConflict(level, ActorsOf(next), destination, out _))
                        continue;

                    yield return next;
                }
            }
        }

        private static void BuildPassengerSets(
            List<int> available,
            int capacity,
            bool allowEmptyBoat,
            List<List<int>> result)
        {
            if (allowEmptyBoat)
                result.Add(new List<int>());

            AddPassengerSetsRecursive(available, capacity, 0, new List<int>(), result);
        }

        private static void AddPassengerSetsRecursive(
            List<int> available,
            int capacity,
            int nextIndex,
            List<int> current,
            List<List<int>> result)
        {
            for (int index = nextIndex; index < available.Count; index++)
            {
                if (current.Count >= capacity)
                    return;

                current.Add(available[index]);
                result.Add(new List<int>(current));
                AddPassengerSetsRecursive(available, capacity, index + 1, current, result);
                current.RemoveAt(current.Count - 1);
            }
        }

        private static bool HasExplicitRoutes(LevelData level)
        {
            if (level.Locations == null || level.Locations.Count < 2)
                return false;

            List<int> buffer = new List<int>();
            for (int location = 0; location < level.Locations.Count; location++)
            {
                level.GetAdjacentLocationIndices(location, buffer);
                if (buffer.Count > 0)
                    return true;
            }

            return false;
        }

        private static void GetNeighbours(LevelData level, int locationIndex, bool explicitRoutes, List<int> result)
        {
            if (explicitRoutes)
            {
                level.GetAdjacentLocationIndices(locationIndex, result);
                return;
            }

            result.Clear();
            if (level.Locations == null)
                return;

            if (locationIndex > 0)
                result.Add(locationIndex - 1);

            if (locationIndex < level.Locations.Count - 1)
                result.Add(locationIndex + 1);
        }

        private static string StateKey(int[] state)
        {
            StringBuilder builder = new StringBuilder(state.Length * 3);
            for (int i = 0; i < state.Length; i++)
            {
                if (i > 0)
                    builder.Append(',');
                builder.Append(state[i]);
            }

            return builder.ToString();
        }

        private static bool ContainsState(List<int[]> path, int[] state)
        {
            for (int pathIndex = 0; pathIndex < path.Count; pathIndex++)
            {
                if (SameState(path[pathIndex], state))
                    return true;
            }

            return false;
        }

        private static bool SameState(int[] first, int[] second)
        {
            if (first.Length != second.Length)
                return false;

            for (int i = 0; i < first.Length; i++)
            {
                if (first[i] != second[i])
                    return false;
            }

            return true;
        }

        private static int[] ActorsOf(int[] state)
        {
            int[] actors = new int[state.Length - 1];
            for (int i = 1; i < state.Length; i++)
                actors[i - 1] = state[i];

            return actors;
        }
    }
}
