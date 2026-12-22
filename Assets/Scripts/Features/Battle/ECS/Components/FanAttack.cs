using Unity.Entities;
using Unity.Mathematics;

namespace Features.Battle.ECS.Components
{
    // 每发保存独立的枪口快照。表现与碰撞共用此时间轴。
    [InternalBufferCapacity(4)]
    public struct FanAttack : IBufferElementData
    {
        public float3 Origin;
        public float3 Direction;
        public float Range, Angle, CosHalfAngle, Elapsed;
        public int Damage;

        // 与 LabFan.shader 的前沿一致。左开右闭避免同一发重复结算。
        public float Radius(float t) => math.min(Range, 9f * t + 68f * t * t);

        public bool Sweeps(float3 point, float previousSquared, float nextSquared)
        {
            float2 delta = point.xz - Origin.xz;
            float d2 = math.lengthsq(delta);
            if (d2 <= previousSquared || d2 > nextSquared) return false;
            float projection = math.dot(delta, Direction.xz);
            return projection >= 0f && projection * projection + 1e-6f >= d2 * CosHalfAngle * CosHalfAngle;
        }
    }

    public struct BattleProgress : IComponentData
    {
        public int Defeated;
        public float Speed;
    }

    [InternalBufferCapacity(16)]
    public struct HitFeedback : IBufferElementData
    {
        public float3 Position;
        public int Damage;
        public bool Fatal;
    }
}
