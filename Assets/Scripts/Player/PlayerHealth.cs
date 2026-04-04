using Mirror;
using Network.Core;
using UnityEngine;

public class PlayerHealth : NetworkBehaviour
{
    [SyncVar(hook = nameof(OnHpChanged))]
    public int currentHP = 100;

    public int maxHP = 100;

    CharacterController cc;

    // 防止多次触发回合重置（例如双方同帧死亡）
    private static bool _isRoundResetting = false;

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();

        cc = GetComponent<CharacterController>();

        PlayerModel.GetInstance().Init(maxHP, 0);
        PlayerModel.GetInstance().SetHP(currentHP);

        UIManager.GetInstance().ShowPanel<PlayerHUDPanel>("PlayerHUDPanel");
    }


    void OnHpChanged(int oldVal, int newVal)
    {
        if (isLocalPlayer)
        {
            PlayerModel.GetInstance().SetHP(newVal);
        }
    }

    [Server]
    public void TakeDamage(int amount)
    {
        if (currentHP <= 0) return;

        currentHP = Mathf.Max(currentHP - amount, 0);

        if (currentHP == 0) Die();
    }

    // ==================== 死亡 → 触发回合重置 ====================

    [Server]
    void Die()
    {
        // 防止同帧双杀导致重复触发
        if (_isRoundResetting) return;
        _isRoundResetting = true;

        // 1. 通知所有客户端：这个玩家死了（播放死亡动画、禁用输入等）
        RpcOnDeath();

        // 2. 死亡玩家 → 显示死亡面板
        TargetShowDeathPanel(connectionToClient);

        // 3. 存活玩家 → 显示回合结束面板
        NotifyAlivePlayersRoundEnd();

        // 4. 服务器开始倒计时 → 结束后重置全场
        StartCoroutine(RoundResetCoroutine());
    }

    /// <summary>
    /// 通知所有存活玩家：回合结束
    /// </summary>
    [Server]
    void NotifyAlivePlayersRoundEnd()
    {
        foreach (var ph in FindObjectsOfType<PlayerHealth>())
        {
            // 跳过死亡玩家（已经显示了 DeathPanel）
            if (ph.currentHP <= 0) continue;
            if (ph.connectionToClient == null) continue;

            ph.TargetShowRoundEndPanel(ph.connectionToClient);
        }
    }

    // ==================== 回合倒计时 ====================

    System.Collections.IEnumerator RoundResetCoroutine()
    {
        for (int i = 5; i > 0; i--)
        {
            // 向所有客户端广播倒计时
            RpcBroadcastCountdown(i);
            yield return new WaitForSeconds(1);
        }

        // 倒计时结束 → 重置全场
        ResetAllPlayers();
        _isRoundResetting = false;
    }

    /// <summary>
    /// 广播倒计时给所有客户端（死亡面板和回合结束面板都更新）
    /// </summary>
    [ClientRpc]
    void RpcBroadcastCountdown(int seconds)
    {
        // 更新死亡面板倒计时（如果有）
        var deathPanel = UIManager.GetInstance().GetPanel<DeathPanel>("DeathPanel");
        if (deathPanel != null)
        {
            deathPanel.UpdateCountdown(seconds);
        }

        // 更新回合结束面板倒计时（如果有）
        var roundEndPanel = UIManager.GetInstance().GetPanel<RoundEndPanel>("RoundEndPanel");
        if (roundEndPanel != null)
        {
            roundEndPanel.UpdateCountdown(seconds);
        }
    }

    // ==================== 全场重置 ====================

    /// <summary>
    /// 服务器：重置场上所有玩家（位置、血量、状态）
    /// </summary>
    [Server]
    void ResetAllPlayers()
    {
        foreach (var ph in FindObjectsOfType<PlayerHealth>())
        {
            ph.ResetPlayer();
        }
    }

    /// <summary>
    /// 服务器：重置单个玩家
    /// </summary>
    [Server]
    void ResetPlayer()
    {
        // 1. 传送到出生点（需要先禁用 CC 才能改 position）
        var myCC = GetComponent<CharacterController>();
        if (myCC != null) myCC.enabled = false;

        Transform spawn = NetworkManager.singleton.GetStartPosition();
        if (spawn != null)
        {
            transform.position = spawn.position;
            transform.rotation = spawn.rotation;
        }

        if (myCC != null) myCC.enabled = true;

        // 2. 先通知客户端恢复状态（IsDead=false、EnableInput → 重新显示 HUD 面板）
        RpcOnRoundReset();

        // 3. 隐藏死亡/回合结束面板
        if (connectionToClient != null)
        {
            TargetHideAllPanels(connectionToClient);
        }

        // 4. 最后才恢复 HP（SyncVar hook 会触发 UI 更新，此时面板已重新显示）
        currentHP = maxHP;
    }

    // ==================== 客户端 RPC ====================

    [ClientRpc]
    void RpcOnDeath()
    {
        var entity = GetComponent<PlayerEntity>();
        entity.IsDead = true;

        if (entity.Animator != null)
        {
            Debug.Log("播放死亡动画");
            entity.Animator.Play("Dead", 0, 0f);
        }

        if (isLocalPlayer)
        {
            entity.DisableInput();
        }
    }

    [ClientRpc]
    void RpcOnRoundReset()
    {
        var entity = GetComponent<PlayerEntity>();
        entity.IsDead = false;

        if (entity.Animator != null)
        {
            entity.Animator.Play("Movement", 0, 0f);
        }

        if (isLocalPlayer)
        {
            entity.EnableInput();
        }
    }

    // ==================== TargetRpc（定向通知） ====================

    [TargetRpc]
    void TargetShowDeathPanel(NetworkConnection target)
    {
        UIManager.GetInstance().ShowPanel<DeathPanel>("DeathPanel");
    }

    [TargetRpc]
    void TargetShowRoundEndPanel(NetworkConnection target)
    {
        UIManager.GetInstance().ShowPanel<RoundEndPanel>("RoundEndPanel",E_UI_Layer.Top);
    }

    [TargetRpc]
    void TargetHideAllPanels(NetworkConnection target)
    {
        UIManager.GetInstance().HidePanel("DeathPanel");
        UIManager.GetInstance().HidePanel("RoundEndPanel");
    }

    // 保留旧方法的兼容（如果外部还在调用）
    [TargetRpc]
    void TargetUpdateCountdown(NetworkConnection target, int seconds)
    {
        var deathPanel = UIManager.GetInstance().GetPanel<DeathPanel>("DeathPanel");
        if (deathPanel != null)
        {
            deathPanel.UpdateCountdown(seconds);
        }
    }
}
