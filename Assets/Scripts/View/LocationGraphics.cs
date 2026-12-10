using System;
using System.Collections.Generic;
using Scripts.Data.Location;
using UnityEngine;

namespace Scripts.View
{
    [Serializable]
    public sealed class LocationElement
    {
        public LocationType Type;
        public GameObject Prefab;
        public float Scale = 1f;
    }

    [CreateAssetMenu(fileName = "LocationGraphics", menuName = "Apart/Location Graphics")]
    public sealed class LocationGraphics : ScriptableObject
    {
        public List<LocationElement> elements = new List<LocationElement>();

        public LocationElement Get(LocationType type)
        {
            if (elements == null)
            {
                return null;
            }

            for (var i = 0; i < elements.Count; i++)
            {
                var element = elements[i];
                if (element != null && element.Type == type)
                {
                    return element;
                }
            }

            return null;
        }
    }
}