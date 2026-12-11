using System.Collections.Generic;
using Scripts.Data.Actor;
using Scripts.Data.Level;

namespace Scripts.Core
{
    public sealed class CrossingState
    {
        private readonly List<int> boatPassengers = new List<int>();

        public LevelData Level { get; }
        private int[] actorLocations;
        public IReadOnlyList<int> ActorLocations { get; private set; }
        public int BoatLocationIndex { get; private set; }
        public int Crossings { get; private set; }
        public bool IsComplete { get; private set; }

        public int BoatCapacity => Level.BoatCapacity;
        public bool AllowEmptyBoat => Level.AllowEmptyBoat;
        public int PassengerCount => boatPassengers.Count;

        public IReadOnlyList<int> BoatPassengers { get; }

        public CrossingState(LevelData level)
        {
            var errors = LevelValidator.Validate(level);
            if (errors.Count > 0)
                throw new System.ArgumentException(string.Join(" ", errors), nameof(level));
            Level = level.Clone();
            BoatPassengers = boatPassengers.AsReadOnly();
            Reset();
        }

        public void Reset()
        {
            actorLocations = new int[Level.Actors.Count];
            ActorLocations = System.Array.AsReadOnly(actorLocations);
            int boatStart = Level.BoatStartLocationIndex;
            for (int i = 0; i < Level.Actors.Count; i++)
            {
                int startIndex = Level.GetLocationIndex(Level.Actors[i].StartLocationId);
                actorLocations[i] = startIndex;
            }

            BoatLocationIndex = boatStart;
            Crossings = 0;
            IsComplete = CrossingRules.IsWin(Level, ActorLocations, BoatLocationIndex);
            boatPassengers.Clear();
        }

        public int GetActorLocation(int actorIndex)
        {
            if (ActorLocations == null || actorIndex < 0 || actorIndex >= actorLocations.Length)
                return CrossingRules.UnknownLocation;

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

            actorLocations[actorIndex] = CrossingRules.InBoat;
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

            actorLocations[actorIndex] = BoatLocationIndex;
            boatPassengers.Remove(actorIndex);
            IsComplete = CrossingRules.IsWin(Level, ActorLocations, BoatLocationIndex);
            return true;
        }

        public void DisembarkAll()
        {
            for (int i = boatPassengers.Count - 1; i >= 0; i--)
                actorLocations[boatPassengers[i]] = BoatLocationIndex;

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

            if (CrossingRules.HasUnsupervisedConflict(Level, ActorLocations, BoatLocationIndex, out _))
            {
                reason = "На другой локации уже есть конфликт без присмотра.";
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
            if (direction == 0)
                return false;

            destinationIndex = BoatLocationIndex + (direction > 0 ? 1 : -1);
            return CrossingRules.AreAdjacent(Level, BoatLocationIndex, destinationIndex);
        }

        public bool MoveTo(int destinationIndex)
        {
            if (IsComplete)
                return false;

            if (!CrossingRules.AreAdjacent(Level, BoatLocationIndex, destinationIndex))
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
            return Level.CalculateStars(Crossings);
        }

        public string GetActorName(int actorIndex)
        {
            ActorData actor = Level.GetActor(actorIndex);
            return actor == null ? "Actor" : actor.DisplayName;
        }
    }
}
