using System;
using System.Linq.Expressions;
using FSM;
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
    public Transform LeftHandIKTarget;  // 左手应该握住的枪管上的空物体(IK点)
    [Range(0f, 1f)]
    public float LeftHandIKWeight = 1f; // IK权重，1表示手完全吸附在IK点上，0表示使用原本动画
    public Transform RightHandIKTarget; // 右手应该握住的枪柄上的空物体(IK点)
    public Rig RigsAim;
    public LayerMask AimMask; // 射线检测的层级，确保只检测到可瞄准的物体
    public Transform AimTarget; // 瞄准目标位置
    private float targetAimWeight = 1f; // 瞄准Rig的目标权重
    private float currentAimWeight = 0f; // 瞄准Rig的当前权重

    [Header("武器参数")]
    public float fireRate = 0.1f; // 连发模式下的开火间隔
    public WeaponController currentWeapon; // 当前武器
    private float nextFireTime = 0f; // 下次允许开火的时间点

    //武器设计模式枚举
    public enum FireMode {SemiAuto,FullAuto}
    public FireMode currentFireMode = FireMode.FullAuto; // 当前武器的射击模式

    // --- 初始化注册所有状态 ---
    protected override void InitEntity()
    {
        base.InitEntity(); // 调用父类初始化
        
        StateMachine.AddState(EPlayerState.IdleState, new PlayerIdleState(this));
        StateMachine.AddState(EPlayerState.MoveState, new PlayerMoveState(this));
        StateMachine.AddState(EPlayerState.AirState,new PlayerAirState(this));
        StateMachine.AddState(EPlayerState.FallenState,new PlayerFallenState(this));
        StateMachine.AddState(EPlayerState.LandState,new PlayerLandState(this));
        
        // 设置初始状态
        StateMachine.ChangeState(EPlayerState.IdleState);
    }

    void Awake()
    {
        // 隐藏鼠标
        Cursor.visible = false;

        // 锁定鼠标到屏幕中心
        Cursor.lockState = CursorLockMode.Locked;

        
        _controller = GetComponent<CharacterController>();
        _animator = GetComponentInChildren<Animator>();
        _input = GetComponent<PlayerInputBuffer>();

        _camera = Camera.main != null ? Camera.main.transform : null;
    }

    void Start()
    {
        InitEntity();
    }


    void Update()
    {
        base.Update();
        HandleWeaponInput();
        UpdateAimTarget();
        UpdateRiggingAndRotation();
        UpdatePaperModeVisuals();
    }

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

    private void UpdateRiggingAndRotation()
    {
        if (RigsAim != null)
        {
            // 每帧计算权重的平滑过渡
            currentAimWeight = Mathf.Lerp(currentAimWeight, targetAimWeight, Time.deltaTime * 20f);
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

    void LateUpdate()
    {
        if (CameraRoot == null || InputBuffer == null) return;

        // 1. 获取鼠标输入 (从 InputBuffer)
        Vector2 look = InputBuffer.lookInput * MouseSensitivity;

        // 2. 累加旋转角度 (鼠标向上推 Y 是正数，但在 Unity 里绕 X 轴旋转正数是低头，所以要减去)
        _cameraYaw += look.x;
        _cameraPitch -= look.y;

        // 3. 限制上下看的角度 (防止翻白眼或者看穿底裤)，例如 -80 到 60 度
        _cameraPitch = Mathf.Clamp(_cameraPitch, -45f, 60f);

        // 4. 将计算好的角度赋给 CameraRoot
        CameraRoot.rotation = Quaternion.Euler(_cameraPitch, _cameraYaw, 0f);

        // 5. 将 CameraRoot 始终跟随在玩家身上
        CameraRoot.position = transform.position + Vector3.up * 1.5f; // 可以根据需要修改高度偏移
    }

    public void OnLand()
    {
        Animator.SetTrigger("Land");
        isAir = false;
    }

    private void ExecuteFire()
    {
        Debug.Log("Fire!");
        
        if (currentWeapon != null && _camera != null)
        {
            // 假设十字准星在屏幕正中心，射线的起点和方向由从摄像机发出
            // 这里将 AimTarget.position 和 相机方向作为开火参数传入
            currentWeapon.SimulateFire(_camera.position, _camera.forward);
        }
    }

    private void StopFire()
    {
        Debug.Log("Stop Fire!");
        nextFireTime = 0f; // 重置射速计时器

        Animator.SetBool("IsFire", false); // 触发停止开火动画参数
    }
}
