using Mirror;
using UnityEngine;
using System.Collections.Generic;
using System;

namespace Network.Core
{
    
public enum ReadyState{ NotReady, Ready }
    

//网络大厅管理器，管理房间和玩家准备状态以及角色选择
public class NetworkLobbyManager : NetworkBehaviour
{
    public static NetworkLobbyManager Instance{get; private set;}


    // 客户端存储自己的 connectionId
    // [SyncVar] 
    public int localConnectionId = -1;


    #region 同步数据
    [SyncVar(hook =nameof(OnRoomIdChanged))]
    public string RoomId = "";

    [SyncVar]
    public int MaxPlayers = 2;

    [SyncVar(hook =nameof(OnGameStartingChanged))] 
    public bool IsGameStarting = false;

    //玩家准备状态 key = 连接id , value = ReadyState
    public readonly SyncDictionary<int,ReadyState> playerReadyStates =  new SyncDictionary<int,ReadyState>();    //玩家ID和准备状态的映射
    //玩家角色选择 key = 连接id , value = 角色索引
    public readonly SyncDictionary<int,int> playerCharacterSelections = new SyncDictionary<int,int>(); //玩家ID和角色选择的映射
    #endregion


    #region 客户端事件
    
    public Action<string> OnRoomIdChangedEvent; //房间ID改变事件
    public Action OnPlayerListChanged; //玩家列表改变事件
    public Action OnGameStartEvent; //游戏开始状态改变事件

    #endregion


    #region 生命周期
    private void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        var identity = GetComponent<NetworkIdentity>();
        Debug.Log($"[LobbyManager] Awake: netId={identity.netId}, sceneId={identity.sceneId}");
        // DontDestroyOnLoad(gameObject);
    }

    public override void OnStartServer()
    {
        RoomId = GenerateRoomId();
        Debug.Log($"[LobbyManager] OnStartServer: netId={netId}, RoomId={RoomId}");
    }

    public override void OnStartClient()
    {
        Debug.Log($"[LobbyManager] OnStartClient: netId={netId}, RoomId='{RoomId}', isClient={isClient}, isServer={isServer}");
        playerReadyStates.OnChange += OnPlayerReadyStatesChanged;
        playerCharacterSelections.OnChange += OnPlayerCharacterSelectionsChanged;
        Debug.Log($"[LobbyManager] OnStartClient 绑定完成，准备手动触发刷新。readyStatesCount={playerReadyStates.Count}, charSelCount={playerCharacterSelections.Count}");
        OnPlayerListChanged?.Invoke();
    }

    private void OnDestroy()
    {
        if (isClient)
        {
            playerReadyStates.OnChange -= OnPlayerReadyStatesChanged;
            playerCharacterSelections.OnChange -= OnPlayerCharacterSelectionsChanged;
        }
        Instance = null;
    }
    #endregion


    #region  SyncVar / Dctionary回调
    
    private void OnRoomIdChanged(string oldId, string newId)
    {
        Debug.Log($"房间ID已更新: {newId}");
        OnRoomIdChangedEvent?.Invoke(newId);
    }

    private void OnGameStartingChanged(bool oldValue, bool newValue)
    {
        Debug.Log($"游戏开始状态已更新: {newValue}");
        if(newValue) OnGameStartEvent?.Invoke();
    }

    private void OnPlayerReadyStatesChanged(SyncDictionary<int, ReadyState>.Operation op, int key, ReadyState value)
    {
        Debug.Log($"[LobbyManager] OnPlayerReadyStatesChanged: op={op}, key={key}, value={value}, dictCount={playerReadyStates.Count}");
        OnPlayerListChanged?.Invoke();
    }

    private void OnPlayerCharacterSelectionsChanged(SyncIDictionary<int, int>.Operation op, int key, int item)
    {
        Debug.Log($"[LobbyManager] OnPlayerCharacterSelectionsChanged: op={op}, key={key}, item={item}, dictCount={playerCharacterSelections.Count}");
        OnPlayerListChanged?.Invoke();
    }

