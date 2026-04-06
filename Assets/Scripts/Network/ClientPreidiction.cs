using UnityEngine;
using FSM;
using Network.Player;

/// <summary>
/// 客户端预测引擎 (Client-Side Prediction + Server Reconciliation)
///
/// 核心原理：
///   本地玩家按下按键后，立即用 MovementSimulator 在本地执行物理模拟（零延迟手感）
///   同时将输入发送给服务器。服务器算出权威结果后回传。
///   客户端拿服务器结果与自己之前的预测做对比，偏差过大则回滚修正。
///
/// 使用方式：
///   1. PlayerEntity.Update() 中，本地客户端（非 Host）调用 PredictAndSend(input)
///   2. NetworkPlayer.OnSnapshotChanged 中，本地玩家调用 OnServerStateReceived(serverState, serverTick)
///
/// 前置条件：
///   - 本地客户端的 CharacterController 需要启用（用于预测碰撞检测）
///   - 服务器快照需要携带 lastProcessedTick（对应客户端发送的 TickInput.tick）
/// </summary>
public class ClientPrediction : MonoBehaviour
{
    // ====== 配置 ======
    [Header("回滚配置")]
    [Tooltip("位置误差超过此阈值才触发回滚修正（米）")]
    public float reconcileThreshold = 0.2f;

    // ====== 环形缓冲区 ======
    // 1024 帧的历史足够覆盖约 20 秒（以 50 tick/s 计算）
    private const int BUFFER_SIZE = 1024;
    private TickInput[] _inputHistory  = new TickInput[BUFFER_SIZE];
    private MoveState[] _stateHistory  = new MoveState[BUFFER_SIZE];

    // ====== Tick 追踪 ======
    private uint _currentTick   = 0;
    private uint _lastServerTick = 0;
    private bool _initialized    = false;

    // ====== 组件引用 ======
    private PlayerEntity        _entity;
    private CharacterController _cc;

    // ====== 缓存 ======
    private MovementSimulator.Config _config;

    /// <summary>
    /// 当前客户端帧号（供外部读取，附加到网络命令中）
    /// </summary>
    public uint CurrentTick => _currentTick;


    void Awake()
    {
        _entity = GetComponent<PlayerEntity>();
        _cc     = GetComponent<CharacterController>();
    }

    // ================================================================
    //  公开接口
    // ================================================================

    /// <summary>
    /// 每帧由 PlayerEntity.Update() 调用（仅本地客户端，非 Host）
    /// 执行本地预测 → 记录历史 → 立即应用到视觉
    /// </summary>
    /// <param name="input">
    ///   由 PlayerEntity 从 InputBuffer 采集并构造好的 TickInput，
    ///   tick 字段会被本方法自动填充，外部不需要设置。
    /// </param>
    public void PredictAndSend(TickInput input)
    {
        if (!_initialized) Initialize();

        // 打上帧序号
        input.tick = _currentTick;

        int idx = (int)(_currentTick % BUFFER_SIZE);

        // 记录输入到历史
        _inputHistory[idx] = input;

        // 获取上一帧的预测状态作为起点
        MoveState prevState;
        if (_currentTick > 0)
        {
            int prevIdx = (int)((_currentTick - 1) % BUFFER_SIZE);
            prevState = _stateHistory[prevIdx];
            // 用 transform 的真实位置纠正（CC.Move 碰到墙壁后的实际位置可能与纯计算不同）
            prevState.position = transform.position;
        }
        else
        {
            prevState = SnapshotCurrentState();
        }

        // 执行预测（和服务器调用同一个纯函数）
        _config = BuildConfig();
        // 使用固定时间步长，确保与服务器完全一致
        MoveState predicted = MovementSimulator.Simulate(
            prevState, input, MovementSimulator.FIXED_TIMESTEP, _config, GroundCheck
        );

        // 立即应用到角色
        ApplyState(predicted, updateVisuals: true);
        predicted.position = transform.position; //以cc移动后的真实坐标为准

        //保存预测结果到历史
        _stateHistory[idx] = predicted;

        _currentTick++;
    }

