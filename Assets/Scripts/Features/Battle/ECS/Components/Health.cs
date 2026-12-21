using Unity.Entities;

namespace Features.Battle.ECS.Components
{
    public struct Health : IComponentData
    {
        public int Current;
        public int Max;
    }
}