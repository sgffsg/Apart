using System.Collections;
using Scripts.Data;
using Scripts.Data.Level;
using Scripts.Runtime;
using Scripts.UI;
using Scripts.View;
using UnityEngine;

namespace Scripts.Core
{
    public sealed class CrossingGame : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private GameHud hud;
        [SerializeField] private BoardBuilder board;
        [SerializeField] private PointerInput pointerInput;
        [SerializeField] private Camera gameCamera;
        [SerializeField] private CameraRig cameraRig;

        private GameManager manager;
        private LevelsDB levelsDatabase;
        private LevelData level;
        private CrossingState state;
        private int levelNumber;
        private int levelCount;
        private bool moving;

        private void Start()
        {
            BuildGame();
        }

        private void OnDestroy()
        {
            if (pointerInput != null)
            {
                pointerInput.Tapped -= OnTapped;
                pointerInput.Swiped -= OnSwiped;
                pointerInput.Panned -= OnPanned;
            }
        }

        private void BuildGame()
        {
            manager = GameManager.EnsureExists();
            AssetLoader.Load();
            levelsDatabase = AssetLoader.Levels;
            if (levelsDatabase == null)
            {
                ShowFatal("База уровней не найдена.\nСоздайте контент через меню Apart.");
                return;
            }

            levelCount = levelsDatabase.GetLastLevelNumber();
            if (levelCount <= 0)
            {
                ShowFatal("В базе нет уровней.\nСоздайте уровни в редакторе Apart.");
                return;
            }

            int requestedLevel = manager.SelectedLevel > 0 ? manager.SelectedLevel : manager.Data.currentLevel;
            levelNumber = Mathf.Clamp(requestedLevel, 1, levelCount);
            level = levelsDatabase.GetLevel(levelNumber);
            if (level == null)
            {
                ShowFatal("Не удалось загрузить уровень " + levelNumber + ".");
                return;
            }

            state = new CrossingState(level);
            SetupCamera();
            BuildBoard();
            SetupPointerInput();
            BuildHud();
            UpdateHud();

            if (hud != null)
                hud.ShowMessage("Тап по актору — посадка или высадка. Свайп по воде — переправа.", false);
        }

        private void SetupCamera()
        {
            if (gameCamera == null)
                gameCamera = Camera.main;

            if (gameCamera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                gameCamera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            if (cameraRig == null)
                cameraRig = gameCamera.GetComponent<CameraRig>();

            if (cameraRig == null)
                cameraRig = gameCamera.gameObject.AddComponent<CameraRig>();

            cameraRig.FrameLevel(level);
        }

        private void BuildBoard()
        {
            if (board == null)
            {
                ShowFatal("BoardBuilder не назначен в сцене.");
                return;
            }

            board.Build(level, state, AssetLoader.Actors, AssetLoader.Locations, AssetLoader.Boat);
        }

        private void SetupPointerInput()
        {
            if (pointerInput == null)
            {
                ShowFatal("PointerInput не назначен в сцене.");
                return;
            }

            pointerInput.Tapped -= OnTapped;
            pointerInput.Swiped -= OnSwiped;
            pointerInput.Panned -= OnPanned;

            pointerInput.Tapped += OnTapped;
            pointerInput.Swiped += OnSwiped;
            pointerInput.Panned += OnPanned;
        }

        private void BuildHud()
        {
            if (hud == null)
            {
                ShowFatal("GameHud не назначен в сцене.");
                return;
            }

            hud.Initialize(level, manager.Data.GetBestStars(levelNumber), levelCount, RestartLevel, GoHome, NextLevel);
        }

        private void UpdateHud()
        {
            if (hud != null)
                hud.SetState(state.Crossings, state.PassengerCount, state.BoatCapacity);
        }

        private void OnTapped(Vector2 screenPosition)
        {
            if (!CanAcceptInput() || gameCamera == null)
                return;

            Ray ray = gameCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 250f))
                return;

