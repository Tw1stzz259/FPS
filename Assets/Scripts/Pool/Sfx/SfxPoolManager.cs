using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 池化 AudioSource 播放器（PooledSfx）
/// - 一个 2D 池 + 一个 3D 池（最常用）
/// - Get 后设置位置（3D）/不设置（2D），然后 Play(...)，播完自动回收
/// </summary>
public class SfxPoolManager : MonoBehaviour
{
    public static SfxPoolManager Instance { get; private set; }

    [Header("Pool Roots")]
    [SerializeField] private Transform sfxRoot2D;
    [SerializeField] private Transform sfxRoot3D;

    [Header("Prefab (must have PooledSfx + AudioSource)")]
    [SerializeField] private PooledSfx pooledSfxPrefab;

    [Header("Pool Settings")]
    [SerializeField, Min(0)] private int prewarm2D = 8;
    [SerializeField, Min(0)] private int prewarm3D = 16;

    [SerializeField, Min(1)] private int maxSize2D = 32;
    [SerializeField, Min(1)] private int maxSize3D = 64;

    [SerializeField, Min(0)] private int defaultCapacity2D = 0;
    [SerializeField, Min(0)] private int defaultCapacity3D = 0;

    private ObjectPool<PooledSfx> _pool2D;
    private ObjectPool<PooledSfx> _pool3D;

    private void Awake()
    {
        // 单例
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // 自动创建 Root，避免忘记拖引用
        if (sfxRoot2D == null)
        {
            var go = new GameObject("[SfxPoolRoot-2D]");
            go.transform.SetParent(transform, false);
            sfxRoot2D = go.transform;
        }
        if (sfxRoot3D == null)
        {
            var go = new GameObject("[SfxPoolRoot-3D]");
            go.transform.SetParent(transform, false);
            sfxRoot3D = go.transform;
        }

        if (pooledSfxPrefab == null)
        {
            Debug.LogError("[SfxPoolManager] pooledSfxPrefab is null. Please assign a prefab with PooledSfx.");
            enabled = false;
            return;
        }

        // 创建 2D/3D 两个池
        _pool2D = CreatePool(is3D: false);
        _pool3D = CreatePool(is3D: true);

        // 预热
        Prewarm(_pool2D, prewarm2D);
        Prewarm(_pool3D, prewarm3D);
    }

    /// <summary>
    /// 播放 2D 音效（UI/系统音）
    /// </summary>
    public void Play2D(in PooledSfx.PlayParams p)
    {
        var sfx = _pool2D.Get();
        // 2D 音效通常不需要位置
        sfx.transform.SetParent(sfxRoot2D, false);
        sfx.Play(p);
    }

    /// <summary>
    /// 播放 3D 音效（命中点/爆炸点）
    /// </summary>
    public void Play3D(Vector3 worldPos, in PooledSfx.PlayParams p)
    {
        var sfx = _pool3D.Get();
        sfx.transform.SetParent(sfxRoot3D, false);
        sfx.transform.position = worldPos;
        sfx.Play(p);
    }

    /// <summary>
    /// 可选：挂到某个 Transform（例如武器/角色骨骼）作为跟随音效
    /// </summary>
    public void PlayAttached(Transform parent, in PooledSfx.PlayParams p)
    {
        if (parent == null)
        {
            Play2D(p);
            return;
        }

        var sfx = _pool3D.Get(); // 跟随一般仍按 3D 处理
        sfx.transform.SetParent(parent, false);
        sfx.transform.localPosition = Vector3.zero;
        sfx.Play(p);
    }

    public int InactiveCount2D => _pool2D?.CountInactive ?? 0;
    public int InactiveCount3D => _pool3D?.CountInactive ?? 0;

    public void Warmup2D(int count) => Prewarm(_pool2D, count);
    public void Warmup3D(int count) => Prewarm(_pool3D, count);

    private ObjectPool<PooledSfx> CreatePool(bool is3D)
    {
        var root = is3D ? sfxRoot3D : sfxRoot2D;
        var cap = is3D ? defaultCapacity3D : defaultCapacity2D;
        var max = is3D ? maxSize3D : maxSize2D;

        ObjectPool<PooledSfx> pool = null;

        pool = new ObjectPool<PooledSfx>(
            createFunc: () =>
            {
                var sfx = Instantiate(pooledSfxPrefab, root);
                sfx.gameObject.SetActive(false);

                // 让实例知道回哪个池
                sfx.BindPool(pool);

                // 设置 2D/3D 的默认空间参数
                // （也可以在 pooledSfxPrefab 上预设 defaultSpatialBlend）
                var src = sfx.GetComponent<AudioSource>();
                if (src != null)
                {
                    src.spatialBlend = is3D ? 1f : 0f;
                }

                return sfx;
            },
            actionOnGet: sfx =>
            {
                if (sfx == null) return;
                sfx.gameObject.SetActive(true);
                sfx.OnGetFromPool();
            },
            actionOnRelease: sfx =>
            {
                if (sfx == null) return;
                sfx.OnReleaseToPool();
                sfx.gameObject.SetActive(false);

                // 回到对应 root，层级干净
                sfx.transform.SetParent(root, false);
            },
            actionOnDestroy: sfx =>
            {
                if (sfx != null) Destroy(sfx.gameObject);
            },
            collectionCheck: true,
            defaultCapacity: cap,
            maxSize: max
        );

        return pool;
    }

    private static void Prewarm(IObjectPool<PooledSfx> pool, int count)
    {
        if (pool == null || count <= 0) return;

        var temp = new List<PooledSfx>(count);
        for (int i = 0; i < count; i++)
        {
            var sfx = pool.Get();
            if (sfx != null) temp.Add(sfx);
        }
        for (int i = 0; i < temp.Count; i++)
            pool.Release(temp[i]);
    }
}