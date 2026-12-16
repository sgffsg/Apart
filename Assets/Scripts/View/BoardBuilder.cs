using System.Collections;
using System.Collections.Generic;
using Scripts.Core;
using Scripts.Data;
using Scripts.Data.Actor;
using Scripts.Data.Level;
using Scripts.Data.Location;
using UnityEngine;
using UnityEngine.AI;

namespace Scripts.View
{
    public sealed class BoardBuilder : MonoBehaviour
    {
        [SerializeField] private GameObject waterPrefab;

        private LevelData level;
        private CrossingState state;
        private ActorGraphics actorGraphics;
        private LocationGraphics locationGraphics;
        private BoatGraphics boatGraphics;

        private readonly List<LocationView> locationViews = new List<LocationView>();
        private readonly List<ActorView> actorViews = new List<ActorView>();
        private List<int>[] locationActors;
        private Transform boatTransform;
        private Transform contentRoot;
        private Transform actorStaging;
        private Vector3[] boatPositions;
        private bool boatAnimating;
        private ActorView conflictFirst;
        private ActorView conflictSecond;

        public void Build(LevelData levelData, CrossingState crossingState, ActorGraphics actors, LocationGraphics locations, BoatGraphics boat)
        {
            Clear();
            contentRoot = new GameObject("Board Content").transform;
            contentRoot.SetParent(transform, false);
            actorStaging = new GameObject("Actor staging").transform;
            actorStaging.SetParent(contentRoot, false);
            actorStaging.gameObject.SetActive(false);
            level = levelData;
            state = crossingState;
            actorGraphics = actors;
            locationGraphics = locations;
            boatGraphics = boat;

            BuildWater();
            BuildLocations();
            BuildActors();
            BuildBoat();
            CacheBoatPositions();
            if (boatTransform != null)
                boatTransform.position = GetBoatPosition(state.BoatLocationIndex);
            InitializeTargets();
        }

        public void Clear()
        {
            if (contentRoot != null)
            {
                contentRoot.gameObject.SetActive(false);
                Destroy(contentRoot.gameObject);
            }
            locationViews.Clear();
            actorViews.Clear();
            boatTransform = null;
            actorStaging = null;
            boatPositions = null;
            state = null;
            boatAnimating = false;
            conflictFirst = null;
            conflictSecond = null;
        }

        public IEnumerator AnimateCrossing(int destination, float duration)
        {
            boatAnimating = true;
            Vector3 origin = GetBoatCurrentPosition();
            Vector3 target = GetBoatPosition(destination);
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                Vector3 position = Vector3.Lerp(origin, target, Mathf.SmoothStep(0, 1, progress));
                position.y += Mathf.Sin(progress * Mathf.PI) * 0.35f;
                SetBoatPosition(position);
                yield return null;
            }
            SetBoatPosition(target);
            boatAnimating = false;
        }

        public Vector3 GetBoatPosition(int locationIndex)
        {
            return boatPositions != null && locationIndex >= 0 && locationIndex < boatPositions.Length
                ? boatPositions[locationIndex] : Vector3.zero;
        }

        private void CacheBoatPositions()
        {
            boatPositions = new Vector3[locationViews.Count];
            float boatHalfDepth = 0.6f;
            if (boatTransform != null)
            {
                Renderer boatRenderer = boatTransform.GetComponentInChildren<Renderer>();
                if (boatRenderer != null) boatHalfDepth = boatRenderer.bounds.extents.z;
            }

            for (int i = 0; i < locationViews.Count; i++)
            {
                LocationView location = locationViews[i];
                if (location == null) continue;
                float frontEdge = location.AnchorPosition.z - 3.5f;
                foreach (Renderer renderer in location.GetComponentsInChildren<Renderer>())
                    if (renderer.enabled) frontEdge = Mathf.Min(frontEdge, renderer.bounds.min.z);
                boatPositions[i] = new Vector3(location.AnchorPosition.x,
                    location.AnchorPosition.y + 0.6f, frontEdge - boatHalfDepth - 0.25f);
            }
        }

        public Vector3 GetBoatCurrentPosition()
        {
            return boatTransform == null ? Vector3.zero : boatTransform.position;
        }

        public void SetBoatPosition(Vector3 position)
        {
            if (boatTransform != null)
                boatTransform.position = position;
        }

