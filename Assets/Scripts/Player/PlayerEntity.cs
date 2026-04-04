using System;
using Mirror;
using FSM;
using Network.Player;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerEntity : StateEntity<EPlayerState>
{
    [Header("调试")]
    public bool offlineMode = false; 
    // --- 核心物理/视觉组件 ---
    private CharacterController _controller;
    private Animator _animator;
    private PlayerInputBuffer _input;
    private Transform _camera;
    public Transform visualContainer;   //模型容器
    public PlayerHealth _playerHealth;   //玩家生命值脚本
    public PlayerWeapon _playerWeapon;  //玩家武器脚本

    // --- 物理设置 ---
    public float Gravity = -15f;            //重力常数
    public float TerminalVelocity = -50f;   //最大下落速度
    public float JumpHeight = 1.5f; //最大跳跃高度

    public LayerMask groundLayer; // 地面层级，用于落地检测

    // --- 状态系统共享运算数据 ---
    [HideInInspector] public float VerticalVelocity;    //当前垂直速度y
    [HideInInspector] public Vector3 Momentum;     //当前水平观星动量(x,z)

    // --- 公开属性 (供状态机读取) ---
    public CharacterController Controller => _controller;
    public Animator Animator => _animator;
    public PlayerInputBuffer InputBuffer => _input;
    public Transform CameraTransform => _camera;

    // --- 玩家属性 (由状态机修改) ---
    [Header("Movement Settings")]
    public float MoveSpeed = 5f;
    public float SprintSpeed = 8f;
    private float targetX = 1.0f;
    public bool IsDead = false;
    public bool isAir = false;
    public bool isPaperMode = false; // 用于记录当前是否确实处于弦化状态

    [Header("Camera Settings (TPS)")]
    public Transform CameraRoot;       // 刚才建的空物体锚点
    public float MouseSensitivity = 0.5f; // 鼠标灵敏度
    private float _cameraPitch;         // 上下旋转 (X轴)
    private float _cameraYaw;           // 左右旋转 (Y轴)

    [Header("IK Settings")]
    public Rig RigsAim;
    public LayerMask AimMask; // 射线检测的层级，确保只检测到可瞄准的物体
    public Transform AimTarget; // 瞄准目标位置
    private float targetAimWeight = 0f; // 瞄准Rig的目标权重
    private float currentAimWeight = 0f; // 瞄准Rig的当前权重

    [Header("武器参数")]
    public float fireRate = 0.1f; // 连发模式下的开火间隔
    public WeaponController currentWeapon; // 当前武器
    private float nextFireTime = 0f; // 下次允许开火的时间点

    //武器设计模式枚举
    public enum FireMode {SemiAuto,FullAuto}
    public FireMode currentFireMode = FireMode.FullAuto; // 当前武器的射击模式

    // ========== 网络同步相关 ==========
    //网络组件
    public NetworkPlayer networkPlayer;
    //网络同步数据
    [HideInInspector] public float NetworkCameraYaw;    //服务器收到的相机Yaw角
    [HideInInspector] public Vector3 ServerAimPos;  //服务器收到的相机Pitch角
    [HideInInspector] public Vector3 ServerAimDir;   //服务器收到的瞄准方向（世界坐标）

    // --- 客户端插值目标 ---
    private Vector3 _targetPosition;
    private float _positionLerpSpeed = 15f;

    // --- 初始化注册所有状态 ---
    protected override void InitEntity()
    {
        base.InitEntity(); // 调用父类初始化
        
        #region 状态机注册所有状态
        StateMachine.AddState(EPlayerState.IdleState, new PlayerIdleState(this));
        StateMachine.AddState(EPlayerState.MoveState, new PlayerMoveState(this));
        StateMachine.AddState(EPlayerState.AirState,new PlayerAirState(this));
        StateMachine.AddState(EPlayerState.FallenState,new PlayerFallenState(this,groundLayer));
        StateMachine.AddState(EPlayerState.LandState,new PlayerLandState(this));
        #endregion
        
        // 设置初始状态
        StateMachine.ChangeState(EPlayerState.IdleState);
    }

    void Awake()
    {
        // 隐藏鼠标
        Cursor.visible = false;

        // 锁定鼠标到屏幕中心
        Cursor.lockState = CursorLockMode.Locked;

        networkPlayer = GetComponent<NetworkPlayer>();
        _controller = GetComponent<CharacterController>();
        _animator = GetComponentInChildren<Animator>();
        _input = GetComponent<PlayerInputBuffer>();
        _playerHealth = GetComponent<PlayerHealth>();
        
        _camera = GetComponentInChildren<Camera>(true)?.transform;
        
        _playerWeapon = GetComponent<PlayerWeapon>();

        enableStateMachineUpdate = false;

    // ===== 新增：离线模式初始化 =====
    if (offlineMode)
    {
        if (_input != null) _input.enabled = true;
        if (GetComponent<PlayerInput>() != null) GetComponent<PlayerInput>().enabled = true;
        GetComponentInChildren<Camera>()?.gameObject.SetActive(true);
    }
    }

    void Start()
    {
        InitEntity();
    }


    void Update()
    {   
        if(IsDead) return;

        if (offlineMode || (networkPlayer != null && networkPlayer.isServer))
        {
            // ====== 服务器：运行完整逻辑 ======
            RunServerLogic();
        }
        else
        {
            // ====== 客户端：纯插值显示 ======
            RunClientVisual();
        }
        
        // 所有端都更新 IK 和瞄准
        UpdateRiggingAndRotation();
        UpdateAimTarget();         
    }
    #region 服务端逻辑
    void RunServerLogic()
    {
        StateMachine.Update();

       // Host 本地玩家：读取输入
        if (networkPlayer.isLocalPlayer)
        {
            NetworkCameraYaw = _camera != null ? _camera.eulerAngles.y : 0f;
            networkPlayer.syncCameraYaw = NetworkCameraYaw;
            ServerAimPos = _camera != null ? _camera.position : transform.position;
            ServerAimDir = _camera != null ? _camera.forward : transform.forward;
            networkPlayer.syncAimPos = ServerAimPos;
            networkPlayer.syncAimDir = ServerAimDir;
        }

         bool isGrounded = CheckIsGrounded();

         // 调试
        // Debug.Log($"[Server] State={StateMachine.CurrentStateType}, " +
        //       $"isGrounded={isGrounded}, " +
        //       $"CC_isGrounded={_controller.isGrounded}");

        // 打包并同步状态快照
        var snapshot = new PlayerStateSnapshot
        {
            position = transform.position,
            verticalVelocity = VerticalVelocity,
            state = StateMachine.CurrentStateType,
            axisX = _animator.GetFloat("AxisX"),
            axisY = _animator.GetFloat("AxisY"),
            isGrounded = isGrounded, 
            cameraYaw = NetworkCameraYaw
        };
        
        networkPlayer.syncSnapshot = snapshot;
        
        // 处理武器
        HandleWeaponInput(); 
    }
#endregion


    #region 客户端视觉
    void RunClientVisual()
    {
        // 本地玩家：发送输入
        if (networkPlayer.isLocalPlayer)
        {
            networkPlayer.CmdSendInput(
                _input.moveInput,
                _camera != null ? _camera.eulerAngles.y : 0f,
                _input.jumpPressed,
                _input.firePressed,
                _input.fireHeld,
                _input.fireReleased,
                _camera != null ? _camera.position : transform.position,
                _camera != null ? _camera.forward : transform.forward
            );

            _input.jumpPressed = false;
            _input.firePressed = false;
            _input.fireReleased = false;
            
            UpdatePaperModeVisuals();
        }
        
        // 所有客户端：插值位置
        transform.position = Vector3.Lerp(transform.position, _targetPosition, Time.deltaTime * _positionLerpSpeed);
        
        // 更新旋转（从 SyncVar）
        float camYaw = networkPlayer.syncCameraYaw;
        Quaternion targetRotation = Quaternion.Euler(0, camYaw, 0);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 12f);
    }
    #endregion


    #region 应用服务器快照
    public void ApplySnapshot(PlayerStateSnapshot snapshot, PlayerStateSnapshot oldSnapshot)
    {
        Debug.Log($"[ApplySnapshot] 应用快照: {oldSnapshot.state} -> {snapshot.state}, isGrounded={snapshot.isGrounded}");
        // 设置插值目标

           _animator.ResetTrigger("Jump");
            _animator.ResetTrigger("Land");

        _targetPosition = snapshot.position;
        
        // 同步动画参数（关键：这样远程玩家才有动画！）
        _animator.SetFloat("AxisX", snapshot.axisX);
        _animator.SetFloat("AxisY", snapshot.axisY);
        
        // 状态变化检测（触发器动画）
        HandleStateTransitions(snapshot, oldSnapshot);

        if (snapshot.isGrounded && (snapshot.state == EPlayerState.IdleState || snapshot.state == EPlayerState.MoveState))
        {
            // 检查是否需要在本地修正 isAir 标记
            if (isAir)
            {
                Debug.Log("[Client] 保险触发：强制落地");
                OnLand();
            }
        }
        
        // 更新本地状态标记
        isAir = snapshot.state == EPlayerState.AirState || snapshot.state == EPlayerState.FallenState;
    }
    
    void HandleStateTransitions(PlayerStateSnapshot newSnap, PlayerStateSnapshot oldSnap)
    {
        // 进入跳跃
        if (oldSnap.state != EPlayerState.AirState && newSnap.state == EPlayerState.AirState)
        {
            _animator.SetTrigger("Jump");
            Debug.Log("[Client] 触发 Jump 动画");
        }
        
        // 落地
        if (!oldSnap.isGrounded && newSnap.isGrounded)
        {
            _animator.SetTrigger("Land");
            Debug.Log("[Client] 触发 Land 动画");
        }
        
        // 进入下落状态（可选）
        if (oldSnap.state != EPlayerState.FallenState && newSnap.state == EPlayerState.FallenState)
        {
            // 如果有 Fall 动画触发器可以在这里设置
        }
    }
    #endregion


    #region 更新准星
    private void UpdateAimTarget()
    {
        if(AimTarget == null) return;

        Vector3 aimPos, aimDir;
        if(networkPlayer.isLocalPlayer && _camera != null)
        {
            aimPos = _camera.position;
            aimDir = _camera.forward;

            Ray ray = new Ray(aimPos, aimDir);
            if(Physics.Raycast(ray, out RaycastHit hit, 1000f, AimMask))
                AimTarget.position = hit.point;
            else
                AimTarget.position = ray.GetPoint(100f);
        }
        else
        {
            aimPos = networkPlayer.syncAimPos;
            aimDir = networkPlayer.syncAimDir;

            Ray ray = new Ray(aimPos, aimDir);
            if(Physics.Raycast(ray, out RaycastHit hit, 1000f, AimMask))
                AimTarget.position = hit.point;
            else
                AimTarget.position = ray.GetPoint(100f);
        }
        
    }
