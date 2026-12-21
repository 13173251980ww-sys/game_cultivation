using Unity.Entities;
using Unity.Mathematics;

namespace Features.Battle.ECS.Components
{
    public struct EnemyPosition : IComponentData
    {
        public float3 Value;
    }
}