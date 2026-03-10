using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 挂在每个 VFX prefab 上的“池化适配器”。
/// Manager 负责：Get/Release + 设置位置旋转父节点
/// PooledVfx 负责：重置/清理 + 在合适时机 ReturnToPool()
/// </summary>
public class PooledVfx : MonoBehaviour
{
    public enum ReturnMode
    {
        Manual = 0,
        ByLifetime = 1,
        ByParticlesStopped = 2,
    }

    [Header("Return Settings")]
    [SerializeField] private ReturnMode returnMode = ReturnMode.ByParticlesStopped;

    [Tooltip("默认回收时间（秒）。Spawn时可覆盖。仅在 ByLifetime 下生效。")]
    [SerializeField] private float defaultLifetime = 0.6f;

    [Tooltip("粒子停止后延迟回收（秒）。用于更自然的余尾/音效。")]
    [SerializeField] private float particleStopDelay = 0.0f;

    [Header("Reset Settings")]
    [Tooltip("取出时是否自动播放粒子系统")]
    [SerializeField] private bool playParticlesOnGet = true;

    [Tooltip("归还时是否 Stop+Clear 粒子系统")]
    [SerializeField] private bool stopAndClearOnRelease = true;

    private IObjectPool<PooledVfx> _pool;   //所属对象池引用
    private bool _released;

    private ParticleSystem[] _particles;
    private TrailRenderer[] _trails;
    private Animator[] _animators;

    private Coroutine _returnRoutine;

    // 当前实例本次使用的 lifetime（可被 Configure 覆写）
    private float _runtimeLifetime = -1f;

    private void Awake()
    {
        // 缓存常用组件（包含子物体）
        _particles = GetComponentsInChildren<ParticleSystem>(true);
        _trails = GetComponentsInChildren<TrailRenderer>(true);
        _animators = GetComponentsInChildren<Animator>(true);
    }

    /// <summary>由 VfxPoolManager 在 createFunc 中调用，绑定所属池。</summary>
    public void BindPool(IObjectPool<PooledVfx> pool)
    {
        _pool = pool;
    }

    /// <summary>
    /// 可选：在 Spawn 后、播放前覆写本次使用参数（例如 lifetime）。
    /// </summary>
    public void Configure(float? lifetimeOverride = null, ReturnMode? modeOverride = null)
    {
        if (lifetimeOverride.HasValue)
            _runtimeLifetime = lifetimeOverride.Value;

        if (modeOverride.HasValue)
            returnMode = modeOverride.Value;
    }

    /// <summary>由 Manager 的 actionOnGet 调用：重置并启动回收策略。</summary>
    public void OnGetFromPool()
    {
        _released = false;

        // 清理可能残留的协程/Invoke
        StopReturnRoutine();

        // 重置 Trail（不清会从上一次位置拉线到这一次）
        if (_trails != null)
        {
            foreach (var t in _trails)
                t.Clear();
        }

        // 重置并（可选）播放粒子
        if (_particles != null)
        {
            foreach (var ps in _particles)
            {
                // 先清干净再播，避免复用残留
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Clear(true);

                if (playParticlesOnGet)
                    ps.Play(true);
            }
        }

        // 动画：按需重置
        if (_animators != null)
        {
            foreach (var an in _animators)
            {
                if (an == null) continue;
                an.Rebind();
                an.Update(0f);
            }
        }

        // 启动回收策略
        switch (returnMode)
        {
            case ReturnMode.Manual:
                // 外部事件触发 ReturnToPool()
                break;

            case ReturnMode.ByLifetime:
                {
                    var lt = _runtimeLifetime >= 0f ? _runtimeLifetime : defaultLifetime;
                    if (lt > 0f)
                        _returnRoutine = StartCoroutine(ReturnAfterSeconds(lt));
                    break;
                }

            case ReturnMode.ByParticlesStopped:
                _returnRoutine = StartCoroutine(ReturnWhenParticlesStop());
                break;
        }
    }

    /// <summary>由 Manager 的 actionOnRelease 调用：停止、清理并取消回收策略。</summary>
    public void OnReleaseToPool()
    {
        StopReturnRoutine();

        // 归还时建议清理 runtime 覆写，避免下次沿用
        _runtimeLifetime = -1f;

        if (stopAndClearOnRelease && _particles != null)
        {
            foreach (var ps in _particles)
            {
                if (ps == null) continue;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Clear(true);
            }
        }
    }

    /// <summary>特效播完/到期/手动触发时调用。</summary>
    public void ReturnToPool()
    {
        if (_released) return;
        _released = true;

        StopReturnRoutine();

        if (_pool == null)
        {
            // 没绑定池：兜底销毁，避免悬挂对象
            Destroy(gameObject);
            return;
        }

        _pool.Release(this);
    }

    private IEnumerator ReturnAfterSeconds(float seconds)
    {
        if (seconds <= 0f)
        {
            ReturnToPool();
            yield break;
        }

        yield return new WaitForSeconds(seconds);
        ReturnToPool();
    }

    private IEnumerator ReturnWhenParticlesStop()
    {
        // 如果没有粒子系统，直接回收（否则会卡住永不回收）
        if (_particles == null || _particles.Length == 0)
        {
            ReturnToPool();
            yield break;
        }

        // 等到所有粒子都停止（包括子粒子）
        while (true)
        {
            bool anyAlive = false;

            for (int i = 0; i < _particles.Length; i++)
            {
                var ps = _particles[i];
                if (ps == null) continue;

                // true 表示检查子系统
                if (ps.IsAlive(true))
                {
                    anyAlive = true;
                    break;
                }
            }

            if (!anyAlive) break;
            yield return null;
        }

        if (particleStopDelay > 0f)
            yield return new WaitForSeconds(particleStopDelay);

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
