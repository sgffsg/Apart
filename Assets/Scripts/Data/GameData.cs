using System;

namespace Scripts.Save
{
    [Serializable]
    public sealed class LevelResultData
    {
        public int levelIndex;
        public int bestCrossings;
        public int bestStars;
    }
}
