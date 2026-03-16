using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Pool;

public sealed class PooledSfx : MonoBehaviour
{
    public enum ReturnMode
    {
        Manual = 0,
        ByClipEnd = 1,     // 等 AudioSource 播完
        ByLifetime = 2     // 按时间回收（极少用）
    }

    [Header("Default Settings (can be overridden per play)")]
    [SerializeField] private ReturnMode returnMode = ReturnMode.ByClipEnd;

    [Tooltip("2D=0, 3D=1")]
    [Range(0f, 1f)]
    [SerializeField] private float defaultSpatialBlend = 1f;

    [SerializeField] private float defaultMinDistance = 1f;
    [SerializeField] private float defaultMaxDistance = 20f;

    [Tooltip("默认音量（可被播放参数覆盖）")]
    [Range(0f, 1f)]
    [SerializeField] private float defaultVolume = 1f;

    [Tooltip("默认 pitch（可被播放参数覆盖）")]
    [SerializeField] private float defaultPitch = 1f;

    [SerializeField] private AudioMixerGroup defaultMixerGroup;

    private IObjectPool<PooledSfx> _pool;
    private AudioSource _src;
    private Coroutine _returnRoutine;
    private bool _released;

    private void Awake()
    {
        _src = GetComponent<AudioSource>();
        if (_src == null) _src = gameObject.AddComponent<AudioSource>();

        // 建议给池化音效统一一些“安全默认值”
        _src.playOnAwake = false;       //禁用自动播放，由对象池控制
        _src.loop = false;              //禁用循环，避免无法归还
        _src.spatialBlend = defaultSpatialBlend;    //应用Inspector设置的2d/3d
        _src.minDistance = defaultMinDistance;      //应用3d距离设置
        _src.maxDistance = defaultMaxDistance;      
        _src.volume = defaultVolume;                //应用默认音量和音调
        _src.pitch = defaultPitch;
        _src.outputAudioMixerGroup = defaultMixerGroup;    //应用混音组
    }

    public void BindPool(IObjectPool<PooledSfx> pool) => _pool = pool;

    /// <summary>
    /// 播放参数（你后续做 SO 配置表时就把这些当作 entry 的字段）
    /// </summary>
    public struct PlayParams
    {
        public AudioClip clip;
        public float volume;         // <=0 表示用默认
        public float pitch;          // <=0 表示用默认
        public float spatialBlend;   // <0 表示用默认
        public float minDistance;    // <=0 表示用默认
        public float maxDistance;    // <=0 表示用默认
        public AudioMixerGroup mixerGroup; // null 表示用默认
        public ReturnMode? modeOverride;    //可空类型，为空时表示默认
        public float lifetime;       // ByLifetime 用
    }

    // 从对象池中取出时调用
    public void OnGetFromPool()
    {
        _released = false;
        StopReturnRoutine();  //停止之前的归还协程（如果有）

        // 取出时先停掉上一次
        if (_src.isPlaying) _src.Stop();
        _src.time = 0f;

        // 清掉上次残留的 clip
        _src.clip = null;
        _src.loop = false;
    }

    //归还到对象池时调用
    public void OnReleaseToPool()
    {
        StopReturnRoutine();

        if (_src.isPlaying) _src.Stop();
        _src.time = 0f;
        _src.clip = null;
        _src.loop = false;

        //恢复默认参数，避免残留
        _src.spatialBlend = defaultSpatialBlend;
        _src.minDistance = defaultMinDistance;
        _src.maxDistance = defaultMaxDistance;
        _src.volume = defaultVolume;
        _src.pitch = defaultPitch;
        _src.outputAudioMixerGroup = defaultMixerGroup;
    }

    /// <summary>
    /// 播放入口：设置参数 + Play + 启动回收
    /// </summary>
    public void Play(in PlayParams p)  //使用in关键字，传递只读引用，避免复制开销
    {
        if (p.clip == null)
        {
            // 没有 clip 就直接回收
            ReturnToPool();
            return;
        }

        // 应用参数（带默认值兜底）
        _src.clip = p.clip;
        _src.volume = (p.volume > 0f) ? p.volume : defaultVolume;
        _src.pitch = (p.pitch > 0f) ? p.pitch : defaultPitch;

        _src.spatialBlend = (p.spatialBlend >= 0f) ? p.spatialBlend : defaultSpatialBlend;
        if (p.minDistance > 0f) _src.minDistance = p.minDistance;
        if (p.maxDistance > 0f) _src.maxDistance = p.maxDistance;

        _src.outputAudioMixerGroup = p.mixerGroup != null ? p.mixerGroup : defaultMixerGroup;

        var mode = p.modeOverride ?? returnMode;  //如果传入的回收类型为空就用默认的

        _src.Play();

        // 启动自动回收
        switch (mode)
        {
            case ReturnMode.Manual:
                break;

            case ReturnMode.ByLifetime:
                {
                    float t = p.lifetime > 0f ? p.lifetime : (p.clip.length / Mathf.Max(0.01f, _src.pitch));//长度除以播放速度
                    _returnRoutine = StartCoroutine(ReturnAfterSeconds(t));
                    break;
                }

            case ReturnMode.ByClipEnd:
            default:
                _returnRoutine = StartCoroutine(ReturnWhenClipEnds());
                break;
        }
    }

    public void ReturnToPool()
    {
        if (_released) return;
        _released = true;

        StopReturnRoutine();

        if (_pool == null)
        {
            Destroy(gameObject);
            return;
        }

        _pool.Release(this);
    }

    private IEnumerator ReturnWhenClipEnds()
    {
        // 等到 AudioSource 播完（最稳，pitch/暂停都能适配）
        while (_src != null && _src.isPlaying)
            yield return null;

        ReturnToPool();
    }

    private IEnumerator ReturnAfterSeconds(float seconds)
    {
        if (seconds <= 0f) { ReturnToPool(); yield break; }
        yield return new WaitForSeconds(seconds);
        ReturnToPool();
    }

    private void StopReturnRoutine()
    {
        if (_returnRoutine != null)
        {
            StopCoroutine(_returnRoutine);
            _returnRoutine = null;
        }
    }
}