        public IEnumerator AnimateConflict(int first, int second, int destination, CameraRig cameraRig)
        {
            const float departureDuration = 0.3f;
            conflictFirst = actorViews[first];
            conflictSecond = actorViews[second];
            Vector3 boatStart = GetBoatCurrentPosition();
            Vector3 boatDirection = (GetBoatPosition(destination) - boatStart).normalized;
            boatAnimating = true;

            if (conflictFirst == null || conflictSecond == null)
            {
                yield return new WaitForSecondsRealtime(1.4f);
                yield break;
            }

            Transform firstActor = conflictFirst.transform;
            Transform secondActor = conflictSecond.transform;
            Vector3 firstStart = firstActor.position;
            Vector3 secondStart = secondActor.position;
            Vector3 direction = Vector3.ProjectOnPlane(secondStart - firstStart, Vector3.up).normalized;
            Quaternion firstRotation = firstActor.rotation;
            Quaternion secondRotation = secondActor.rotation;
            Quaternion firstFacing = firstRotation;
            Quaternion secondFacing = secondRotation;
            if (direction.sqrMagnitude > 0f)
            {
                firstFacing = Quaternion.LookRotation(direction);
                secondFacing = Quaternion.LookRotation(-direction);
            }

            TextMesh firstMarker = CreateConflictMarker(firstActor);
            TextMesh secondMarker = CreateConflictMarker(secondActor);
            IEnumerator focus = cameraRig.FocusConflict(firstStart, secondStart, departureDuration);

            for (float elapsed = 0f; elapsed < departureDuration; elapsed += Time.unscaledDeltaTime)
            {
                focus.MoveNext();
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / departureDuration);
                SetBoatPosition(boatStart + boatDirection * (0.85f * progress));
                firstActor.rotation = Quaternion.Slerp(firstRotation, firstFacing, progress);
                secondActor.rotation = Quaternion.Slerp(secondRotation, secondFacing, progress);
                yield return null;
            }

            while (focus.MoveNext())
                yield return null;
            SetBoatPosition(boatStart + boatDirection * 0.85f);

            firstActor.rotation = firstFacing;
            secondActor.rotation = secondFacing;

