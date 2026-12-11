using System.Collections;
using Scripts.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scripts.UI
{
    public sealed class SceneTransition : MonoBehaviour
    {
        private static SceneTransition prefab;
        private const float FadeDuration = 0.25f;

        private static SceneTransition instance;

        private CanvasGroup canvasGroup;
        private bool busy;

        public static void LoadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return;
            }

#if UNITY_EDITOR
            UnityEditor.Selection.objects = System.Array.Empty<UnityEngine.Object>();
#endif

            EnsureInstance();
            if (instance == null)
            {
                SceneManager.LoadScene(sceneName);
                return;
            }

            if (instance.busy)
            {
                return;
            }

            instance.StartCoroutine(instance.Run(sceneName));
        }

        public static void ReloadCurrentScene()
        {
            LoadScene(SceneManager.GetActiveScene().name);
        }

        public static void SetPrefab(SceneTransition value)
        {
            prefab = value;
        }
        
        public static void EnsureInstance()
        {
            if (instance != null)
                return;

            if (prefab == null)
            {
                Debug.LogWarning("SceneTransition: prefab is not assigned.");
                return;
            }

            instance = Instantiate(prefab);
            DontDestroyOnLoad(instance.gameObject);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            canvasGroup = GetComponentInChildren<CanvasGroup>(true);

            if (canvasGroup == null)
            {
                Debug.LogError("SceneTransition prefab has no CanvasGroup.");
                return;
            }

            canvasGroup.alpha = 0f;
            SetBlocking(false);
        }

        private IEnumerator Run(string sceneName)
        {
            busy = true;
            SetBlocking(true);

            yield return Fade(0f, 1f, FadeDuration);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null)
            {
                Debugger.Log(LogType.Error, "SceneTransition: cannot load scene '" + sceneName + "'.");
                SetBlocking(false);
                busy = false;
                yield break;
            }

            while (!operation.isDone)
                yield return null;

            yield return null;
            yield return Fade(1f, 0f, FadeDuration);

            SetBlocking(false);
            busy = false;
        }

        private void SetBlocking(bool blocking)
        {
            if (canvasGroup == null)
            {
                return;
            }

            canvasGroup.blocksRaycasts = blocking;
            canvasGroup.interactable = blocking;
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            if (canvasGroup == null)
            {
                yield break;
            }

            float elapsed = 0f;
            canvasGroup.alpha = from;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            canvasGroup.alpha = to;
        }
    }
}
