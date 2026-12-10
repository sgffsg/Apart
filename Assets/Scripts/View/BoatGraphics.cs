using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scripts.View
{
    [Serializable]
    public sealed class BoatElement
    {
        public string Id;
        public GameObject Prefab;
        public float Scale = 1f;
    }

    [CreateAssetMenu(fileName = "BoatGraphics", menuName = "Apart/Boat Graphics")]
    public sealed class BoatGraphics : ScriptableObject
    {
        public List<BoatElement> elements = new List<BoatElement>();

        public BoatElement Default
        {
            get
            {
                if (elements == null || elements.Count == 0)
                {
                    return null;
                }

                return elements[0];
            }
        }

        public BoatElement Get(string id)
        {
            if (elements == null || string.IsNullOrEmpty(id))
            {
                return null;
            }

            for (var i = 0; i < elements.Count; i++)
            {
                var element = elements[i];
                if (element != null && element.Id == id)
                {
                    return element;
                }
            }

            return null;
        }
    }
}