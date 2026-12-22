using Features.Battle.ECS.Components;
using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

namespace Features.Battle.ECS.Systems
{
    [BurstCompile]
    public partial struct DamageSystem : ISystem
    {
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<BattleProgress>();

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var events = SystemAPI.GetSingletonBuffer<HitFeedback>();
            var progress = SystemAPI.GetSingletonRW<BattleProgress>();
            foreach (var (health, damage, animation, position, entity) in
                     SystemAPI.Query<RefRW<Health>, RefRW<Damage>, RefRW<EnemyAnimation>, RefRO<EnemyPosition>>()
                         .WithAll<EnemyTag>().WithDisabled<DeadTag>().WithEntityAccess())
            {
                int amount = damage.ValueRO.Value;
                if (amount <= 0) continue;
                damage.ValueRW.Value = 0;
                int previous = health.ValueRO.Current;
                int remaining = math.max(0, previous - amount);
                health.ValueRW.Current = remaining;
                bool fatal = remaining == 0;
                if (fatal)
                {
                    SystemAPI.SetComponentEnabled<DeadTag>(entity, true);
                    progress.ValueRW.Defeated++;
                }
                animation.ValueRW = new EnemyAnimation
                {
                    State = fatal ? EnemyAnimationState.Defeat : EnemyAnimationState.Hit
                };
                events.Add(new HitFeedback
                {
                    Position = position.ValueRO.Value,
                    Damage = previous - remaining,
                    Fatal = fatal
                });
            }
        }
    }
}