            ActorView actorView = hit.collider.GetComponentInParent<ActorView>();
            if (actorView != null)
                HandleActorTap(actorView.ActorIndex);
        }

        private void HandleActorTap(int actorIndex)
        {
            if (state.IsActorInBoat(actorIndex))
            {
                if (state.Disembark(actorIndex))
                    UpdateHud();
                return;
            }

            if (state.IsActorAtBoatLocation(actorIndex))
            {
                if (state.Board(actorIndex))
                {
                    UpdateHud();
                }
                else
                {
                    hud.ShowMessage("В лодке нет свободного места.", true);
                    board.ShakeActors(actorIndex, -1, 0.3f);
                }

                return;
            }

            int locationIndex = state.GetActorLocation(actorIndex);
            LocationData location = level.GetLocation(locationIndex);
            string locationName = location == null ? "другой локации" : location.DisplayName;
            hud.ShowMessage(state.GetActorName(actorIndex) + " находится на локации " + locationName + ".", true);
        }

        private void OnSwiped(int direction)
        {
            if (!CanAcceptInput())
                return;

            if (!state.TryGetMoveDestination(direction, out int destination))
            {
                hud.ShowMessage("В эту сторону нет переправы.", true);
                return;
            }

            if (!state.CanDepart(out string reason))
            {
                if (state.HasConflictAtBoatLocation(out int first, out int second))
                {
                    HandleLoss(first, second, reason);
                    return;
                }

                hud.ShowMessage(reason, true);
                return;
            }

            StartCoroutine(AnimateMove(destination));
        }

        private IEnumerator AnimateMove(int destination)
        {
            moving = true;
            pointerInput.Enabled = false;
            board.SetBoatAnimating(true);

            Vector3 origin = board.GetBoatCurrentPosition();
            Vector3 destinationPosition = board.GetBoatPosition(destination);
            float duration = Mathf.Max(0.1f, level.BoatMoveDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float smooth = Mathf.SmoothStep(0f, 1f, progress);
                Vector3 position = Vector3.Lerp(origin, destinationPosition, smooth);
                position.y += Mathf.Sin(progress * Mathf.PI) * 0.35f;
                board.SetBoatPosition(position);
                yield return null;
            }

            board.SetBoatPosition(destinationPosition);
            board.SetBoatAnimating(false);

            bool moved = state.MoveTo(destination);
            UpdateHud();

            if (!moved)
            {
                hud.ShowMessage("Переправа не удалась.", true);
                board.SetBoatPosition(board.GetBoatPosition(state.BoatLocationIndex));
                moving = false;
                pointerInput.Enabled = true;
                yield break;
            }

            if (state.IsComplete)
            {
                HandleWin();
                yield break;
            }

            moving = false;
            pointerInput.Enabled = true;
        }

        private void HandleLoss(int first, int second, string reason)
        {
            moving = true;
            if (pointerInput != null)
                pointerInput.Enabled = false;

            if (board != null)
                board.ShakeActors(first, second, 0.55f);

            if (hud != null)
                hud.ShowLoss(reason, 2.6f, RestartLevel);
        }

        private void HandleWin()
        {
            int stars = state.Stars();
            int crossings = state.Crossings;
            manager.RecordCompletion(levelNumber, crossings, stars, levelCount);

            LevelResultData result = manager.Data.GetResult(levelNumber);
            int bestCrossings = result == null ? crossings : result.bestCrossings;
            bool hasNext = levelNumber < levelCount;
            hud.ShowWin(stars, crossings, bestCrossings, hasNext, NextLevel, RestartLevel, GoHome);
            pointerInput.Enabled = false;
        }

        private void OnPanned(Vector2 delta)
        {
            if (moving || cameraRig == null || hud == null || hud.IsBlockingInput)
                return;

            cameraRig.Pan(delta);
        }

        private bool CanAcceptInput()
        {
            return pointerInput != null
                && pointerInput.Enabled
                && !moving
                && state != null
                && !state.IsComplete
                && hud != null
                && !hud.IsBlockingInput;
        }

        private void NextLevel()
        {
            if (levelNumber < levelCount)
            {
                manager.SelectedLevel = levelNumber + 1;
                manager.SaveData();
            }

            SceneTransition.LoadScene(LinkKeeper.GameScene);
        }

        private void RestartLevel()
        {
            manager.SelectedLevel = levelNumber;
            SceneTransition.LoadScene(LinkKeeper.GameScene);
        }

        private void GoHome()
        {
            SceneTransition.LoadScene(LinkKeeper.HomeScene);
        }

        private void ShowFatal(string message)
        {
            Debug.LogError(message);
        }
    }
}
