using UnityEngine;

public class PlayerFallenState : PlayerBaseState
{
    private LayerMask groundLayer;

    public PlayerFallenState(PlayerEntity owner,LayerMask layerMask) : base(owner)
    {
        groundLayer = layerMask;
    }

    public override void OnEnter(object data)
    {
        Debug.Log("Enter Fallen State");
        base.OnEnter(data);
    }

    public override void OnUpdate()
    {
         if (!Owner.networkPlayer.isServer) return;

        base.OnUpdate();

        //继续下落
        if(Owner.VerticalVelocity > Owner.TerminalVelocity)
        {
            Owner.VerticalVelocity += Owner.Gravity * Time.deltaTime;
        }

        Vector3 myfinalVelocity = Owner.Momentum + new Vector3(0,Owner.VerticalVelocity,0);

        if (Controller.enabled)
        {
            Controller.Move(myfinalVelocity * Time.deltaTime);
        }


        if (Controller.isGrounded || Owner.CheckIsGrounded())
        {
            Owner.VerticalVelocity = -2f;

            SwitchState(EPlayerState.LandState);
        }
    }

}
