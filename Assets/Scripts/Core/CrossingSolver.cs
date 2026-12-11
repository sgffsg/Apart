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

        public static CrossingSolverResult Solve(LevelData level, int maxExpandedStates = 1000000)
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

            var queue = new Queue<int[]>();
            var parents = new Dictionary<string, int[]>();
            queue.Enqueue(start);
            parents.Add(StateKey(start), null);

            while (queue.Count > 0)
            {
                if (result.ExpandedStates >= maxExpandedStates)
                {
                    result.Message = "Search limit reached; solvability is unknown.";
                    return result;
                }
                int[] current = queue.Dequeue();
                result.ExpandedStates++;
                foreach (int[] next in Steps(level, current))
                {
                    string key = StateKey(next);
                    if (parents.ContainsKey(key))
                        continue;
                    parents.Add(key, current);
                    if (CrossingRules.IsWin(level, ActorsOf(next), next[0]))
                    {
                        for (int[] step = next; step != null; step = parents[StateKey(step)])
                            result.Path.Add(step);
                        result.Path.Reverse();
                        result.IsSolvable = true;
                        result.MinimumCrossings = result.Path.Count - 1;
                        result.Message = "Solved in " + result.MinimumCrossings + " crossings.";
                        return result;
                    }
                    queue.Enqueue(next);
                }
            }
            result.Message = "No solution exists.";
            return result;
        }

        private static IEnumerable<int[]> Steps(LevelData level, int[] state)
        {
            int boat = state[0];
            int actorCount = state.Length - 1;

            List<int> neighbours = new List<int>();
            level.GetAdjacentLocationIndices(boat, neighbours);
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

        private static string StateKey(int[] state)
        {
            StringBuilder builder = new StringBuilder(state.Length * 3);
            for (int i = 0; i < state.Length; i++)
            {
                if (i > 0)
                    builder.Append(',');
                builder.Append(state[i] == CrossingRules.InBoat ? state[0] : state[i]);
            }

            return builder.ToString();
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
