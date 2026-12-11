using UnityEngine;

namespace Scripts.View
{
    public sealed class ActorView : MonoBehaviour
    {
        public int ActorIndex;
        public BoardBuilder Board;
        private Animator animator;
        private bool? inBoat;

        private void Awake() => animator = GetComponentInChildren<Animator>();

        public void SetInBoat(bool value)
        {
            if (inBoat == value || animator == null)
            {
                return;
            }

            inBoat = value;
            animator.CrossFade(value ? "Idle" : "Walk", 0.15f);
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
