using System;
using Scripts.Data.Location;

namespace Scripts.Data
{
    [Serializable]
    public sealed class LocationData
    {
        public string Id = "location";
        public string DisplayName = "Location";
        public LocationType LocationType;
        public bool IsBoatStart;

        public LocationData Clone()
        {
            return (LocationData)MemberwiseClone();
        }
    }
}