using System;

namespace Scripts.Data.Actor
{
    [Serializable]
    public sealed class ActorData
    {
        public string Id = "actor";
        public string DisplayName = "Actor";
        public string StartLocationId = string.Empty;
        public string TargetLocationId = string.Empty;

        public ActorData Clone()
        {
            return (ActorData)MemberwiseClone();
        }
    }
}