using System;
using Scripts.Core;
using Scripts.Data;
using Scripts.Data.Actor;
using Scripts.Data.Level;
using Scripts.Data.Location;
using UnityEditor;
using UnityEngine;

namespace Scripts.Editor
{
    public static class CrossingRegressionChecks
    {
        [MenuItem("Apart/Tests/Run Crossing Checks")]
        public static void Run()
        {
            CheckSolution(CreateChain(3, 1), 7);
            CheckSolution(CreateChain(4, 2), 3);
            CheckFirstLevelCompletion();
            CheckConfiguredLevels();
            CheckRejectedMoves();
            CheckConflictRemapping();
            CheckIslands();
            CheckDatabaseCopies();
            CheckInvalidDefinitions();
            Debug.Log("Apart: all crossing regression checks passed.");
        }

        private static void CheckSolution(LevelData level, int expectedCrossings)
        {
            var result = CrossingSolver.Solve(level);
            Require(result.IsSolvable && result.MinimumCrossings == expectedCrossings, "Wrong optimal solution.");
            var state = new CrossingState(level);
            for (int step = 1; step < result.Path.Count; step++)
            {
                int[] next = result.Path[step];
                state.DisembarkAll();
                for (int actor = 0; actor < level.Actors.Count; actor++)
                    if (next[actor + 1] == CrossingRules.InBoat)
                        Require(state.Board(actor), "Solver selected an unavailable passenger.");
                Require(state.MoveTo(next[0]), "Solver path cannot be played.");
                Require(!CrossingRules.HasUnsupervisedConflict(state.Level, state.ActorLocations,
                    state.BoatLocationIndex, out _), "Conflict after crossing.");
            }
            Require(state.IsComplete && state.Crossings == expectedCrossings, "Replay did not win.");
            state.Reset();
            Require(!state.IsComplete && state.Crossings == 0 && state.PassengerCount == 0, "Reset failed.");
        }

        private static void CheckFirstLevelCompletion()
        {
            LevelsDB database = Resources.Load<LevelsDB>("LevelsDataBase");
            Require(database != null, "Levels database missing.");
            LevelData level = database.GetLevel(1);
            Require(level != null && level.Actors.Count == 1, "First level is not the chicken tutorial.");

            var deliveredInBoat = new CrossingState(level);
            Require(deliveredInBoat.Board(0) && deliveredInBoat.MoveTo(level.FinishLocationIndex)
                && deliveredInBoat.IsComplete, "Delivering the chicken did not complete level 1.");

        }

        private static void CheckConfiguredLevels()
        {
            LevelsDB database = Resources.Load<LevelsDB>("LevelsDataBase");
            Require(database != null, "Levels database missing.");
            for (int number = 1; number <= database.GetLastLevelNumber(); number++)
            {
                LevelData level = database.GetLevel(number);
                Require(level != null, "Missing level " + number + ".");
                CheckSolution(level, level.ThreeStarCrossings);
            }
        }

        private static void CheckRejectedMoves()
        {
            var state = new CrossingState(CreateChain(3, 1));
            Require(!state.Board(-1) && !state.Disembark(99), "Invalid actor accepted.");
            Require(!state.MoveTo(-1) && !state.MoveTo(2), "Invalid destination accepted.");
            Require(state.Board(0), "Board failed.");
            Require(!state.Board(1), "Capacity exceeded.");
            Require(!state.MoveTo(1) && state.Crossings == 0, "Unsafe departure accepted.");
            state.Reset();
            Require(state.Board(1) && state.MoveTo(1), "Central actor must be a safe first move.");
            Require(state.Disembark(1) && state.MoveTo(0), "Empty return failed.");
            var noEmpty = CreateChain(3, 1);
            noEmpty.AllowEmptyBoat = false;
            var blocked = new CrossingState(noEmpty);
            Require(!blocked.CanDepart(out _), "Empty boat restriction ignored.");
        }

        private static void CheckConflictRemapping()
        {
            var original = CreateChain(4, 2).Conflicts;
            var swapped = original.Remap(new[] { 3, 1, 2, 0 });
            Require(swapped.IsIncompatible(0, 2) && swapped.IsIncompatible(1, 3), "Reorder lost conflicts.");
            var removed = original.Remap(new[] { 0, 2, 3 });
            Require(!removed.IsIncompatible(0, 1) && removed.IsIncompatible(1, 2), "Removal shifted conflicts.");
            var copy = original.Clone();
            copy.Clear();
            Require(original.IsIncompatible(0, 1), "Clone shares conflict storage.");
        }

        private static void CheckIslands()
        {
            var level = CreateChain(1, 1);
            level.Locations.Insert(1, new LocationData { Id = "island", Type = LocationType.Island });
            CheckSolution(level, 2);
            var state = new CrossingState(level);
            Require(!state.MoveTo(2), "Boat skipped an island.");
        }

        private static void CheckDatabaseCopies()
        {
            var database = ScriptableObject.CreateInstance<LevelsDB>();
            try
            {
                database.AddLevelFromTemplate(CreateChain(3, 1));
                var copy = database.GetLevel(1);
                copy.Actors[0].Id = "changed";
                copy.Conflicts.Clear();
                Require(database.GetLevel(1).Actors[0].Id == "actor0", "Database leaked actor data.");
                Require(database.GetLevel(1).Conflicts.IsIncompatible(0, 1), "Database leaked conflicts.");
                database.AddLevelFromTemplate(copy);
                database.RemoveLevel(1);
                Require(database.GetLastLevelNumber() == 1 && database.GetLevel(1).LevelNumber == 1, "Numbering failed.");
            }
            finally { UnityEngine.Object.DestroyImmediate(database); }
        }

        private static void CheckInvalidDefinitions()
        {
            var level = CreateChain(3, 1);
            level.Actors[0].StartLocationId = "missing";
            Require(!CrossingSolver.Solve(level).IsSolvable, "Invalid reference accepted.");
            Require(level.Actors[0].StartLocationId == "missing", "Validation changed data.");
            level.Locations = null;
            Require(level.ValidateDefinition().Count > 0, "Missing locations accepted.");
            var impossible = CreateChain(4, 1);
            Require(!CrossingSolver.Solve(impossible).IsSolvable, "Impossible level accepted.");
        }

        private static LevelData CreateChain(int actors, int capacity)
        {
            var level = new LevelData { BoatCapacity = capacity };
            level.Locations.Add(new LocationData { Id = "start", Type = LocationType.StartBank });
            level.Locations.Add(new LocationData { Id = "finish", Type = LocationType.FinishBank });

            for (int i = 0; i < actors; i++)
                level.Actors.Add(new ActorData { Id = "actor" + i, StartLocationId = "start", TargetLocationId = "finish" });

            level.Conflicts.EnsureSize(actors);

            for (int i = 1; i < actors; i++)
                level.Conflicts.SetIncompatible(i - 1, i, true);

            return level;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
