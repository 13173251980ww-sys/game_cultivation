using Features.Battle.ECS.Components;
using Features.Battle.VAT;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace Features.Battle.ECS.Bootstrap
{
    public sealed class EnemyBootstrap : MonoBehaviour
    {
        [SerializeField] private VATInstancedRenderer vatRenderer;
        [SerializeField, Min(1)] private int initialHealth = 100;

        private World world;
        private EntityManager manager;
        private NativeArray<Entity> enemies;
        private Entity session;
        public int Count => enemies.IsCreated ? enemies.Length : 0;
        public VATInstancedRenderer Formation => vatRenderer;
        public int Defeated => manager.GetComponentData<BattleProgress>(session).Defeated;
        public DynamicBuffer<FanAttack> Shots => manager.GetBuffer<FanAttack>(session);
        public DynamicBuffer<HitFeedback> Hits => manager.GetBuffer<HitFeedback>(session);
        public float HealthFraction(int index) =>
            (float)manager.GetComponentData<Health>(enemies[index]).Current / initialHealth;

        public void BeginWave(int wave)
        {
            Release();
            vatRenderer.SetWave(wave);
            world = World.DefaultGameObjectInjectionWorld;
            manager = world.EntityManager;
            session = manager.CreateSingleton(vatRenderer.AnimationDurations);
            manager.AddComponentData(session, new BattleProgress { Speed = 1f });
            manager.AddBuffer<FanAttack>(session);
            manager.AddBuffer<HitFeedback>(session);

            var archetype = manager.CreateArchetype(typeof(EnemyTag), typeof(EnemyId),
                typeof(EnemyPosition), typeof(Health), typeof(Damage), typeof(DeadTag), typeof(EnemyAnimation));
            enemies = manager.CreateEntity(archetype, vatRenderer.InstanceCount, Allocator.Persistent);
            for (int i = 0; i < enemies.Length; i++)
            {
                Entity enemy = enemies[i];
                manager.SetComponentData(enemy, new EnemyId { Value = i });
                manager.SetComponentData(enemy, new EnemyPosition { Value = vatRenderer.GetInstancePosition(i) });
                manager.SetComponentData(enemy, new Health { Current = initialHealth, Max = initialHealth });
                manager.SetComponentEnabled<DeadTag>(enemy, false);
            }
        }

        public void SetSpeed(float speed)
        {
            var progress = manager.GetComponentData<BattleProgress>(session);
            if (progress.Speed == speed) return;
            progress.Speed = speed;
            manager.SetComponentData(session, progress);
        }

        public bool TryFindTarget(Vector3 origin, out Vector3 target)
        {
            target = default;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < Count; i++)
            {
                Vector3 point = vatRenderer.GetInstancePosition(i);
                float distance = (point - origin).sqrMagnitude;
                if (distance >= closest || manager.IsComponentEnabled<DeadTag>(enemies[i])) continue;
                target = point;
                closest = distance;
            }
            return !float.IsInfinity(closest);
        }

        private void OnDestroy() => Release();

        private void Release()
        {
            if (world != null && world.IsCreated)
            {
                if (enemies.IsCreated) manager.DestroyEntity(enemies);
                if (manager.Exists(session)) manager.DestroyEntity(session);
            }
            if (enemies.IsCreated) enemies.Dispose();
            session = Entity.Null;
        }
    }
}
