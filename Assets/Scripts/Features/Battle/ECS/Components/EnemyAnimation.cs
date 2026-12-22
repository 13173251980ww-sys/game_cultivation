using Unity.Entities;

namespace Features.Battle.ECS.Components
{
    public enum EnemyAnimationState : byte
    {
        Idle = 0,
        Hit = 1,
        Defeat = 2
    }

    public struct EnemyAnimation : IComponentData
    {
        public EnemyAnimationState State;
        public float ElapsedTime;
    }

    // 当前阵列共用一套 VAT，时长只需在战斗开始时读取一次。
    public struct EnemyAnimationDurations : IComponentData
    {
        public float Idle;
        public float Hit;
        public float Defeat;
    }
}
