using UnityEngine;

public static class VfsService
{
    private static VfxCatalog _catalog;

    //对_catalog进行封装，外部无法直接拿到，并且只读，设置唯一获取入口
    public static VfxCatalog Catalog
    {
        get
        {
            if (_catalog == null)
            {
                _catalog = Resources.Load<VfxCatalog>("Catalog/VfxCatalog");
                if (_catalog == null)
                    Debug.LogError("[VfxService] VfxCatalog not found at Resources/Catalog/VfxCatalog.asset");
            }
            return _catalog;
        }
    }

    //播放特效，传想要播放哪个特效，及其位置信息
    public static void Play(VfxEvent evt, Vector3 pos, Vector3 normal)
    {
        var catalog = Catalog;
        if (catalog == null) return;

        if (!catalog.TryGet(evt, out var entry)) return;


        var mgr = VfxPoolManager.Instance;
        if (mgr == null)
        {
            Debug.LogError("[VfxService] VfxPoolManager.Instance is null.");
            return;
        }

        var rot = Quaternion.LookRotation(normal.sqrMagnitude < 1e-6f ? Vector3.forward : normal);
        mgr.Spawn(entry.prefab, pos, rot);
    }

    public static void PlayTracer(VfxEvent evt,Vector3 start,Vector3 end)
    {
        var catalog = Catalog;
        if (catalog == null) return;
        if (!catalog.TryGet(evt, out var entry)) return;

        var mgr = VfxPoolManager.Instance;
        if (mgr == null)
        {
            Debug.LogError("[VfxService] VfxPoolManager.Instance is null.");
            return;
        }

        var vfx = mgr.Spawn(entry.prefab,start,Quaternion.identity);
        if(vfx == null) return;
        var tracer = vfx.GetComponent<TracerBehavior>();
        if(tracer != null)
        {
            tracer.Initialized(start,end);
        }
    }
}