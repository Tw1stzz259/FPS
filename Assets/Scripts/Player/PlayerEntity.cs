using System;
using System.Linq.Expressions;
using FSM;
using Network.Player;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;

public class PlayerEntity : StateEntity<EPlayerState>
{
    // --- 核心物理/视觉组件 ---
    private CharacterController _controller;
    private Animator _animator;
    private PlayerInputBuffer _input;
    private Transform _camera;
    public Transform visualContainer;   //模型容器

    // --- 物理设置 ---
    public float Gravity = -15f;            //重力常数
    public float TerminalVelocity = -50f;   //最大下落速度
    public float JumpHeight = 1.5f; //最大跳跃高度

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

    // --- 初始化注册所有状态 ---
    protected override void InitEntity()
    {
        base.InitEntity(); // 调用父类初始化
        
        #region 状态机注册所有状态
        StateMachine.AddState(EPlayerState.IdleState, new PlayerIdleState(this));
        StateMachine.AddState(EPlayerState.MoveState, new PlayerMoveState(this));
        StateMachine.AddState(EPlayerState.AirState,new PlayerAirState(this));
        StateMachine.AddState(EPlayerState.FallenState,new PlayerFallenState(this));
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

        _camera = GetComponentInChildren<Camera>()?.transform;
    }

    void Start()
    {
        InitEntity();
    }


    void Update()
    {   
        // ====== 服务器：运行移动和战斗逻辑（对所有玩家） ======
        if (networkPlayer.isServer)
        {
        // Host 本地玩家：从本地输入 + 相机读取数据
        if (networkPlayer.isLocalPlayer)
        {
            NetworkCameraYaw = _camera != null ? _camera.eulerAngles.y : 0f;
            ServerAimPos = _camera != null ? _camera.position : transform.position;
            ServerAimDir = _camera != null ? _camera.forward : transform.forward;
        }
            base.Update();          // 状态机（移动）
            HandleWeaponInput();    // 开火逻辑
        }

        // ====== 客户端：只发送输入，不做移动计算 ======
        if(networkPlayer.isLocalPlayer && !networkPlayer.isServer)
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

            //消费掉一次性输入标志
            _input.jumpPressed = false;
            _input.firePressed = false;
            _input.fireReleased = false;
        }


        //如果是本地玩家执行视觉和输入相关的逻辑
         if (networkPlayer.isLocalPlayer)
        {
            UpdateAimTarget();          // 更新准星位置
            UpdateRiggingAndRotation(); // 更新IK权重和角色旋转
            UpdatePaperModeVisuals();   // 更新弦化模式的视觉效果
        }
    }


    #region 更新准星
    private void UpdateAimTarget()
    {
        if (AimTarget != null && _camera != null)
        {
            // _camera 实际上就是主摄像机，它的位置和前方，就是屏幕正中心的射线
            Ray ray = new Ray(_camera.position, _camera.forward);
            
            // 发射射线检测
            if (Physics.Raycast(ray, out RaycastHit hit, 1000f, AimMask))
            {
                AimTarget.position = hit.point;
            }
            else
            {
                AimTarget.position = ray.GetPoint(100f);
            }
        }
    }
#endregion


    #region 更新IK权重和角色旋转
    private void UpdateRiggingAndRotation()
    {
        if (RigsAim != null)
        {
            // 每帧计算权重的平滑过渡
            currentAimWeight = Mathf.Lerp(currentAimWeight, targetAimWeight, Time.deltaTime * 100f);
            RigsAim.weight = currentAimWeight;
            
            // 当角色处于瞄准状态时，强行让下半身（根节点）也慢慢转过去对着相机前方！
            if (currentAimWeight > 0.05f && _camera != null)
            {
                // 只取相机的水平旋转 (Yaw)，忽略相机的上下俯仰角
                float camYaw = _camera.eulerAngles.y;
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
        // 按下开火键
        if (InputBuffer.firePressed)
        {
            targetAimWeight = 1f;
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
            targetAimWeight = 1f;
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
            targetAimWeight = 0f;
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
        if (currentWeapon != null && _camera != null)
        {
            // 服务器端：射线检测（权威判定）
            Vector3 hitPos = ServerAimPos + ServerAimDir * currentWeapon.range;
            Vector3 hitNormal = Vector3.forward;
            bool hasHit = false;
            Ray ray = new Ray(ServerAimPos, ServerAimDir);
            if (Physics.Raycast(ray, out RaycastHit hit, currentWeapon.range, currentWeapon.hitMask))
            {
                hitPos = hit.point;
                hitNormal = hit.normal;
                hasHit = true;
                // TODO: 伤害判定
            }
            // 广播给所有客户端播放特效
            networkPlayer.RpcPlayFireVFX(hitPos, hitNormal, hasHit);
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
        Animator.SetTrigger("Land");
        isAir = false;
    }
    #endregion

}
