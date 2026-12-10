using System.IO;
using UnityEngine;

namespace Scripts.Core
{
    public static class LinkKeeper
    {
        public static string saveFile = Path.Combine(Application.persistentDataPath, "apart.data.json");
    }
}