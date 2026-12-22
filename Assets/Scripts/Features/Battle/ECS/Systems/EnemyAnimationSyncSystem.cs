using Features.Battle.ECS.Components;
using Unity.Entities;
using UnityEngine;

namespace Features.Battle.ECS.Systems
{
    // 在伤害和死亡结算后生成本帧快照，供渲染器在 LateUpdate 中读取。
    [UpdateAfter(typeof(DamageSystem))]
    public partial class EnemyAnimationSyncSystem : SystemBase
    {
        public Vector4[] AnimationData { get; private set; }
        private EntityQuery _enemies;

        protected override void OnCreate()
        {
            _enemies = GetEntityQuery(ComponentType.ReadOnly<EnemyTag>(),
                ComponentType.ReadOnly<EnemyId>(), ComponentType.ReadOnly<EnemyAnimation>());
            RequireForUpdate(_enemies);
        }

        protected override void OnUpdate()
        {
            int count = _enemies.CalculateEntityCount();
            if (AnimationData == null || AnimationData.Length != count)
                AnimationData = new Vector4[count];

            // 死亡实体仍占用原站位。按 EnemyId 对齐矩阵，不能依赖 Chunk 遍历顺序。
            foreach (var (id, animation) in SystemAPI.Query<RefRO<EnemyId>, RefRO<EnemyAnimation>>()
                         .WithAll<EnemyTag>())
            {
                int index = id.ValueRO.Value;
                if ((uint)index >= (uint)count)
                    continue;

                ref readonly var anim = ref animation.ValueRO;
                AnimationData[index] = new Vector4((float)anim.State, anim.ElapsedTime, index, 0f);
            }
        }

        protected override void OnStopRunning()
        {
            AnimationData = null;
        }
    }
}
