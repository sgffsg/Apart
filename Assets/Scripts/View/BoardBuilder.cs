using System.Collections.Generic;
using Scripts.Core;
using Scripts.Data;
using Scripts.Data.Actor;
using Scripts.Data.Level;
using UnityEngine;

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
        private bool boatAnimating;
        private float shakeTime;
        private int shakeFirst = -1;
        private int shakeSecond = -1;

        public Transform BoatTransform => boatTransform;
        public bool BoatAnimating => boatAnimating;

        public void Build(LevelData levelData, CrossingState crossingState, ActorGraphics actors, LocationGraphics locations, BoatGraphics boat)
        {
            level = levelData;
            state = crossingState;
            actorGraphics = actors;
            locationGraphics = locations;
            boatGraphics = boat;

            BuildWater();
            BuildLocations();
            BuildActors();
            BuildBoat();
            InitializeTargets();
        }

        public Vector3 GetBoatPosition(int locationIndex)
        {
            if (locationIndex < 0 || locationIndex >= locationViews.Count)
                return Vector3.zero;

            return locationViews[locationIndex].AnchorPosition + new Vector3(0f, -0.15f, -4f);
        }

        public Vector3 GetBoatCurrentPosition()
        {
            return boatTransform == null ? Vector3.zero : boatTransform.position;
        }

        public void SetBoatAnimating(bool animating)
        {
            boatAnimating = animating;
        }

        public void SetBoatPosition(Vector3 position)
        {
            if (boatTransform != null)
                boatTransform.position = position;
        }

        public void ShakeActors(int first, int second, float duration = 0.5f)
        {
            shakeFirst = first;
            shakeSecond = second;
            shakeTime = duration;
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
            water.transform.SetParent(transform, false);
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
                GameObject locationObject = CreateLocationObject(location);
                if (locationObject == null)
                {
                    locationViews.Add(null);
                    continue;
                }

                locationObject.name = "Location_" + location.Id;
                locationObject.transform.SetParent(transform, false);
                locationObject.transform.position = position;

                LocationView view = locationObject.GetComponent<LocationView>();
                if (view == null)
                    view = locationObject.AddComponent<LocationView>();
                view.LocationIndex = i;
                view.AnchorPosition = position;
                locationViews.Add(view);

                CreateWorldLabel(location.DisplayName, position + new Vector3(0f, 2.3f, 0f));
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
                actorObject.transform.SetParent(transform, false);

                ActorView view = actorObject.GetComponent<ActorView>();
                if (view == null)
                    view = actorObject.AddComponent<ActorView>();
                view.ActorIndex = i;
                view.Board = this;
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
            boatObject.transform.SetParent(transform, false);
            boatTransform = boatObject.transform;
            boatTransform.position = GetBoatPosition(state == null ? 0 : state.BoatLocationIndex);

            if (boatObject.GetComponent<BoatView>() == null)
                boatObject.AddComponent<BoatView>();
        }

        private void InitializeTargets()
        {
            if (state == null || level == null)
                return;

            EnsureLocationLists();
            for (int i = 0; i < locationActors.Length; i++)
                locationActors[i].Clear();

            for (int i = 0; i < state.ActorLocations.Length; i++)
            {
                int location = state.ActorLocations[i];
                if (location >= 0 && location < locationActors.Length)
                    locationActors[location].Add(i);
            }

            for (int locationIndex = 0; locationIndex < locationActors.Length; locationIndex++)
            {
                List<int> actors = locationActors[locationIndex];
                for (int i = 0; i < actors.Count; i++)
                {
                    int actorIndex = actors[i];
                    if (actorIndex < 0 || actorIndex >= actorViews.Count || actorViews[actorIndex] == null)
                        continue;

                    Vector3 position = GetLocationStandPosition(locationIndex, i, actors.Count);
                    actorViews[actorIndex].transform.position = position;
                }
            }

            for (int i = 0; i < state.BoatPassengers.Count; i++)
            {
                int actorIndex = state.BoatPassengers[i];
                if (actorIndex < 0 || actorIndex >= actorViews.Count || actorViews[actorIndex] == null)
                    continue;

                actorViews[actorIndex].transform.position = GetBoatStandPosition(i, state.BoatPassengers.Count);
            }
        }

        private void Update()
        {
            if (shakeTime > 0f)
                shakeTime -= Time.deltaTime;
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

            EnsureLocationLists();
            for (int i = 0; i < locationActors.Length; i++)
                locationActors[i].Clear();

            for (int i = 0; i < state.ActorLocations.Length; i++)
            {
                int location = state.ActorLocations[i];
                if (location >= 0 && location < locationActors.Length)
                    locationActors[location].Add(i);
            }

            for (int locationIndex = 0; locationIndex < locationActors.Length; locationIndex++)
            {
                List<int> actors = locationActors[locationIndex];
                for (int i = 0; i < actors.Count; i++)
                {
                    int actorIndex = actors[i];
                    Vector3 target = GetLocationStandPosition(locationIndex, i, actors.Count);
                    ApplyActorPosition(actorIndex, target);
                }
            }

            int passengerCount = state.BoatPassengers.Count;
            for (int i = 0; i < passengerCount; i++)
            {
                int actorIndex = state.BoatPassengers[i];
                Vector3 target = GetBoatStandPosition(i, passengerCount);
                ApplyActorPosition(actorIndex, target);
            }
        }

        private void ApplyActorPosition(int actorIndex, Vector3 target)
        {
            if (actorIndex < 0 || actorIndex >= actorViews.Count || actorViews[actorIndex] == null)
                return;

            target.y += Mathf.Sin(Time.time * 2.2f + actorIndex * 0.9f) * 0.035f;
            if (shakeTime > 0f && (actorIndex == shakeFirst || actorIndex == shakeSecond))
                target += new Vector3(Mathf.Sin(Time.time * 70f) * 0.12f, 0f, Mathf.Cos(Time.time * 58f) * 0.08f);

            Transform actorTransform = actorViews[actorIndex].transform;
            float blend = 1f - Mathf.Exp(-14f * Time.deltaTime);
            actorTransform.position = Vector3.Lerp(actorTransform.position, target, blend);
        }

        private Vector3 GetLocationStandPosition(int locationIndex, int slot, int count)
        {
            if (locationIndex < 0 || locationIndex >= locationViews.Count || locationViews[locationIndex] == null)
                return Vector3.zero;

            Vector3 basePosition = locationViews[locationIndex].AnchorPosition + new Vector3(0f, 0.95f, 0f);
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
            float offset = (slot - (count - 1) * 0.5f) * 0.55f;
            return basePosition + new Vector3(offset, 0f, 0f);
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
            EnsureCollider(result);
            return result;
        }

        private GameObject CreateBoatObject()
        {
            BoatElement element = boatGraphics == null ? null : boatGraphics.Default;
            if (element == null || element.Prefab == null)
                return null;

            GameObject result = Instantiate(element.Prefab);
            result.transform.localScale *= element.Scale <= 0f ? 1f : element.Scale;
            EnsureCollider(result);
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

            GameObject result = Instantiate(element.Prefab);
            result.transform.localScale *= element.Scale <= 0f ? 1f : element.Scale;
            EnsureCollider(result);
            return result;
        }

        private void EnsureCollider(GameObject target)
        {
            if (target.GetComponentInChildren<Collider>() != null)
                return;

            BoxCollider boxCollider = target.AddComponent<BoxCollider>();
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                boxCollider.size = Vector3.one;
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            Vector3 lossyScale = target.transform.lossyScale;
            boxCollider.center = target.transform.InverseTransformPoint(bounds.center);
            boxCollider.size = new Vector3(
                bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.x)),
                bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.y)),
                bounds.size.z / Mathf.Max(0.0001f, Mathf.Abs(lossyScale.z)));
        }

        private void CreateWorldLabel(string text, Vector3 position)
        {
            string content = string.IsNullOrEmpty(text) ? "?" : text;
            GameObject labelObject = new GameObject("Label_" + content, typeof(TextMesh));
            labelObject.transform.SetParent(transform, false);
            labelObject.transform.position = position;

            TextMesh textMesh = labelObject.GetComponent<TextMesh>();
            textMesh.text = content;
            textMesh.font = GetDefaultFont();
            textMesh.fontSize = 48;
            textMesh.characterSize = 0.1f;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = new Color(1f, 1f, 1f, 0.92f);

            MeshRenderer renderer = labelObject.GetComponent<MeshRenderer>();
            if (textMesh.font != null)
                renderer.sharedMaterial = textMesh.font.material;

            labelObject.AddComponent<Billboard>();
        }

        private static Font cachedFont;

        private static Font GetDefaultFont()
        {
            if (cachedFont != null)
                return cachedFont;

            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (cachedFont == null)
                cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (cachedFont == null)
                cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Liberation Sans" }, 48);
            return cachedFont;
        }
    }
}
