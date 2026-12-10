using Scripts.UI;
using UnityEngine;

namespace Scripts.Core
{
    public sealed class Loader : MonoBehaviour
    {
        [SerializeField] private SceneTransition sceneTransitionPrefab;

        private void Awake()
        {
            GameManager.EnsureExists();

            if (sceneTransitionPrefab != null)
            {
                SceneTransition.SetPrefab(sceneTransitionPrefab);
                SceneTransition.EnsureInstance();
            }
        }
    }
}
