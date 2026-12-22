using Features.Battle.VAT;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Features.Battle.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private InputActionReference moveAction;
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [SerializeField, Min(0f)] private float turnSpeed = 720f;
        [SerializeField, Min(0f)] private float clearance = 3.5f;
        [SerializeField] private VATInstancedRenderer formation;
        [SerializeField] private Transform view;
        
        private const float MoveDeadZone = 0.1f;
        private PlayerStateMachine stateMachine;
        private InputAction move;

        public InputAction AttackAction => moveAction.action.actionMap.FindAction("Attack", true);
        public bool Aiming { get; set; }
        public Vector2 AutoMove { get; set; }
        public bool IsManual => move != null && move.ReadValue<Vector2>().sqrMagnitude > MoveDeadZone * MoveDeadZone;
        public Vector2 MoveInput { get; private set; }
        public bool HasMoveInput => MoveInput.sqrMagnitude > MoveDeadZone * MoveDeadZone;
        public PlayerIdleState IdleState { get; private set; }
        public PlayerMoveState MoveState { get; private set; }

        private static readonly int Moving = Animator.StringToHash("Moving");

        private void Awake()
        {
            stateMachine = new PlayerStateMachine();

            IdleState = new PlayerIdleState(this);
            MoveState = new PlayerMoveState(this);
        }

        private void Update()
        {
            MoveInput = Vector2.ClampMagnitude(IsManual ? move.ReadValue<Vector2>() : AutoMove, 1f);
            stateMachine.Update();
        }

        public void ChangeState(PlayerState newState)
        {
            stateMachine.ChangeState(newState);
        }

        public void SetMoving(bool moving)
        {
            animator.SetBool(Moving, moving);
        }

        public void Move()
        {
            if (!HasMoveInput) return;
            Vector3 direction = new Vector3(MoveInput.x, 0f, MoveInput.y);
            if (view) direction = Quaternion.Euler(0f, view.eulerAngles.y, 0f) * direction;
            if (!Aiming)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);

            Vector3 next = transform.position + direction * (moveSpeed * Time.deltaTime);
            if (formation)
            {
                // 单挑从左侧起步，围阵从中心起步。各自保留安全距离。
                float radius = formation.InnerRadius - Mathf.Min(clearance, formation.InnerRadius * 0.45f);
                Vector2 center = formation.InstanceCount == 1 ? Vector2.left * formation.InnerRadius : Vector2.zero;
                Vector2 offset = center + Vector2.ClampMagnitude(new Vector2(next.x, next.z) - center, radius);
                next = new Vector3(offset.x, next.y, offset.y);
            }
            transform.position = next;
        }

        private void Reset()
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        private void OnEnable()
        {
            if (!animator || !animator.runtimeAnimatorController)
            {
                Debug.LogError("请为玩家绑定红莉栖的 Animator 和 Kurisu 动画控制器。", this);
                enabled = false;
                return;
            }

            move = moveAction ? moveAction.action : null;
            if (move == null)
            {
                Debug.LogError("请将 BattleInput 中的 Player/Move 绑定到 Move Action。", this);
                enabled = false;
                return;
            }

            animator.applyRootMotion = false;
            move.Enable();
            ChangeState(IdleState);
        }

        private void OnDisable()
        {
            move?.Disable();
            MoveInput = Vector2.zero;
            stateMachine?.ChangeState(null);
        }
    }
}
