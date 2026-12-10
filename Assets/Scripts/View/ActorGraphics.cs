using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scripts.View
{
    [Serializable]
    public sealed class ActorElement
    {
        public string Id;
        public GameObject Prefab;
        public float Scale = 1f;
    }

    [CreateAssetMenu(fileName = "ActorGraphics", menuName = "Apart/Actor Graphics")]
    public sealed class ActorGraphics : ScriptableObject
    {
        public List<ActorElement> elements = new List<ActorElement>();

        public ActorElement Get(string id)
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