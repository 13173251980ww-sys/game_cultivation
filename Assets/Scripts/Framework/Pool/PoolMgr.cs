using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 单个对象池的数据。
/// 闲置对象按栈复用，活跃对象按获取顺序排列。
/// </summary>
public class PoolData
{
    // 该对象池的名称
    private string Name;
    
    // 层级面板中用于存放同类对象的父节点
    private GameObject _rootObj;
    
    // 保存已经归还、等待复用的对象
    private readonly Stack<GameObject> _dataStack = new();
    private readonly LinkedList<GameObject> _activeList = new();
    private readonly int _maxCount = 100;
    
    public PoolData(string name)
    {
        Name = name;
    }
    
    /// <summary>
    /// 将对象压入栈，并挂载到该类对象的父节点下。
    /// </summary>
    public void Push(GameObject obj, GameObject poolObj)
    {
        // 先移出活跃链表，避免重复归还或 OnDisable 再次触发归还。
        if (!_activeList.Remove(obj)) return;

        Deactivate(obj);
        // 首次归还此类对象时，创建对应的分类节点
        if (_rootObj == null)
        {
            _rootObj = new GameObject(Name);
            _rootObj.transform.SetParent(poolObj.transform);
        }

        obj.transform.SetParent(_rootObj.transform);
        _dataStack.Push(obj);
    }

    private static void Deactivate(GameObject obj)
    {
        // PoolObj 在 OnEnable 中会重新安排 3 秒后的归还。
        if (obj.TryGetComponent<PoolObj>(out var timer))
            timer.CancelInvoke(nameof(PoolObj.PushDelay));
        obj.SetActive(false);
    }

    /// <summary>
    /// 达到上限时直接复用最早取出的对象，否则优先使用闲置对象。
    /// </summary>
    public GameObject Pop(GameObject prefab = null)
    {
        GameObject obj = null;
        if (_activeList.Count >= _maxCount)
        {
            var oldest = _activeList.First;
            _activeList.RemoveFirst();
            obj = oldest.Value;
            if (obj)
            {
                Deactivate(obj);
                _activeList.AddLast(oldest);
            }
        }

        if (!obj)
        {
            // 跨场景时，先前取出的对象可能已随场景销毁。
            while (!obj && _dataStack.Count > 0)
                obj = _dataStack.Pop();

            if (!obj)
            {
                obj = GameObject.Instantiate(prefab ? prefab : Resources.Load<GameObject>(Name));
                obj.name = Name;
            }
            _activeList.AddLast(obj);
        }

        obj.transform.SetParent(null);
        obj.SetActive(true);
        return obj;
    }
    
    /// <summary>
    /// 获取当前池中可复用对象的数量。
    /// </summary>
    public int Count()
    {
        return _dataStack.Count;
    }
}

/// <summary>
/// 对象池管理器。
/// 按名称管理不同类型的对象，提供对象的获取、归还和清理。
/// </summary>
public class PoolMgr : BaseMgr<PoolMgr>
{
    [UnityEngine.Scripting.Preserve]
    private PoolMgr(){}
    
    // 所有分类对象池的根节点
    private GameObject _poolObj;
    
    // 以对象名称为键，保存对应的对象池数据
    private Dictionary<string,PoolData> _poolDic = new Dictionary<string,PoolData>();
    
    /// <summary>
    /// 将对象归还到对应的对象池，并将其设为未激活。
    /// </summary>
    public void PushObj(GameObject obj)
    {
        if (!obj || !_poolDic.TryGetValue(obj.name, out var pool)) return;

        // 首次归还对象时创建根节点，并在场景切换时保留
        if (_poolObj == null)
        {
            _poolObj = new GameObject("Pool");
            GameObject.DontDestroyOnLoad(_poolObj);
        }
        
        pool.Push(obj, _poolObj);
    }
    
    /// <summary>
    /// 根据名称获取对象。
    /// 第一次获取就建立分类池，记录每个活跃对象。
    /// </summary>
    public GameObject GetObj(string name) => GetObj(name, null);

    // 场景已绑定预制体时直接使用该引用，池中有闲置对象时仍优先复用。
    public GameObject GetObj(string name, GameObject prefab)
    {
        if (!_poolDic.TryGetValue(name, out var pool))
        {
            pool = new PoolData(name);
            _poolDic.Add(name, pool);
        }
        return pool.Pop(prefab);
    }
    
    /// <summary>
    /// 销毁对象池根节点，并清除所有池数据。
    /// </summary>
    public void Clear()
    {
        if (_poolObj != null)
        {
            GameObject.Destroy(_poolObj);
            _poolObj = null;
        }
        
        _poolDic.Clear();
    }
}