    #endregion


    #region  服务端方法

    [Server]
    private string GenerateRoomId()
    {
        return UnityEngine.Random.Range(1000, 9999).ToString();
    }

    [Command(requiresAuthority = false)]
    public void CmdRequestConnectionId(NetworkConnectionToClient sender = null)
    {
        // 服务器知道客户端的 ID
        int id = sender.connectionId;
        
        // 通过 TargetRpc 下发给这个客户端
        TargetSetConnectionId(sender, id);
    }

    [TargetRpc]
    private void TargetSetConnectionId(NetworkConnection target, int id)
    {
        localConnectionId = id;
        Debug.Log($"[LobbyManager] TargetSetConnectionId: localConnectionId set to {id}");
        OnPlayerListChanged?.Invoke();
    }

    [Server]
    public void OnPlayerConnect(int connectionId)
    {
        playerReadyStates[connectionId] = ReadyState.NotReady;
        playerCharacterSelections[connectionId] = -1;
        Debug.Log($"[LobbyManager] OnPlayerConnect: connId={connectionId}, totalPlayers={playerReadyStates.Count}");
        OnPlayerListChanged?.Invoke();
    }

    [Server]
    public void OnPlayerDisconnected(int connectionId)
    {
        playerReadyStates.Remove(connectionId);
        playerCharacterSelections.Remove(connectionId);
        Debug.Log($"玩家断开连接: 连接ID={connectionId}");
        
        // 主动刷新 UI
        OnPlayerListChanged?.Invoke();
    }
    [Command(requiresAuthority =false)]
    private void CmdSetCharacter(int characterId, NetworkConnectionToClient sender = null)
    {
        int connId = sender.connectionId;
        playerCharacterSelections[connId] = characterId;
        Debug.Log($"[Server] 玩家 {connId} 进入大厅，预选角色 {characterId}");

        // 主动刷新 UI
        OnPlayerListChanged?.Invoke();
    }

    [Command(requiresAuthority =false)]
    private void CmdSetReady(int characterId, NetworkConnectionToClient sender = null)
    {
        
        int connId = sender.connectionId;
            
        playerReadyStates[connId] = ReadyState.Ready;
        playerCharacterSelections[connId] = characterId;
            
        Debug.Log($"[Server] 玩家 {connId} 已准备，选择角色 {characterId}");

        // Mirror 在作为 Host 单机运行时，修改 SyncDictionary 可能不会再触发本地 Client 的 OnChange 事件
        // 因此我们在 Server 端修改完毕后，主动 Invoke 刷新事件，确保 UI 能够收到更新
        OnPlayerListChanged?.Invoke();

        // 检查是否所有玩家都准备好了
        CheckAllPlayersReady();           
    }

    // 接收客户端的取消准备指令
    [Command(requiresAuthority = false)]
    private void CmdCancelReady(NetworkConnectionToClient sender = null)
    {
        int connId = sender.connectionId;
        playerReadyStates[connId] = ReadyState.NotReady;
        Debug.Log($"[Server] 玩家 {connId} 取消准备");

        // 主动刷新 UI
        OnPlayerListChanged?.Invoke();
    }

    [Server]
    private void CheckAllPlayersReady()
    {
        // 人数不够
        if (playerReadyStates.Count < MaxPlayers)
            return;

        // 有人没准备
        foreach (var state in playerReadyStates.Values)
        {
            if (state != ReadyState.Ready)
                return;
        }

        // 所有条件满足，开始游戏
        StartGame();
    }

    [Server]
    private void StartGame()
    {
        StartCoroutine(CountdownCoroutine());
    }

    [Server]
    private void ChangeToGameScene()
    {
        // 核心：在切场景大厅管理器被销毁前，将其内部的角色字典“托付”给不会被销毁的 Game Manager
        NetworkGameManager.Instance.playerCharacters.Clear();
        foreach (var kvp in playerCharacterSelections)
        {
            NetworkGameManager.Instance.playerCharacters[kvp.Key] = kvp.Value;
        }

        // 调用NetworkManager切换场景
        NetworkGameManager.Instance.ServerChangeScene("GameScene");
    }

