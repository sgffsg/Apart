using System.IO;
using UnityEngine;

namespace Scripts.Core
{
    public static class LinkKeeper
    {
        public static string saveFile = Path.Combine(Application.persistentDataPath, "apart.data.json");
        public static string StartScene = "StartScene";
        public static string HomeScene = "HomeScene";
        public static string GameScene = "GameScene";
        public static string levelsDatabase = "LevelsDataBase";
        public static string actorGraphics = "ActorGraphics";
        public static string locationGraphics = "LocationGraphics";
        public static string boatGraphics = "BoatGraphics";
        public static int currentLevel = 1;
    }
}
