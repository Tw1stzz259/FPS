using UnityEngine;

public class PlayerLandState : PlayerBaseState
{
    public PlayerLandState(PlayerEntity owner) : base(owner)
    {
    }

    public override void OnEnter(object data)
    {
        base.OnEnter(data);
        Debug.Log("Enter Land State");

        // 关键：重置 isAir 状态
        Owner.OnLand();
    
    }

    public override void OnLeave()
    {
        base.OnLeave();
        // 确保离开 LandState 时 isAir 是 false（保险）
        Owner.isAir = false;
    }

    public override void OnUpdate()
    {
         if (!Owner.networkPlayer.isServer) return;

        base.OnUpdate();

        if(Input.moveInput.sqrMagnitude > 0.01)
        {
            SwitchState(EPlayerState.MoveState);
        }
        else
        {
            SwitchState(EPlayerState.IdleState);
        }
    }
}