#endregion


    #region 更新IK权重和角色旋转
    private void UpdateRiggingAndRotation()
    {
        if (RigsAim != null)
        {
            float targetWeight = networkPlayer.syncAimWeight; // 从网络同步的变量获取目标权重
            // 每帧计算权重的平滑过渡
            currentAimWeight = Mathf.Lerp(currentAimWeight, targetWeight, Time.deltaTime * 100f);
            RigsAim.weight = currentAimWeight;
            
            // 当角色处于瞄准状态时，强行让下半身（根节点）也慢慢转过去对着相机前方！
            if (currentAimWeight > 0.05f)
            {
                // 只取相机的水平旋转 (Yaw)，忽略相机的上下俯仰角
                float camYaw = networkPlayer.syncCameraYaw;
                Quaternion targetRotation = Quaternion.Euler(0, camYaw, 0);
                
                // 让角色的转身有一个平滑的过程 (数值越大转得越快)
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 12f);
            }
        }
    }
    #endregion


    #region 处理开火输入和射击逻辑
    private void HandleWeaponInput()
    {
        // Debug.Log($"[HandleWeapon] {name} firePressed={InputBuffer.firePressed}");
        // 按下开火键
        if (InputBuffer.firePressed)
        {
            networkPlayer.syncAimWeight = 1f; // 同步瞄准权重到所有客户端
            InputBuffer.firePressed = false;
            Animator.SetBool("IsFire", true); 

            if(currentFireMode == FireMode.SemiAuto)
            {
                ExecuteFire();
            }
        }

        // 按住开火键 (全自动模式)
        if(InputBuffer.fireHeld && currentFireMode == FireMode.FullAuto)
        {
            networkPlayer.syncAimWeight = 1f; // 同步瞄准权重到所有客户端
            Animator.SetBool("IsFire", true); 

            if(Time.time >= nextFireTime)
            {
                nextFireTime = Time.time + fireRate;
                ExecuteFire();
            }
        }

        // 松开开火键
        if (InputBuffer.fireReleased)
        {
            networkPlayer.syncAimWeight = 0f; // 同步瞄准权重到所有客户端
            InputBuffer.fireReleased = false;
            Animator.SetBool("IsFire", false); 
            StopFire();
        }
    }

    //执行开火
    private void ExecuteFire()
    {
        Debug.Log("Fire!");
        SfxService.Play(SfxEvent.Fire, this.transform.position);    //播放特效和音效
        _playerWeapon.AmmosConsume();   //消耗弹药
        Debug.LogError($"Weapon: {currentWeapon != null}, Camera: {_camera != null}");
        if (currentWeapon != null && _camera != null)
        {
            // 服务器端：射线检测（权威判定）
            Vector3 hitPos = ServerAimPos + ServerAimDir * currentWeapon.range;
            Vector3 hitNormal = Vector3.forward;
            bool hasHit = false;
            Ray ray = new Ray(ServerAimPos, ServerAimDir);

            Debug.DrawLine(ServerAimPos, hitPos, Color.yellow, 2f);
        

            if (Physics.Raycast(ray, out RaycastHit hit, currentWeapon.range, currentWeapon.hitMask))
            {
                hitPos = hit.point;
                hitNormal = hit.normal;
                hasHit = true;

                Debug.DrawLine(ServerAimPos, hit.point, Color.red, 2f);


                // 伤害判定
                var targetHealth = hit.collider.GetComponent<PlayerHealth>();
                if(targetHealth != null)
                {
                    Debug.Log($"[命中] {hit.collider.name}，造成伤害 20");
                    targetHealth.TakeDamage(currentWeapon.damage);
                }
            }
            if(networkPlayer != null)
            {
                 // 广播给所有客户端播放特效
                networkPlayer.RpcPlayFireVFX(hitPos, hitNormal, hasHit);   
            }else if(currentWeapon != null)
            {
                // 离线模式：直接本地播放特效
    currentWeapon.PlayFireVFX(hitPos, hitNormal, hasHit);
    currentWeapon.AppleyRecoil();
            }
        }
            // 假设十字准星在屏幕正中心，射线的起点和方向由从摄像机发出
            // 这里将 AimTarget.position 和 相机方向作为开火参数传入
            // currentWeapon.SimulateFire(_camera.position, _camera.forward);
    }

    //停止开火
    private void StopFire()
    {
        Debug.Log("Stop Fire!");
        nextFireTime = 0f; // 重置射速计时器

        Animator.SetBool("IsFire", false); // 触发停止开火动画参数
    }
    #endregion


    #region 处理弦化模式视觉效果
    private void UpdatePaperModeVisuals()
    {
        // 1. 这里只负责“监听按键并且反转状态”
        if (InputBuffer.isPaper)
        {
            InputBuffer.isPaper = false; // 消费按键
            isPaperMode = !isPaperMode;  // 每次按下反转状态 (弦化/正常)
            targetX = isPaperMode ? 0.1f : 1.0f; // 根据状态设置目标厚度
        }

        // 2. 这里的插值逻辑必须每帧都在外层执行
        if (visualContainer != null) 
        {
            float currentX = Mathf.Lerp(visualContainer.localScale.x, targetX, Time.deltaTime * 10f);
            visualContainer.localScale = new Vector3(currentX, 1f, 1f);
        }
    }
    #endregion


    #region 动画事件
    public void OnLand()
    {
        Debug.Log("[OnLand] 设置 Land trigger");
        Animator.SetTrigger("Land");
        isAir = false;
    }
    #endregion


    #region Check Ground
    [Header("Ground Check")]
    public float groundCheckRadius = 0.25f;   // SphereCast 球体半径
    public float groundCheckDistance = 0.1f;  // 向下投射的最大距离
    public bool CheckIsGrounded() 
    {
        // 第一优先：CharacterController 内建检测（Move 包含重力时最可靠）
        if (_controller != null && _controller.enabled && _controller.isGrounded)
            return true;

        // 第二优先：向下 SphereCast —— 方向性检测，不会误检侧面墙壁
        // 球心起点 = 脚底上方 (radius + 0.02)，保证初始球体不与地面重叠
        Vector3 origin = transform.position + Vector3.up * (groundCheckRadius + 0.02f);
        return Physics.SphereCast(origin, groundCheckRadius, Vector3.down, 
                                  out _, groundCheckDistance, groundLayer);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + Vector3.up * (groundCheckRadius + 0.02f);
        Vector3 endPos = origin + Vector3.down * groundCheckDistance;

        // 绿/红 = 当前是否着地
        bool grounded = Application.isPlaying && CheckIsGrounded();
        Gizmos.color = grounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(origin, groundCheckRadius);   // 起始球

        Gizmos.color = new Color(1f, 1f, 0f, 0.4f);         // 半透明黄色
        Gizmos.DrawWireSphere(endPos, groundCheckRadius);    // 终止球（最大检测位置）
    }
    #endregion


    #region 禁用和启用输入
    public void DisableInput()
    {
        _input.enabled = false;
        _controller.enabled = false;

        UIManager.GetInstance().HidePanel("PlayerHUDPanel");
        UIManager.GetInstance().HidePanel("PlayerWeaponPanel");
    }
    public void EnableInput()
    {
        _input.enabled = true;
        _controller.enabled = true;

        UIManager.GetInstance().ShowPanel<PlayerHUDPanel>("PlayerHUDPanel");
        UIManager.GetInstance().ShowPanel<WeaponHUDPanel>("PlayerWeaponPanel");
    }

    #endregion


}

