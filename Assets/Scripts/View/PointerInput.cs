using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Scripts.View
{
    public sealed class PointerInput : MonoBehaviour
    {
        private const float TapMaxDistance = 28f;
        private const float SwipeMinDistance = 60f;

        public event Action<Vector2> Tapped;
        public event Action<int> Swiped;
        public event Action<Vector2> Panned;

        public bool Enabled = true;

        private bool tracking;
        private bool trackingTouch;
        private int touchId = -1;
        private Vector2 startPosition;
        private Vector2 currentPosition;
        private float startTime;

        private bool touchPanning;
        private Vector2 lastTouchPanPosition;
        private bool mousePanning;
        private Vector2 lastMousePanPosition;

        private void Update()
        {
            if (!Enabled)
                return;

            HandlePan();
            HandleTouch();
            HandleMouse();
        }

        private void HandlePan()
        {
            if (Input.touchCount >= 2)
            {
                Vector2 center = (Input.GetTouch(0).position + Input.GetTouch(1).position) * 0.5f;
                if (!touchPanning)
                {
                    touchPanning = true;
                }
                else if (!IsPointerOverUi(-1))
                {
                    Vector2 delta = center - lastTouchPanPosition;
                    if (delta.sqrMagnitude > 0.01f)
                        Panned?.Invoke(delta);
                }

                lastTouchPanPosition = center;
                CancelTracking();
                return;
            }

            touchPanning = false;

            bool mousePanPressed = Input.GetMouseButton(1) || Input.GetMouseButton(2);
            if (mousePanPressed)
            {
                Vector2 currentMouse = Input.mousePosition;
                if (!mousePanning)
                {
                    mousePanning = true;
                }
                else if (!IsPointerOverUi(-1))
                {
                    Vector2 delta = currentMouse - lastMousePanPosition;
                    if (delta.sqrMagnitude > 0.01f)
                        Panned?.Invoke(delta);
                }

                lastMousePanPosition = currentMouse;
                return;
            }

            mousePanning = false;
        }

        private void HandleTouch()
        {
            if (Input.touchCount != 1 || touchPanning)
                return;

            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                if (!IsPointerOverUi(touch.fingerId))
                {
                    tracking = true;
                    trackingTouch = true;
                    touchId = touch.fingerId;
                    startPosition = touch.position;
                    currentPosition = touch.position;
                    startTime = Time.unscaledTime;
                }

                return;
            }

            if (!tracking || !trackingTouch || touch.fingerId != touchId)
                return;

            currentPosition = touch.position;

            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                FinishTracking();
        }

        private void HandleMouse()
        {
            if (trackingTouch || Input.touchCount > 0)
                return;

            if (Input.GetMouseButtonDown(0) && !IsPointerOverUi(-1))
            {
                tracking = true;
                trackingTouch = false;
                touchId = -1;
                startPosition = Input.mousePosition;
                currentPosition = startPosition;
                startTime = Time.unscaledTime;
            }

            if (!tracking || trackingTouch)
                return;

            currentPosition = Input.mousePosition;

            if (Input.GetMouseButtonUp(0))
                FinishTracking();
        }

        private void FinishTracking()
        {
            tracking = false;
            trackingTouch = false;
            touchId = -1;

            Vector2 delta = currentPosition - startPosition;
            float distance = delta.magnitude;

            if (distance >= SwipeMinDistance && Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * 1.15f)
            {
                Swiped?.Invoke(delta.x > 0f ? 1 : -1);
                return;
            }

            if (distance <= TapMaxDistance && Time.unscaledTime - startTime <= 0.6f)
                Tapped?.Invoke(currentPosition);
        }

        private void CancelTracking()
        {
            tracking = false;
            trackingTouch = false;
            touchId = -1;
        }

        private static bool IsPointerOverUi(int pointerId)
        {
            if (EventSystem.current == null)
                return false;

            return pointerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(pointerId)
                : EventSystem.current.IsPointerOverGameObject();
        }
    }
}
