using UnityEngine;
using Mirror;

namespace Network.Core
{
public class NetworkGameManager : NetworkManager
{
    private static NetworkGameManager _instance;
    public static NetworkGameManager Instance
    {
        get
        {
            // 保险：如果 singleton 为 null，自动去场景里找
            if (_instance == null)
            {
                var found = FindObjectOfType<NetworkGameManager>();
                if (found != null)
                    _instance = found;
            }
            return _instance;
        }
    }

    [Header("FPS游戏设置")]
    [Tooltip("存放你的多个玩家角色预制体：Player_0, Player_1, Player_2")]
    public GameObject[] characterPrefabs; 
    public Transform[] spawnPoints; //出生点数组
    public GameObject lobbyManagerPrefab; // 在此处拖入LobbyManager的预制体
    
    [Header("大厅设置")]
    [Tooltip("大厅专门用的空壳观察者预制体（必须挂NetworkIdentity）")]
    public GameObject dummyObserverPrefab; 

    // 独立存储大厅选角数据，防止 LobbyManager 销毁后数据丢失
    public System.Collections.Generic.Dictionary<int, int> playerCharacters = new System.Collections.Generic.Dictionary<int, int>();

    private int nextSpawnIndex = 0;

    public override void OnStartServer()
    {
        base.OnStartServer();
        if (lobbyManagerPrefab != null)
        {
            GameObject lobby = Instantiate(lobbyManagerPrefab);
            NetworkServer.Spawn(lobby);
            Debug.Log("[NetMgr] 已通过代码动态生成并全服同步 LobbyManager！");
        }
        else
        {
            Debug.LogError("[NetMgr] lobbyManagerPrefab 未赋值，无法生成联机大厅管理器！请在 Inspector 拖入预制体。");
        }
    }

    // 新增：当客户端 Ready 时，分配一个“隐形的假肉身”给它，否则它无法接收场景同步消息！
    public override void OnServerReady(NetworkConnectionToClient conn)
    {
        base.OnServerReady(conn);
        
        if (conn.identity == null && dummyObserverPrefab != null)
        {
            GameObject dummy = Instantiate(dummyObserverPrefab);
            DontDestroyOnLoad(dummy); // 核心修复：保护假人防止切地图时被意外收割，让Mirror去执行官方销毁
            NetworkServer.AddPlayerForConnection(conn, dummy);
            Debug.Log($"[NetMgr] 客户端已就绪，分配了一个大厅空壳假玩家：connId={conn.connectionId}");
        }
    }

    public override void Awake()
    {
        base.Awake();
        // DontDestroyOnLoad(gameObject);
        Debug.Log($"[NetworkGameManager] Awake 执行，singleton = {singleton != null}");
    }

     // ========== 服务器回调 ==========

    public override void OnServerConnect(NetworkConnectionToClient conn)
    {
        base.OnServerConnect(conn);
        
        string serverNetId = NetworkLobbyManager.Instance != null ? NetworkLobbyManager.Instance.netId.ToString() : "null";
        string serverSceneId = NetworkLobbyManager.Instance != null ? NetworkLobbyManager.Instance.GetComponent<NetworkIdentity>().sceneId.ToString() : "null";
        
        Debug.Log($"[NetMgr] OnServerConnect: connId={conn.connectionId}, LobbyManager={(NetworkLobbyManager.Instance!=null?"OK":"NULL")}, ServerLobbyNetId={serverNetId}, ServerLobbySceneId={serverSceneId}");

        if (NetworkLobbyManager.Instance != null)
        {
            NetworkLobbyManager.Instance.OnPlayerConnect(conn.connectionId);
        }
        else
        {
            Debug.LogWarning("[NetMgr] OnServerConnect: LobbyManager.Instance is NULL!");
        }
    }

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        // 联动大厅：玩家断开时从大厅清理数据
        if (NetworkLobbyManager.Instance != null)
        {
            NetworkLobbyManager.Instance.OnPlayerDisconnected(conn.connectionId);
        }
        
        base.OnServerDisconnect(conn);
    }

        public override void OnServerAddPlayer(NetworkConnectionToClient conn)
        {
            base.OnServerAddPlayer(conn);
        }

        
      
        // 场景变换时生成玩家
        public override void OnServerSceneChanged(string sceneName)
        {
            base.OnServerSceneChanged(sceneName);

            if (sceneName == "GameScene") 
            {
                foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
                {
                    // 1. 使用 Mirror 原生的 GetStartPosition 自动获取新场景里的出生点
                    Transform spawn = GetStartPosition();
                    Vector3 position = spawn != null ? spawn.position : Vector3.zero;
                    Quaternion rotation = spawn != null ? spawn.rotation : Quaternion.identity;

                    // 2. 从自身保存的字典中获取该玩家选定的角色 ID
                    int charId = 0;
                    if (playerCharacters.ContainsKey(conn.connectionId))
                    {
                        charId = playerCharacters[conn.connectionId];
                    }
                    else
                    {
                        Debug.LogWarning($"[NetMgr] 找不到玩家 {conn.connectionId} 的角色选择记录，默认使用 0 号角色！");
                    }

                    // 容错：防止数组越界
                    if (charId < 0 || characterPrefabs == null || charId >= characterPrefabs.Length) 
                    {
                        charId = 0;
                    }

                    GameObject prefabToSpawn = characterPrefabs[charId];

                    // 3. 召唤指定的 FPS 人物躯体
                    GameObject realPlayer = Instantiate(prefabToSpawn, position, rotation);

                    NetworkServer.ReplacePlayerForConnection(conn, realPlayer, ReplacePlayerOptions.Destroy);
                    
                    Debug.Log($"[NetMgr] 玩家 {conn.connectionId} 载入实战，生成于 {position}");
                }
            }
        }

        // ========== 客户端回调 ==========

        // 当连接到服务器时
        public override void OnClientConnect()
        {
            Debug.Log($"[NetMgr] OnClientConnect: NetworkClient.ready={NetworkClient.ready}, connection={(NetworkClient.connection!=null?"OK":"NULL")}, LobbyManager={(NetworkLobbyManager.Instance!=null?"OK":"NULL")}");
            base.OnClientConnect();
            if(!NetworkClient.ready){
                NetworkClient.Ready();
                Debug.Log("[NetMgr] NetworkClient.Ready() called");
            }
            else
            {
                Debug.Log("[NetMgr] NetworkClient.ready 已经是 true");
            }
        }
}
}
