using Features.Battle.ECS.Components;
using Unity.Burst;
using Unity.Entities;

namespace Features.Battle.ECS.Systems
{
    [BurstCompile]
    [UpdateBefore(typeof(DamageSystem))]
    public partial struct FanAttackSystem : ISystem
    {
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<BattleProgress>();

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var shots = SystemAPI.GetSingletonBuffer<FanAttack>();
            float dt = SystemAPI.Time.DeltaTime * SystemAPI.GetSingleton<BattleProgress>().Speed;
            if (dt <= 0f) return;
            for (int i = shots.Length - 1; i >= 0; --i)
            {
                var shot = shots[i];
                float previous = shot.Radius(shot.Elapsed);
                float lower = shot.Elapsed == 0f ? -1f : previous * previous;
                shot.Elapsed += dt;
                float next = shot.Radius(shot.Elapsed);
                foreach (var (position, damage) in SystemAPI.Query<RefRO<EnemyPosition>, RefRW<Damage>>()
                             .WithAll<EnemyTag>().WithDisabled<DeadTag>())
                {
                    if (shot.Sweeps(position.ValueRO.Value, lower, next * next))
                        damage.ValueRW.Value += shot.Damage;
                }
                if (next >= shot.Range) shots.RemoveAtSwapBack(i);
                else shots[i] = shot;
            }
        }
    }
}
