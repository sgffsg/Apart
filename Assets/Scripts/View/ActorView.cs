using UnityEngine;

namespace Scripts.View
{
    public sealed class ActorView : MonoBehaviour
    {
        public int ActorIndex;
        public BoardBuilder Board;
        private Animator animator;
        private bool? inBoat;
        private int wanderLocation = -1;
        private Vector3 wanderTarget;
        private float nextWanderTime;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.applyRootMotion = false;
        }

        public void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }

        public void SetInBoat(bool value)
        {
            if (inBoat == value || animator == null)
            {
                return;
            }

            inBoat = value;
            if (value) wanderLocation = -1;
            animator.CrossFade(value ? "Idle" : "Walk", 0.15f);
        }

        public Vector3 GetWanderTarget(int location, Vector3 center, float radius)
        {
            if (wanderLocation != location || Time.time >= nextWanderTime ||
                Vector3.Distance(transform.position, wanderTarget) < 0.12f)
            {
                wanderLocation = location;
                Vector2 offset = Random.insideUnitCircle * radius;
                wanderTarget = center + new Vector3(offset.x, 0f, offset.y);
                nextWanderTime = Time.time + Random.Range(1.5f, 3.5f);
            }
            return wanderTarget;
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
