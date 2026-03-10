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
public class BulletPool : MonoBehaviour
{
    [Serializable]
    public class PoolConfig
    {
        public GameObject prefab;
        [Min(0)] public int prewarmCount = 0;
        [Min(1)] public int maxSize = 128;
        [Min(0)] public int DefaultCapacity = 0;
    }

    [Header("Pool Root(池对象的实例会挂在这下面)")]
    [SerializeField] private Transform poolRoot;

    [Header("可选为热点特效提前预热，其他的特效使用懒加载")]
    [SerializeField] private List<PoolConfig> hotConfigs = new();

    [Header("其他特效的配置，使用懒加载")]
    [SerializeField,Min(1)] private int defaultMaxSize = 128;
    [SerializeField,Min(1)] private int defaultCapacity = 0;

    //使用字典按预设体将对象池分类
    private readonly Dictionary<GameObject, ObjectPool<PooledBullet>> pools = new();
    private readonly Dictionary<GameObject,PoolConfig> _configMap = new();

    //单例池
    public static BulletPool Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);//池对象不随场景切换销毁

        if(poolRoot == null)
        {
            //自动创建root
            var rootGO = new GameObject("[BulletPoolRoot]");
            rootGO.transform.SetParent(transform,false);            
        }

        //建配置索引（只给热点特效配置，其他走默认）
        _configMap.Clear();
        foreach(var cfg in hotConfigs)
        {
            if(cfg == null || cfg.prefab == null) continue;
            _configMap[cfg.prefab] = cfg;
        }

        //预热热点池
        foreach(var cfg in hotConfigs)
        {
            if(cfg == null || cfg.prefab == null) continue;
            // var pool = GetOrCreate(cfg.prefab);
            // Prewarm(pool,cfg.prewarmCount);
        }
    }

    void Start()
    {
        
    }

    
    void Update()
    {
        
    }
}
