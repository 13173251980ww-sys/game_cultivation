using Features.Battle.ECS.Components;
using UnityEngine;

namespace Features.Battle.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerFanAttack : MonoBehaviour
    {
        [Header("扇形攻击")]
        [SerializeField] private Transform muzzle;
        [SerializeField, Min(0f)] private float attackRadius = 128f;
        [SerializeField, Range(1f, 150f)] private float attackAngle = 68f;
        [SerializeField, Min(1)] private int attackDamage = 50;
        [SerializeField, Min(0.1f)] private float attackInterval = 0.5f;

        public float AttackRadius => attackRadius;
        public float AttackAngle => attackAngle;
        public int AttackDamage => attackDamage;
        public float AttackInterval => attackInterval;

        private static readonly int FireTrigger = Animator.StringToHash("FanAttack");
        private Animator animator;
        private float cooldown;
        private float windup;
        public float Cooldown => Mathf.Clamp01(cooldown / attackInterval);
        public bool Ready => cooldown <= 0f && windup <= 0f;
        public bool WindingUp => windup > 0f;

        private void Awake() => animator = muzzle.GetComponentInParent<Animator>();

        public void ResetAttack()
        {
            cooldown = windup = 0f;
            animator.ResetTrigger(FireTrigger);
            animator.Play("Idle", 0, 0f);
        }

        public void Begin()
        {
            animator.SetTrigger(FireTrigger);
            windup = 0.1f;
            cooldown = attackInterval;
        }

        // 在 Animator 更新之后校正根节点，保证枪口朝向拖动方向。
        public void Face(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f || !TryGetAim(out _, out var forward)) return;
            float yaw = Vector3.SignedAngle(forward, direction, Vector3.up);
            transform.Rotate(Vector3.up, yaw, Space.World);
        }

        public bool Advance(float dt, out FanAttack shot)
        {
            shot = default;
            cooldown = Mathf.Max(0, cooldown - dt);
            if (!WindingUp) return false;
            windup -= dt;
            if (windup > 0f || !TryGetAim(out var origin, out var direction)) return false;
            shot = new FanAttack
            {
                Origin = origin, Direction = direction, Range = attackRadius,
                Angle = attackAngle, CosHalfAngle = Mathf.Cos(attackAngle * 0.5f * Mathf.Deg2Rad),
                Damage = attackDamage
            };
            return true;
        }

        private void Reset()
        {
            Animator animator = GetComponentInChildren<Animator>(true);
            if (animator) muzzle = animator.transform.Find("Torso/Sprayer/Muzzle");
        }

        public bool TryGetAim(out Vector3 origin, out Vector3 forward)
        {
            origin = forward = Vector3.zero;
            if (!muzzle) return false;

            // 枪口与角色根节点朝向有偏差，取枪口局部 +Z 在战场平面上的投影。
            origin = muzzle.position;
            forward = muzzle.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) return false;

            forward.Normalize();
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            if (!TryGetAim(out Vector3 origin, out Vector3 forward)) return;

            const int segments = 32;
            float halfAngle = attackAngle * 0.5f;
            Vector3 center = forward * attackRadius;
            Vector3 previous = origin + Quaternion.AngleAxis(-halfAngle, Vector3.up) * center;
            Color previousColor = Gizmos.color;
            Gizmos.color = Color.red;
            Gizmos.DrawLine(origin, previous);
            for (int i = 1; i <= segments; i++)
            {
                float angle = -halfAngle + attackAngle * i / segments;
                Vector3 point = origin + Quaternion.AngleAxis(angle, Vector3.up) * center;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
            Gizmos.DrawLine(origin, previous);

            Gizmos.color = Color.green;
            Gizmos.DrawRay(origin, center);
            Gizmos.color = previousColor;
        }
    }
}
