using Scripts.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI
{
    public sealed class StartScreen : MonoBehaviour
    {
        [SerializeField] private Button startButton;

        private void Start()
        {
            GameManager.EnsureExists();

            if (startButton == null)
            {
                Debug.LogError("StartScreen: startButton is not assigned.");
                return;
            }

            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(OnStartClicked);
        }

        private void OnStartClicked()
        {
            SceneTransition.LoadScene(LinkKeeper.HomeScene);
        }
    }
}
