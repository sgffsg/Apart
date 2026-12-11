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

        private void Awake()
        {
            initialRotation = transform.rotation;
            animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
        }

        public void SetInBoat(bool value)
        {
            if (inBoat == value)
            {
                return;
            }

            inBoat = value;
            if (!value) transform.rotation = initialRotation * Quaternion.Euler(0f, 180f, 0f);
            if (animator != null) animator.CrossFade("Idle", 0.15f);
        }

        public void PlayAttack()
        {
            if (animator != null)
            {
                animator.CrossFade("Attack", 0.1f);
            }
        }
    }
}
