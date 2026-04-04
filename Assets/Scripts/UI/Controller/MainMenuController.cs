using UnityEngine;
using Mirror;
using Network.Core;


namespace Network.Core{
/// <summary>
/// MainMenu 控制器层 - 处理主菜单业务逻辑
/// 职责：监听从 View 发出的事件，读取 View 层的输入，并联动 NetworkLobbyManager
/// </summary>
public class MainMenuController : MonoBehaviour
{
    private MainMenuView view;

    void Start()
    {
        Debug.Log("[MainMenu] Start: 准备显示主菜单");
        UIManager.GetInstance().ShowPanel<MainMenuView>("MainMenuPanel", E_UI_Layer.Top, OnViewReady);
    }

    private void OnViewReady(MainMenuView panel)
    {
        view = panel;
        Debug.Log("[MainMenu] OnViewReady: 面板已就绪，绑定事件");
        view.OnCreateRoomEvent += CreateRoom;
        view.OnJoinRoomEvent += JoinRoom;
    }

    /// <summary>
    /// 创建房间：开始 Host 模式并联动 LobbyManager
    /// </summary>
    private void CreateRoom()
    {
        Debug.Log("[MainMenu] CreateRoom 按钮被点击");
        NetworkGameManager.Instance.StartHost();
        StartCoroutine(WaitForNextStage());
    }

    /// <summary>
    /// 加入房间：从 View 层直接读取输入地址
    /// </summary>
    /// <param name="dummy">本方法忽略 View 传入的参数，直接从 view 引用中读取以满足控制器拉取的逻辑</param>
    private void JoinRoom(string dummy)
    {
        string hostAddress = view.RoomIdField.text;
        Debug.Log($"[MainMenu] JoinRoom 按钮被点击, address='{hostAddress}'");
        
        if (string.IsNullOrEmpty(hostAddress))
        {
            Debug.LogWarning("[MainMenu] 地址为空，不连接");
            return;
        }
        NetworkGameManager.Instance.networkAddress = hostAddress;
        Debug.Log("[MainMenu] 调用 StartClient()...");
        NetworkGameManager.Instance.StartClient();
        StartCoroutine(WaitForNextStage());
    }

    /// <summary>
    /// 核心联动逻辑：检测 LobbyManager 状态
    /// 对的话（成功创建/加入且获取到房间号）就进入下一阶段
    /// </summary>
    private System.Collections.IEnumerator WaitForNextStage()
    {
        Debug.Log("[MainMenu] WaitForNextStage 开始...");
        
        // 查找场景中所有的 NetworkIdentity 看看 LobbyManager 到底是什么状态
        NetworkIdentity[] identities = Resources.FindObjectsOfTypeAll<NetworkIdentity>();
        foreach(var id in identities)
        {
            if (id.gameObject.name.Contains("LobbyManager"))
            {
                Debug.Log($"[Debug] 找到 LobbyManager! Active={id.gameObject.activeInHierarchy}, sceneId={id.sceneId}, netId={id.netId}");
            }
        }

        int frame = 0;
        // 关键改动：仅仅 Instance != null 没用，在 Awake 时它就被赋值了。
        // 我们必须等待它不但不为空，而且 netId 不为 0（代表真正被 Mirror 从服务端下发 Spawn 激活了！）
        while (NetworkLobbyManager.Instance == null || NetworkLobbyManager.Instance.netId == 0 || !NetworkClient.active)
        {
            frame++;
            if (frame % 60 == 0) Debug.Log($"[MainMenu] 还在等... Instance={(NetworkLobbyManager.Instance!=null?"OK":"NULL")}, netId={(NetworkLobbyManager.Instance!=null?NetworkLobbyManager.Instance.netId.ToString():"0")}");
            if (!NetworkClient.active && !NetworkServer.active) 
            {
                Debug.LogWarning("[MainMenu] 连接失败，退出等待。");
                yield break;
            }
            yield return null;
        }
        Debug.Log($"[MainMenu] 条件满足: Instance={(NetworkLobbyManager.Instance!=null?"OK":"NULL")}, active={NetworkClient.active}, isHost={NetworkServer.active && NetworkClient.active}");
        UIManager.GetInstance().HidePanel("MainMenuPanel");
        GetComponent<CharacterSelectController>().Init();
    }

    private void OnDestroy()
    {
        // 释放事件绑定
        if (view != null)
        {
            view.OnCreateRoomEvent -= CreateRoom;
            view.OnJoinRoomEvent -= JoinRoom;
        }
    }
}

}