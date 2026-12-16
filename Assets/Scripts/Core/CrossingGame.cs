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
        private enum Phase { Loading, Playing, Crossing, Won, Lost, Error }
        private Phase phase;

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
            SetPhase(Phase.Loading);
            if (board == null || pointerInput == null || hud == null)
            {
                ShowFatal("Назначьте BoardBuilder, PointerInput и GameHud в сцене.");
                return;
            }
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

            var definitionErrors = level.ValidateDefinition();
            if (definitionErrors.Count > 0)
            {
                ShowFatal("Уровень не готов к запуску: " + string.Join(" ", definitionErrors));
                return;
            }

            if (AssetLoader.Actors == null || AssetLoader.Locations == null || AssetLoader.Boat?.Default?.Prefab == null)
            {
                ShowFatal("Не найдены префабы персонажей, локаций или лодки.");
                return;
            }

            foreach (var actor in level.Actors)
            {
                if (AssetLoader.Actors.Get(actor.Id)?.Prefab != null) continue;
                ShowFatal("Не найден префаб персонажа: " + actor.Id);
                return;
            }

            foreach (var location in level.Locations)
            {
                if (AssetLoader.Locations.Get(location.Type)?.Prefab != null) continue;
                ShowFatal("Не найден префаб локации: " + location.Type);
                return;
            }

            state = new CrossingState(level);
            SetupCamera();
            BuildBoard();
            SetupPointerInput();
            BuildHud();
            UpdateHud();

            SetPhase(Phase.Playing);
            if (state.IsComplete)
            {
                HandleWin();
                return;
            }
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

            board.Build(level, state, AssetLoader.Actors, AssetLoader.Locations, AssetLoader.Boat);
        }

        private void SetupPointerInput()
        {
            pointerInput.Tapped += OnTapped;
            pointerInput.Swiped += OnSwiped;
            pointerInput.Panned += OnPanned;
        }

        private void BuildHud()
        {

            hud.Initialize(level, AssetLoader.Actors, RestartLevel, GoHome, NextLevel);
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
            RaycastHit[] tapHits = Physics.RaycastAll(ray, 250f);
            ActorView nearestActor = null;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < tapHits.Length; i++)
            {
                ActorView actor = tapHits[i].collider.GetComponentInParent<ActorView>();
                if (actor == null || tapHits[i].distance >= nearestDistance) continue;
                nearestActor = actor;
                nearestDistance = tapHits[i].distance;
            }
            if (nearestActor != null)
                HandleActorTap(nearestActor.ActorIndex);
        }

        private void HandleActorTap(int actorIndex)
        {
            if (state.IsActorInBoat(actorIndex))
            {
                if (state.Disembark(actorIndex))
                {
                    UpdateHud();
                    if (state.IsComplete)
                        HandleWin();
                }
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
                    SetPhase(Phase.Lost);
                    StartCoroutine(AnimateLoss(first, second, destination));
                    return;
                }

                hud.ShowMessage(reason, true);
                return;
            }

            StartCoroutine(AnimateMove(destination));
        }

        private IEnumerator AnimateMove(int destination)
        {
            SetPhase(Phase.Crossing);
            yield return board.AnimateCrossing(destination, level.BoatMoveDuration);

            bool moved = state.MoveTo(destination);
            UpdateHud();

            if (!moved)
            {
                hud.ShowMessage("Переправа не удалась.", true);
                board.SetBoatPosition(board.GetBoatPosition(state.BoatLocationIndex));
                SetPhase(Phase.Playing);
                yield break;
            }

            if (state.IsComplete)
            {
                HandleWin();
                yield break;
            }

            SetPhase(Phase.Playing);
        }

        private IEnumerator AnimateLoss(int first, int second, int destination)
        {
            hud.ShowConflictLoss(level.GetActor(first), level.GetActor(second));
            yield return board.AnimateConflict(first, second, destination, cameraRig);
            RestartLevel();
        }

        private void HandleWin()
        {
            SetPhase(Phase.Won);
            int stars = state.Stars();
            int crossings = state.Crossings;
            LevelResultData previous = manager.Data.GetResult(levelNumber);
            int bestCrossings = previous == null || previous.bestCrossings <= 0
                ? crossings : Mathf.Min(previous.bestCrossings, crossings);
            bool hasNext = levelNumber < levelCount;
            hud.ShowWin(stars, crossings, bestCrossings, hasNext, NextLevel, RestartLevel, GoHome);
            try
            {
                manager.RecordCompletion(levelNumber, crossings, stars, levelCount);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("Apart: level completed, but saving progress failed: " + exception);
            }
        }

        private void OnPanned(Vector2 delta)
        {
            if (!CanAcceptInput() || cameraRig == null)
                return;

            cameraRig.Pan(delta);
        }

        private bool CanAcceptInput()
        {
            return phase == Phase.Playing && !hud.IsBlockingInput;
        }

        private void SetPhase(Phase value)
        {
            phase = value;
            if (pointerInput != null)
                pointerInput.Enabled = value == Phase.Playing;
        }

        private void NextLevel()
        {
            if (levelNumber < levelCount)
                manager.SelectedLevel = levelNumber + 1;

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
            SetPhase(Phase.Error);
            Debug.LogError(message);
            if (hud != null)
                hud.ShowMessage(message, true);
        }
    }
}
