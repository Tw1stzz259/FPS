using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
namespace Network.Player{

public struct PlayerInputData
{
    public Vector2 moveInput;
    public Vector2 lookInput;
}


[RequireComponent(typeof(NetworkIdentity))]
public class NetworkPlayer : NetworkBehaviour
{
    private System.Collections.Generic.Dictionary<uint,TickInput> _serverInputBuffer = new System.Collections.Generic.Dictionary<uint,TickInput>();
    public PlayerEntity _entity;
    public ClientPrediction _prediction;
    public PlayerInputBuffer _input;
    public uint lastClientTick;
    

    [SyncVar(hook = nameof(OnSnapshotChanged))]
    public PlayerStateSnapshot syncSnapshot;

    [SyncVar(hook = nameof(OnAimWeightChanged))]
    public float syncAimWeight = 0f; 

    [SyncVar]
    public float syncCameraYaw;  // 同步相机水平角度

    [SyncVar]
    public Vector3 syncAimPos;  // 同步瞄准点位置

    [SyncVar]
    public Vector3 syncAimDir;  // 同步瞄准点方向

    public GameObject localCamera;


    void Awake()
    {
        _entity     = GetComponent<PlayerEntity>();
        _prediction = GetComponent<ClientPrediction>();
        _input      = GetComponent<PlayerInputBuffer>();
    }

    void OnSnapshotChanged(PlayerStateSnapshot oldVal, PlayerStateSnapshot newVal)
    {
        if (isServer) return; // 服务器不需要处理
        if(_entity == null) return;
    
        if (isLocalPlayer)
        {
            MoveState serverState = new MoveState
            {
                position            = newVal.position,
                verticalVelocity    = newVal.verticalVelocity,
                rotationVelocity    = newVal.rotationVelocity,
                fsmState            = newVal.state,
                isGrounded          = newVal.isGrounded,
                isAir               = !newVal.isGrounded,
                yaw                 = newVal.yaw,
                lastProcessedTick   = newVal.lastProcessedTick,
                momentum            = newVal.momentum
            };
            _prediction.OnServerStateReceived(serverState,newVal.lastProcessedTick);                 
        }
        else
        {
            _entity.ApplySnapshot(newVal, oldVal);
        }
    }

    void OnAimWeightChanged(float oldVal, float newVal)
    {
        Debug.Log($"[Sync] {gameObject.name} 权重: {oldVal} -> {newVal}");
    }


    void Start()
    {
        Debug.Log($"[Start] netId={netId}, isLocalPlayer={isLocalPlayer}");
    }

    public override void OnStartLocalPlayer()
    {
        SetupLocalPlayer();
        //比Start更早调用，且只有本地玩家会触发
            
        if(localCamera != null) 
        {
            localCamera.SetActive(true);
        }

        if(UIManager.GetInstance() != null)
        {
            UIManager.GetInstance().HidePanel("GameBeginPanel");
            UIManager.GetInstance().HidePanel("RoomWaitPanel");
            UIManager.GetInstance().HidePanel("CharacterSelectPanel");
            UIManager.GetInstance().ShowPanel<CursorController>("Cursor",E_UI_Layer.Top);
        }
            
        Debug.Log("OnStartLocalPlayer: 本地玩家已准备好");
    }

    void SetupLocalPlayer()
    {
        // 输入系统：必须启用 PlayerInput，否则 PlayerInputBuffer 的回调永远不会触发
        var playerInput = GetComponent<PlayerInput>();
        if (playerInput != null) playerInput.enabled = true;

        GetComponent<PlayerInputBuffer>().enabled = true;
        GetComponent<PlayerEntity>().enabled = true;

        // 相机系统：确保本地玩家的相机和控制器全部启用
        GetComponentInChildren<Camera>(true)?.gameObject.SetActive(true);

        var cinemaCam = GetComponentInChildren<CinemachineCamera>(true);
        if (cinemaCam != null) cinemaCam.enabled = true;

        var camCtrl = GetComponent<TPSCameraController>();
        if (camCtrl != null) camCtrl.enabled = true;
    }

