using Features.Battle.ECS.Components;
using Unity.Entities;
using UnityEngine;

namespace Features.Battle.ECS.Bootstrap
{
    public class EnemyBootstrap : MonoBehaviour
    {
        private EntityManager _entityManager;
        private EntityArchetype _enemyArchetype;
        
        private void Start()
        {
            //获取ECS的运行环境
            World world = World.DefaultGameObjectInjectionWorld;

            //实体管理器，用于管理当前world中的实体
            _entityManager = world.EntityManager;

            //实体原型，用于定义一个实体拥有哪些组件类型
            _enemyArchetype = _entityManager.CreateArchetype(
                typeof(EnemyTag),
                typeof(EnemyId),
                typeof(EnemyPosition),
                typeof(Health),
                typeof(Damage)
            );

            Debug.Log($"敌人原型是否有效：{_enemyArchetype.Valid}");
            Debug.Log($"每个Chunk最大容纳数量：{_enemyArchetype.ChunkCapacity}");
        }
    }
}