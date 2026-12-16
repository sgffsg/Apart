using Scripts.Data.Level;
using UnityEngine;

namespace Scripts.View
{
    public sealed class CameraRig : MonoBehaviour
    {
        [SerializeField] private float cameraHeight = 16f;
        [SerializeField] private float cameraDistance = 16f;
        [SerializeField] private float margin = 3f;
        [SerializeField] private float minimumSize = 5.5f;

        private Camera targetCamera;
        private Vector3 homePosition;
        private Vector3 panLimitMin;
        private Vector3 panLimitMax;

        public void FrameLevel(LevelData level)
        {
            EnsureCamera();
            EnsureLight();

            if (level == null || level.Locations == null || level.Locations.Count == 0)
            {
                SetHome(new Vector3(0f, cameraHeight, -cameraDistance));
                return;
            }

            float minX;
            float maxX;
            BoardLayout.GetHorizontalRange(level, out minX, out maxX);

            float centerX = (minX + maxX) * 0.5f;
            float spanX = maxX - minX;
            float aspect = targetCamera.aspect > 0.01f ? targetCamera.aspect : 16f / 9f;

            float sizeForWidth = (spanX * 0.5f + margin) / aspect;
            float sizeForDepth = margin * 0.5f + 2.5f;
            targetCamera.orthographic = true;
            targetCamera.orthographicSize = Mathf.Max(minimumSize, sizeForWidth, sizeForDepth);

            Vector3 home = new Vector3(centerX, cameraHeight, -cameraDistance);
            SetHome(home);

            panLimitMin = home + new Vector3(-(spanX * 0.5f + 4f), 0f, -4f);
            panLimitMax = home + new Vector3(spanX * 0.5f + 4f, 0f, 4f);
        }

        public System.Collections.IEnumerator FocusConflict(Vector3 first, Vector3 second, float duration)
        {
            Vector3 center = (first + second) * 0.5f + Vector3.up;
            Vector3 start = transform.position;
            Vector3 target = center - transform.forward * Vector3.Dot(center - start, transform.forward);
            float startSize = targetCamera.orthographicSize;
            float pairWidth = Mathf.Abs(Vector3.Dot(second - first, transform.right));
            float targetSize = Mathf.Max(2.6f, (pairWidth * 0.5f + 1.4f) / targetCamera.aspect);

            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float blend = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                transform.position = Vector3.Lerp(start, target, blend);
                targetCamera.orthographicSize = Mathf.Lerp(startSize, targetSize, blend);
                yield return null;
            }

            transform.position = target;
            targetCamera.orthographicSize = targetSize;
        }

        public void Pan(Vector2 screenDelta)
        {
            if (targetCamera == null)
                return;

            float worldPerPixel = (targetCamera.orthographicSize * 2f) / Mathf.Max(1f, Screen.height);
            Vector3 delta = new Vector3(-screenDelta.x, 0f, -screenDelta.y) * worldPerPixel;
            Vector3 position = transform.position + delta;
            position.x = Mathf.Clamp(position.x, panLimitMin.x, panLimitMax.x);
            position.z = Mathf.Clamp(position.z, panLimitMin.z, panLimitMax.z);
            position.y = homePosition.y;
            transform.position = position;
        }

        public void ResetView()
        {
            transform.position = homePosition;
        }

        private void EnsureCamera()
        {
            targetCamera = GetComponent<Camera>();
            if (targetCamera == null)
                targetCamera = gameObject.AddComponent<Camera>();

            targetCamera.orthographic = true;
            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            targetCamera.backgroundColor = new Color(0.035f, 0.07f, 0.12f);
            targetCamera.nearClipPlane = 0.1f;
            targetCamera.farClipPlane = 200f;
            transform.rotation = Quaternion.Euler(45f, 0f, 0f);

            if (GetComponent<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();
        }

        private void EnsureLight()
        {
            Light existing = FindObjectOfType<Light>();
            if (existing != null)
                return;

            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.96f, 0.88f);
            lightObject.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        }

        private void SetHome(Vector3 home)
        {
            homePosition = home;
            transform.position = homePosition;
            transform.rotation = Quaternion.Euler(45f, 0f, 0f);
            panLimitMin = homePosition;
            panLimitMax = homePosition;
        }
    }
}
