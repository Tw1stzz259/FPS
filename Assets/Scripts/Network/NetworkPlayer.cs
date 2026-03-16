using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
namespace Network.Player{

[RequireComponent(typeof(NetworkIdentity))]
public class NetworkPlayer : NetworkBehaviour
{
    [SyncVar(hook = nameof(OnPlayerNameChanged))]
    public string playerName;

    [SyncVar]
    public int PlayerId;

        void Start()
        {
             Debug.Log($"[Start] netId={netId}, isLocalPlayer={isLocalPlayer}");
        }

        public override void OnStartLocalPlayer()
        {
            SetupLocalPlayer();
            //比Start更早调用，且只有本地玩家会触发
            Debug.Log("OnStartLocalPlayer: 本地玩家已准备好");
        }

        void SetupLocalPlayer()
        {
            GetComponent<PlayerInputBuffer>().enabled = true;
            GetComponent<PlayerEntity>().enabled = true;
            GetComponentInChildren<Camera>()?.gameObject.SetActive(true);
            CmdSetPlayerName($"玩家{netId}");
        }

        // 远程玩家设置（给其他人的玩家用）
    public override void OnStartClient()
    {
        // 如果不是本地玩家，禁用控制
        if (!isLocalPlayer)
        {
            Debug.Log($"[OnStartClient] 设置远程玩家 netId={netId}");
            GetComponent<PlayerInputBuffer>().enabled = false;
            GetComponent<PlayerEntity>().enabled = false;
            GetComponentInChildren<Camera>()?.gameObject.SetActive(false);

            //禁用远程玩家的CC组件，防止与NetworkTransform冲突
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            // 禁用 PlayerInput，防止远程玩家抢占本地输入设备（键盘/鼠标）
            var playerInput = GetComponent<PlayerInput>();
            if (playerInput != null) playerInput.enabled = false;

            // 禁用 CinemachineCamera，防止干扰本地 CinemachineBrain 的虚拟相机选择
            var cinemaCam = GetComponentInChildren<CinemachineCamera>();
            if (cinemaCam != null) cinemaCam.enabled = false;

            // 禁用远程玩家的相机控制器
            var camCtrl = GetComponent<TPSCameraController>();
            if (camCtrl != null) camCtrl.enabled = false;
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
        void CmdSetPlayerName(string newName)
        {
            playerName = newName;
            Debug.Log($"[Server] 设置玩家名字: {playerName}");
        }

        [Command]
        public void CmdSendInput(Vector2 moveInput,float cameraYaw,bool jump,bool firePressed,bool fireHeld,
        bool fireRelased,Vector3 aimPos,Vector3 aimDir)
        {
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
}
}
