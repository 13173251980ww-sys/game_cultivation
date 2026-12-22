using Features.Battle.ECS.Components;
using Features.Battle.VAT;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Features.Battle.ECS.Bootstrap
{
    public class EnemyBootstrap : MonoBehaviour
    {
        [SerializeField] private VATInstancedRenderer vatRenderer;
        [SerializeField] private int initialHealth = 100;

        private World _world;
        private NativeArray<Entity> _enemies;
        
        private EntityManager _entityManager;
        private EntityArchetype _enemyArchetype;
        
        private void Start()
        {
            if (vatRenderer == null || vatRenderer.InstanceCount == 0)
            {
                Debug.LogError("VAT 渲染器未绑定或排阵尚未初始化");
                return;
            }

            _world = World.DefaultGameObjectInjectionWorld;
            _entityManager = _world.EntityManager;

            _enemyArchetype = _entityManager.CreateArchetype(
                typeof(EnemyTag),
                typeof(EnemyId),
                typeof(EnemyPosition),
                typeof(Health),
                typeof(Damage)
            );

            // 批量创建实体
            _enemies = _entityManager.CreateEntity(
                _enemyArchetype,
                vatRenderer.InstanceCount,
                Allocator.Persistent
            );

            // 初始化敌人数据
            InitializeEnemies();

            Debug.Log($"创建敌人数量：{_enemies.Length}");
        }
        
        /// <summary>
        /// 初始化敌人数据
        /// </summary>
        private void InitializeEnemies()
        {
            for (int i = 0; i < _enemies.Length; i++)
            {
                Entity enemy = _enemies[i];

                // 获取对应的渲染位置
                Vector3 position = vatRenderer.GetInstancePosition(i);

                // 初始化敌人编号
                _entityManager.SetComponentData(enemy, new EnemyId
                {
                    Value = i
                });

                // 初始化敌人位置
                _entityManager.SetComponentData(enemy, new EnemyPosition
                {
                    Value = new float3(
                        position.x,
                        position.y,
                        position.z
                    )
                });

                // 初始化敌人血量
                _entityManager.SetComponentData(enemy, new Health
                {
                    Current = initialHealth,
                    Max = initialHealth
                });

                // 初始化伤害
                _entityManager.SetComponentData(enemy, new Damage
                {
                    Value = 0
                });
            }
        }
        
        private void OnDestroy()
        {
            if (!_enemies.IsCreated)
                return;

            if (_world != null && _world.IsCreated)
            {
                _entityManager.DestroyEntity(_enemies);
            }

            _enemies.Dispose();
        }
    }
}