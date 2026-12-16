using UnityEngine;

namespace Scripts.View
{
    public sealed class ActorView : MonoBehaviour
    {
        public int ActorIndex;
        public BoardBuilder Board;
        private Animator animator;
        private bool? inBoat;
        private Quaternion initialRotation;
        private string idleState = "Idle";
        private string conflictState = "Attack";

        private void Awake()
        {
            initialRotation = transform.rotation;
            animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
        }

        public void ConfigureAnimations(string idle, string conflict)
        {
            idleState = string.IsNullOrEmpty(idle) ? "Idle" : idle;
            conflictState = string.IsNullOrEmpty(conflict) ? "Attack" : conflict;
            if (animator == null) return;
            if (!HasState(idleState))
                Debug.LogError(name + ": missing idle animation state '" + idleState + "'.");
            if (!HasState(conflictState))
                Debug.LogError(name + ": missing conflict animation state '" + conflictState + "'.");
        }

        private bool HasState(string stateName)
        {
            return animator.HasState(0, Animator.StringToHash(stateName)) ||
                   animator.HasState(0, Animator.StringToHash("Base Layer." + stateName));
        }

        public void SetInBoat(bool value)
        {
            if (inBoat == value)
            {
                return;
            }

            inBoat = value;
            if (!value) transform.rotation = initialRotation * Quaternion.Euler(0f, 180f, 0f);
            if (animator != null) animator.CrossFade(idleState, 0.15f);
        }

        public void PlayAttack()
        {
            if (animator != null && HasState(conflictState))
            {
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.CrossFade(conflictState, 0.1f);
            }
        }
    }
}