    // 广播给所有客户端：游戏开始了
    [ClientRpc]
    private void RpcGameStart()
    {
        OnGameStartEvent?.Invoke();
    }

    #endregion


    #region 客户端公开方法(UI调用)
        
        /// <summary>
        /// 同步角色预选（进入房间时调用）
        /// </summary>
        public void UpdateCharacterSelection(int characterId)
        {
            CmdSetCharacter(characterId);
        }

        /// <summary>
        /// 准备游戏（选择角色后调用）
        /// </summary>
        public void Ready(int characterId)
        {
            CmdSetReady(characterId);
        }

        /// <summary>
        /// 取消准备
        /// </summary>
        public void CancelReady()
        {
            CmdCancelReady();
        }

        /// <summary>
        /// 获取当前玩家数量
        /// </summary>
        public int GetPlayerCount()
        {
            return playerReadyStates.Count;
        }

        /// <summary>
        /// 获取已准备玩家数量
        /// </summary>
        public int GetReadyCount()
        {
            int count = 0;
            foreach (var state in playerReadyStates.Values)
            {
                if (state == ReadyState.Ready)
                    count++;
            }
            return count;
        }

        /// <summary>
        /// 获取指定玩家的角色选择
        /// </summary>
        public int GetPlayerCharacter(int connectionId)
        {
            if (playerCharacterSelections.TryGetValue(connectionId, out int charId))
                return charId;
            return 0;
        }

        /// <summary>
        /// 获取自己的连接ID
        /// </summary>
        public int GetLocalConnectionId()
        {
            if (isServer && isClient) return 0;
            if(localConnectionId >= 0) return localConnectionId;
            
            Debug.Log($"[LobbyManager] GetLocalConnectionId fallback: readyStates.Count={playerReadyStates.Count}, keys=[{string.Join(",", playerReadyStates.Keys)}]");
            foreach(int id in playerReadyStates.Keys)
            {
                if(id != 0) return id;
            }
            Debug.LogWarning("[LobbyManager] GetLocalConnectionId 返回 -1!");
            return -1;
        }

        /// <summary>
        /// 获取所有玩家的连接ID列表（用于遍历显示）
        /// </summary>
        public List<int> GetAllConnectionIds()
        {
            return new List<int>(playerReadyStates.Keys);
        }

        /// <summary>
        /// 获取指定玩家的准备状态
        /// </summary>
        public ReadyState GetPlayerReadyState(int connectionId)
        {
            if (playerReadyStates.TryGetValue(connectionId, out ReadyState state))
                return state;
            return ReadyState.NotReady;
        }

        /// <summary>
        /// 自己是否已准备
        /// </summary>
        public bool IsLocalPlayerReady()
        {
            return GetPlayerReadyState(GetLocalConnectionId()) == ReadyState.Ready;
        }

        #endregion


    #region 游戏开始倒计时
    [SyncVar(hook =nameof(OnCountdownChanged))]
    public int countdownValue = -1;  // -1表示倒计时未开始

    public Action<int> OnCountdownChangedEvent; //倒计时变化事件

    private void OnCountdownChanged(int oldVal, int newVal)
    {
        Debug.Log($"倒计时已更新: {newVal}");
        OnCountdownChangedEvent?.Invoke(newVal);
    }

    [Server]
    private System.Collections.IEnumerator CountdownCoroutine()
    {
        for(int i = 5; i >= 0; i--)
        {
            countdownValue = i;
            yield return new WaitForSeconds(1f);        
        }
        // 倒计时结束，切换场景
        IsGameStarting = true;
        RpcGameStart();
        Invoke(nameof(ChangeToGameScene), 1f);
    }
    
    #endregion
}


}   //命名空间结束