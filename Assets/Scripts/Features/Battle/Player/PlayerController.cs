using UnityEngine;

namespace Features.Battle.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private Animator animator;

        private static readonly int Moving = Animator.StringToHash("Moving");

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

            animator.applyRootMotion = false;
            SetMoving(false);
        }

        public void SetMoving(bool moving)
        {
            animator.SetBool(Moving, moving);
        }
    }
}
