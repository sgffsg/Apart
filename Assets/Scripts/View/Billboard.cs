using UnityEngine;

namespace Scripts.View
{
    public sealed class Billboard : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
                transform.rotation = mainCamera.transform.rotation;
        }
    }
}
