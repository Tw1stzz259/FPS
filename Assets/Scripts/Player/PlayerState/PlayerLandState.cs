using UnityEngine;

public class PlayerLandState : PlayerBaseState
{
    public PlayerLandState(PlayerEntity owner) : base(owner)
    {
    }

    public override void OnEnter(object data)
    {
        base.OnEnter(data);

        //重置 isAir 状态
        Owner.OnLand();
    
    }

    public override void OnLeave()
    {
        base.OnLeave();
        Owner.isAir = false;
    }

    public override void OnUpdate()
    {
        base.OnUpdate();

        // if(Input.moveInput.sqrMagnitude > 0.01)
        // {
        //     SwitchState(EPlayerState.MoveState);
        // }
        // else
        // {
        //     SwitchState(EPlayerState.IdleState);
        // }
    }
}
