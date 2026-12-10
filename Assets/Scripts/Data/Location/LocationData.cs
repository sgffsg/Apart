using System;
using Scripts.Data.Location;
using UnityEngine;

namespace Scripts.Data
{
    [Serializable]
    public sealed class LocationData
    {
        public string Id = "location";
        public string DisplayName = "Location";
        public LocationType Type = LocationType.Island;

        public LocationData Clone()
        {
            return (LocationData)MemberwiseClone();
        }
    }
}
