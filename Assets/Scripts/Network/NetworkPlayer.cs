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


    // [SyncVar(hook = nameof(OnPlayerStateChanged))]
    // public EPlayerState syncPlayerState;

    void OnSnapshotChanged(PlayerStateSnapshot oldVal, PlayerStateSnapshot newVal)
        {
            // Debug.Log($"[Snapshot] 收到更新: State={newVal.state}, isGrounded={newVal.isGrounded}, Pos={newVal.position}");

            if (isServer) return; // 服务器不需要处理
            
            var entity = GetComponent<PlayerEntity>();
            if (entity != null)
            {
                entity.ApplySnapshot(newVal, oldVal);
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
        else
        {
            // 即使是本地玩家，客户端实例也不需要物理模拟
            if (!isServer)
            {
                var cc = GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                Debug.Log($"[Client] CC 已禁用: {netId}");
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

        //禁用其他玩家的输入组件
        // void SetupRemotePlayer()
        // {
        //     GetComponent<PlayerInputBuffer>().enabled = false;
        //     GetComponent<PlayerEntity>().enabled = false;
        //     GetComponentInChildren<Camera>()?.gameObject.SetActive(false);
        // }

        void OnPlayerNameChanged(string oldName, string newName)
        {
            Debug.Log($"玩家名字改变: {oldName} -> {newName}");
        }


        // ========== Command（客户端→服务器） ==========

        [Command]
        public void CmdSendInput(Vector2 moveInput,float cameraYaw,bool jump,bool firePressed,bool fireHeld,
        bool fireRelased,Vector3 aimPos,Vector3 aimDir)
        {
            Debug.Log($"[Cmd] 玩家{netId} firePressed={firePressed}");
            //  Debug.Log($"[Cmd收到] 玩家{netId} 输入:{moveInput}");
            //服务器收到客户端输入，写入该玩家的InputBuffer和Entity
            var input = GetComponent<PlayerInputBuffer>();
            var entity = GetComponent<PlayerEntity>();

            input.moveInput = moveInput;
            input.jumpPressed = jump;
            if(jump) input.jumpPressed = true;
            if(firePressed) input.firePressed = true;
            input.fireHeld = fireHeld;
            if(fireRelased) input.fireReleased = true;

            entity.NetworkCameraYaw = cameraYaw;
            entity.ServerAimPos = aimPos;
            entity.ServerAimDir = aimDir;

            entity.NetworkCameraYaw = cameraYaw;

            //同步相机Yaw给其他客户端
            syncCameraYaw = cameraYaw;

            syncAimPos = aimPos;
            syncAimDir = aimDir;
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
