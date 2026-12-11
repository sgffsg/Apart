using Scripts.Data;
using Scripts.View;
using UnityEngine;

namespace Scripts.Core
{
    public static class AssetLoader
    {
        public static LevelsDB Levels { get; private set; }
        public static ActorGraphics Actors { get; private set; }
        public static LocationGraphics Locations { get; private set; }
        public static BoatGraphics Boat { get; private set; }

        public static void Load()
        {
            Levels = Resources.Load<LevelsDB>(LinkKeeper.levelsDatabase);
            Actors = Resources.Load<ActorGraphics>(LinkKeeper.actorGraphics);
            Locations = Resources.Load<LocationGraphics>(LinkKeeper.locationGraphics);
            Boat = Resources.Load<BoatGraphics>(LinkKeeper.boatGraphics);

            if (Levels == null)
                Debug.LogError("Levels database was not found in Resources at " + LinkKeeper.levelsDatabase + ".");
            if (Actors == null)
                Debug.LogError("Actor graphics catalog was not found.");
            if (Locations == null)
                Debug.LogError("Location graphics catalog was not found.");
            if (Boat == null)
                Debug.LogError("Boat graphics catalog was not found.");
        }

    }
}
