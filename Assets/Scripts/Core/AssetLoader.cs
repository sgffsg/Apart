using Scripts.Data;
using Scripts.View;
using UnityEngine;

namespace Scripts.Core
{
    public static class AssetLoader
    {
        private static bool loaded;

        public static LevelsDB Levels { get; private set; }
        public static ActorGraphics Actors { get; private set; }
        public static LocationGraphics Locations { get; private set; }
        public static BoatGraphics Boat { get; private set; }

        public static void Load()
        {
            if (loaded)
                return;

            loaded = true;
            Levels = Resources.Load<LevelsDB>(LinkKeeper.levelsDatabase);
            Actors = Resources.Load<ActorGraphics>(LinkKeeper.actorGraphics);
            Locations = Resources.Load<LocationGraphics>(LinkKeeper.locationGraphics);
            Boat = Resources.Load<BoatGraphics>(LinkKeeper.boatGraphics);

            if (Levels == null)
                Debug.LogError("Levels database was not found in Resources at " + LinkKeeper.levelsDatabase + ".");
            if (Actors == null)
                Debug.LogWarning("Actor graphics catalog was not found. Placeholder actors will be used.");
            if (Locations == null)
                Debug.LogWarning("Location graphics catalog was not found. Placeholder locations will be used.");
            if (Boat == null)
                Debug.LogWarning("Boat graphics catalog was not found. A placeholder boat will be used.");
        }

        public static void ForceReload()
        {
            loaded = false;
            Load();
        }
    }
}
