using System.Collections.Generic;
using Scripts.Data.Actor;
using Scripts.Data.Level;

namespace Scripts.Core
{
    public sealed class CrossingState
    {
        private readonly List<int> boatPassengers = new List<int>();

        public LevelData Level { get; }
        public int[] ActorLocations { get; private set; }
        public int BoatLocationIndex { get; private set; }
        public int Crossings { get; private set; }
        public bool IsComplete { get; private set; }

        public int BoatCapacity => Level == null ? 1 : Level.BoatCapacity;
        public bool AllowEmptyBoat => Level == null || Level.AllowEmptyBoat;
        public int PassengerCount => boatPassengers.Count;

        public IReadOnlyList<int> BoatPassengers => boatPassengers;

        public CrossingState(LevelData level)
        {
            Level = level;
            Reset();
        }

        public void Reset()
        {
            if (Level == null || Level.Actors == null)
            {
                ActorLocations = new int[0];
                BoatLocationIndex = -1;
                Crossings = 0;
                IsComplete = false;
                boatPassengers.Clear();
                return;
            }

            ActorLocations = new int[Level.Actors.Count];
            int boatStart = Level.BoatStartLocationIndex;
            for (int i = 0; i < Level.Actors.Count; i++)
            {
                int startIndex = Level.GetLocationIndex(Level.Actors[i].StartLocationId);
                ActorLocations[i] = startIndex >= 0 ? startIndex : boatStart;
            }

            BoatLocationIndex = boatStart;
            Crossings = 0;
            IsComplete = false;
            boatPassengers.Clear();
        }

        public int GetActorLocation(int actorIndex)
        {
            if (ActorLocations == null || actorIndex < 0 || actorIndex >= ActorLocations.Length)
                return -1;

            return ActorLocations[actorIndex];
        }

        public bool IsActorInBoat(int actorIndex)
        {
            return GetActorLocation(actorIndex) == CrossingRules.InBoat;
        }

        public bool IsActorAtBoatLocation(int actorIndex)
        {
            return GetActorLocation(actorIndex) == BoatLocationIndex;
        }

        public bool CanBoard(int actorIndex)
        {
            return !IsComplete
                && IsActorAtBoatLocation(actorIndex)
                && boatPassengers.Count < BoatCapacity;
        }

        public bool Board(int actorIndex)
        {
            if (!CanBoard(actorIndex))
                return false;

            ActorLocations[actorIndex] = CrossingRules.InBoat;
            boatPassengers.Add(actorIndex);
            return true;
        }

        public bool CanDisembark(int actorIndex)
        {
            return !IsComplete && IsActorInBoat(actorIndex);
        }

        public bool Disembark(int actorIndex)
        {
            if (!CanDisembark(actorIndex))
                return false;

            ActorLocations[actorIndex] = BoatLocationIndex;
            boatPassengers.Remove(actorIndex);
            return true;
        }

        public void DisembarkAll()
        {
            for (int i = boatPassengers.Count - 1; i >= 0; i--)
                ActorLocations[boatPassengers[i]] = BoatLocationIndex;

            boatPassengers.Clear();
        }

        public bool HasConflictAtBoatLocation(out int firstActorIndex, out int secondActorIndex)
        {
            return CrossingRules.TryFindConflict(Level, ActorLocations, BoatLocationIndex, out firstActorIndex, out secondActorIndex);
        }

        public bool CanDepart(out string reason)
        {
            reason = string.Empty;
            if (IsComplete)
            {
                reason = "Уровень уже завершён.";
                return false;
            }

            if (!AllowEmptyBoat && boatPassengers.Count == 0)
            {
                reason = "Лодка не может плыть пустой.";
                return false;
            }

            if (HasConflictAtBoatLocation(out int first, out int second))
            {
                reason = GetActorName(first) + " и " + GetActorName(second) + " не могут остаться вместе.";
                return false;
            }

            return true;
        }

        public bool TryGetMoveDestination(int direction, out int destinationIndex)
        {
            destinationIndex = -1;
            if (Level == null || direction == 0)
                return false;

            List<int> adjacent = new List<int>();
            Level.GetAdjacentLocationIndices(BoatLocationIndex, adjacent);
            if (adjacent.Count == 0)
                return false;

            int best = direction > 0 ? int.MaxValue : int.MinValue;
            for (int i = 0; i < adjacent.Count; i++)
            {
                int candidate = adjacent[i];
                if (direction > 0)
                {
                    if (candidate > BoatLocationIndex && candidate < best)
                        best = candidate;
                }
                else
                {
                    if (candidate < BoatLocationIndex && candidate > best)
                        best = candidate;
                }
            }

            if (best == int.MaxValue || best == int.MinValue)
                return false;

            destinationIndex = best;
            return true;
        }

        public bool MoveTo(int destinationIndex)
        {
            if (IsComplete || Level == null)
                return false;

            List<int> adjacent = new List<int>();
            Level.GetAdjacentLocationIndices(BoatLocationIndex, adjacent);
            if (!adjacent.Contains(destinationIndex))
                return false;

            if (!CanDepart(out _))
                return false;

            BoatLocationIndex = destinationIndex;
            Crossings++;

            if (CrossingRules.IsWin(Level, ActorLocations, BoatLocationIndex))
            {
                DisembarkAll();
                IsComplete = true;
            }

            return true;
        }

        public int Stars()
        {
            return Level == null ? 1 : Level.CalculateStars(Crossings);
        }

        public string GetActorName(int actorIndex)
        {
            ActorData actor = Level == null ? null : Level.GetActor(actorIndex);
            return actor == null ? "Actor" : actor.DisplayName;
        }
    }
}
