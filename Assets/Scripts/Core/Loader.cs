using UnityEngine;

namespace Scripts.Core
{
    public sealed class Loader : MonoBehaviour
    {
        private void Awake()
        {
            GameManager.EnsureExists();
        }
    }
}