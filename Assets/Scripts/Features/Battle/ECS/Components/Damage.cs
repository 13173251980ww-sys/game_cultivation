using Unity.Entities;

namespace Features.Battle.ECS.Components
{
    public struct Damage : IComponentData
    {
        public int Value;
    }
}