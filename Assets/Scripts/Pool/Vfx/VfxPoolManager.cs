using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Unity 6 官方对象池封装：
/// - 按 prefab（GameObject引用）分池
/// - 懒加载创建池（第一次 Spawn 时才建）
/// - 可选预热（热点特效）
/// - maxSize 防止无限膨胀
/// </summary>
public class VfxPoolManager : MonoBehaviour
{
    [Serializable]
    public class PoolConfig
    {
        public GameObject prefab;
        [Min(0)] public int prewarmCount = 0;
        [Min(1)] public int maxSize = 128;
        [Min(0)] public int defaultCapacity = 0;
    }

    [Header("Pool Root (inactive instances will be parented here)")]
    [SerializeField] private Transform poolRoot;

    [Header("Optional configs for hot prefabs (others are lazy-created)")]
    [SerializeField] private List<PoolConfig> hotConfigs = new();

    [Header("Defaults for prefabs not in hotConfigs")]
    [SerializeField, Min(1)] private int defaultMaxSize = 128;
    [SerializeField, Min(0)] private int defaultCapacity = 0;

    // Key = prefab reference (recommended, stable, rename-safe)
    private readonly Dictionary<GameObject, ObjectPool<PooledVfx>> _pools = new();
    private readonly Dictionary<GameObject, PoolConfig> _configMap = new();


    //单例池
    public static VfxPoolManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject); // 需要跨场景就开


        if (poolRoot == null)
        {
            // 自动创建 root
            var rootGo = new GameObject("[VfxPoolRoot]");
            rootGo.transform.SetParent(transform, false);
            poolRoot = rootGo.transform;
        }

        // 建配置索引（只给热点特效配置，其他走默认）
        _configMap.Clear();
        foreach (var cfg in hotConfigs)
        {
            if (cfg == null || cfg.prefab == null) continue;
            _configMap[cfg.prefab] = cfg;
        }

        // 预热热点池
        foreach (var cfg in hotConfigs)
        {
            if (cfg == null || cfg.prefab == null) continue;
            var pool = GetOrCreatePool(cfg.prefab);
            Prewarm(pool, cfg.prewarmCount);
        }
    }

    /// <summary>
    /// 生成一个 VFX（位置/旋转/父节点由调用方决定）。
    /// 回收时机由 PooledVfx 自己决定（lifetime 或粒子播完等）。
    /// </summary>
    public PooledVfx Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (prefab == null)
        {
            Debug.LogWarning("[VfxPoolManager] Spawn called with null prefab.");
            return null;
        }

        var pool = GetOrCreatePool(prefab);
        var vfx = pool.Get();

        // 位置/旋转/父节点：由 manager 设置（而不是写死在 PooledVfx 里）
        if (parent != null)
            vfx.transform.SetParent(parent, worldPositionStays: true);

        vfx.transform.SetPositionAndRotation(position, rotation);
        return vfx;
    }

    /// <summary>
    /// 手动回收（通常不需要直接调用；更推荐 vfx.ReturnToPool()）。
    /// </summary>
    public void Despawn(PooledVfx instance)
    {
        if (instance == null) return;
        instance.ReturnToPool(); // 让实例按绑定池回收（防归还错池）
    }

    /// <summary>
    /// 手动预热某个 prefab（例如进战斗/进Boss房前 Warmup 一次）。
    /// </summary>
    public void Warmup(GameObject prefab, int count)
    {
        if (prefab == null || count <= 0) return;
        var pool = GetOrCreatePool(prefab);
        Prewarm(pool, count);
    }

    /// <summary>
    /// 方便调试：返回某个 prefab 的池里闲置数量。
    /// </summary>
    public int GetInactiveCount(GameObject prefab)
    {
        if (prefab == null) return 0;
        return _pools.TryGetValue(prefab, out var pool) ? pool.CountInactive : 0;
    }

    private ObjectPool<PooledVfx> GetOrCreatePool(GameObject prefab)
    {
        if (_pools.TryGetValue(prefab, out var existing))
            return existing;

        // 读取配置（热点用自定义；否则用默认）
        var hasCfg = _configMap.TryGetValue(prefab, out var cfg);
        var maxSize = hasCfg ? Mathf.Max(1, cfg.maxSize) : defaultMaxSize;
        var cap = hasCfg ? Mathf.Max(0, cfg.defaultCapacity) : defaultCapacity;

        ObjectPool<PooledVfx> pool = null;

        pool = new ObjectPool<PooledVfx>(
            createFunc: () =>
            {
                var go = Instantiate(prefab, poolRoot);
                go.SetActive(false);

                var vfx = go.GetComponent<PooledVfx>();
                if (vfx == null)
                {
                    Debug.LogError($"[VfxPoolManager] Prefab '{prefab.name}' has no PooledVfx component.");
                    Destroy(go);
                    return null;
                }

                vfx.BindPool(pool); // 关键：实例知道自己属于哪个池
                return vfx;
            },
            actionOnGet: vfx =>
            {
                // createFunc 失败会返回 null，这里做一次保护
                if (vfx == null) return;
                vfx.gameObject.SetActive(true);
                vfx.OnGetFromPool(); // 重置：trail/particle/anim 等
            },
            actionOnRelease: vfx =>
            {
                if (vfx == null) return;
                vfx.OnReleaseToPool(); // 清理：Stop/Clear 等
                vfx.gameObject.SetActive(false);

                // 归还后统一塞回 root，层级干净
                vfx.transform.SetParent(poolRoot, false);
            },
            actionOnDestroy: vfx =>
            {
                if (vfx != null) Destroy(vfx.gameObject);
            },
            collectionCheck: true,  // 开发期开着：防重复 Release
            defaultCapacity: cap,
            maxSize: maxSize
        );

        _pools.Add(prefab, pool);
        return pool;
    }

    private static void Prewarm(IObjectPool<PooledVfx> pool, int count)
    {
        if (pool == null || count <= 0) return;

        // 注意：预热的正确姿势是 Get -> Release，让对象进入 inactive 队列
        var temp = new List<PooledVfx>(count);
        for (int i = 0; i < count; i++)
        {
            var vfx = pool.Get();
            if (vfx != null) temp.Add(vfx);
        }

        for (int i = 0; i < temp.Count; i++)
            pool.Release(temp[i]);
    }
}