using UnityEngine;

public static class SfxService
{
    // Resources 路径（Resources/ 下的相对路径，不带扩展名）
    private const string CatalogPath = "Catalog/SfxCatalog";

    private static SfxCatalog _catalog;

    private static SfxCatalog Catalog
    {
        get
        {
            if (_catalog == null)
            {
                _catalog = Resources.Load<SfxCatalog>(CatalogPath);
                if (_catalog == null)
                {
                    Debug.LogError($"[SfxService] SfxCatalog not found at Resources/{CatalogPath}.asset");
                }
            }
            return _catalog;
        }
    }

    /// <summary>
    /// 播放 SFX（自动根据 catalog 的 spatialBlend 走 2D/3D）
    /// </summary>
    public static void Play(SfxEvent evt, Vector3 worldPos)
    {
        var catalog = Catalog;
        if (catalog == null) return;

        if (!catalog.TryGet(evt, out var entry)) return;

        var mgr = SfxPoolManager.Instance;
        if (mgr == null)
        {
            Debug.LogError("[SfxService] SfxPoolManager.Instance is null.");
            return;
        }

        // 随机化（避免重复“机关枪感”）
        float vol = RandomRange(entry.volumeMin, entry.volumeMax);
        float pitch = RandomRange(entry.pitchMin, entry.pitchMax);

        var p = new PooledSfx.PlayParams
        {
            clip = entry.clip,
            volume = vol,
            pitch = pitch,
            spatialBlend = entry.spatialBlend,
            minDistance = entry.minDistance,
            maxDistance = entry.maxDistance,
            mixerGroup = entry.mixerGroup,
            modeOverride = PooledSfx.ReturnMode.ByClipEnd
        };

        // spatialBlend=0 -> 2D；>0 -> 3D
        if (entry.spatialBlend <= 0f)
            mgr.Play2D(p);
        else
            mgr.Play3D(worldPos, p);
    }

    /// <summary>
    /// 2D 专用（UI 点击等）
    /// </summary>
    public static void Play2D(SfxEvent evt)
    {
        Play(evt, Vector3.zero);
    }

    /// <summary>
    /// 3D 专用（强制 3D 播放），适合你想 override 配置时
    /// </summary>
    public static void Play3D(SfxEvent evt, Vector3 worldPos)
    {
        var catalog = Catalog;
        if (catalog == null) return;

        if (!catalog.TryGet(evt, out var entry)) return;

        var mgr = SfxPoolManager.Instance;
        if (mgr == null)
        {
            Debug.LogError("[SfxService] SfxPoolManager.Instance is null.");
            return;
        }

        float vol = RandomRange(entry.volumeMin, entry.volumeMax);
        float pitch = RandomRange(entry.pitchMin, entry.pitchMax);

        var p = new PooledSfx.PlayParams
        {
            clip = entry.clip,
            volume = vol,
            pitch = pitch,
            spatialBlend = 1f, // 强制 3D
            minDistance = entry.minDistance,
            maxDistance = entry.maxDistance,
            mixerGroup = entry.mixerGroup,
            modeOverride = PooledSfx.ReturnMode.ByClipEnd
        };

        mgr.Play3D(worldPos, p);
    }

    /// <summary>
    /// 可选：你想“挂在角色/武器上跟随播放”的版本
    /// </summary>
    public static void PlayAttached(SfxEvent evt, Transform parent)
    {
        var catalog = Catalog;
        if (catalog == null) return;

        if (!catalog.TryGet(evt, out var entry)) return;

        var mgr = SfxPoolManager.Instance;
        if (mgr == null)
        {
            Debug.LogError("[SfxService] SfxPoolManager.Instance is null.");
            return;
        }

        float vol = RandomRange(entry.volumeMin, entry.volumeMax);
        float pitch = RandomRange(entry.pitchMin, entry.pitchMax);

        var p = new PooledSfx.PlayParams
        {
            clip = entry.clip,
            volume = vol,
            pitch = pitch,
            spatialBlend = Mathf.Max(entry.spatialBlend, 0.0001f), // 跟随一般当 3D
            minDistance = entry.minDistance,
            maxDistance = entry.maxDistance,
            mixerGroup = entry.mixerGroup,
            modeOverride = PooledSfx.ReturnMode.ByClipEnd
        };

        mgr.PlayAttached(parent, p);
    }

    private static float RandomRange(float min, float max)
    {
        // 避免配置没填导致返回 0
        if (min <= 0f && max <= 0f) return 1f;
        if (max < min) (min, max) = (max, min);
        if (Mathf.Approximately(min, max)) return min;
        return UnityEngine.Random.Range(min, max);
    }
}