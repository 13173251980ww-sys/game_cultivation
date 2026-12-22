using Features.Battle.ECS.Components;
using Unity.Entities;
using Unity.Mathematics;

namespace Features.Battle.ECS.Systems
{
    [UpdateBefore(typeof(DamageSystem))]
    public partial struct EnemyAnimationSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<BattleProgress>();
            state.RequireForUpdate<EnemyAnimationDurations>();
        }

        public void OnUpdate(ref SystemState state)
        {
            float deltaTime = SystemAPI.Time.DeltaTime * SystemAPI.GetSingleton<BattleProgress>().Speed;
            var durations = SystemAPI.GetSingleton<EnemyAnimationDurations>();

            foreach (var animation in
                     SystemAPI.Query<RefRW<EnemyAnimation>>()
                         .WithAll<EnemyTag>())
            {
                if (animation.ValueRO.State == EnemyAnimationState.Defeat &&
                    animation.ValueRO.ElapsedTime >= durations.Defeat)
                    continue;

                ref EnemyAnimation anim = ref animation.ValueRW;
                anim.ElapsedTime += deltaTime;

                switch (anim.State)
                {
                    case EnemyAnimationState.Idle:
                        anim.ElapsedTime %= durations.Idle;
                        break;

                    case EnemyAnimationState.Hit:
                        if (anim.ElapsedTime >= durations.Hit)
                        {
                            anim.State = EnemyAnimationState.Idle;
                            anim.ElapsedTime = 0f;
                        }
                        break;

                    case EnemyAnimationState.Defeat:
                        anim.ElapsedTime = math.min(anim.ElapsedTime, durations.Defeat);
                        break;
                }
            }
        }
    }
}