            conflictFirst.PlayAttack();
            conflictSecond.PlayAttack();
            float reach = Vector3.Distance(firstStart, secondStart) * 0.38f;
            for (float elapsed = 0f; elapsed < 1.1f; elapsed += Time.unscaledDeltaTime)
            {
                float lunge = Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed / 0.65f));
                firstActor.position = firstStart + direction * (reach * lunge);
                secondActor.position = secondStart - direction * (reach * lunge);
                float pulse = 1f + 0.25f * lunge;
                firstMarker.transform.localScale = Vector3.one * pulse;
                secondMarker.transform.localScale = Vector3.one * pulse;
                yield return null;
            }

            firstActor.position = firstStart;
            secondActor.position = secondStart;
        }

        private TextMesh CreateConflictMarker(Transform actor)
        {
            float top = actor.position.y;
            foreach (Renderer renderer in actor.GetComponentsInChildren<Renderer>())
                top = Mathf.Max(top, renderer.bounds.max.y);

            Vector3 position = new Vector3(actor.position.x, top + 0.35f, actor.position.z);
            TextMesh marker = BoardVisuals.CreateWorldLabel(actor, "!", position);
            marker.characterSize = 0.2f / Mathf.Max(0.01f, actor.lossyScale.y);
            marker.color = new Color(1f, 0.35f, 0.15f);
            return marker;
        }

        private void BuildWater()
        {
            if (waterPrefab == null)
            {
                Debug.LogError("BoardBuilder: waterPrefab is not assigned.");
                return;
            }

            GameObject water = Instantiate(waterPrefab);
            water.name = "Water";
            water.transform.SetParent(contentRoot, false);
        }

        private void BuildLocations()
        {
            locationViews.Clear();
            int count = level == null || level.Locations == null ? 0 : level.Locations.Count;
            locationActors = new List<int>[count];
            for (int i = 0; i < locationActors.Length; i++)
                locationActors[i] = new List<int>();

            for (int i = 0; i < count; i++)
            {
                LocationData location = level.Locations[i];
                if (location == null)
                {
                    locationViews.Add(null);
                    continue;
                }

                Vector3 position = BoardLayout.GetLocationPosition(level, i);
                if (location.Type == LocationType.StartBank || location.Type == LocationType.FinishBank)
                    position.y += 1f;
                GameObject locationObject = CreateLocationObject(location);
                if (locationObject == null)
                {
                    locationViews.Add(null);
                    continue;
                }

                locationObject.name = "Location_" + location.Id;
                locationObject.transform.SetParent(contentRoot, false);
                locationObject.transform.position = position;

                LocationView view = locationObject.GetComponent<LocationView>();
                if (view == null)
                    view = locationObject.AddComponent<LocationView>();
                view.LocationIndex = i;
                view.AnchorPosition = position;
                locationViews.Add(view);

                BoardVisuals.CreateWorldLabel(contentRoot, location.DisplayName, position + new Vector3(0f, 2.3f, 0f));
            }
        }

        private void BuildActors()
        {
            actorViews.Clear();
            if (level == null || level.Actors == null)
                return;

            for (int i = 0; i < level.Actors.Count; i++)
            {
                ActorData actor = level.Actors[i];
                if (actor == null)
                {
                    actorViews.Add(null);
                    continue;
                }

                GameObject actorObject = CreateActorObject(actor);
                if (actorObject == null)
                {
                    actorViews.Add(null);
                    continue;
                }

                actorObject.name = "Actor_" + actor.Id;
                actorObject.transform.SetParent(contentRoot, false);

                ActorView view = actorObject.GetComponent<ActorView>();
                if (view == null)
                    view = actorObject.AddComponent<ActorView>();
                view.ActorIndex = i;
                view.Board = this;
                ActorElement graphics = actorGraphics.Get(actor.Id);
                view.ConfigureAnimations(graphics.IdleState, graphics.ConflictState);
                actorViews.Add(view);
            }
        }

        private void BuildBoat()
        {
            GameObject boatObject = CreateBoatObject();
            if (boatObject == null)
            {
                Debug.LogError("BoardBuilder: boat prefab is not assigned.");
                return;
            }

            boatObject.name = "Boat";
            boatObject.transform.SetParent(contentRoot, false);
            boatTransform = boatObject.transform;

            if (boatObject.GetComponent<BoatView>() == null)
                boatObject.AddComponent<BoatView>();
        }

        private void InitializeTargets()
        {
            UpdateActorPositions(true);
        }

        private void LateUpdate()
        {
            if (state == null || level == null || boatTransform == null)
                return;

            if (!boatAnimating)
            {
                Vector3 boatTarget = GetBoatPosition(state.BoatLocationIndex);
                float boatBlend = 1f - Mathf.Exp(-11f * Time.deltaTime);
                boatTransform.position = Vector3.Lerp(boatTransform.position, boatTarget, boatBlend);
            }

            UpdateActorPositions(false);
        }

        private void UpdateActorPositions(bool immediate)
        {
            RefreshLocationActors();

            for (int locationIndex = 0; locationIndex < locationActors.Length; locationIndex++)
            {
                List<int> actors = locationActors[locationIndex];
                for (int i = 0; i < actors.Count; i++)
                {
                    int actorIndex = actors[i];
                    actorViews[actorIndex]?.SetInBoat(false);
                    Vector3 target = GetLocationStandPosition(locationIndex, i, actors.Count);

                    ApplyActorPosition(actorIndex, target, immediate);
                }
            }

            int passengerCount = state.BoatPassengers.Count;
            for (int i = 0; i < passengerCount; i++)
            {
                int actorIndex = state.BoatPassengers[i];
                actorViews[actorIndex]?.SetInBoat(true);
                Vector3 target = GetBoatStandPosition(i, passengerCount);
                ApplyActorPosition(actorIndex, target, immediate);
            }
        }

        private void ApplyActorPosition(int actorIndex, Vector3 target, bool immediate)
        {
            if (actorIndex < 0 || actorIndex >= actorViews.Count || actorViews[actorIndex] == null)
                return;

            if (actorViews[actorIndex] == conflictFirst || actorViews[actorIndex] == conflictSecond)
                return;

            if (immediate)
            {
                actorViews[actorIndex].transform.position = target;
                return;
            }

            Transform actorTransform = actorViews[actorIndex].transform;
            bool passenger = false;
            for (int i = 0; i < state.BoatPassengers.Count; i++)
            {
                if (state.BoatPassengers[i] != actorIndex)
                    continue;

                passenger = true;
                break;
            }

            if (!passenger && Vector3.Distance(actorTransform.position, target) > 2f)
            {
                actorTransform.position = target;
                return;
            }

            actorTransform.position = Vector3.Lerp(actorTransform.position, target, 1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        private Vector3 GetLocationStandPosition(int locationIndex, int slot, int count)
        {
            if (locationIndex < 0 || locationIndex >= locationViews.Count || locationViews[locationIndex] == null)
                return Vector3.zero;

            Vector3 basePosition = locationViews[locationIndex].AnchorPosition + new Vector3(0f, 0.35f, 0f);
            if (count <= 1)
                return basePosition;

            float angle = (Mathf.PI * 2f * slot) / count;
            float radius = 0.7f + count * 0.08f;
            return basePosition + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        private Vector3 GetBoatStandPosition(int slot, int count)
        {
            if (boatTransform == null)
                return Vector3.zero;

            Vector3 basePosition = boatTransform.position + new Vector3(0f, 0.66f, 0f);
            float seatSpacing = 0.55f * BoatSizeMultiplier();
            float offset = (slot - (count - 1) * 0.5f) * seatSpacing;
            return basePosition + new Vector3(offset, 0f, 0f);
        }

        private float BoatSizeMultiplier()
        {
            return 1f + (Mathf.Max(1, level.BoatCapacity) - 1) * 0.5f;
        }

        private void RefreshLocationActors()
        {
            EnsureLocationLists();
            for (int i = 0; i < locationActors.Length; i++)
                locationActors[i].Clear();

            for (int i = 0; i < state.ActorLocations.Count; i++)
            {
                int location = state.ActorLocations[i];
                if (location >= 0 && location < locationActors.Length)
                    locationActors[location].Add(i);
            }

        }

        private void EnsureLocationLists()
        {
            int count = level == null || level.Locations == null ? 0 : level.Locations.Count;
            if (locationActors == null || locationActors.Length != count)
                locationActors = new List<int>[count];

            for (int i = 0; i < locationActors.Length; i++)
            {
                if (locationActors[i] == null)
                    locationActors[i] = new List<int>();
            }
        }

        private GameObject CreateLocationObject(LocationData location)
        {
            LocationElement element = locationGraphics == null ? null : locationGraphics.Get(location.Type);
            if (element == null || element.Prefab == null)
            {
                Debug.LogError("BoardBuilder: no prefab for location type " + location.Type + ".");
                return null;
            }

            GameObject result = Instantiate(element.Prefab);
            result.transform.localScale *= element.Scale <= 0f ? 1f : element.Scale;
            BoardVisuals.EnsureCollider(result);
            return result;
        }

        private GameObject CreateBoatObject()
        {
            BoatElement element = boatGraphics == null ? null : boatGraphics.Default;
            if (element == null || element.Prefab == null)
                return null;

            GameObject result = Instantiate(element.Prefab);
            result.transform.localScale *= element.Scale <= 0f ? 1f : element.Scale;

            Vector3 scale = result.transform.localScale;
            float sizeMultiplier = BoatSizeMultiplier();
            scale.x *= sizeMultiplier;
            scale.z *= sizeMultiplier;
            result.transform.localScale = scale;

            BoardVisuals.EnsureCollider(result);
            return result;
        }

        private GameObject CreateActorObject(ActorData actor)
        {
            ActorElement element = actorGraphics == null ? null : actorGraphics.Get(actor.Id);
            if (element == null || element.Prefab == null)
            {
                Debug.LogError("BoardBuilder: no prefab for actor '" + actor.Id + "'.");
                return null;
            }

            GameObject result = Instantiate(element.Prefab, actorStaging);

            foreach (var behaviour in result.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour is Polyperfect.Common.Common_WanderScript)
                    behaviour.enabled = false;

            foreach (var agent in result.GetComponentsInChildren<NavMeshAgent>(true))
                agent.enabled = false;

            result.transform.SetParent(null, false);

            result.transform.localScale *= element.Scale <= 0f ? 1f : element.Scale;
            BoardVisuals.EnsureCollider(result);

            return result;
        }

    }
}
