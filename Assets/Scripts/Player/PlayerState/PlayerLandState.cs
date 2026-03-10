using Unity.VisualScripting;
using UnityEditor;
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
        Owner.OnLand();
    }

    public override void OnUpdate()
    {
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