    /// <summary>
    /// 收到服务器权威状态时调用。
    /// 将服务器结果与本地预测对比，偏差过大则回滚+重播。
    /// </summary>
    /// <param name="serverState">服务器计算的权威 MoveState</param>
    /// <param name="serverTick">服务器处理的是客户端哪一帧的输入</param>
    public void OnServerStateReceived(MoveState serverState, uint serverTick)
    {
        if (!_initialized) return;

        // 防御：忽略还没有预测到的未来帧
        if (serverTick >= _currentTick) return;

        // 防御：忽略过旧的或重复的帧（网络乱序）
        if (_lastServerTick > 0 && serverTick <= _lastServerTick) return;
        _lastServerTick = serverTick;

        // ① 找到该 tick 对应的本地预测
        int idx = (int)(serverTick % BUFFER_SIZE);
        MoveState predicted = _stateHistory[idx];

        // ② 对比位置误差
        // float posError = Vector3.Distance(predicted.position, serverState.position);
        Vector2 predXZ = new Vector2(predicted.position.x, predicted.position.z);
        Vector2 serverXZ = new Vector2(serverState.position.x, serverState.position.z);
        float posError = Vector2.Distance(predXZ, serverXZ);
        
        Vector3 diff = predicted.position - serverState.position;

        if (posError < reconcileThreshold)
        {
            // 预测准确，什么都不做（大多数帧会走到这里）
            return;
        }

        // ========= ③ 回滚 + 重播 =========
        Debug.Log($"[Reconcile] tick={serverTick}, error={posError:F3}m, 回滚修正");

        // 3a. 用服务器权威状态覆盖该 tick 的历史
        _stateHistory[idx] = serverState;

        // 3b. 从 serverTick+1 开始，用保存的输入重新模拟到当前帧
        //     这个循环不触发任何视觉/动画更新，纯数值计算
        _config = BuildConfig();
        MoveState replayState = serverState;

        for (uint t = serverTick + 1; t < _currentTick; t++)
        {
            int tIdx = (int)(t % BUFFER_SIZE);
            TickInput historicInput = _inputHistory[tIdx];

            replayState = MovementSimulator.Simulate(
                replayState, historicInput, MovementSimulator.FIXED_TIMESTEP, _config, GroundCheck
            );

            // 覆盖历史（后续帧的预测也被连锁修正了）
            _stateHistory[tIdx] = replayState;
        }

        // 3c. 把最终修正后的状态应用到角色
        ApplyState(replayState, updateVisuals: true);
    }


    // ================================================================
    //  内部方法
    // ================================================================

    /// <summary>
    /// 初始化：记录初始状态，重置帧计数
    /// </summary>
    private void Initialize()
    {
        _config = BuildConfig();
        _stateHistory[0] = SnapshotCurrentState();
        _currentTick    = 0;
        _lastServerTick = 0;
        _initialized    = true;
    }

    /// <summary>
    /// 将 MoveState 应用到角色的物理和视觉
    /// </summary>
    /// <param name="state">要应用的状态</param>
    /// <param name="updateVisuals">是否驱动 FSM 和动画（回滚中间帧传 false）</param>
    private void ApplyState(MoveState state, bool updateVisuals)
    {
        // ---- 位移 ----
        // 通过 CharacterController.Move 执行，这样碰撞检测仍然生效
        if (_cc != null && _cc.enabled)
        {
            Vector3 delta = state.position - transform.position;
            _cc.Move(delta);
        }
        else
        {
            // CC 未启用的降级处理（首帧或特殊情况）
            transform.position = state.position;
        }

        // ---- 旋转 ----
        transform.rotation = Quaternion.Euler(0f, state.yaw, 0f);

        // ---- 同步物理数据回 Entity（供 FSM 状态和外部系统读取）----
        _entity.VerticalVelocity  = state.verticalVelocity;
        _entity.Momentum          = state.momentum;
        _entity.isAir             = state.isAir;
        _entity.rotationVelocity  = state.rotationVelocity;

        // ---- 更新 FSM 状态（如果模拟器判定状态变了）----
        if (state.fsmState != _entity.StateMachine.CurrentStateType)
        {
            _entity.StateMachine.ChangeState(state.fsmState);
        }

        // ---- 驱动动画 ----
        // 只在最终帧做视觉更新；回滚中间帧不触发动画，避免闪烁
        if (updateVisuals)
        {
            _entity.StateMachine.currentState?.OnUpdate();
        }
    }

    /// <summary>
    /// 从 Entity 的当前实际状态构建 MoveState 快照
    /// </summary>
    private MoveState SnapshotCurrentState()
    {
        return new MoveState
        {
            position          = transform.position,
            verticalVelocity  = _entity.VerticalVelocity,
            momentum          = _entity.Momentum,
            fsmState          = _entity.StateMachine.CurrentStateType,
            isGrounded        = _entity.CheckIsGrounded(transform.position),
            isAir             = _entity.isAir,
            yaw               = transform.eulerAngles.y,
            rotationVelocity  = _entity.rotationVelocity
        };
    }

    /// <summary>
    /// 地面检测委托，传给 MovementSimulator.Simulate()
    /// 复用 PlayerEntity 的 SphereCast 逻辑，保证双端一致
    /// </summary>
    private bool GroundCheck(Vector3 position)
    {
        return _entity.CheckIsGrounded(position);
    }

    /// <summary>
    /// 从 PlayerEntity 的字段构建模拟器参数
    /// 必须与服务器 RunServerLogic() 中的 Config 完全一致
    /// </summary>
    private MovementSimulator.Config BuildConfig()
    {
        return new MovementSimulator.Config
        {
            moveSpeed          = _entity.MoveSpeed,
            gravity            = _entity.Gravity,
            TerminalVelocity   = _entity.TerminalVelocity,
            JumpHeight         = _entity.JumpHeight,
            walkSpeedLimit     = 0.7f,
            rotationSmoothTime = _entity.RotationSmoothTime
        };
    }
}
