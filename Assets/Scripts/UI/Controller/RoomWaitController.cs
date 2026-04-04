using System.Collections.Generic;
using Network.Core;
using NUnit.Framework;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SocialPlatforms;

public class RoomWaitController : MonoBehaviour
{
    private RoomWaitView view;

    [Header("角色立绘配置（顺序需与CharacterSelectView按钮对应）")]
    public Sprite[] characterPortraits;

    public int localCharacterID = -1;

    public void Init(int id)
    {
        localCharacterID = id;
        UIManager.GetInstance().ShowPanel<RoomWaitView>("RoomWaitPanel",E_UI_Layer.Top,OnViewReady);
    }

    public void OnViewReady(RoomWaitView panel)
    {
        view = panel;
        view.OnReadyEvent += OnReadyClicked;
        Debug.Log($"[RoomWait] OnViewReady: view已绑定。isServer={NetworkLobbyManager.Instance.isServer}");

        NetworkLobbyManager.Instance.OnPlayerListChanged += RefreshAllSlots;
        NetworkLobbyManager.Instance.OnCountdownChangedEvent += OnCountdownChanged;
        NetworkLobbyManager.Instance.OnGameStartEvent += OnGameStart;

        if (!NetworkLobbyManager.Instance.isServer)
        {
            Debug.Log("[RoomWait] 客户端调用 CmdRequestConnectionId");
            NetworkLobbyManager.Instance.CmdRequestConnectionId();
        }
       
        // 核心修复：一进房间就向全服广播自己刚刚在上一级界面选择的角色
        NetworkLobbyManager.Instance.UpdateCharacterSelection(localCharacterID);

        Debug.Log("[RoomWait] OnViewReady 结束，准备调用 RefreshAllSlots");
        RefreshAllSlots();
    }

    private void OnReadyClicked()
    {
        Debug.Log($"[RoomWaitController] OnReadyClicked called! localCharacterID={localCharacterID}");
        NetworkLobbyManager.Instance.Ready(localCharacterID);
    }

    public void RefreshAllSlots()
    {
        if (view == null)
        {
            Debug.LogWarning("[RoomWait] RefreshAllSlots: view is null，跳过");
            return;
        }

        int localID = NetworkLobbyManager.Instance.GetLocalConnectionId();
        List<int> allIds = NetworkLobbyManager.Instance.GetAllConnectionIds();
        int dictCount = NetworkLobbyManager.Instance.GetPlayerCount();
        Debug.Log($"[RoomWait] RefreshAllSlots ENTER: localID={localID}, allIds.Count={allIds.Count}, dictCount={dictCount}");

        if (allIds.Count == 0)
        {
            Debug.LogWarning("[RoomWait] RefreshAllSlots: allIds 为空，无玩家数据可显示");
        }

        foreach(int id in allIds)
        {
            int charId = NetworkLobbyManager.Instance.GetPlayerCharacter(id);
            ReadyState state = NetworkLobbyManager.Instance.GetPlayerReadyState(id);

            if (id == localID)
            {
                charId = localCharacterID;
            }

            Sprite potrait = null;
            if (characterPortraits != null && charId >= 0 && charId < characterPortraits.Length)
            {
                potrait = characterPortraits[charId];
            }

            string statusStr = (state == ReadyState.Ready) ? "READY" : "UNREADY";
            Debug.Log($"[RoomWait] Slot: id={id}, isLocal={id==localID}, charId={charId}, state={state}, portrait={(potrait!=null?potrait.name:"NULL")}");

            if (id == localID)
            {
                view.UpdatePlayerInfo(true, potrait, statusStr);
            }
            else
            {
                view.UpdatePlayerInfo(false, potrait, statusStr);
            }
        }
        Debug.Log("[RoomWait] RefreshAllSlots EXIT");
    }

    public void OnCountdownChanged(int second)
    {
        view.UpdateCountdown(second);
    }

    public void OnGameStart()
    {
        UIManager.GetInstance().HidePanel("RoomWaitPanel");
    }

    private void OnDestroy()
    {
        if (view != null) 
        {
            view.OnReadyEvent -= OnReadyClicked;
        }

        if (NetworkLobbyManager.Instance != null)
        {
            NetworkLobbyManager.Instance.OnPlayerListChanged -= RefreshAllSlots;
            NetworkLobbyManager.Instance.OnCountdownChangedEvent -= OnCountdownChanged;
            NetworkLobbyManager.Instance.OnGameStartEvent -= OnGameStart;
        }
    }
}