    // 远程玩家设置（给其他人的玩家用）
    public override void OnStartClient()
    {
        if (isLocalPlayer)
        {
            var cc = GetComponent<CharacterController>();
            cc.enabled = true;
        }
        // 如果不是本地玩家，禁用控制
        if (!isLocalPlayer)
        {
            Debug.Log($"[OnStartClient] 设置远程玩家 netId={netId}");
            GetComponentInChildren<Camera>()?.gameObject.SetActive(false);

            // 禁用 PlayerInput，防止远程玩家抢占本地输入设备（键盘/鼠标）
            var playerInput = GetComponent<PlayerInput>();
            if (playerInput != null) playerInput.enabled = false;

            // 禁用 CinemachineCamera，防止干扰本地 CinemachineBrain 的虚拟相机选择
            var cinemaCam = GetComponentInChildren<CinemachineCamera>();
            if (cinemaCam != null) cinemaCam.enabled = false;

            // 禁用远程玩家的相机控制器
            var camCtrl = GetComponent<TPSCameraController>();
            if (camCtrl != null) camCtrl.enabled = false;

            if (!isServer)
            {
                //禁用远程玩家的CC组件，防止与NetworkTransform冲突
                var cc = GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;

                // GetComponent<PlayerEntity>().enabled = false;
                GetComponent<PlayerInputBuffer>().enabled = false;
            }
        }
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        //服务器上所有玩家都需要运行PlayerEntity
        GetComponent<PlayerEntity>().enabled = true;
        GetComponent<PlayerInputBuffer>().enabled = true;
    }


        // ========== Command（客户端→服务器） ==========

        [Command]
        public void CmdSendInput(Vector2 moveInput,float cameraYaw,bool jump,bool firePressed,bool fireHeld,
        bool fireRelased,Vector3 aimPos,Vector3 aimDir,uint tick)
        {
            TickInput input = new TickInput{
                tick = tick,
                moveInput = moveInput,
                cameraYaw = cameraYaw,
                jump = jump
            };
            if(!_serverInputBuffer.ContainsKey(tick))
                _serverInputBuffer.Add(tick,input);

            if(_serverInputBuffer.Count > 100){
                uint oldestKey = tick - 100;
                _serverInputBuffer.Remove(oldestKey);
            }
            this.lastClientTick = tick;
            _input.moveInput = moveInput;
            _input.jumpPressed = jump;
            if(jump) _input.jumpPressed = true;
            if(firePressed) _input.firePressed = true;
            _input.fireHeld = fireHeld;
            if(fireRelased) _input.fireReleased = true;

            _entity.NetworkCameraYaw = cameraYaw;
            _entity.ServerAimPos = aimPos;
            _entity.ServerAimDir = aimDir;

            _entity.NetworkCameraYaw = cameraYaw;

            //同步相机Yaw给其他客户端
            syncCameraYaw = cameraYaw;

            syncAimPos = aimPos;
            syncAimDir = aimDir;
        }

        public bool GetBufferInput(uint tick,out TickInput input)
        {
            return _serverInputBuffer.TryGetValue(tick,out input);
        }  

        [ClientRpc]
        public void RpcPlayFireVFX(Vector3 hitPos, Vector3 hitNormal, bool hasHit)
        {
           var entity = GetComponent<PlayerEntity>();
           if(entity.currentWeapon != null)
            {
                entity.currentWeapon.AppleyRecoil();
                entity.currentWeapon.PlayFireVFX(hitPos, hitNormal, hasHit);
            }
            //播放音效
            SfxService.Play(SfxEvent.Fire, transform.position);

        }
        void OnPlayerStateChanged(EPlayerState oldState, EPlayerState newState)
        {
            if (isServer) return; // 提前返回，简化层级

            Debug.Log($"[StateSync] {oldState} -> {newState}");  // 添加日志
    
            var entity = GetComponent<PlayerEntity>();

            EPlayerState clientCurrentState = entity.StateMachine.CurrentStateType;
            Debug.Log($"[StateSync] 收到同步: {oldState} -> {newState}, 客户端当前: {clientCurrentState}");

            entity.StateMachine.ChangeState(newState);
    
            // 宽松的落地补偿：只要在空中且新状态是地面状态
            if (entity.isAir && 
            (newState == EPlayerState.IdleState || newState == EPlayerState.MoveState))
            {
                Debug.Log("[StateSync] 空中->地面，补偿落地");
                entity.OnLand();
            }
        }

        /// <summary>
        /// 服务器广播落地事件给所有客户端（用RPC而非SyncVar，因为LandState只存在1帧会被SyncVar跳过）
        /// </summary>
        [ClientRpc]
        public void RpcOnLand()
        {
            var entity = GetComponent<PlayerEntity>();
            entity.OnLand();
        }
}
}
