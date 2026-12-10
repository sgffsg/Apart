using Scripts.Core;
using Scripts.Data;
using Scripts.Data.Level;
using UnityEngine;
using UnityEngine.UI;

namespace Scripts.UI
{
    public sealed class HomeScreen : MonoBehaviour
    {
        [SerializeField] private Button backButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Text starsText;
        [SerializeField] private RectTransform levelGrid;
        [SerializeField] private Button levelTilePrefab;

        private LevelsDB levels;

        private void Start()
        {
            GameManager.EnsureExists();
            AssetLoader.Load();
            levels = AssetLoader.Levels;

            Initialize();
        }

        private void Initialize()
        {
            if (backButton != null)
            {
                backButton.onClick.RemoveListener(OnBackClicked);
                backButton.onClick.AddListener(OnBackClicked);
            }

            if (continueButton != null)
            {
                continueButton.onClick.RemoveAllListeners();
                continueButton.onClick.AddListener(OnContinueClicked);
            }

            UpdateHeader();
            BuildLevelGrid();
        }

        private void UpdateHeader()
        {
            if (starsText == null)
                return;

            int levelCount = levels == null ? 0 : levels.GetLastLevelNumber();
            int totalStars = GameManager.Instance.Data.GetTotalStars();
            starsText.text = "Звёзды: " + totalStars + " / " + Mathf.Max(1, levelCount * 3);
        }

        private void BuildLevelGrid()
        {
            if (levelGrid == null)
                return;

            for (int i = levelGrid.childCount - 1; i >= 0; i--)
                Destroy(levelGrid.GetChild(i).gameObject);

            if (levelTilePrefab == null)
            {
                Debug.LogError("HomeScreen: levelTilePrefab is not assigned.");
                return;
            }

            int levelCount = levels == null ? 0 : levels.GetLastLevelNumber();
            if (levelCount <= 0)
            {
                Debug.LogWarning("HomeScreen: база уровней пуста.");
                return;
            }

            int unlockedThrough = Mathf.Max(1, GameManager.Instance.Data.currentLevel);
            for (int levelNumber = 1; levelNumber <= levelCount; levelNumber++)
            {
                int captured = levelNumber;
                int stars = GameManager.Instance.Data.GetBestStars(levelNumber);
                bool unlocked = levelNumber <= unlockedThrough;

                Button tile = Instantiate(levelTilePrefab, levelGrid);
                tile.name = "Level" + levelNumber;
                tile.interactable = unlocked;
                tile.onClick.RemoveAllListeners();
                tile.onClick.AddListener(() => OnLevelSelected(captured));

                Transform labelTransform = tile.transform.Find("Label");
                Text label = labelTransform == null ? null : labelTransform.GetComponent<Text>();
                if (label != null)
                {
                    label.text = levelNumber + "\n" + StarsString(stars);
                    label.color = unlocked ? Color.white : new Color(0.66f, 0.72f, 0.79f);
                }

                Transform hintTransform = tile.transform.Find("Hint");
                Text hint = hintTransform == null ? null : hintTransform.GetComponent<Text>();
                if (hint != null && unlocked)
                    hint.text = GetLevelName(levelNumber);
            }
        }

        private string GetLevelName(int levelNumber)
        {
            if (levels == null || !levels.HasLevel(levelNumber))
                return string.Empty;

            LevelData level = levels.levels[levelNumber - 1];
            return level == null ? string.Empty : level.LevelName;
        }

        private static string StarsString(int stars)
        {
            stars = Mathf.Clamp(stars, 0, 3);
            return new string('★', stars) + new string('☆', 3 - stars);
        }

        private void OnBackClicked()
        {
            SceneTransition.LoadScene(LinkKeeper.StartScene);
        }

        private void OnContinueClicked()
        {
            GameManager manager = GameManager.Instance;
            manager.SelectedLevel = Mathf.Max(1, manager.Data.currentLevel);
            SceneTransition.LoadScene(LinkKeeper.GameScene);
        }

        private void OnLevelSelected(int levelNumber)
        {
            GameManager manager = GameManager.Instance;
            manager.SelectedLevel = levelNumber;
            SceneTransition.LoadScene(LinkKeeper.GameScene);
        }
    }
}
