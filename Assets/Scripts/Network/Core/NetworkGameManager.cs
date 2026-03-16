using UnityEngine;
using Mirror;

namespace Network.Core
{
public class NetworkGameManager : NetworkManager
{
    public static NetworkGameManager Instance => singleton as NetworkGameManager;

    [Header("FPS游戏设置")]
    public Transform[] spawnPoints; //出生点数组

    private int nextSpawnIndex = 0;

     // ========== 服务器回调 ==========

    // 当客户端连接时
    public override void OnServerConnect(NetworkConnectionToClient conn)
    {
        base.OnServerConnect(conn);
        Debug.Log($"客户端连接: {conn.connectionId}");
    }

        public override void OnServerAddPlayer(NetworkConnectionToClient conn)
        {
            Transform spawn = spawnPoints[nextSpawnIndex % spawnPoints.Length];
            nextSpawnIndex++;

            GameObject player = Instantiate(playerPrefab,spawn.position, spawn.rotation);

            //将玩家对象绑定给这个连接
            NetworkServer.AddPlayerForConnection(conn, player);

            Debug.Log($"玩家加入: {conn.connectionId}, 生成在 {spawn.position}");
        }

        // ========== 客户端回调 ==========

        // 当连接到服务器时
        public override void OnClientConnect()
        {
            Debug.Log("[Client] 已连接到服务器");
            base.OnClientConnect();
            
            // 自动请求添加玩家,过没有勾选“自动添加玩家”选项的话需要手动调用
            // NetworkClient.AddPlayer();
        }
}
}
